using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Outliner;

/// <summary>
/// Rounded grid outline. It follows the occupied cells of the item's grid
/// shape, so L-shaped modules and weapons get an L-shaped outline instead of a
/// rectangle around their bounding box.
/// </summary>
internal sealed class GridOutline
{
    internal const float DefaultGap = 1f;
    private const int PreviewCornerRadius = 3;
    private const int SpriteSize = 32;

    private static readonly Dictionary<int, Sprite> RoundedSprites =
        new Dictionary<int, Sprite>();
    private static readonly List<Texture2D> RoundedTextures = new List<Texture2D>();

    private readonly GameItemElement element;
    private readonly TreeNodeRender background;
    private readonly List<Vector2> pathBuffer = new List<Vector2>();
    private readonly List<List<Vector2>> localPaths = new List<List<Vector2>>();
    private readonly List<Rect> exclusions = new List<Rect>();
    private readonly List<RectTransform> badgeRects = new List<RectTransform>();

    private GameObject rootObject;
    private RectTransform rootRect;
    private OutlinerShapeGraphic graphic;
    private Color color = Color.white;
    private int width = 1;
    private float gap = DefaultGap;
    private bool visible;

    internal bool Visible => visible;

    internal GridOutline(GameItemElement element)
    {
        this.element = element;
        background = element != null ? element.background : null;
        CreateRoot();
        Hide();
    }

    internal void SetStyle(Color value, float valueWidth)
    {
        color = value;
        width = Mathf.Clamp(Mathf.RoundToInt(valueWidth), 1, 3);
        if (visible)
        {
            Apply();
        }
    }

    internal void Draw()
    {
        Draw(null);
    }

    internal void Draw(List<RectTransform> badges)
    {
        badgeRects.Clear();
        if (badges != null)
        {
            for (int i = 0; i < badges.Count; i++)
            {
                if (badges[i] != null)
                {
                    badgeRects.Add(badges[i]);
                }
            }
        }

        if (element == null || element.IsDestroyed() || element.middle == null ||
            background == null || background.rectTransform == null)
        {
            return;
        }

        bool wasVisible = visible;
        Apply();
        if (!visible)
        {
            return;
        }

        if (rootObject != null)
        {
            rootObject.SetActive(true);
            if (!wasVisible)
            {
                // Newly shown frames go above item art; existing frames keep
                // their stable sibling order between refreshes.
                rootRect.SetAsLastSibling();
            }
        }
    }

    internal void SetGap(float value)
    {
        value = Mathf.Clamp(value, -3f, 16f);
        if (Mathf.Abs(gap - value) < 0.01f)
        {
            return;
        }

        gap = value;
        if (visible)
        {
            Apply();
        }
    }

    internal void BringToFront()
    {
        if (rootRect != null && rootObject != null && rootObject.activeSelf)
        {
            rootRect.SetAsLastSibling();
        }
    }

    internal void Hide()
    {
        visible = false;
        if (graphic != null)
        {
            graphic.enabled = false;
        }

        if (rootObject != null)
        {
            rootObject.SetActive(false);
        }
    }

    internal void Dispose()
    {
        Hide();
        if (rootObject != null)
        {
            UnityEngine.Object.Destroy(rootObject);
            rootObject = null;
            rootRect = null;
            graphic = null;
        }
    }

    /// <summary>
    /// Rounded rectangle sprite used only by the settings preview. The live
    /// search outline is a shape-following mesh instead.
    /// </summary>
    internal static Sprite GetRoundedSprite(int thickness)
    {
        return GetRoundedSprite(thickness, PreviewCornerRadius);
    }

