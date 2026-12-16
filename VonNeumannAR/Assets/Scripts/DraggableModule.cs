using UnityEngine;
using UnityEngine.Events;

public class DraggableModule : MonoBehaviour
{
    [Header("Ρυθμίσεις Κουμπώματος (Snap)")]
    [Tooltip("Το κενό αντικείμενο-υποδοχή πάνω στην πλακέτα όπου πρέπει να κουμπώσει")]
    public Transform targetSlot;

    [Tooltip("Απόσταση (σε μέτρα) στην οποία γίνεται το αυτόματο snap (0.04 = 4cm)")]
    public float snapDistance = 0.04f;

    [Header("Οπτική Αλλαγή (Materials)")]
    [Tooltip("Ο δίαυλος ή το slot που αλλάζει χρώμα όταν κουμπώσει")]
    public Renderer connectionRenderer;
    public Material connectedMaterial;

    [Header("Προαιρετικό Event (π.χ. για ξεκλείδωμα εντολής OUT)")]
    public UnityEvent onModuleSnapped;

    private Camera mainCam;
    private bool isDragging = false;
    private bool isSnapped = false;
    private Plane dragPlane;
    private Vector3 offset;

    void Start()
    {
        mainCam = Camera.main;
    }

    void Update()
    {
        if (isSnapped) return;

        // Υποστήριξη τόσο για Touch (κινητό) όσο και για Mouse (δοκιμή στον υπολογιστή)
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Began)
                TryStartDrag(touch.position);
            else if (touch.phase == TouchPhase.Moved && isDragging)
                ContinueDrag(touch.position);
            else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                EndDrag();
        }
        else
        {
            if (Input.GetMouseButtonDown(0))
                TryStartDrag(Input.mousePosition);
            else if (Input.GetMouseButton(0) && isDragging)
                ContinueDrag(Input.mousePosition);
            else if (Input.GetMouseButtonUp(0) && isDragging)
                EndDrag();
        }
    }

    private void TryStartDrag(Vector2 screenPos)
    {
        if (mainCam == null) mainCam = Camera.main;
        if (mainCam == null) return;

        Ray ray = mainCam.ScreenPointToRay(screenPos);
        if (Physics.Raycast(ray, out RaycastHit hit, 10f))
        {
            // Ελέγχουμε αν το πάτημα έγινε πάνω σε αυτό το module
            if (hit.transform == transform || hit.transform.IsChildOf(transform))
            {
                isDragging = true;

                // Φτιάχνουμε επίπεδο κίνησης παράλληλο με την πλακέτα στο ύψος του module
                Vector3 planeNormal = transform.parent != null ? transform.parent.up : Vector3.up;
                dragPlane = new Plane(planeNormal, transform.position);

                if (dragPlane.Raycast(ray, out float enter))
                {
                    offset = transform.position - ray.GetPoint(enter);
                }
            }
        }
    }

    private void ContinueDrag(Vector2 screenPos)
    {
        Ray ray = mainCam.ScreenPointToRay(screenPos);
        if (dragPlane.Raycast(ray, out float enter))
        {
            transform.position = ray.GetPoint(enter) + offset;

            // Έλεγχος αν πλησίασε αρκετά κοντά στο targetSlot
            if (targetSlot != null && Vector3.Distance(transform.position, targetSlot.position) <= snapDistance)
            {
                SnapToSlot();
            }
        }
    }

    private void EndDrag()
    {
        isDragging = false;
        if (targetSlot != null && Vector3.Distance(transform.position, targetSlot.position) <= snapDistance)
        {
            SnapToSlot();
        }
    }

    private void SnapToSlot()
    {
        isDragging = false;
        isSnapped = true;

        // Ακριβής τοποθέτηση και ευθυγράμμιση πάνω στην υποδοχή
        transform.position = targetSlot.position;
        transform.rotation = targetSlot.rotation;

        // Αλλαγή υλικού (Material) σε φωτεινό/πράσινο
        if (connectionRenderer != null && connectedMaterial != null)
        {
            connectionRenderer.material = connectedMaterial;
        }

        onModuleSnapped?.Invoke();
    }
}