
using System.Collections.Generic;
using UnityEngine;

public static class StrokeGeometry
{
    // Compute the distance between a point and a segment.
    public static float DistanceToSegment(
        Vector3 point,
        Vector3 start,
        Vector3 end)
    {
        Vector3 segment = end - start;

        float lengthSquared = segment.sqrMagnitude;

        // Handle degenerate segments.
        if (lengthSquared <= 1e-12f)
        {
            return Vector3.Distance(point, start);
        }

        float t = Vector3.Dot(
            point - start,
            segment
        ) / lengthSquared;

        t = Mathf.Clamp01(t);

        Vector3 closestPoint = start + t * segment;

        return Vector3.Distance(point, closestPoint);
    }


    // Compute the minimum distance to a polyline.
    public static float DistanceToStroke(
        Vector3 point,
        IReadOnlyList<Vector3> points)
    {
        if (points == null || points.Count == 0)
        {
            return float.PositiveInfinity;
        }

        if (points.Count == 1)
        {
            return Vector3.Distance(point, points[0]);
        }

        float minDistance = float.PositiveInfinity;

        for (int i = 0; i < points.Count - 1; i++)
        {
            float distance = DistanceToSegment(
                point,
                points[i],
                points[i + 1]
            );

            minDistance = Mathf.Min(minDistance, distance);
        }

        return minDistance;
    }
}
