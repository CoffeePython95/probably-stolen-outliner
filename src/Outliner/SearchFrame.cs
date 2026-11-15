using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Outliner;

/// <summary>
/// Rounded search highlight. It is deliberately a little smaller than the
/// item's grid footprint so it hugs the item instead of drawing a full slot
/// rectangle.
/// </summary>
internal sealed class SearchFrame
{
    internal const float DefaultGap = -2f;
    private const int CornerRadius = 4;
    private const int SpriteSize = 32;

    private static readonly Dictionary<int, Sprite> RoundedSprites =
        new Dictionary<int, Sprite>();
    private static readonly List<Texture2D> RoundedTextures = new List<Texture2D>();

    private float gap = DefaultGap;

    private readonly TreeNodeRender background;

    private GameObject rootObject;
    private RectTransform rootRect;
    private Image outlineImage;
    private Color color = Color.white;
    private int width = 1;
    private bool visible;

    internal SearchFrame(TreeNodeRender background)
    {
        this.background = background;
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
        if (background == null || background.image == null)
        {
            return;
        }

        bool wasVisible = visible;
        CopyLayout();
        Apply();
        visible = true;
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
            CopyLayout();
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
            Object.Destroy(rootObject);
            rootObject = null;
            rootRect = null;
            outlineImage = null;
        }
    }

    internal static Sprite GetRoundedSprite(int thickness)
    {
        thickness = Mathf.Clamp(thickness, 1, 3);
        if (RoundedSprites.TryGetValue(thickness, out Sprite cached) && cached != null)
        {
            return cached;
        }

        int border = CornerRadius + thickness;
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
                    CornerRadius);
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
                    Mathf.Max(1, CornerRadius - thickness));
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
            name = "OutlinerSearchFrame"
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
        sprite.name = "OutlinerSearchFrameSprite";
        RoundedSprites[thickness] = sprite;
        return sprite;
    }

    internal static void ClearCache()
    {
        RoundedSprites.Clear();
        for (int i = 0; i < RoundedTextures.Count; i++)
        {
            if (RoundedTextures[i] != null)
            {
                Object.Destroy(RoundedTextures[i]);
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
        rootObject = new GameObject("OutlinerSearchFrame", typeof(RectTransform), typeof(Image));
        rootRect = rootObject.GetComponent<RectTransform>();
        rootRect.SetParent(background != null ? background.rectTransform.parent : null, false);
        rootRect.SetAsLastSibling();

        outlineImage = rootObject.GetComponent<Image>();
        outlineImage.raycastTarget = false;
        outlineImage.type = Image.Type.Sliced;
        outlineImage.preserveAspect = false;
        outlineImage.color = color;
        rootObject.SetActive(false);
    }

    private void CopyLayout()
    {
        RectTransform source = background.rectTransform;
        Vector3 center = source.TransformPoint(source.rect.center);

        PixelWindow window = background.FindParentWindow();
        RectTransform target = window != null && window.handler != null
            ? window.handler.rectTransform
            : null;

        if (target == null)
        {
            target = source.parent as RectTransform;
        }

        if (target == null)
        {
            return;
        }

        if (rootRect.parent != target)
        {
            rootRect.SetParent(target, false);
            rootRect.SetAsLastSibling();
        }

        rootRect.pivot = new Vector2(0.5f, 0.5f);
        rootRect.position = center;
        rootRect.rotation = source.rotation;
        Vector3 sourceScale = source.lossyScale;
        Vector3 targetScale = target.lossyScale;
        rootRect.localScale = new Vector3(
            targetScale.x != 0f ? sourceScale.x / targetScale.x : 1f,
            targetScale.y != 0f ? sourceScale.y / targetScale.y : 1f,
            targetScale.z != 0f ? sourceScale.z / targetScale.z : 1f);
        rootRect.sizeDelta = source.rect.size + new Vector2(gap * 2f, gap * 2f);
    }

    private void Apply()
    {
        if (outlineImage == null)
        {
            return;
        }

        outlineImage.sprite = GetRoundedSprite(width);
        outlineImage.color = color;
        outlineImage.type = Image.Type.Sliced;
        outlineImage.enabled = true;
    }
}
