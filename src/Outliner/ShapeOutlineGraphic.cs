using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Outliner;

/// <summary>
/// Draws a thick, rounded polyline as a single UI mesh. It supports rectangular
/// cut-outs so warning icons can keep a clean one-pixel gap from the outline.
/// </summary>
public sealed class OutlinerShapeGraphic : MaskableGraphic
{
    private const int JointSegments = 8;

    private struct Interval
    {
        internal float Start;
        internal float End;

        internal Interval(float start, float end)
        {
            Start = start;
            End = end;
        }
    }

    private readonly List<List<Vector2>> paths = new List<List<Vector2>>();
    private readonly List<Rect> exclusions = new List<Rect>();
    private readonly List<Interval> blocked = new List<Interval>();
    private float thickness = 1f;

    internal void SetOutline(List<List<Vector2>> pathList, float strokeWidth, Color tint)
    {
        SetOutline(pathList, strokeWidth, tint, null);
    }

    internal void SetOutline(
        List<List<Vector2>> pathList,
        float strokeWidth,
        Color tint,
        List<Rect> exclusionRects)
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
        float padding = (thickness * 0.5f) + 1f;
        exclusions.Clear();
        if (exclusionRects != null)
        {
            for (int i = 0; i < exclusionRects.Count; i++)
            {
                Rect rect = exclusionRects[i];
                exclusions.Add(new Rect(
                    rect.xMin - padding,
                    rect.yMin - padding,
                    rect.width + (padding * 2f),
                    rect.height + (padding * 2f)));
            }
        }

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
                AddClippedSegment(helper, a, b, radius, tint);
            }

            // Round joins hide the small gaps where two independently expanded
            // line segments meet at a concave corner. They are omitted when the
            // icon cut-out reaches them.
            for (int i = 0; i < points.Count; i++)
            {
                if (!IsBlocked(points[i]))
                {
                    AddDisc(helper, points[i], radius, tint);
                }
            }
        }
    }

    private void AddClippedSegment(
        VertexHelper helper,
        Vector2 a,
        Vector2 b,
        float radius,
        Color32 tint)
    {
        if ((b - a).sqrMagnitude < 0.0001f)
        {
            return;
        }

        if (exclusions.Count == 0)
        {
            AddSegmentQuad(helper, a, b, 0f, 1f, radius, tint);
            return;
        }

        blocked.Clear();
        for (int i = 0; i < exclusions.Count; i++)
        {
            if (TryGetInsideInterval(a, b, exclusions[i], out float start, out float end))
            {
                blocked.Add(new Interval(start, end));
            }
        }

        if (blocked.Count == 0)
        {
            AddSegmentQuad(helper, a, b, 0f, 1f, radius, tint);
            return;
        }

        blocked.Sort((left, right) => left.Start.CompareTo(right.Start));
        float cursor = 0f;
        for (int i = 0; i < blocked.Count; i++)
        {
            Interval interval = blocked[i];
            if (interval.Start > cursor)
            {
                AddSegmentQuad(helper, a, b, cursor, interval.Start, radius, tint);
            }

            if (interval.End > cursor)
            {
                cursor = interval.End;
            }
        }

        if (cursor < 1f)
        {
            AddSegmentQuad(helper, a, b, cursor, 1f, radius, tint);
        }
    }

    private static void AddSegmentQuad(
        VertexHelper helper,
        Vector2 a,
        Vector2 b,
        float start,
        float end,
        float radius,
        Color32 tint)
    {
        if (end - start <= 0.0001f)
        {
            return;
        }

        Vector2 from = Vector2.LerpUnclamped(a, b, start);
        Vector2 to = Vector2.LerpUnclamped(a, b, end);
        Vector2 delta = to - from;
        if (delta.sqrMagnitude < 0.0001f)
        {
            return;
        }

        Vector2 normal = new Vector2(-delta.y, delta.x).normalized * radius;
        AddQuad(helper, from + normal, to + normal, to - normal, from - normal, tint);
    }

    private static bool TryGetInsideInterval(
        Vector2 a,
        Vector2 b,
        Rect rect,
        out float start,
        out float end)
    {
        start = 0f;
        end = 1f;
        Vector2 delta = b - a;

        if (Mathf.Abs(delta.x) < 0.0001f)
        {
            if (a.x < rect.xMin || a.x > rect.xMax)
            {
                return false;
            }
        }
        else
        {
            float first = (rect.xMin - a.x) / delta.x;
            float last = (rect.xMax - a.x) / delta.x;
            if (first > last)
            {
                float swap = first;
                first = last;
                last = swap;
            }

            start = Mathf.Max(start, first);
            end = Mathf.Min(end, last);
        }

        if (Mathf.Abs(delta.y) < 0.0001f)
        {
            if (a.y < rect.yMin || a.y > rect.yMax)
            {
                return false;
            }
        }
        else
        {
            float first = (rect.yMin - a.y) / delta.y;
            float last = (rect.yMax - a.y) / delta.y;
            if (first > last)
            {
                float swap = first;
                first = last;
                last = swap;
            }

            start = Mathf.Max(start, first);
            end = Mathf.Min(end, last);
        }

        return end > start;
    }

    private bool IsBlocked(Vector2 point)
    {
        for (int i = 0; i < exclusions.Count; i++)
        {
            if (exclusions[i].Contains(point))
            {
                return true;
            }
        }

        return false;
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
