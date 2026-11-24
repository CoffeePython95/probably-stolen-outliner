using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Outliner;

/// <summary>
/// Grid outline rendered as a feathered border around the item's occupied
/// grid cells. The border geometry follows Client Demand Highlight's compact
/// edge-band construction, including rounded convex corners and filled
/// concave corners.
/// </summary>
internal sealed class GridOutline
{
    // Kept for the settings preview; the live outline is edge-centred.
    internal const float DefaultGap = 1f;
    private const int PreviewCornerRadius = 3;
    private const int SpriteSize = 32;

    private static readonly Dictionary<int, Sprite> RoundedSprites =
        new Dictionary<int, Sprite>();
    private static readonly List<Texture2D> RoundedTextures = new List<Texture2D>();

    private readonly GameItemElement element;

    private GameObject rootObject;
    private RectTransform rootRect;
    private GridFrameGraphic graphic;
    private Color color = Color.white;
    private int width = 1;
    private bool visible;

    // Rebuilding the feathered mesh every refresh is unnecessary when the
    // item's shape, rect and style have not changed.
    private GridMask cachedMask;
    private GridShape cachedShape;
    private bool meshBuilt;
    private float meshWidth = -1f;
    private float meshHeight = -1f;
    private int meshThickness = -1;
    private int meshRounding = -1;

    internal bool Visible => visible;

    internal GridOutline(GameItemElement element)
    {
        this.element = element;
        CreateRoot();
        Hide();
    }

    internal void SetStyle(Color value, float valueWidth)
    {
        color = value;
        width = Mathf.Clamp(Mathf.RoundToInt(valueWidth), 1, 3);

        // The caller always invokes Draw after changing the style. Applying
        // here would build the mesh twice per refresh.
    }

    internal void Draw()
    {
        if (element == null || element.IsDestroyed())
        {
            Hide();
            return;
        }

        bool wasVisible = visible;
        Apply();
        if (!visible || rootObject == null || rootRect == null)
        {
            return;
        }

        rootObject.SetActive(true);
        if (!wasVisible)
        {
            // Newly shown frames go above item art; existing frames keep
            // their stable sibling order between refreshes.
            rootRect.SetAsLastSibling();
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
            cachedMask = GridMask.Unusable;
            cachedShape = null;
            meshBuilt = false;
        }
    }

    /// <summary>
    /// Rounded rectangle sprite used only by the settings preview. The live
    /// outline uses GridFrameGeometry instead.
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

