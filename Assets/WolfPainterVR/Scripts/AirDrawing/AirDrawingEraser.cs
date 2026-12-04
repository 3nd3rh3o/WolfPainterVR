using UnityEngine;

public class AirDrawingEraser : MonoBehaviour
{
    private const float MinRadius = 0.005f;
    private const float MaxRadius = 0.2f;

    [Header("Eraser")]
    [SerializeField] private Transform tip;

    [Header("Eraser settings")]
    [SerializeField, Range(MinRadius, MaxRadius)]
    private float eraserRadius = 0.03f;

    [Header("Erasing state")]
    [SerializeField] private bool isErasing = false;

    private void Start()
    {
        if (tip == null)
        {
            Debug.LogError("Eraser tip is missing.");
            enabled = false;
        }
    }

    private void Update()
    {
        if (isErasing)
        {
            EraseClosestStroke();
        }
    }

    // Enable erasing.
    public void StartErasing()
    {
        if (tip == null)
        {
            return;
        }

        isErasing = true;
    }

    // Disable erasing.
    public void StopErasing()
    {
        isErasing = false;
    }

    // Set the eraser radius.
    public void SetRadius(float radius)
    {
        if (float.IsNaN(radius) || float.IsInfinity(radius))
        {
            return;
        }

        eraserRadius = Mathf.Clamp(radius, MinRadius, MaxRadius);
    }

    // Return the current eraser radius.
    public float GetRadius()
    {
        return eraserRadius;
    }

    // Find and remove the closest stroke across all pens.
    private void EraseClosestStroke()
    {
        if (tip == null)
        {
            return;
        }

        AirDrawingPen[] pens = FindObjectsByType<AirDrawingPen>();

        AirDrawingPen closestPen = null;
        StrokeRenderer closestStroke = null;
        float closestDistance = float.PositiveInfinity;

        Vector3 eraserPosition = tip.position;

        // Search the stroke history of every pen.
        foreach (AirDrawingPen pen in pens)
        {
            StrokeRenderer stroke = pen.FindClosestStroke(
                eraserPosition,
                out float distance
            );

            if (stroke != null &&
                distance <= eraserRadius &&
                distance < closestDistance)
            {
                closestDistance = distance;
                closestStroke = stroke;
                closestPen = pen;
            }
        }

        // Ask the owner to remove the selected stroke.
        if (closestPen != null && closestStroke != null)
        {
            closestPen.RemoveStroke(closestStroke);
        }
    }

    // Stop erasing when the component is disabled.
    private void OnDisable()
    {
        StopErasing();
    }

    // Display the eraser radius in the Scene view.
    private void OnDrawGizmosSelected()
    {
        if (tip == null)
        {
            return;
        }

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(tip.position, eraserRadius);
    }
}