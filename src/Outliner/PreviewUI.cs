using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Outliner;

/// <summary>
/// Life-size item preview shown below the outline-width setting. The preview
/// is composited from the item sprite and a generated gap outline, so it
/// matches the in-game outline at every width.
/// </summary>
internal static class PreviewUI
{
    private sealed class FallbackItem
    {
        internal readonly string Atlas;
        internal readonly string Sprite;

        internal FallbackItem(string atlas, string sprite)
        {
            Atlas = atlas;
            Sprite = sprite;
        }
    }

    private static readonly FallbackItem[] FallbackItems =
    {
        new FallbackItem("Items/items_winemaking", "bottle5"),
        new FallbackItem("Items/items_winemaking", "illegal_yeast"),
        new FallbackItem("Items/water_container4", "pitcher"),
        new FallbackItem("Items/items_medical", "bandage_small"),
        new FallbackItem("Items/items_food", "cheese"),
        new FallbackItem("Items/items_food", "cat_bar"),
        new FallbackItem("Items/items_misc", "the_coin"),
        new FallbackItem("Items/items_misc", "blank_card"),
        new FallbackItem("Items/items_misc", "liquid_luck_bottle"),
        new FallbackItem("Items/items_winemaking", "yeast_gen"),
        new FallbackItem("Items/water_container3", "50ml"),
        new FallbackItem("Items/items_armor", "kotton_fabric"),
        new FallbackItem("Items/items_hydroponic_plant", "fillerweed_seed"),
        new FallbackItem("Items/items_tool2", "toolbox_new")
    };

    internal const float VisualScale = 1.5f;

    private static readonly System.Random RandomSource = new System.Random();
    private static Color currentColor = Color.white;
    private static float currentWidth = 1f;

    private static CustomUIElement previewRoot;
    private static RectTransform previewRow;
    private static Image baseImage;
    private static RectTransform frameRoot;
    private static readonly Image[] frameEdges = new Image[4];
    private static Sprite baseSprite;
    private static Vector2 baseGameSize;
    private static float canvasScale = 1f;

    internal static void Build(CustomUIBuilder builder)
    {
        Sprite sprite;
        Vector2 gameSize;
        if (!TryGetGameItem(out sprite, out gameSize))
        {
            int start = RandomSource.Next(FallbackItems.Length);
            for (int i = 0; i < FallbackItems.Length; i++)
            {
                FallbackItem fallback = FallbackItems[(start + i) % FallbackItems.Length];
                sprite = RenderHandler.TryLoadFromAtlas(fallback.Atlas, fallback.Sprite);
                if (sprite != null)
                {
                    gameSize = sprite.rect.size;
                    break;
                }
            }
        }

        builder.BeginRow(4f, TextAnchor.MiddleLeft);
        builder.AddLabel("Preview:", "label_outline_preview");
        builder.End();

        if (sprite == null || gameSize.x <= 0f || gameSize.y <= 0f)
        {
            return;
        }

        builder.BeginRow(0f, TextAnchor.MiddleLeft);
        previewRow = builder.CurrentContainer;
        builder.AddImage((Sprite)null, 1f, 1f, "outline_preview");
        previewRoot = builder.Last;
        if (previewRoot.image != null)
        {
            previewRoot.image.sprite = null;
            previewRoot.image.type = Image.Type.Simple;
            previewRoot.image.color = new Color(0f, 0f, 0f, 0f);
            previewRoot.image.raycastTarget = false;
        }

        Canvas settingsCanvas = previewRoot.root != null
            ? previewRoot.root.GetComponentInParent<Canvas>()
            : null;
        float settingsScale = settingsCanvas != null
            ? Mathf.Max(0.01f, settingsCanvas.scaleFactor)
            : 1f;
        float gameScale = RenderHandler.current != null &&
                          RenderHandler.current.windowUICanvas != null
            ? Mathf.Max(0.01f, RenderHandler.current.windowUICanvas.scaleFactor)
            : 1f;
        canvasScale = Mathf.Clamp(gameScale / settingsScale, 0.5f, 4f);

        baseSprite = sprite;
        baseGameSize = gameSize;
        CreateImages();
        Rebuild();
        builder.End();
    }

    internal static void SetColor(Color color)
    {
        currentColor = color;
        for (int i = 0; i < frameEdges.Length; i++)
        {
            if (frameEdges[i] != null)
            {
                frameEdges[i].color = currentColor;
            }
        }

        WarningPreviewUI.RefreshHighlight();
    }

    internal static void SetWidth(float width)
    {
        currentWidth = Mathf.Clamp(Mathf.Round(width), 1f, 3f);
        Rebuild();
        WarningPreviewUI.RefreshHighlight();
    }

