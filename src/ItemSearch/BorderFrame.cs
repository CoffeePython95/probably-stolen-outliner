using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ItemSearch;

/// <summary>
/// Multi-layer contour drawn around an item footprint. The soft outer layers
/// make the highlight read as a glow instead of a flat one-pixel border.
/// </summary>
internal sealed class BorderFrame
{
    private static readonly float[] LayerScales = { 3.2f, 1.9f, 0.95f };
    private static readonly float[] LayerAlphas = { 0.18f, 0.4f, 1f };
    private const int LayerCount = 3;

    private readonly TreeNodeRender parent;
    private readonly List<TreeNodeRender> edges = new List<TreeNodeRender>();

    private OutlineGeometry geometry;
    private int previousGridSize = -1;
    private int activeCount;
    private bool hidden = true;
    private bool styleDirty = true;

    private Color color = Color.white;
    private float baseWidth = 2f;

    internal BorderFrame(TreeNodeRender parent)
    {
        this.parent = parent;
    }

    internal void SetStyle(Color value, float width)
    {
        if (color == value && Math.Abs(baseWidth - width) < 0.001f)
        {
            return;
        }

        color = value;
        baseWidth = Math.Max(0.1f, width);
        styleDirty = true;

        if (geometry != null && activeCount > 0 && previousGridSize > 0)
        {
            Layout(previousGridSize, geometry);
        }
    }

    internal void Draw(int gridSize, GridShape shape)
    {
        if (shape == null)
        {
            Hide();
            return;
        }

        bool shapeChanged = geometry == null || !geometry.Matches(shape);
        if (shapeChanged)
        {
            geometry = OutlineGeometry.Capture(shape);
        }

        if (shapeChanged || previousGridSize != gridSize || styleDirty)
        {
            Layout(gridSize, geometry);
            previousGridSize = gridSize;
            styleDirty = false;
        }

        if (hidden)
        {
            for (int i = 0; i < activeCount; i++)
            {
                TreeNodeRender edge = edges[i];
                if (edge != null && edge.image != null)
                {
                    edge.image.enabled = true;
                }
            }

            hidden = false;
        }
    }

    private void Layout(int gridSize, OutlineGeometry outline)
    {
        int needed = outline.Segments.Count * LayerCount;
        while (edges.Count < needed)
        {
            TreeNodeRender edge = TreeNodeRender.Instantiate();
            if (edge == null)
            {
                return;
            }

            edges.Add(edge);
            edge.SetParent(parent);
            edge.gameObject.name = "ItemSearchOutline";
            edge.image.sprite = null;
            edge.image.type = Image.Type.Simple;
            edge.image.raycastTarget = false;
            edge.image.enabled = false;
            edge.rectTransform.localScale = Vector3.one;
        }

        float gridScale = Math.Max(0.5f, gridSize / 32f);
        int index = 0;
        for (int layer = 0; layer < LayerCount; layer++)
        {
            float layerWidth = Math.Max(layer == LayerCount - 1 ? 0.65f : 0.5f, baseWidth * LayerScales[layer] * gridScale);
            Color layerColor = new Color(color.r, color.g, color.b, color.a * LayerAlphas[layer]);

            for (int segmentIndex = 0; segmentIndex < outline.Segments.Count; segmentIndex++)
            {
                OutlineSegment segment = outline.Segments[segmentIndex];
                TreeNodeRender edge = edges[index++];
                if (edge == null || edge.image == null)
                {
                    continue;
                }

                RectTransform rect = edge.rectTransform;
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = rect.anchorMin;
                rect.pivot = new Vector2(0.5f, 0.5f);

                if (segment.Horizontal)
                {
                    rect.anchoredPosition = new Vector2(
                        (segment.X + (segment.Length / 2f)) * gridSize,
                        -segment.Y * gridSize);
                    rect.sizeDelta = new Vector2((segment.Length * gridSize) + layerWidth, layerWidth);
                }
                else
                {
                    rect.anchoredPosition = new Vector2(
                        segment.X * gridSize,
                        -(segment.Y + (segment.Length / 2f)) * gridSize);
                    rect.sizeDelta = new Vector2(layerWidth, (segment.Length * gridSize) + layerWidth);
                }

                rect.SetAsLastSibling();
                edge.image.color = layerColor;
                edge.image.enabled = true;
            }
        }

        for (int i = needed; i < edges.Count; i++)
        {
            TreeNodeRender edge = edges[i];
            if (edge != null && edge.image != null)
            {
                edge.image.enabled = false;
            }
        }

        activeCount = needed;
        hidden = false;
    }

    internal void Hide()
    {
        for (int i = 0; i < edges.Count; i++)
        {
            TreeNodeRender edge = edges[i];
            if (edge != null && edge.image != null)
            {
                edge.image.enabled = false;
            }
        }

        hidden = true;
    }

    internal void Dispose()
    {
        for (int i = 0; i < edges.Count; i++)
        {
            TreeNodeRender edge = edges[i];
            if (edge == null)
            {
                continue;
            }

            if (edge.image != null)
            {
                edge.image.enabled = false;
            }

            UnityEngine.Object.Destroy(edge.gameObject);
        }

        edges.Clear();
        activeCount = 0;
        hidden = true;
    }
}
