using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds a drawn track segment by appending world-space points to a LineRenderer and EdgeCollider2D.
/// </summary>
public class LineBehaviour : MonoBehaviour
{
    const float MinPointSpacing = 0.1f;

    public LineRenderer line;
    public EdgeCollider2D lineCollider;
    public List<Vector2> points = new List<Vector2>();

    /// <summary>
    /// Appends a point if it is far enough from the previous point, clamping to <paramref name="maxAllowedLength"/>.
    /// Returns the actual world distance added (0 for the initial anchor point or if skipped).
    /// </summary>
    public float TryAddPoint(Vector2 worldPoint, float maxAllowedLength)
    {
        if (points == null) points = new List<Vector2>();

        if (points.Count == 0)
        {
            AddPoint(worldPoint);
            return 0f;
        }

        Vector2 last = points[points.Count - 1];
        float dist = Vector2.Distance(last, worldPoint);
        if (dist < MinPointSpacing || maxAllowedLength <= 0f) return 0f;

        if (dist > maxAllowedLength)
        {
            worldPoint = last + (worldPoint - last).normalized * maxAllowedLength;
            dist = maxAllowedLength;
        }

        AddPoint(worldPoint);
        return dist;
    }

    void AddPoint(Vector2 point)
    {
        points.Add(point);
        line.positionCount = points.Count;
        line.SetPosition(points.Count - 1, point);
        if (points.Count > 1) lineCollider.points = points.ToArray();
    }
}
