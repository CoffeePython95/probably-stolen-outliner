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
        internal PreviewGridFrame GridFrame;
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
        internal PreviewGridFrame GridFrame;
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
        internal Image FrameImage;
        internal PreviewGridFrame GridFrame;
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
    private static readonly Dictionary<OutlineKind, List<CustomUIElement>> PriorityIcons =
        new Dictionary<OutlineKind, List<CustomUIElement>>();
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
        preview.GridFrame = new PreviewGridFrame(rootRect);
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

        GameObject frameObject = new GameObject(
            "Frame",
            typeof(RectTransform),
            typeof(Image));
        preview.Frame = frameObject.GetComponent<RectTransform>();
        preview.Frame.SetParent(rootRect, false);
        preview.Frame.anchorMin = new Vector2(0.5f, 0.5f);
        preview.Frame.anchorMax = new Vector2(0.5f, 0.5f);
        preview.Frame.pivot = new Vector2(0.5f, 0.5f);
        preview.Frame.anchoredPosition = Vector2.zero;
        preview.Frame.sizeDelta = Vector2.zero;
        preview.FrameImage = frameObject.GetComponent<Image>();
        preview.FrameImage.type = Image.Type.Sliced;
        preview.FrameImage.preserveAspect = false;
        preview.FrameImage.raycastTarget = false;
        preview.FrameImage.enabled = true;
        preview.GridFrame = new PreviewGridFrame(rootRect);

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
        customerPreview.GridFrame = new PreviewGridFrame(rootRect);
        RefreshCustomer();
    }

    internal static void RegisterPriorityIcon(OutlineKind kind, CustomUIElement icon)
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

        RefreshPriorityIcon(OutlineKinds.FromWarning(kind));
    }

    internal static void RefreshPriorityIcon(OutlineKind kind)
    {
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
            WarningKind.MachineBlocked,
            WarningKind.Stolen,
            WarningKind.Contraband,
            WarningKind.Broken,
            WarningKind.OutputReady
        };
        for (int i = 0; i < kinds.Length; i++)
        {
            Refresh(kinds[i]);
        }

        RefreshPriorityIcons();
        RefreshHighlight();
        RefreshCustomer();
    }

    private static void RefreshPriorityIcons()
    {
        for (int i = 0; i < OutlineKinds.DefaultPriority.Length; i++)
        {
            RefreshPriorityIcon(OutlineKinds.DefaultPriority[i]);
        }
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

        ApplyPreviewOutline(
            customerPreview.Base,
            customerPreview.Outline,
            customerPreview.GridFrame,
            customerPreview.ItemSize,
            customerPreview.ItemSprite,
            ModSettings.CustomerColor,
            ModSettings.CustomerWidth,
            ModSettings.CustomerOutlineEnabled);
        RefreshPriorityIcon(OutlineKind.Customer);
    }

    private static void RefreshFramePreview(HighlightPreview preview)
    {
        if (preview == null || preview.Root == null)
        {
            return;
        }

        ApplyPreviewOutline(
            preview.Base,
            preview.FrameImage,
            preview.GridFrame,
            preview.ItemSize,
            preview.ItemSprite,
            ModSettings.BorderColor,
            Mathf.Clamp(Mathf.RoundToInt(ModSettings.BorderWidth), 1, 3),
            true);
        RefreshPriorityIcon(OutlineKind.Search);
    }

    private static void ApplyPreviewOutline(
        Image baseImage,
        Image outline,
        PreviewGridFrame gridFrame,
        Vector2 itemSize,
        Sprite itemSprite,
        Color color,
        int width,
        bool enabled)
    {
        if (baseImage == null || outline == null)
        {
            return;
        }

        float scale = PreviewUI.ItemScaleFor(itemSize);
        baseImage.rectTransform.sizeDelta = itemSize * scale;
        baseImage.rectTransform.anchoredPosition = Vector2.zero;

        if (ModSettings.GridOutlines)
        {
            outline.enabled = false;
            if (gridFrame != null)
            {
                if (enabled)
                {
                    gridFrame.Apply(
                        itemSize,
                        scale,
                        width,
                        color,
                        ModSettings.GridRounding);
                }
                else
                {
                    gridFrame.Hide();
                }
            }

            return;
        }

        if (gridFrame != null)
        {
            gridFrame.Hide();
        }

        Sprite generated = SpriteOutline.GetGeneratedPreview(
            itemSprite,
            width,
            out int margin);
        Vector2 fullSize = itemSize + new Vector2(margin * 2f, margin * 2f);
        outline.sprite = generated;
        outline.type = Image.Type.Simple;
        outline.rectTransform.sizeDelta = fullSize * scale;
        outline.rectTransform.anchoredPosition = Vector2.zero;
        outline.color = color;
        outline.enabled = enabled && generated != null;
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

        ApplyPreviewOutline(
            preview.Base,
            preview.Outline,
            preview.GridFrame,
            preview.ItemSize,
            preview.ItemSprite,
            ModSettings.WarningColor(preview.Kind),
            ModSettings.WarningWidth(preview.Kind),
            ModSettings.WarningOutlineEnabled(preview.Kind));
        RefreshPriorityIcon(OutlineKinds.FromWarning(preview.Kind));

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

    private static void RefreshPriorityIcon(OutlineKind kind, CustomUIElement icon)
    {
        if (icon == null || icon.root == null || kind == OutlineKind.None)
        {
            return;
        }

        icon.image.sprite = OutlineIcons.SpriteFor(kind);
        icon.image.color = OutlineIcons.TintFor(kind);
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
