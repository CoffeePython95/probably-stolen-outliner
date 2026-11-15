using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Outliner;

/// <summary>
/// Live previews for the highlight and warning settings plus the icon
/// thumbnails in the outline-priority list.
/// </summary>
internal static class WarningPreviewUI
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

    private sealed class ItemChoice
    {
        internal Sprite Sprite;
        internal Vector2 Size;
        internal int Id;
    }

    private sealed class HeaderPreview
    {
        internal WarningKind Kind;
        internal RectTransform Root;
        internal Image Base;
        internal Image Outline;
        internal Image Icon;
        internal Vector2 ItemSize;
        internal Sprite ItemSprite;
        internal float TokenWidth;
        internal float TokenHeight;
    }

    private sealed class CustomerHeaderPreview
    {
        internal RectTransform Root;
        internal Image Base;
        internal Image Outline;
        internal Vector2 ItemSize;
        internal Sprite ItemSprite;
        internal float TokenWidth;
        internal float TokenHeight;
    }

    private sealed class HighlightPreview
    {
        internal RectTransform Root;
        internal Image Base;
        internal RectTransform Frame;
        internal readonly Image[] Edges = new Image[4];
        internal Vector2 ItemSize;
        internal Sprite ItemSprite;
        internal float TokenWidth;
        internal float TokenHeight;
    }

    private static readonly FallbackItem[] Fallbacks =
    {
        new FallbackItem("Items/items_misc", "the_coin"),
        new FallbackItem("Items/items_medical", "bandage_small"),
        new FallbackItem("Items/water_container3", "300ml"),
        new FallbackItem("Items/water_container3", "50ml"),
        new FallbackItem("Items/items_winemaking", "illegal_yeast"),
        new FallbackItem("Items/items_winemaking", "yeast_gen")
    };

    private static readonly Dictionary<WarningKind, HeaderPreview> Headers =
        new Dictionary<WarningKind, HeaderPreview>();
    private static readonly Dictionary<WarningKind, List<CustomUIElement>> PriorityIcons =
        new Dictionary<WarningKind, List<CustomUIElement>>();
    private static readonly HashSet<int> UsedItems = new HashSet<int>();
    private static readonly System.Random RandomSource = new System.Random();

    private static HighlightPreview highlightPreview;
    private static CustomerHeaderPreview customerPreview;

    internal static void AddHeaderPreview(CustomUIBuilder builder, WarningKind kind)
    {
        if (builder == null || kind == WarningKind.None)
        {
            return;
        }

        builder.AddFlexibleSpace();
        if (!TryChooseItem(out ItemChoice choice))
        {
            builder.AddImage(
                WarningStyle.Icon(kind, ModSettings.WarningColor(kind)),
                18f,
                18f,
                "warning_header_fallback_" + kind);
            CustomUIElement fallback = builder.Last;
            fallback.SetFixedWidth(18f);
            fallback.SetPreferredSize(18f, 18f);
            fallback.SetImageColor(Color.white);
            return;
        }

        float scale = PreviewUI.ItemScaleFor(choice.Size);
        float reserved = SpriteOutline.MaxPreviewMargin * 2f;
        float tokenWidth = Mathf.Max(24f, (choice.Size.x + reserved) * scale);
        float tokenHeight = Mathf.Max(24f, (choice.Size.y + reserved) * scale);

        builder.AddImage((Sprite)null, tokenWidth, tokenHeight, "warning_header_preview_" + kind);
        CustomUIElement root = builder.Last;
        root.SetFixedWidth(tokenWidth);
        root.SetPreferredSize(tokenWidth, tokenHeight);
        if (root.image != null)
        {
            root.image.sprite = null;
            root.image.type = Image.Type.Simple;
            root.image.color = Color.clear;
            root.image.raycastTarget = false;
        }

        RectTransform rootRect = root.root != null
            ? root.root.GetComponent<RectTransform>()
            : null;
        if (rootRect == null)
        {
            return;
        }

        HeaderPreview preview = new HeaderPreview
        {
            Kind = kind,
            Root = rootRect,
            ItemSprite = choice.Sprite,
            ItemSize = choice.Size,
            TokenWidth = tokenWidth,
            TokenHeight = tokenHeight
        };

        preview.Base = CreateImage("Base", rootRect, Color.white);
        preview.Base.sprite = choice.Sprite;
        preview.Base.preserveAspect = false;
        preview.Outline = CreateImage("Outline", rootRect, ModSettings.WarningColor(kind));
        preview.Icon = CreateImage("Icon", rootRect, Color.white);
        preview.Icon.sprite = WarningStyle.Icon(kind, ModSettings.WarningColor(kind));
        preview.Icon.preserveAspect = true;

        Headers[kind] = preview;
        RefreshHeader(preview);
    }

    internal static void AddHighlightHeaderPreview(CustomUIBuilder builder)
    {
        if (builder == null)
        {
            return;
        }

        // Search highlight is the first preview subsection, so this starts a
        // fresh random set for the whole settings window.
        UsedItems.Clear();
        builder.AddFlexibleSpace();
        if (!TryChooseItem(out ItemChoice choice))
        {
            return;
        }

        float scale = PreviewUI.ItemScaleFor(choice.Size);
        float reserved = SpriteOutline.MaxPreviewMargin * 2f;
        float tokenWidth = Mathf.Max(24f, (choice.Size.x + reserved) * scale);
        float tokenHeight = Mathf.Max(24f, (choice.Size.y + reserved) * scale);

        builder.AddImage((Sprite)null, tokenWidth, tokenHeight, "highlight_header_preview");
        CustomUIElement root = builder.Last;
        root.SetFixedWidth(tokenWidth);
        root.SetPreferredSize(tokenWidth, tokenHeight);
        if (root.image != null)
        {
            root.image.sprite = null;
            root.image.type = Image.Type.Simple;
            root.image.color = Color.clear;
            root.image.raycastTarget = false;
        }

        RectTransform rootRect = root.root != null
            ? root.root.GetComponent<RectTransform>()
            : null;
        if (rootRect == null)
        {
            return;
        }

        HighlightPreview preview = new HighlightPreview
        {
            Root = rootRect,
            ItemSprite = choice.Sprite,
            ItemSize = choice.Size,
            TokenWidth = tokenWidth,
            TokenHeight = tokenHeight
        };

        preview.Base = CreateImage("Base", rootRect, Color.white);
        preview.Base.sprite = choice.Sprite;
        preview.Base.preserveAspect = false;

        GameObject frameObject = new GameObject("Frame", typeof(RectTransform));
        preview.Frame = frameObject.GetComponent<RectTransform>();
        preview.Frame.SetParent(rootRect, false);
        preview.Frame.anchorMin = new Vector2(0.5f, 0.5f);
        preview.Frame.anchorMax = new Vector2(0.5f, 0.5f);
        preview.Frame.pivot = new Vector2(0.5f, 0.5f);
        preview.Frame.anchoredPosition = Vector2.zero;
        preview.Frame.sizeDelta = Vector2.zero;
        preview.Edges[0] = CreateEdge("Top", preview.Frame, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f));
        preview.Edges[1] = CreateEdge("Bottom", preview.Frame, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f));
        preview.Edges[2] = CreateEdge("Left", preview.Frame, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f));
        preview.Edges[3] = CreateEdge("Right", preview.Frame, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f));

        highlightPreview = preview;
        RefreshHighlight();
    }

    internal static void AddCustomerHeaderPreview(CustomUIBuilder builder)
    {
        if (builder == null)
        {
            return;
        }

        builder.AddFlexibleSpace();
        if (!TryChooseItem(out ItemChoice choice))
        {
            return;
        }

        float scale = PreviewUI.ItemScaleFor(choice.Size);
        float reserved = SpriteOutline.MaxPreviewMargin * 2f;
        float tokenWidth = Mathf.Max(24f, (choice.Size.x + reserved) * scale);
        float tokenHeight = Mathf.Max(24f, (choice.Size.y + reserved) * scale);

        builder.AddImage((Sprite)null, tokenWidth, tokenHeight, "customer_header_preview");
        CustomUIElement root = builder.Last;
        root.SetFixedWidth(tokenWidth);
        root.SetPreferredSize(tokenWidth, tokenHeight);
        if (root.image != null)
        {
            root.image.sprite = null;
            root.image.type = Image.Type.Simple;
            root.image.color = Color.clear;
            root.image.raycastTarget = false;
        }

        RectTransform rootRect = root.root != null
            ? root.root.GetComponent<RectTransform>()
            : null;
        if (rootRect == null)
        {
            return;
        }

        customerPreview = new CustomerHeaderPreview
        {
            Root = rootRect,
            ItemSprite = choice.Sprite,
            ItemSize = choice.Size,
            TokenWidth = tokenWidth,
            TokenHeight = tokenHeight
        };

        customerPreview.Base = CreateImage("Base", rootRect, Color.white);
        customerPreview.Base.sprite = choice.Sprite;
        customerPreview.Base.preserveAspect = false;
        customerPreview.Outline = CreateImage(
            "Outline",
            rootRect,
            ModSettings.CustomerColor);
        RefreshCustomer();
    }

    internal static void RegisterPriorityIcon(WarningKind kind, CustomUIElement icon)
    {
        if (icon == null)
        {
            return;
        }

        if (!PriorityIcons.TryGetValue(kind, out List<CustomUIElement> icons))
        {
            icons = new List<CustomUIElement>();
            PriorityIcons[kind] = icons;
        }

        icons.Add(icon);
        RefreshPriorityIcon(kind, icon);
    }

    internal static void Refresh(WarningKind kind)
    {
        if (Headers.TryGetValue(kind, out HeaderPreview preview))
        {
            RefreshHeader(preview);
        }

        if (PriorityIcons.TryGetValue(kind, out List<CustomUIElement> icons))
        {
            for (int i = 0; i < icons.Count; i++)
            {
                RefreshPriorityIcon(kind, icons[i]);
            }
        }
    }

    internal static void RefreshAll()
    {
        WarningKind[] kinds =
        {
            WarningKind.Power,
            WarningKind.Stolen,
            WarningKind.Contraband,
            WarningKind.Broken
        };
        for (int i = 0; i < kinds.Length; i++)
        {
            Refresh(kinds[i]);
        }

        RefreshHighlight();
        RefreshCustomer();
    }

    internal static void RefreshHighlight()
    {
        RefreshFramePreview(highlightPreview);
    }

    internal static void RefreshCustomer()
    {
        if (customerPreview == null || customerPreview.Root == null)
        {
            return;
        }

        int width = ModSettings.CustomerWidth;
        Sprite outline = SpriteOutline.GetGeneratedPreview(
            customerPreview.ItemSprite,
            width,
            out int margin);
        customerPreview.Outline.sprite = outline;
        customerPreview.Outline.color = ModSettings.CustomerColor;
        customerPreview.Outline.enabled =
            outline != null && ModSettings.CustomerOutlineEnabled;

        float scale = PreviewUI.ItemScaleFor(customerPreview.ItemSize);
        float fullWidth = customerPreview.ItemSize.x + (margin * 2f);
        float fullHeight = customerPreview.ItemSize.y + (margin * 2f);
        customerPreview.Base.rectTransform.sizeDelta = customerPreview.ItemSize * scale;
        customerPreview.Outline.rectTransform.sizeDelta =
            new Vector2(fullWidth, fullHeight) * scale;
        customerPreview.Base.rectTransform.anchoredPosition = Vector2.zero;
        customerPreview.Outline.rectTransform.anchoredPosition = Vector2.zero;
    }

    private static void RefreshFramePreview(HighlightPreview preview)
    {
        if (preview == null || preview.Root == null)
        {
            return;
        }

        float scale = PreviewUI.ItemScaleFor(preview.ItemSize);
        Vector2 baseSize = preview.ItemSize * scale;
        float gap = -1f * scale;
        float thickness = Mathf.Clamp(ModSettings.BorderWidth, 1f, 6f) * scale;
        preview.Base.rectTransform.sizeDelta = baseSize;
        preview.Base.rectTransform.anchoredPosition = Vector2.zero;
        preview.Frame.sizeDelta = baseSize + new Vector2(gap * 2f, gap * 2f);
        for (int i = 0; i < preview.Edges.Length; i++)
        {
            Image edge = preview.Edges[i];
            if (edge == null)
            {
                continue;
            }

            edge.enabled = true;
            edge.color = ModSettings.BorderColor;
            edge.rectTransform.sizeDelta = i <= 1
                ? new Vector2(0f, thickness)
                : new Vector2(thickness, 0f);
        }
    }

    private static void RefreshHeader(HeaderPreview preview)
    {
        if (preview == null || preview.Root == null)
        {
            return;
        }

        if (preview.Base != null)
        {
            preview.Base.color = Color.white;
        }

        if (preview.Outline != null)
        {
            int width = ModSettings.WarningWidth(preview.Kind);
            Sprite outline = SpriteOutline.GetGeneratedPreview(
                preview.ItemSprite,
                width,
                out int margin);
            preview.Outline.sprite = outline;
            preview.Outline.color = ModSettings.WarningColor(preview.Kind);
            preview.Outline.enabled =
                outline != null && ModSettings.WarningOutlineEnabled(preview.Kind);

            float fullWidth = preview.ItemSize.x + (margin * 2f);
            float fullHeight = preview.ItemSize.y + (margin * 2f);
            float scale = PreviewUI.ItemScaleFor(preview.ItemSize);
            preview.Base.rectTransform.sizeDelta = preview.ItemSize * scale;
            preview.Outline.rectTransform.sizeDelta = new Vector2(fullWidth, fullHeight) * scale;
            preview.Base.rectTransform.anchoredPosition = Vector2.zero;
            preview.Outline.rectTransform.anchoredPosition = Vector2.zero;
        }

        if (preview.Icon != null)
        {
            preview.Icon.sprite = WarningStyle.Icon(
                preview.Kind,
                ModSettings.WarningColor(preview.Kind));
            preview.Icon.enabled = ModSettings.WarningIconEnabled(preview.Kind);
            float iconSize = 24f;
            preview.Icon.rectTransform.sizeDelta = new Vector2(iconSize, iconSize);
            preview.Icon.rectTransform.anchoredPosition = new Vector2(
                (preview.TokenWidth * 0.5f) - (iconSize * 0.5f) - 1f,
                (preview.TokenHeight * 0.5f) - (iconSize * 0.5f) - 1f);
        }
    }

    private static void RefreshPriorityIcon(WarningKind kind, CustomUIElement icon)
    {
        if (icon == null || icon.root == null)
        {
            return;
        }

        icon.image.sprite = WarningStyle.Icon(kind, ModSettings.WarningColor(kind));
        icon.image.color = Color.white;
    }

    private static Image CreateImage(string name, RectTransform parent, Color color)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
        RectTransform rect = gameObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.localScale = Vector3.one;
        rect.sizeDelta = new Vector2(18f, 18f);

        Image image = gameObject.GetComponent<Image>();
        image.type = Image.Type.Simple;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static Image CreateEdge(
        string name,
        RectTransform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot)
    {
        Image image = CreateImage(name, parent, Color.white);
        RectTransform rect = image.rectTransform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.zero;
        return image;
    }

    private static bool TryChooseItem(out ItemChoice choice)
    {
        choice = null;
        List<ItemChoice> candidates = new List<ItemChoice>();

        if (PlayerStore.HasInstance)
        {
            List<GameItem> items = PlayerStore.Instance.FindAllItem();
            for (int i = 0; i < items.Count; i++)
            {
                if (!(items[i] is GameItemElement element) || element.IsDestroyed() ||
                    element.background == null || element.background.image == null ||
                    element.background.image.sprite == null || element.modifiedShape == null)
                {
                    continue;
                }

                if (element.modifiedShape.width != 2 || element.modifiedShape.height != 2)
                {
                    continue;
                }

                Vector2 size = element.background.rectTransform.rect.size;
                if (size.x <= 0f || size.y <= 0f)
                {
                    size = element.background.image.sprite.rect.size;
                }

                candidates.Add(new ItemChoice
                {
                    Sprite = element.background.image.sprite,
                    Size = size,
                    Id = element.GetHashCode()
                });
            }
        }

        if (candidates.Count == 0)
        {
            for (int i = 0; i < Fallbacks.Length; i++)
            {
                try
                {
                    Sprite sprite = RenderHandler.TryLoadFromAtlas(Fallbacks[i].Atlas, Fallbacks[i].Sprite);
                    if (sprite != null)
                    {
                        candidates.Add(new ItemChoice
                        {
                            Sprite = sprite,
                            Size = sprite.rect.size,
                            Id = 100000 + i
                        });
                    }
                }
                catch
                {
                    // Ignore missing fallback sprites.
                }
            }
        }

        if (candidates.Count == 0)
        {
            return false;
        }

        List<ItemChoice> unused = candidates.FindAll(candidate => !UsedItems.Contains(candidate.Id));
        if (unused.Count == 0)
        {
            unused = candidates;
        }

        choice = unused[RandomSource.Next(unused.Count)];
        UsedItems.Add(choice.Id);
        return true;
    }
}
