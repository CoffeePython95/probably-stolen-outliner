using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Outliner;

/// <summary>
/// Per-item warning visuals: one nested silhouette ring per active warning
/// and a small badge row in the item's top-right corner. Everything is
/// parented to the owning PixelWindow so it clips and moves with the window.
/// </summary>
internal sealed class WarningOverlay
{
    private readonly GameItemElement element;
    private readonly TreeNodeRender background;
    private readonly Dictionary<WarningKind, SpriteOutline> outlines =
        new Dictionary<WarningKind, SpriteOutline>();
    private readonly List<Image> badges = new List<Image>();

    private Transform badgeParent;
    private WarningKind currentFlags;

    internal WarningOverlay(GameItemElement element)
    {
        this.element = element;
        background = element != null ? element.background : null;
    }

    internal WarningKind Flags
    {
        get { return currentFlags; }
    }

    internal void Draw(WarningKind flags, PixelWindow window)
    {
        currentFlags = flags;
        if (background == null || background.rectTransform == null)
        {
            Hide();
            return;
        }

        bool searchMatched = HighlightController.IsMatched(element);
        int searchWidth = Mathf.Clamp(Mathf.RoundToInt(ModSettings.BorderWidth), 1, 6);
        int gap = searchMatched ? searchWidth + 2 : 1;

        for (int i = 0; i < WarningStyle.DisplayOrder.Length; i++)
        {
            WarningKind kind = WarningStyle.DisplayOrder[i];
            bool active = WarningStyle.Has(flags, kind) && ModSettings.WarningOutlineEnabled(kind);
            if (!outlines.TryGetValue(kind, out SpriteOutline outline))
            {
                if (!active)
                {
                    continue;
                }

                outline = new SpriteOutline(background);
                outlines.Add(kind, outline);
            }

            if (!active)
            {
                outline.Hide();
                continue;
            }

            int warningWidth = ModSettings.WarningWidth(kind);
            outline.SetExtraGap(gap);
            outline.SetStyle(ModSettings.WarningColor(kind), warningWidth);
            outline.Draw();
            gap += warningWidth + 2;
        }

        // The word-search outline always stays inside the warning rings and
        // is explicitly brought above them when both are present.
        HighlightController.BringMatchedOutlineToFront(element);
        UpdateBadges(flags, window);
    }

    internal void Hide()
    {
        foreach (SpriteOutline outline in outlines.Values)
        {
            outline.Hide();
        }

        for (int i = 0; i < badges.Count; i++)
        {
            if (badges[i] != null)
            {
                badges[i].enabled = false;
            }
        }
    }

    internal void BringBadgesToFront()
    {
        for (int i = 0; i < badges.Count; i++)
        {
            Image badge = badges[i];
            if (badge != null && badge.enabled)
            {
                badge.rectTransform.SetAsLastSibling();
            }
        }
    }

    internal void Dispose()
    {
        foreach (SpriteOutline outline in outlines.Values)
        {
            outline.Dispose();
        }

        outlines.Clear();
        for (int i = 0; i < badges.Count; i++)
        {
            if (badges[i] != null)
            {
                UnityEngine.Object.Destroy(badges[i].gameObject);
            }
        }

        badges.Clear();
        badgeParent = null;
        currentFlags = WarningKind.None;
    }

    private void UpdateBadges(WarningKind flags, PixelWindow window)
    {
        if (window == null || window.handler == null)
        {
            HideBadges();
            return;
        }

        Transform parent = window.handler.transform;
        if (badgeParent != parent)
        {
            ClearBadges();
            badgeParent = parent;
        }

        List<WarningKind> kinds = GetIconKinds(flags);
        if (kinds.Count == 0)
        {
            HideBadges();
            return;
        }

        while (badges.Count < kinds.Count)
        {
            badges.Add(CreateBadge(parent));
        }

        for (int i = 0; i < badges.Count; i++)
        {
            Image badge = badges[i];
            if (badge == null)
            {
                continue;
            }

            if (i >= kinds.Count)
            {
                badge.enabled = false;
                continue;
            }

            WarningKind kind = kinds[i];
            badge.sprite = WarningStyle.Icon(kind, ModSettings.WarningColor(kind));
            badge.enabled = true;
        }

        PlaceBadges(kinds.Count, window);
    }

    private static List<WarningKind> GetIconKinds(WarningKind flags)
    {
        List<WarningKind> kinds = new List<WarningKind>(4);
        for (int i = 0; i < WarningStyle.DisplayOrder.Length; i++)
        {
            WarningKind kind = WarningStyle.DisplayOrder[i];
            if (WarningStyle.Has(flags, kind) && ModSettings.WarningIconEnabled(kind))
            {
                kinds.Add(kind);
            }
        }

        return kinds;
    }

