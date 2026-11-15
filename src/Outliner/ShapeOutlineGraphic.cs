using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Outliner;

/// <summary>
/// Draws a thick, rounded polyline as a single UI mesh. Search uses this so an
/// irregular grid shape (for example an L-shaped module or a weapon) gets one
/// outline that follows the occupied cells instead of a bounding rectangle.
/// </summary>
public sealed class OutlinerShapeGraphic : MaskableGraphic
{
    private const int JointSegments = 8;

    private readonly List<List<Vector2>> paths = new List<List<Vector2>>();
    private float thickness = 1f;

    internal void SetOutline(List<List<Vector2>> pathList, float strokeWidth, Color tint)
    {
        paths.Clear();
        if (pathList != null)
        {
            for (int i = 0; i < pathList.Count; i++)
            {
                List<Vector2> path = pathList[i];
                if (path != null && path.Count >= 2)
                {
                    paths.Add(new List<Vector2>(path));
                }
            }
        }

        thickness = Mathf.Max(0.1f, strokeWidth);
        color = tint;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper helper)
    {
        helper.Clear();
        if (paths.Count == 0 || thickness <= 0f)
        {
            return;
        }

        Color32 tint = color;
        float radius = thickness * 0.5f;

        for (int pathIndex = 0; pathIndex < paths.Count; pathIndex++)
        {
            List<Vector2> points = paths[pathIndex];
            for (int i = 0; i < points.Count; i++)
            {
                Vector2 a = points[i];
                Vector2 b = points[(i + 1) % points.Count];
                Vector2 delta = b - a;
                if (delta.sqrMagnitude < 0.0001f)
                {
                    continue;
                }

                Vector2 normal = new Vector2(-delta.y, delta.x).normalized * radius;
                AddQuad(helper, a + normal, b + normal, b - normal, a - normal, tint);
            }

            // Round joins hide the small gaps where two independently expanded
            // line segments meet at a concave corner.
            for (int i = 0; i < points.Count; i++)
            {
                AddDisc(helper, points[i], radius, tint);
            }
        }
    }

    private static void AddQuad(
        VertexHelper helper,
        Vector2 a,
        Vector2 b,
        Vector2 c,
        Vector2 d,
        Color32 tint)
    {
        int index = helper.currentVertCount;
        helper.AddVert(a, tint, Vector2.zero);
        helper.AddVert(b, tint, Vector2.zero);
        helper.AddVert(c, tint, Vector2.zero);
        helper.AddVert(d, tint, Vector2.zero);
        helper.AddTriangle(index, index + 1, index + 2);
        helper.AddTriangle(index, index + 2, index + 3);
    }

    private static void AddDisc(VertexHelper helper, Vector2 center, float radius, Color32 tint)
    {
        if (radius <= 0.01f)
        {
            return;
        }

        int centerIndex = helper.currentVertCount;
        helper.AddVert(center, tint, Vector2.zero);

        for (int i = 0; i < JointSegments; i++)
        {
            float angle = (Mathf.PI * 2f * i) / JointSegments;
            Vector2 point = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            helper.AddVert(point, tint, Vector2.zero);
        }

        for (int i = 0; i < JointSegments; i++)
        {
            int next = (i + 1) % JointSegments;
            helper.AddTriangle(centerIndex, centerIndex + 1 + i, centerIndex + 1 + next);
        }
    }
}
