using UnityEngine;
using UnityEngine.UI;

namespace Outliner;

/// <summary>
/// Settings-preview renderer for the live grid border. It uses the same
/// feathered edge-band mesh as the in-game outline so the preview does not
/// show sliced-sprite corner artifacts.
/// </summary>
internal sealed class PreviewGridFrame
{
    private static readonly bool[] SquareCells =
    {
        true, true,
        true, true
    };

    private static readonly GridMask SquareMask =
        new GridMask(null, 2, 2, SquareCells);

    private readonly GameObject rootObject;
    private readonly RectTransform rootRect;
    private readonly GridFrameGraphic graphic;

    internal PreviewGridFrame(RectTransform parent)
    {
        rootObject = new GameObject(
            "PreviewGridFrame",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(GridFrameGraphic));
        rootRect = rootObject.GetComponent<RectTransform>();
        rootRect.SetParent(parent, false);
        rootRect.anchorMin = new Vector2(0.5f, 0.5f);
        rootRect.anchorMax = new Vector2(0.5f, 0.5f);
        rootRect.pivot = new Vector2(0.5f, 0.5f);
        rootRect.anchoredPosition = Vector2.zero;
        rootRect.localScale = Vector3.one;
        rootRect.sizeDelta = Vector2.zero;

        graphic = rootObject.GetComponent<GridFrameGraphic>();
        graphic.raycastTarget = false;
        graphic.enabled = false;
        rootObject.SetActive(false);
    }

    internal void Apply(
        Vector2 itemSize,
        float scale,
        int width,
        Color color,
        int rounding)
    {
        Vector2 size = itemSize * scale;
        rootRect.sizeDelta = size;
        rootRect.anchoredPosition = Vector2.zero;

        graphic.Configure(
            in SquareMask,
            size.x,
            size.y,
            width,
            rounding);
        graphic.color = color;
        graphic.enabled = true;
        rootObject.SetActive(true);
    }

    internal void Hide()
    {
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
        if (rootObject != null)
        {
            Object.Destroy(rootObject);
        }
    }
}