    internal static Sprite GetRoundedSprite(int thickness, int cornerRadius)
    {
        thickness = Mathf.Clamp(thickness, 1, 3);
        cornerRadius = Mathf.Clamp(cornerRadius, 0, 8);
        int key = (cornerRadius << 8) | thickness;
        if (RoundedSprites.TryGetValue(key, out Sprite cached) && cached != null)
        {
            return cached;
        }

        int border = cornerRadius + thickness;
        Color32[] pixels = new Color32[SpriteSize * SpriteSize];
        Color32 white = new Color32(255, 255, 255, 255);
        float innerLeft = thickness;
        float innerTop = thickness;
        float innerRight = SpriteSize - thickness;
        float innerBottom = SpriteSize - thickness;

        for (int y = 0; y < SpriteSize; y++)
        {
            for (int x = 0; x < SpriteSize; x++)
            {
                float px = x + 0.5f;
                float py = y + 0.5f;
                bool insideOuter = InsideRoundedRect(
                    px,
                    py,
                    0f,
                    0f,
                    SpriteSize,
                    SpriteSize,
                    cornerRadius);
                if (!insideOuter)
                {
                    continue;
                }

                bool insideInner = InsideRoundedRect(
                    px,
                    py,
                    innerLeft,
                    innerTop,
                    innerRight,
                    innerBottom,
                    Mathf.Max(0, cornerRadius - thickness));
                if (!insideInner)
                {
                    pixels[(y * SpriteSize) + x] = white;
                }
            }
        }

        Texture2D texture = new Texture2D(SpriteSize, SpriteSize, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = "OutlinerGridOutline"
        };
        texture.SetPixels32(pixels);
        texture.Apply(false, false);
        RoundedTextures.Add(texture);

        Sprite sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, SpriteSize, SpriteSize),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            new Vector4(border, border, border, border));
        sprite.name = "OutlinerGridOutlineSprite";
        RoundedSprites[key] = sprite;
        return sprite;
    }

    internal static void ClearCache()
    {
        RoundedSprites.Clear();
        for (int i = 0; i < RoundedTextures.Count; i++)
        {
            if (RoundedTextures[i] != null)
            {
                UnityEngine.Object.Destroy(RoundedTextures[i]);
            }
        }

        RoundedTextures.Clear();
    }

    private static bool InsideRoundedRect(
        float x,
        float y,
        float left,
        float bottom,
        float right,
        float top,
        float radius)
    {
        if (x < left || x > right || y < bottom || y > top)
        {
            return false;
        }

        float nearestX = Mathf.Clamp(x, left + radius, right - radius);
        float nearestY = Mathf.Clamp(y, bottom + radius, top - radius);
        float dx = x - nearestX;
        float dy = y - nearestY;
        return (dx * dx) + (dy * dy) <= radius * radius;
    }

    private void CreateRoot()
    {
        rootObject = new GameObject(
            "OutlinerGridOutline",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(OutlinerShapeGraphic));
        rootRect = rootObject.GetComponent<RectTransform>();
        rootRect.SetParent(background != null ? background.rectTransform.parent : null, false);
        rootRect.SetAsLastSibling();

        graphic = rootObject.GetComponent<OutlinerShapeGraphic>();
        graphic.raycastTarget = false;
        graphic.enabled = false;
        rootObject.SetActive(false);
    }

    private void Apply()
    {
        pathBuffer.Clear();
        localPaths.Clear();
        exclusions.Clear();
        if (graphic == null || !ConfigureTarget())
        {
            Hide();
            return;
        }

        BuildExclusions();
        if (!BuildPath() || localPaths.Count == 0)
        {
            Hide();
            return;
        }

        graphic.SetOutline(localPaths, width, color, exclusions);
        graphic.enabled = true;
        visible = true;
    }

    private void BuildExclusions()
    {
        if (badgeRects.Count == 0 || rootRect == null)
        {
            return;
        }

        Vector3[] corners = new Vector3[4];
        for (int i = 0; i < badgeRects.Count; i++)
        {
            RectTransform badge = badgeRects[i];
            if (badge == null || !badge.gameObject.activeInHierarchy)
            {
                continue;
            }

            badge.GetWorldCorners(corners);
            float minX = float.MaxValue;
            float minY = float.MaxValue;
            float maxX = float.MinValue;
            float maxY = float.MinValue;
            for (int c = 0; c < corners.Length; c++)
            {
                Vector3 local = rootRect.InverseTransformPoint(corners[c]);
                if (local.x < minX)
                {
                    minX = local.x;
                }

                if (local.y < minY)
                {
                    minY = local.y;
                }

                if (local.x > maxX)
                {
                    maxX = local.x;
                }

                if (local.y > maxY)
                {
                    maxY = local.y;
                }
            }

            if (maxX > minX && maxY > minY)
            {
                Image badgeImage = badge.GetComponent<Image>();
                Vector4 opaque = OutlineIconBounds.GetNormalized(badgeImage);
                float width = maxX - minX;
                float height = maxY - minY;
                float left = minX + (width * opaque.x);
                float bottom = minY + (height * opaque.y);
                float right = minX + (width * opaque.z);
                float top = minY + (height * opaque.w);
                if (right > left && top > bottom)
                {
                    exclusions.Add(Rect.MinMaxRect(left, bottom, right, top));
                }
            }
        }
    }

    private bool ConfigureTarget()
    {
        if (element == null || element.middle == null || background == null)
        {
            return false;
        }

        PixelWindow window = element.middle.FindParentWindow();
        RectTransform target = window != null && window.handler != null
            ? window.handler.rectTransform
            : background.rectTransform.parent as RectTransform;
        if (target == null)
        {
            return false;
        }

        if (rootRect.parent != target)
        {
            rootRect.SetParent(target, false);
        }

        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;
        rootRect.pivot = new Vector2(0.5f, 0.5f);
        rootRect.localRotation = Quaternion.identity;
        rootRect.localScale = Vector3.one;
        return true;
    }

    private bool BuildPath()
    {
        GridShape shape = element.modifiedShape;
        TreeNodeRender middle = element.middle;
        if (shape == null || middle == null || middle.rectTransform == null)
        {
            return false;
        }

        int minX = shape.minX;
        int minY = shape.minY;
        int widthCells = shape.maxX - minX + 1;
        int heightCells = shape.maxY - minY + 1;
        if (widthCells <= 0 || heightCells <= 0 || widthCells > 64 || heightCells > 64)
        {
            return false;
        }

        bool[] solid = new bool[widthCells * heightCells];
        int solidCount = 0;
        for (int y = 0; y < heightCells; y++)
        {
            for (int x = 0; x < widthCells; x++)
            {
                if (shape.Get(minX + x, minY + y) != 0)
                {
                    solid[(y * widthCells) + x] = true;
                    solidCount++;
                }
            }
        }

        if (solidCount == 0)
        {
            return false;
        }

        float cellSize = ResolveCellSize(shape, widthCells);
        if (cellSize <= 0.1f)
        {
            return false;
        }

        List<List<Vector2Int>> loops = TraceLoops(solid, widthCells, heightCells);
        if (loops.Count == 0)
        {
            return false;
        }

        Rect middleRect = middle.rectTransform.rect;
        for (int i = 0; i < loops.Count; i++)
        {
            List<Vector2Int> loop = SimplifyLoop(loops[i]);
            if (loop.Count < 4)
            {
                continue;
            }

            pathBuffer.Clear();
            AppendRoundedLoop(loop, cellSize, pathBuffer);
            if (pathBuffer.Count < 4)
            {
                continue;
            }

            List<Vector2> localPath = new List<Vector2>(pathBuffer.Count);
            for (int p = 0; p < pathBuffer.Count; p++)
            {
                Vector2 point = pathBuffer[p];
                Vector3 middleLocal = new Vector3(
                    middleRect.xMin + point.x,
                    middleRect.yMax - point.y,
                    0f);
                Vector3 world = middle.rectTransform.TransformPoint(middleLocal);
                localPath.Add(rootRect.InverseTransformPoint(world));
            }

            localPaths.Add(localPath);
        }

        return localPaths.Count > 0;
    }

    private float ResolveCellSize(GridShape shape, int widthCells)
    {
        if (UISettings.current != null && UISettings.current.gridSize > 0)
        {
            return UISettings.current.gridSize;
        }

        if (background != null && background.rectTransform != null)
        {
            int sourceWidth = element.shape != null ? element.shape.width : widthCells;
            if (sourceWidth > 0)
            {
                float size = background.rectTransform.rect.width / sourceWidth;
                if (size > 0.1f)
                {
                    return size;
                }
            }
        }

        return 16f;
    }

    private static bool IsSolid(bool[] solid, int widthCells, int heightCells, int x, int y)
    {
        return x >= 0 && x < widthCells && y >= 0 && y < heightCells &&
               solid[(y * widthCells) + x];
    }

    private static List<List<Vector2Int>> TraceLoops(
        bool[] solid,
        int widthCells,
        int heightCells)
    {
        Dictionary<Vector2Int, List<Vector2Int>> outgoing =
            new Dictionary<Vector2Int, List<Vector2Int>>();
        HashSet<Edge> edges = new HashSet<Edge>();

        for (int y = 0; y < heightCells; y++)
        {
            for (int x = 0; x < widthCells; x++)
            {
                if (!IsSolid(solid, widthCells, heightCells, x, y))
                {
                    continue;
                }

                if (!IsSolid(solid, widthCells, heightCells, x, y - 1))
                {
                    AddEdge(outgoing, edges, new Vector2Int(x, y), new Vector2Int(x + 1, y));
                }

                if (!IsSolid(solid, widthCells, heightCells, x + 1, y))
                {
                    AddEdge(
                        outgoing,
                        edges,
                        new Vector2Int(x + 1, y),
                        new Vector2Int(x + 1, y + 1));
                }

                if (!IsSolid(solid, widthCells, heightCells, x, y + 1))
                {
                    AddEdge(
                        outgoing,
                        edges,
                        new Vector2Int(x + 1, y + 1),
                        new Vector2Int(x, y + 1));
                }

                if (!IsSolid(solid, widthCells, heightCells, x - 1, y))
                {
                    AddEdge(
                        outgoing,
                        edges,
                        new Vector2Int(x, y + 1),
                        new Vector2Int(x, y));
                }
            }
        }

        HashSet<Edge> unused = new HashSet<Edge>(edges);
        List<List<Vector2Int>> loops = new List<List<Vector2Int>>();
        while (unused.Count > 0)
        {
            Edge first = default;
            bool found = false;
            foreach (Edge candidate in unused)
            {
                first = candidate;
                found = true;
                break;
            }

            if (!found)
            {
                break;
            }

            unused.Remove(first);
            Vector2Int start = first.A;
            Vector2Int current = first.B;
            List<Vector2Int> loop = new List<Vector2Int>
            {
                start
            };

            if (current != start)
            {
                loop.Add(current);
            }

            int guard = 0;
            while (current != start && guard++ < 10000)
            {
                if (!outgoing.TryGetValue(current, out List<Vector2Int> nextPoints))
                {
                    break;
                }

                bool picked = false;
                for (int i = 0; i < nextPoints.Count; i++)
                {
                    Edge candidate = new Edge(current, nextPoints[i]);
                    if (!unused.Contains(candidate))
                    {
                        continue;
                    }

                    unused.Remove(candidate);
                    current = nextPoints[i];
                    picked = true;
                    break;
                }

                if (!picked)
                {
                    break;
                }

                if (current != start)
                {
                    loop.Add(current);
                }
            }

            if (current == start && loop.Count >= 4)
            {
                loops.Add(loop);
            }
        }

        return loops;
    }

    private static void AddEdge(
        Dictionary<Vector2Int, List<Vector2Int>> outgoing,
        HashSet<Edge> edges,
        Vector2Int from,
        Vector2Int to)
    {
        if (!outgoing.TryGetValue(from, out List<Vector2Int> list))
        {
            list = new List<Vector2Int>();
            outgoing.Add(from, list);
        }

        list.Add(to);
        edges.Add(new Edge(from, to));
    }

    private static List<Vector2Int> SimplifyLoop(List<Vector2Int> loop)
    {
        List<Vector2Int> result = new List<Vector2Int>();
        int count = loop.Count;
        for (int i = 0; i < count; i++)
        {
            Vector2Int previous = loop[(i + count - 1) % count];
            Vector2Int current = loop[i];
            Vector2Int next = loop[(i + 1) % count];
            int ax = current.x - previous.x;
            int ay = current.y - previous.y;
            int bx = next.x - current.x;
            int by = next.y - current.y;
            bool straight = (ax * by) - (ay * bx) == 0 && (ax * bx) + (ay * by) > 0;
            if (!straight)
            {
                result.Add(current);
            }
        }

        return result;
    }

    private void AppendRoundedLoop(List<Vector2Int> loop, float cellSize, List<Vector2> output)
    {
        int count = loop.Count;
        Vector2[] corners = new Vector2[count];
        Vector2[] directionsIn = new Vector2[count];
        Vector2[] directionsOut = new Vector2[count];
        Vector2[] entries = new Vector2[count];
        Vector2[] exits = new Vector2[count];
        Vector2[] centers = new Vector2[count];
        bool[] rounded = new bool[count];

        float offset = gap - (width * 0.5f);
        float cornerRadius = Mathf.Clamp(ModSettings.GridRounding, 0, 6);
        float radius = Mathf.Clamp(cornerRadius - (width * 0.5f), 0f, cornerRadius);

        for (int i = 0; i < count; i++)
        {
            Vector2 previous = ToPixels(loop[(i + count - 1) % count], cellSize);
            Vector2 current = ToPixels(loop[i], cellSize);
            Vector2 next = ToPixels(loop[(i + 1) % count], cellSize);

            Vector2 directionIn = (current - previous).normalized;
            Vector2 directionOut = (next - current).normalized;
            directionsIn[i] = directionIn;
            directionsOut[i] = directionOut;
            corners[i] = current;

            Vector2 inwardIn = new Vector2(-directionIn.y, directionIn.x);
            Vector2 inwardOut = new Vector2(-directionOut.y, directionOut.x);
            Vector2 lineIn = current - (inwardIn * offset);
            Vector2 lineOut = current - (inwardOut * offset);
            Vector2 intersection = LineIntersection(lineIn, directionIn, lineOut, directionOut);
            float cross = (directionIn.x * directionOut.y) -
                          (directionIn.y * directionOut.x);
            bool convex = cross > 0.01f && radius > 0.01f;
            rounded[i] = convex;
            entries[i] = convex ? intersection - (directionIn * radius) : intersection;
            exits[i] = convex ? intersection + (directionOut * radius) : intersection;
            centers[i] = convex
                ? intersection + ((directionOut - directionIn) * radius)
                : intersection;
        }

        for (int i = 0; i < count; i++)
        {
            AddPathPoint(output, exits[i]);
            int next = (i + 1) % count;
            AddPathPoint(output, entries[next]);
            if (rounded[next])
            {
                AppendArc(
                    output,
                    entries[next],
                    exits[next],
                    centers[next],
                    radius);
            }
        }

        if (output.Count > 1)
        {
            Vector2 first = output[0];
            Vector2 last = output[output.Count - 1];
            if ((first - last).sqrMagnitude < 0.0001f)
            {
                output.RemoveAt(output.Count - 1);
            }
        }
    }

    private static Vector2 ToPixels(Vector2Int point, float cellSize)
    {
        return new Vector2(point.x, point.y) * cellSize;
    }

    private static Vector2 LineIntersection(
        Vector2 pointA,
        Vector2 directionA,
        Vector2 pointB,
        Vector2 directionB)
    {
        float denominator = (directionA.x * directionB.y) -
                            (directionA.y * directionB.x);
        if (Mathf.Abs(denominator) < 0.0001f)
        {
            return pointA;
        }

        float distance = (((pointB.x - pointA.x) * directionB.y) -
                          ((pointB.y - pointA.y) * directionB.x)) / denominator;
        return pointA + (directionA * distance);
    }

    private static void AppendArc(
        List<Vector2> output,
        Vector2 start,
        Vector2 end,
        Vector2 center,
        float radius)
    {
        Vector2 fromCenter = start - center;
        Vector2 toCenter = end - center;
        if (fromCenter.sqrMagnitude < 0.0001f || toCenter.sqrMagnitude < 0.0001f)
        {
            AddPathPoint(output, end);
            return;
        }

        Vector2 u = fromCenter.normalized;
        Vector2 v = toCenter.normalized;
        const int Steps = 6;
        for (int i = 1; i <= Steps; i++)
        {
            float angle = (Mathf.PI * 0.5f) * i / Steps;
            Vector2 point = center +
                            ((u * Mathf.Cos(angle)) + (v * Mathf.Sin(angle))) * radius;
            AddPathPoint(output, point);
        }
    }

    private static void AddPathPoint(List<Vector2> output, Vector2 point)
    {
        if (output.Count == 0 ||
            (output[output.Count - 1] - point).sqrMagnitude > 0.0001f)
        {
            output.Add(point);
        }
    }

    private readonly struct Edge : IEquatable<Edge>
    {
        internal readonly Vector2Int A;
        internal readonly Vector2Int B;

        internal Edge(Vector2Int a, Vector2Int b)
        {
            A = a;
            B = b;
        }

        public bool Equals(Edge other)
        {
            return A.Equals(other.A) && B.Equals(other.B);
        }

        public override bool Equals(object obj)
        {
            return obj is Edge other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (A.GetHashCode() * 397) ^ B.GetHashCode();
            }
        }
    }
}
