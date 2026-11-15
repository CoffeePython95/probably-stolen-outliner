using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Outliner;

/// <summary>
/// Rectangular search highlight. Unlike warning outlines, this is deliberately
/// always a plain rectangle around the item's grid footprint, including items
/// with irregular sprite silhouettes.
/// </summary>
internal sealed class SearchFrame
{
    private float gap = -1f;

    private readonly TreeNodeRender background;
    private readonly List<Image> edges = new List<Image>();

    private GameObject rootObject;
    private RectTransform rootRect;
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
        width = Mathf.Clamp(Mathf.RoundToInt(valueWidth), 1, 6);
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
        value = Mathf.Clamp(value, -1f, 16f);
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
            edges.Clear();
        }
    }

    private void CreateRoot()
    {
        rootObject = new GameObject("OutlinerSearchFrame", typeof(RectTransform));
        rootRect = rootObject.GetComponent<RectTransform>();
        rootRect.SetParent(background != null ? background.rectTransform.parent : null, false);
        rootRect.SetAsLastSibling();

        AddEdge("Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f));
        AddEdge("Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f));
        AddEdge("Left", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f));
        AddEdge("Right", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f));
        rootObject.SetActive(false);
    }

    private void AddEdge(
        string name,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot)
    {
        GameObject edgeObject = new GameObject(name, typeof(RectTransform), typeof(Image));
        RectTransform rect = edgeObject.GetComponent<RectTransform>();
        rect.SetParent(rootRect, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.zero;

        Image image = edgeObject.GetComponent<Image>();
        image.raycastTarget = false;
        image.type = Image.Type.Simple;
        image.sprite = null;
        image.color = color;
        edges.Add(image);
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
        for (int i = 0; i < edges.Count; i++)
        {
            Image edge = edges[i];
            if (edge == null)
            {
                continue;
            }

            edge.color = color;
            RectTransform rect = edge.rectTransform;
            if (i <= 1)
            {
                rect.sizeDelta = new Vector2(0f, width);
            }
            else
            {
                rect.sizeDelta = new Vector2(width, 0f);
            }
        }
    }
}
