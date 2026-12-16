using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

public class TapToInspect : MonoBehaviour
{
    [Header("UI Καρτέλα Πληροφοριών")]
    public GameObject infoPanel;
    public TextMeshProUGUI componentTitleText;
    public TextMeshProUGUI componentTheoryText;

    void Update()
    {
        
        if (Input.GetMouseButtonDown(0))
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            CheckRaycast(Input.mousePosition);
        }
        else if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(Input.GetTouch(0).fingerId))
                return;

            CheckRaycast(Input.GetTouch(0).position);
        }
    }

    private void CheckRaycast(Vector2 screenPosition)
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        Ray ray = cam.ScreenPointToRay(screenPosition);
        if (Physics.Raycast(ray, out RaycastHit hit, 10f))
        {
            DraggableModule draggable = hit.transform.GetComponentInParent<DraggableModule>();
            if (draggable != null && !draggable.isSnapped) return;

            string hitName = hit.collider.gameObject.name.ToUpper();

            if (hitName.Contains("ALU"))
            {
                ShowInfo("ALU (Arithmetic Logic Unit)",
                    "Αριθμητική & Λογική Μονάδα: Εκτελεί αριθμητικές πράξεις (π.χ. ADD) και λογικές συγκρίσεις πάνω στα δεδομένα των καταχωρητών.");
            }
            else if (hitName.Contains("CU"))
            {
                ShowInfo("Control Unit (Μονάδα Ελέγχου)",
                    "Αποκωδικοποιεί την εντολή από τον IR και παράγει τα σήματα χρονισμού (Control Bus) που συντονίζουν CPU, RAM και I/O.");
            }
            else if (hitName.Contains("RAM"))
            {
                ShowInfo("RAM (Κύρια Μνήμη)",
                    "Στην αρχιτεκτονική Von Neumann αποθηκεύει στον ίδιο χώρο τόσο τις εντολές του προγράμματος όσο και τα δεδομένα.");
            }
            else if (hitName.Contains("IO") || hitName.Contains("I/O"))
            {
                ShowInfo("I/O (Μονάδα Εισόδου/Εξόδου)",
                    "Επιτρέπει την επικοινωνία του επεξεργαστή με εξωτερικές συσκευές μέσω του κοινού System Bus.");
            }
        }
    }

    private void ShowInfo(string title, string theory)
    {
        if (infoPanel == null) return;
        infoPanel.SetActive(true);
        if (componentTitleText != null) componentTitleText.text = title;
        if (componentTheoryText != null) componentTheoryText.text = theory;
    }

    public void CloseInfoPanel()
    {
        if (infoPanel != null) infoPanel.SetActive(false);
    }
}