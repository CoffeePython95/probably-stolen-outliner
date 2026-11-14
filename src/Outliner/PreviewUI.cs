using UnityEngine;
using UnityEngine.UI;

namespace Outliner;

/// <summary>
/// Life-size outline preview shown below the outline-width setting.
/// </summary>
internal static class PreviewUI
{
    private sealed class PreviewItem
    {
        internal readonly string Atlas;
        internal readonly string Sprite;
        internal readonly int Width;
        internal readonly int Height;

        internal PreviewItem(string atlas, string sprite, int width, int height)
        {
            Atlas = atlas;
            Sprite = sprite;
            Width = width;
            Height = height;
        }
    }

    private static readonly PreviewItem[] Items =
    {
        new PreviewItem("Items/items_winemaking", "bottle5", 1, 4),
        new PreviewItem("Items/items_winemaking", "illegal_yeast", 1, 2),
        new PreviewItem("Items/water_container4", "pitcher", 3, 4)
    };

    private static int previewIndex;
    private static Outline previewOutline;
    private static Color currentColor = Color.white;
    private static float currentWidth = 2f;

    internal static void Build(CustomUIBuilder builder)
    {
        PreviewItem item = Items[previewIndex++ % Items.Length];
        Sprite sprite = RenderHandler.TryLoadFromAtlas(item.Atlas, item.Sprite);
        int grid = UISettings.current != null ? UISettings.current.gridSize : 16;
        if (grid < 1)
        {
            grid = 16;
        }

        Vector2 size;
        bool isFallback = sprite == null;
        if (sprite != null)
        {
            size = new Vector2(item.Width * grid, item.Height * grid);
        }
        else
        {
            CustomUIManager manager = CustomUIManager.Instance;
            sprite = manager != null ? manager.spriteSetting : null;
            size = new Vector2(grid * 2, grid * 2);
        }

        builder.BeginRow(4f, TextAnchor.MiddleLeft);
        builder.AddLabel("Preview:", "label_outline_preview");
        builder.End();

        builder.BeginRow(0f, TextAnchor.MiddleLeft);
        builder.AddImage(sprite, size.x, size.y, "outline_preview");
        CustomUIElement preview = builder.Last;
        preview.SetFixedWidth(size.x);
        preview.SetPreferredSize(size.x, size.y);
        if (preview.image != null)
        {
            preview.image.preserveAspect = isFallback;
            preview.image.raycastTarget = false;
        }

        if (preview.root != null)
        {
            RectTransform rect = preview.root.GetComponent<RectTransform>();
            if (rect != null)
            {
                rect.sizeDelta = size;
            }
        }

        previewOutline = EnsureOutline(preview);
        ApplyStyle();
        builder.End();
    }

    internal static void SetColor(Color color)
    {
        currentColor = color;
        ApplyStyle();
    }

    internal static void SetWidth(float width)
    {
        currentWidth = Mathf.Clamp(width, 0.5f, 6f);
        ApplyStyle();
    }

    private static void ApplyStyle()
    {
        if (previewOutline == null)
        {
            return;
        }

        previewOutline.effectColor = currentColor;
        previewOutline.effectDistance = new Vector2(currentWidth, -currentWidth);
        previewOutline.useGraphicAlpha = true;
        previewOutline.enabled = true;
    }

    private static Outline EnsureOutline(CustomUIElement element)
    {
        if (element == null || element.root == null)
        {
            return null;
        }

        Outline outline = element.root.GetComponent<Outline>();
        if (outline == null)
        {
            outline = element.root.AddComponent<Outline>();
        }

        return outline;
    }
}