        Texture2D texture = new Texture2D(
            SpriteSize,
            SpriteSize,
            TextureFormat.RGBA32,
            false)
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
            typeof(GridFrameGraphic));
        rootRect = rootObject.GetComponent<RectTransform>();
        graphic = rootObject.GetComponent<GridFrameGraphic>();
        graphic.raycastTarget = false;
        graphic.enabled = false;
        rootObject.SetActive(false);
    }

    private void Apply()
    {
        if (graphic == null ||
            !ConfigureTarget(
                out RectTransform anchor,
                out GridShape shape,
                out bool flipped))
        {
            Hide();
            return;
        }

        GridMask mask;
        bool maskChanged = false;
        if (cachedMask.Usable &&
            ReferenceEquals(cachedShape, shape) &&
            cachedMask.W == shape.width &&
            cachedMask.H == shape.height)
        {
            mask = cachedMask;
        }
        else
        {
            mask = BuildMask(shape);
            cachedMask = mask;
            cachedShape = shape;
            maskChanged = true;
        }

        if (!mask.Usable || !Measure(anchor, out float widthPixels, out float heightPixels))
        {
            Hide();
            return;
        }

        int rounding = ModSettings.GridRounding;
        if (!meshBuilt ||
            maskChanged ||
            !Mathf.Approximately(meshWidth, widthPixels) ||
            !Mathf.Approximately(meshHeight, heightPixels) ||
            meshThickness != width ||
            meshRounding != rounding)
        {
            graphic.Configure(
                in mask,
                widthPixels,
                heightPixels,
                width,
                rounding);
            meshBuilt = true;
            meshWidth = widthPixels;
            meshHeight = heightPixels;
            meshThickness = width;
            meshRounding = rounding;
        }

        graphic.color = color;
        graphic.enabled = true;
        rootRect.localScale = new Vector3(MirrorFor(anchor, flipped), 1f, 1f);
        visible = true;
    }

    private bool ConfigureTarget(
        out RectTransform anchor,
        out GridShape shape,
        out bool flipped)
    {
        anchor = null;
        shape = null;
        flipped = false;
        if (element == null || element.IsDestroyed() || element.middle == null)
        {
            return false;
        }

        GridShape baseShape = null;
        GridShape modifiedShape = null;
        try
        {
            baseShape = element.shape;
        }
        catch
        {
        }

        try
        {
            modifiedShape = element.modifiedShape;
        }
        catch
        {
        }

        // Use the current merged shape. Guns and other moddable items can add
        // cells for stocks, silencers, extended magazines and other attached
        // parts; the base shape alone would make the outline too small and
        // stretch it over the larger item rect.
        shape = modifiedShape ?? baseShape;
        if (shape == null)
        {
            return false;
        }

        flipped = FlipOf(modifiedShape) || FlipOf(baseShape);
        bool rotated = IsOriented(baseShape) || IsOriented(modifiedShape);
        try
        {
            anchor = rotated && element.rotator != null
                ? element.rotator.rectTransform
                : element.rectTransform;
        }
        catch
        {
            anchor = null;
        }

        if (anchor == null)
        {
            try
            {
                anchor = element.rectTransform;
            }
            catch
            {
                anchor = null;
            }
        }

        if (anchor == null || rootRect == null)
        {
            return false;
        }

        if (rootRect.parent != anchor)
        {
            rootRect.SetParent(anchor, false);
        }

        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;
        rootRect.pivot = new Vector2(0.5f, 0.5f);
        rootRect.anchoredPosition = Vector2.zero;
        rootRect.localRotation = Quaternion.identity;
        rootRect.localScale = Vector3.one;
        return true;
    }

    private static GridMask BuildMask(GridShape shape)
    {
        if (shape == null)
        {
            return GridMask.Unusable;
        }

        try
        {
            int columns = shape.width;
            int rows = shape.height;
            if (columns <= 0 || rows <= 0 || columns > 64 || rows > 64)
            {
                return GridMask.Unusable;
            }

            bool[] cells = new bool[columns * rows];
            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < columns; x++)
                {
                    cells[(y * columns) + x] = shape.GetLocal(x, y) != 0;
                }
            }

            return new GridMask(shape, columns, rows, cells);
        }
        catch
        {
            return GridMask.Unusable;
        }
    }

    private static bool IsOriented(GridShape shape)
    {
        try
        {
            return shape != null && shape.orientation != 0;
        }
        catch
        {
            return false;
        }
    }

    private static bool FlipOf(GridShape shape)
    {
        try
        {
            return shape != null && shape.flipped;
        }
        catch
        {
            return false;
        }
    }

    private static float MirrorFor(RectTransform anchor, bool flipped)
    {
        float result = flipped ? -1f : 1f;
        try
        {
            if (anchor != null && anchor.localScale.x < 0f)
            {
                result *= -1f;
            }
        }
        catch
        {
        }

        return result;
    }

    private static bool Measure(
        RectTransform rectTransform,
        out float width,
        out float height)
    {
        width = -1f;
        height = -1f;
        if (rectTransform == null)
        {
            return false;
        }

        try
        {
            Rect rect = rectTransform.rect;
            width = rect.width;
            height = rect.height;
            return width >= 1f && height >= 1f;
        }
        catch
        {
            return false;
        }
    }
}
