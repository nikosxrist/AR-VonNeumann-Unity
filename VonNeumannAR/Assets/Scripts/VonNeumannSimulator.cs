using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class VonNeumannSimulator : MonoBehaviour
{
    [System.Serializable]
    public class SimulationStep
    {
        public string phaseTitle;          
        [TextArea(2, 4)]
        public string explanation;          
        public Transform startPoint;        
        public Transform endPoint;          
        public Renderer activeBusOrBlock;   
        public Material inactiveMaterial;   
        public Material activeGlowMaterial; 
        public bool updateRegistersAfter;   
    }

    [Header("3D Αντικείμενα Πλακέτας")]
    public Transform dataPacket;
    public float packetSpeed = 0.25f;

    [Header("3D Κείμενα Καταχωρητών & RAM")]
    public TextMeshPro pcText3D;
    public TextMeshPro irText3D;
    public TextMeshPro accText3D;
    public TextMeshPro[] ramCellsText3D; 

    [Header("Σημεία Αναφοράς (Transforms)")]
    public Transform pcPoint;
    public Transform irPoint;
    public Transform aluPoint;
    public Transform accPoint;
    public Transform ramPoint;

    [Header("Buses & Materials")]
    public Renderer addressBusRenderer;
    public Renderer dataBusRenderer;
    public Renderer controlBusRenderer;
    public Material addressDimMat, addressGlowMat;
    public Material dataDimMat, dataGlowMat;
    public Material controlDimMat, controlGlowMat;

    [Header("2D UI Σκηνής (Συνδέονται αυτόματα ή χειροκίνητα)")]
    public TextMeshProUGUI phaseUIText;
    public TextMeshProUGUI explanationUIText;

    
    private int[] ram = new int[8] { 104, 205, 306, 0, 15, 25, 0, 99 }; 
    private int pc = 0;
    private string ir = "NOP";
    private int acc = 0;

    private int selectedProgram = 0; 
    private List<SimulationStep> currentSteps = new List<SimulationStep>();
    private int stepIndex = -1;
    private bool isAnimating = false;
    private bool isAutoPlaying = false;
    private Renderer lastLitRenderer;
    private Material lastDimMaterial;

    void Start()
    {
        if (dataPacket != null) dataPacket.gameObject.SetActive(false);

        
        if (phaseUIText == null)
            phaseUIText = GameObject.Find("PhaseText")?.GetComponent<TextMeshProUGUI>();
        if (explanationUIText == null)
            explanationUIText = GameObject.Find("ExplanationText")?.GetComponent<TextMeshProUGUI>();

        BuildProgramSteps(0);
        RefreshAll3DTexts();
        UpdateBottomUI("ΕΤΟΙΜΟ", "Επίλεξε εντολή και πάτησε Next Step ή Auto Play.");
    }

    
    public void SelectProgram(int programIndex)
    {
        selectedProgram = programIndex;
        ResetSimulation();
    }

    public void NextStep()
    {
        if (isAnimating) return;

        stepIndex++;
        if (stepIndex >= currentSteps.Count)
        {
            UpdateBottomUI("ΟΛΟΚΛΗΡΩΘΗΚΕ", "Η εκτέλεση της εντολής τελείωσε. Πάτησε Reset για επανάληψη.");
            isAutoPlaying = false;
            return;
        }

        StartCoroutine(ExecuteSingleStep(currentSteps[stepIndex], stepIndex));
    }

    public void ToggleAutoPlay()
    {
        isAutoPlaying = !isAutoPlaying;
        if (isAutoPlaying && !isAnimating)
        {
            StartCoroutine(AutoPlayRoutine());
        }
    }

    public void ResetSimulation()
    {
        StopAllCoroutines();
        isAnimating = false;
        isAutoPlaying = false;
        stepIndex = -1;
        RestoreLastMaterial();

        if (dataPacket != null) dataPacket.gameObject.SetActive(false);

        
        ram = new int[8] { 104, 205, 306, 0, 15, 25, 0, 99 };
        pc = selectedProgram;
        ir = "---";
        if (selectedProgram == 0) acc = 0;       
        if (selectedProgram == 1) acc = 15;      
        if (selectedProgram == 2) acc = 40;      

        BuildProgramSteps(selectedProgram);
        RefreshAll3DTexts();
        UpdateBottomUI("RESET", "Έτοιμο για εκτέλεση: " + GetProgramName(selectedProgram));
    }

    private IEnumerator AutoPlayRoutine()
    {
        while (isAutoPlaying && stepIndex + 1 < currentSteps.Count)
        {
            NextStep();
            while (isAnimating) yield return null;
            yield return new WaitForSeconds(1.0f);
        }
        isAutoPlaying = false;
    }

    private IEnumerator ExecuteSingleStep(SimulationStep step, int index)
    {
        isAnimating = true;
        UpdateBottomUI(step.phaseTitle, step.explanation);

        RestoreLastMaterial();
        if (step.activeBusOrBlock != null && step.activeGlowMaterial != null)
        {
            lastLitRenderer = step.activeBusOrBlock;
            lastDimMaterial = step.inactiveMaterial;
            step.activeBusOrBlock.material = step.activeGlowMaterial;
        }

        if (dataPacket != null && step.startPoint != null && step.endPoint != null)
        {
            dataPacket.gameObject.SetActive(true);
            Vector3 start = step.startPoint.position + Vector3.up * 0.015f;
            Vector3 end = step.endPoint.position + Vector3.up * 0.015f;
            dataPacket.position = start;

            while (Vector3.Distance(dataPacket.position, end) > 0.002f)
            {
                dataPacket.position = Vector3.MoveTowards(dataPacket.position, end, packetSpeed * Time.deltaTime);
                yield return null;
            }
        }

        if (step.updateRegistersAfter)
        {
            ApplyStateChangesForStep(index);
            RefreshAll3DTexts();
        }

        isAnimating = false;
    }

    private void ApplyStateChangesForStep(int index)
    {
        if (selectedProgram == 0) 
        {
            if (index == 1) { ir = "LOAD 04"; pc = 1; }
            if (index == 3) { acc = ram[4]; } 
        }
        else if (selectedProgram == 1) 
        {
            if (index == 1) { ir = "ADD 05"; pc = 2; }
            if (index == 3) { acc = acc + ram[5]; } 
        }
        else if (selectedProgram == 2) 
        {
            if (index == 1) { ir = "STORE 06"; pc = 3; }
            if (index == 3) { ram[6] = acc; } 
        }
    }

    private void BuildProgramSteps(int prog)
    {
        currentSteps.Clear();
        string progName = GetProgramName(prog);
        string targetAddr = prog == 0 ? "0x04" : (prog == 1 ? "0x05" : "0x06");

        
        currentSteps.Add(new SimulationStep
        {
            phaseTitle = "1. FETCH (Address Bus)",
            explanation = $"Ο Program Counter στέλνει τη διεύθυνση εντολής 0x0{prog} στη RAM μέσω του Address Bus.",
            startPoint = pcPoint,
            endPoint = ramPoint,
            activeBusOrBlock = addressBusRenderer,
            inactiveMaterial = addressDimMat,
            activeGlowMaterial = addressGlowMat,
            updateRegistersAfter = false
        });

        
        currentSteps.Add(new SimulationStep
        {
            phaseTitle = "2. FETCH & DECODE (Data Bus)",
            explanation = $"Η RAM επιστρέφει την εντολή '{progName}' στον Instruction Register (IR) και η CU την αποκωδικοποιεί.",
            startPoint = ramPoint,
            endPoint = irPoint,
            activeBusOrBlock = dataBusRenderer,
            inactiveMaterial = dataDimMat,
            activeGlowMaterial = dataGlowMat,
            updateRegistersAfter = true
        });

        
        currentSteps.Add(new SimulationStep
        {
            phaseTitle = "3. EXECUTE (Address Bus)",
            explanation = $"Η CPU στέλνει τη διεύθυνση τελεστέου ({targetAddr}) στη RAM μέσω του Address Bus.",
            startPoint = irPoint,
            endPoint = ramPoint,
            activeBusOrBlock = addressBusRenderer,
            inactiveMaterial = addressDimMat,
            activeGlowMaterial = addressGlowMat,
            updateRegistersAfter = false
        });

        
        if (prog == 0) 
        {
            currentSteps.Add(new SimulationStep
            {
                phaseTitle = "4. EXECUTE (Data Bus -> ACC)",
                explanation = "Η τιμή 15 από τη θέση 0x04 μεταφέρεται μέσω του Data Bus στον Accumulator (ACC).",
                startPoint = ramPoint,
                endPoint = accPoint,
                activeBusOrBlock = dataBusRenderer,
                inactiveMaterial = dataDimMat,
                activeGlowMaterial = dataGlowMat,
                updateRegistersAfter = true
            });
        }
        else if (prog == 1) 
        {
            currentSteps.Add(new SimulationStep
            {
                phaseTitle = "4. EXECUTE (Data Bus -> ALU)",
                explanation = "Η τιμή 25 από τη 0x05 πηγαίνει στην ALU, προστίθεται στον ACC (15+25=40) και αποθηκεύεται.",
                startPoint = ramPoint,
                endPoint = aluPoint,
                activeBusOrBlock = dataBusRenderer,
                inactiveMaterial = dataDimMat,
                activeGlowMaterial = dataGlowMat,
                updateRegistersAfter = true
            });
        }
        else 
        {
            currentSteps.Add(new SimulationStep
            {
                phaseTitle = "4. EXECUTE (ACC -> RAM)",
                explanation = "Η τιμή του ACC (40) στέλνεται μέσω του Data Bus και εγγράφεται στη θέση μνήμης 0x06.",
                startPoint = accPoint,
                endPoint = ramPoint,
                activeBusOrBlock = dataBusRenderer,
                inactiveMaterial = dataDimMat,
                activeGlowMaterial = dataGlowMat,
                updateRegistersAfter = true
            });
        }
    }

    private void RefreshAll3DTexts()
    {
        if (pcText3D != null) pcText3D.text = $"PC: 0x0{pc}";
        if (irText3D != null) irText3D.text = $"IR: {ir}";
        if (accText3D != null) accText3D.text = $"ACC: {acc}";

        if (ramCellsText3D != null)
        {
            for (int i = 0; i < ramCellsText3D.Length && i < ram.Length; i++)
            {
                if (ramCellsText3D[i] != null)
                    ramCellsText3D[i].text = $"0x0{i}: {ram[i]}";
            }
        }
    }

    private void RestoreLastMaterial()
    {
        if (lastLitRenderer != null && lastDimMaterial != null)
        {
            lastLitRenderer.material = lastDimMaterial;
            lastLitRenderer = null;
        }
    }

    private string GetProgramName(int prog)
    {
        if (prog == 0) return "LOAD 04";
        if (prog == 1) return "ADD 05";
        return "STORE 06";
    }

    private void UpdateBottomUI(string phase, string desc)
    {
        if (phaseUIText != null) phaseUIText.text = phase;
        if (explanationUIText != null) explanationUIText.text = desc;
    }
}