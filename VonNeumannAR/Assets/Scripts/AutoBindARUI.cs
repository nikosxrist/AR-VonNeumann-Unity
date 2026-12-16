using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class AutoBindARUI : MonoBehaviour
{
    void Start()
    {
        VonNeumannSimulator sim = GetComponent<VonNeumannSimulator>();
        TapToInspect inspect = GetComponent<TapToInspect>();

        // 1. Σύνδεση κειμένων προσομοίωσης (PhaseText & ExplanationText)
        if (sim != null)
        {
            GameObject phaseObj = GameObject.Find("PhaseText");
            if (phaseObj != null) sim.phaseUIText = phaseObj.GetComponent<TextMeshProUGUI>();

            GameObject expObj = GameObject.Find("ExplanationText");
            if (expObj != null) sim.explanationUIText = expObj.GetComponent<TextMeshProUGUI>();
        }

        // 2. Σύνδεση InfoPanel (ακόμα κι αν είναι απενεργοποιημένο στη σκηνή)
        if (inspect != null)
        {
            foreach (RectTransform rt in Resources.FindObjectsOfTypeAll<RectTransform>())
            {
                if (rt.gameObject.scene.IsValid())
                {
                    if (rt.name == "InfoPanel") inspect.infoPanel = rt.gameObject;
                    else if (rt.name == "TitleText") inspect.componentTitleText = rt.GetComponent<TextMeshProUGUI>();
                    else if (rt.name == "TheoryText") inspect.componentTheoryText = rt.GetComponent<TextMeshProUGUI>();
                }
            }
        }

        // 3. Αυτόματη σύνδεση των 7 κουμπιών του Canvas
        BindButton("Btn_Load", () => sim.SelectProgram(0));
        BindButton("Btn_Add", () => sim.SelectProgram(1));
        BindButton("Btn_Store", () => sim.SelectProgram(2));
        BindButton("Btn_Next", () => sim.NextStep());
        BindButton("Btn_Auto", () => sim.ToggleAutoPlay());
        BindButton("Btn_Reset", () => sim.ResetSimulation());

        if (inspect != null)
        {
            foreach (Button btn in Resources.FindObjectsOfTypeAll<Button>())
            {
                if (btn.gameObject.scene.IsValid() && btn.name == "Btn_Close")
                {
                    btn.onClick.RemoveAllListeners();
                    btn.onClick.AddListener(() => inspect.CloseInfoPanel());
                }
            }
        }
    }

    private void BindButton(string btnName, UnityEngine.Events.UnityAction action)
    {
        GameObject obj = GameObject.Find(btnName);
        if (obj != null && obj.TryGetComponent<Button>(out Button btn))
        {
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(action);
        }
    }
}