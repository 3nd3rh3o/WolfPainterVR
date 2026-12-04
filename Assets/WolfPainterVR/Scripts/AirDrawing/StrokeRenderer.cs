
using System.Collections.Generic;
using UnityEngine;

public abstract class StrokeRenderer : MonoBehaviour
{
    private List<Vector3> strokePoints = new List<Vector3>();
    private float strokeWidth;

    // Initialize the stroke rendering settings.
    public abstract void Initialize(
        Material material,
        Color color,
        float width
    );

    // Update the stroke geometry.
    public abstract void UpdateStroke(List<Vector3> points);


    // Store the geometry used for spatial detection.
    public void SetStrokeGeometry(
        List<Vector3> points,
        float width)
    {
        strokePoints = new List<Vector3>(points);
        strokeWidth = width;
    }


    // Compute the distance to the stroke surface.
    public float DistanceToStroke(Vector3 position)
    {
        float distance = StrokeGeometry.DistanceToStroke(
            position,
            strokePoints
        );

        return Mathf.Max(
            0f,
            distance - strokeWidth * 0.5f
        );
    }
}