    private Image CreateBadge(Transform parent)
    {
        GameObject gameObject = new GameObject("OutlinerWarningBadge", typeof(RectTransform), typeof(Image));
        RectTransform rect = gameObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.localScale = Vector3.one;

        Image image = gameObject.GetComponent<Image>();
        image.type = Image.Type.Simple;
        image.preserveAspect = true;
        image.raycastTarget = false;
        image.color = Color.white;
        image.enabled = false;
        return image;
    }

    private void PlaceBadges(int count, PixelWindow window)
    {
        RectTransform source = background != null ? background.rectTransform : null;
        RectTransform target = window != null && window.handler != null
            ? window.handler.rectTransform
            : null;
        if (source == null || target == null || count <= 0)
        {
            HideBadges();
            return;
        }

        Canvas canvas = target.GetComponentInParent<Canvas>();
        Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;

        Vector3[] corners = new Vector3[4];
        source.GetWorldCorners(corners);
        float minX = float.MaxValue;
        float minY = float.MaxValue;
        float maxX = float.MinValue;
        float maxY = float.MinValue;
        for (int i = 0; i < corners.Length; i++)
        {
            Vector2 point = RectTransformUtility.WorldToScreenPoint(camera, corners[i]);
            if (point.x < minX)
            {
                minX = point.x;
            }

            if (point.y < minY)
            {
                minY = point.y;
            }

            if (point.x > maxX)
            {
                maxX = point.x;
            }

            if (point.y > maxY)
            {
                maxY = point.y;
            }
        }

        float width = maxX - minX;
        float height = maxY - minY;
        if (width < 4f || height < 4f)
        {
            HideBadges();
            return;
        }

        int columns = count <= 2 ? count : 2;
        int rows = Mathf.CeilToInt(count / (float)columns);
        float gap = count == 1 ? 0f : 1f;
        float padding = count == 1 ? 3f : 1.5f;
        float sizeByWidth = (width - (padding * 2f) - ((columns - 1) * gap)) / columns;
        float sizeByHeight = (height - (padding * 2f) - ((rows - 1) * gap)) / rows;
        float badgeSize = Mathf.Clamp(Mathf.Min(sizeByWidth, sizeByHeight), 10f, 24f);
        float totalWidth = (columns * badgeSize) + ((columns - 1) * gap);
        float totalHeight = (rows * badgeSize) + ((rows - 1) * gap);
        float right = maxX - padding;
        float top = maxY - padding;
        float left = right - totalWidth;

        for (int i = 0; i < count && i < badges.Count; i++)
        {
            Image badge = badges[i];
            if (badge == null)
            {
                continue;
            }

            int column = (columns - 1) - (i % columns);
            int row = i / columns;
            float centerX = left + (badgeSize * 0.5f) + (column * (badgeSize + gap));
            float centerY = top - (badgeSize * 0.5f) - (row * (badgeSize + gap));
            PlaceBadge(badge, target, camera, new Vector2(centerX, centerY), badgeSize);
        }
    }

    private static void PlaceBadge(
        Image badge,
        RectTransform target,
        Camera camera,
        Vector2 screenCenter,
        float screenSize)
    {
        if (!RectTransformUtility.ScreenPointToWorldPointInRectangle(
                target,
                screenCenter,
                camera,
                out Vector3 worldPoint))
        {
            badge.enabled = false;
            return;
        }

        RectTransform rect = badge.rectTransform;
        rect.position = worldPoint;
        rect.rotation = target.rotation;
        rect.localScale = Vector3.one;

        Vector2 min = screenCenter - new Vector2(screenSize * 0.5f, screenSize * 0.5f);
        Vector2 max = screenCenter + new Vector2(screenSize * 0.5f, screenSize * 0.5f);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(target, min, camera, out Vector2 localMin);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(target, max, camera, out Vector2 localMax);
        Vector2 localSize = new Vector2(
            Mathf.Abs(localMax.x - localMin.x),
            Mathf.Abs(localMax.y - localMin.y));
        if (localSize.x < 1f || localSize.y < 1f)
        {
            badge.enabled = false;
            return;
        }

        rect.sizeDelta = localSize;
        badge.enabled = true;
        rect.SetAsLastSibling();
    }

    private void HideBadges()
    {
        for (int i = 0; i < badges.Count; i++)
        {
            if (badges[i] != null)
            {
                badges[i].enabled = false;
            }
        }
    }

    private void ClearBadges()
    {
        for (int i = 0; i < badges.Count; i++)
        {
            if (badges[i] != null)
            {
                UnityEngine.Object.Destroy(badges[i].gameObject);
            }
        }

        badges.Clear();
    }
}
