
using System.Collections.Generic;
using UnityEngine;

public enum StrokeRenderMode
{
    LineRenderer,
    TubeMesh
}

public class AirDrawingPen : MonoBehaviour
{
    private const float MinWidth = 0.001f;
    private const float MaxWidth = 0.1f;

    [Header("Pen")]
    [SerializeField] private Transform tip;

    [Header("Rendering")]
    [SerializeField]
    private StrokeRenderMode renderMode = StrokeRenderMode.LineRenderer;

    [Header("Drawing settings")]
    [SerializeField] private Color color = Color.blue;
    [SerializeField, Range(MinWidth, MaxWidth)]
    private float width = 0.01f;
    [SerializeField] private float minDistance = 0.005f;
    [SerializeField] private Material lineMaterial;
    [SerializeField] private Material tubeMaterial;

    [Header("Tube settings")]
    [SerializeField, Range(3, 32)]
    private int radialSegments = 8;

    [Header("Curve smoothing")]
    [SerializeField] private bool useSmoothing = true;

    [SerializeField, Range(1, 20)]
    private int subdivisions = 5;

    [Header("Drawing state")]
    [SerializeField] private bool isDrawing = false;

    private StrokeRenderer currentStroke;
    private float currentStrokeWidth;
    private Vector3 lastPosition;

    // Store original positions before interpolation.
    private List<Vector3> rawPoints = new List<Vector3>();

    // Store completed strokes in creation order.
    private List<StrokeRenderer> strokeHistory = new List<StrokeRenderer>();

    private void Start()
    {
        if (tip == null)
        {
            Debug.LogError("Pen tip is missing.");
            enabled = false;
        }
    }

    private void Update()
    {
        // Handle drawing state.
        if (!isDrawing)
        {
            if (currentStroke != null)
            {
                StopDrawing();
            }

            return;
        }

        if (currentStroke == null)
        {
            StartDrawing();

            if (currentStroke == null)
            {
                return;
            }
        }

        Vector3 currentPosition = tip.position;

        // Sample a point only after sufficient movement.
        if (Vector3.Distance(lastPosition, currentPosition) >= minDistance)
        {
            AddPoint(currentPosition);
        }
    }


    public void StartDrawing()
    {
        if (currentStroke != null || tip == null)
        {
            return;
        }

        Material selectedMaterial =
            renderMode == StrokeRenderMode.LineRenderer
                ? lineMaterial
                : tubeMaterial;

        if (selectedMaterial == null)
        {
            Debug.LogError("Selected rendering material is missing.");
            isDrawing = false;
            return;
        }

        isDrawing = true;

        CreateStroke(selectedMaterial);
    }


    public void StopDrawing()
    {
        isDrawing = false;

        if (currentStroke != null)
        {
            if (rawPoints.Count < 2)
            {
                // Remove incomplete strokes.
                Destroy(currentStroke.gameObject);
            }
            else
            {
                // Register the completed stroke.
                strokeHistory.Add(currentStroke);
            }
        }

        currentStroke = null;
        rawPoints.Clear();
    }


    // Set the color for future strokes.
    public void SetColor(Color newColor)
    {
        color = newColor;
    }

    // Return the current pen color.
    public Color GetColor()
    {
        return color;
    }


    // Set the width for future strokes.
    public void SetWidth(float newWidth)
    {
        if (float.IsNaN(newWidth) || float.IsInfinity(newWidth))
        {
            return;
        }

        width = Mathf.Clamp(newWidth, MinWidth, MaxWidth);
    }

    // Return the current pen width.
    public float GetWidth()
    {
        return width;
    }

    // Remove the latest completed stroke.
    public void Undo()
    {
        // Ignore undo while drawing.
        if (isDrawing || currentStroke != null)
        {
            return;
        }

        while (strokeHistory.Count > 0)
        {
            int lastIndex = strokeHistory.Count - 1;
            StrokeRenderer lastStroke = strokeHistory[lastIndex];

            // Remove invalid references.
            if (lastStroke == null)
            {
                strokeHistory.RemoveAt(lastIndex);
                continue;
            }

            RemoveStroke(lastStroke);
            return;
        }
    }

    // Check whether a completed stroke can be removed.
    public bool CanUndo()
    {
        if (isDrawing || currentStroke != null)
        {
            return false;
        }

        for (int i = strokeHistory.Count - 1; i >= 0; i--)
        {
            if (strokeHistory[i] != null)
            {
                return true;
            }
        }

        return false;
    }


    // Find the closest completed stroke.
    public StrokeRenderer FindClosestStroke(
        Vector3 position,
        out float closestDistance)
    {
        StrokeRenderer closestStroke = null;
        closestDistance = float.PositiveInfinity;

        for (int i = strokeHistory.Count - 1; i >= 0; i--)
        {
            StrokeRenderer stroke = strokeHistory[i];

            // Remove invalid references.
            if (stroke == null)
            {
                strokeHistory.RemoveAt(i);
                continue;
            }

            float distance = stroke.DistanceToStroke(position);

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestStroke = stroke;
            }
        }

        return closestStroke;
    }

    // Remove a completed stroke from the history and scene.
    public bool RemoveStroke(StrokeRenderer stroke)
    {
        if (stroke == null)
        {
            return false;
        }

        if (!strokeHistory.Remove(stroke))
        {
            return false;
        }

        Destroy(stroke.gameObject);

        return true;
    }

    private void CreateStroke(Material material)
    {
        rawPoints.Clear();

        GameObject strokeObject = new GameObject("AirStroke");

        // Select the rendering strategy.
        switch (renderMode)
        {
            case StrokeRenderMode.LineRenderer:

                strokeObject.name = "AirStroke_Line";

                currentStroke =
                    strokeObject.AddComponent<LineStrokeRenderer>();

                break;

            case StrokeRenderMode.TubeMesh:

                strokeObject.name = "AirStroke_Tube";

                TubeStrokeRenderer tubeRenderer =
                    strokeObject.AddComponent<TubeStrokeRenderer>();

                tubeRenderer.SetRadialSegments(radialSegments);

                currentStroke = tubeRenderer;

                break;
        }

        SetWidth(width);

        currentStrokeWidth = width;

        currentStroke.Initialize(
            material,
            color,
            currentStrokeWidth
        );

        AddPoint(tip.position);
    }

    private void AddPoint(Vector3 position)
    {
        rawPoints.Add(position);
        lastPosition = position;

        UpdateStroke();
    }

    private void UpdateStroke()
    {
        List<Vector3> displayPoints;

        if (useSmoothing)
        {
            displayPoints = CatmullRomSpline.GenerateCurve(
                rawPoints,
                subdivisions
            );
        }
        else
        {
            displayPoints = rawPoints;
        }

        // Delegate geometry updates to the rendering strategy.
        currentStroke.UpdateStroke(displayPoints);

        // Store the geometry for eraser detection.
        currentStroke.SetStrokeGeometry(
            displayPoints,
            currentStrokeWidth
        );
    }

}