    private static void CreateImages()
    {
        if (previewRoot == null || previewRoot.root == null)
        {
            return;
        }

        baseImage = CreateImage("OutlinerPreviewBase", Color.white);
        baseImage.sprite = baseSprite;
        baseImage.preserveAspect = false;
        baseImage.raycastTarget = false;

        GameObject frameObject = new GameObject("OutlinerPreviewFrame", typeof(RectTransform));
        frameRoot = frameObject.GetComponent<RectTransform>();
        frameRoot.SetParent(previewRoot.root.transform, false);
        frameRoot.anchorMin = new Vector2(0.5f, 0.5f);
        frameRoot.anchorMax = new Vector2(0.5f, 0.5f);
        frameRoot.pivot = new Vector2(0.5f, 0.5f);
        frameRoot.anchoredPosition = Vector2.zero;
        frameRoot.sizeDelta = Vector2.zero;

        frameEdges[0] = CreateFrameEdge("Top", frameRoot, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f));
        frameEdges[1] = CreateFrameEdge("Bottom", frameRoot, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f));
        frameEdges[2] = CreateFrameEdge("Left", frameRoot, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f));
        frameEdges[3] = CreateFrameEdge("Right", frameRoot, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f));
    }

    private static Image CreateFrameEdge(
        string name,
        RectTransform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot)
    {
        Image image = CreateImage(name, parent, currentColor);
        RectTransform rect = image.rectTransform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.zero;
        return image;
    }

    private static Image CreateImage(string name, Color color)
    {
        return CreateImage(name, previewRoot.root.transform, color);
    }

    private static Image CreateImage(string name, Transform parent, Color color)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
        RectTransform rect = gameObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.zero;

        Image image = gameObject.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        image.type = Image.Type.Simple;
        image.preserveAspect = false;
        return image;
    }

    private static void Rebuild()
    {
        if (previewRoot == null || baseImage == null || frameRoot == null)
        {
            return;
        }

        float scale = ItemScaleFor(baseGameSize);
        Vector2 baseSize = baseGameSize * scale;
        float gap = 1f * scale;
        float thickness = Mathf.Clamp(Mathf.Round(currentWidth), 1f, 3f) * scale;
        bool rotate = baseGameSize.y > baseGameSize.x;

        baseImage.rectTransform.sizeDelta = baseSize;
        baseImage.rectTransform.localEulerAngles = rotate ? new Vector3(0f, 0f, -90f) : Vector3.zero;

        frameRoot.sizeDelta = baseSize + new Vector2(gap * 2f, gap * 2f);
        frameRoot.localEulerAngles = rotate ? new Vector3(0f, 0f, -90f) : Vector3.zero;
        for (int i = 0; i < frameEdges.Length; i++)
        {
            Image edge = frameEdges[i];
            if (edge == null)
            {
                continue;
            }

            edge.color = currentColor;
            edge.rectTransform.sizeDelta = i <= 1
                ? new Vector2(0f, thickness)
                : new Vector2(thickness, 0f);
        }

        Vector2 reservedSize = (baseGameSize + new Vector2(SpriteOutline.MaxPreviewMargin * 2f, SpriteOutline.MaxPreviewMargin * 2f)) * scale;
        Vector2 layoutSize = rotate ? new Vector2(reservedSize.y, reservedSize.x) : reservedSize;
        RectTransform rootRect = previewRoot.root.GetComponent<RectTransform>();
        if (rootRect != null)
        {
            rootRect.sizeDelta = layoutSize;
        }

        previewRoot.SetFixedWidth(layoutSize.x);
        previewRoot.SetPreferredSize(layoutSize.x, layoutSize.y);

        if (previewRow != null)
        {
            LayoutElement layout = previewRow.GetComponent<LayoutElement>();
            if (layout == null)
            {
                layout = previewRow.gameObject.AddComponent<LayoutElement>();
            }

            layout.minWidth = layoutSize.x;
            layout.preferredWidth = layoutSize.x;
            layout.minHeight = layoutSize.y;
            layout.preferredHeight = layoutSize.y;
        }

        if (frameRoot != null)
        {
            frameRoot.SetAsFirstSibling();
        }

        if (baseImage != null)
        {
            baseImage.transform.SetAsLastSibling();
        }
    }

    internal static float ItemScaleFor(Vector2 gameSize)
    {
        // Keep the real relative item size: larger items stay larger and small
        // items stay small. The warning-header yeast preview uses this exact
        // same scale, so the two previews are directly comparable.
        return canvasScale * VisualScale;
    }

    private static bool TryGetGameItem(out Sprite sprite, out Vector2 gameSize)
    {
        sprite = null;
        gameSize = Vector2.zero;
        if (!PlayerStore.HasInstance)
        {
            return false;
        }

        List<GameItemElement> candidates = new List<GameItemElement>();
        List<GameItem> items = PlayerStore.Instance.FindAllItem();
        for (int i = 0; i < items.Count; i++)
        {
            if (!(items[i] is GameItemElement element) || element.IsDestroyed() ||
                element.background == null || element.background.image == null ||
                element.background.image.sprite == null || element.modifiedShape == null)
            {
                continue;
            }

            int width = element.modifiedShape.width;
            int height = element.modifiedShape.height;
            if (width < 1 || height < 1 || width > 5 || height > 5 || width * height > 12)
            {
                continue;
            }

            candidates.Add(element);
        }

        if (candidates.Count == 0)
        {
            return false;
        }

        GameItemElement chosen = candidates[RandomSource.Next(candidates.Count)];
        sprite = chosen.background.image.sprite;
        gameSize = chosen.background.rectTransform.rect.size;
        if (gameSize.x <= 0f || gameSize.y <= 0f)
        {
            gameSize = sprite.rect.size;
        }

        return true;
    }
}
