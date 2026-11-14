using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Outliner;

/// <summary>
/// Simple four-edge rectangle drawn around a storage tab. Unlike UI Outline,
/// this always produces one clean border.
/// </summary>
public sealed class TabBorderBehaviour : MonoBehaviour
{
    private readonly List<Image> edges = new List<Image>();
    private Color color = Color.white;

    internal void SetHighlight(Color value, bool active)
    {
        color = value;
        EnsureEdges();
        for (int i = 0; i < edges.Count; i++)
        {
            Image edge = edges[i];
            if (edge == null)
            {
                continue;
            }

            edge.color = color;
            edge.enabled = active;
        }
    }

    private void EnsureEdges()
    {
        if (edges.Count > 0)
        {
            return;
        }

        const float thickness = 2f;
        AddEdge("Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, thickness), new Vector2(0f, thickness * 0.5f));
        AddEdge("Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, thickness), new Vector2(0f, -thickness * 0.5f));
        AddEdge("Left", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
            new Vector2(thickness, 0f), new Vector2(-thickness * 0.5f, 0f));
        AddEdge("Right", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f),
            new Vector2(thickness, 0f), new Vector2(thickness * 0.5f, 0f));
    }

    private void AddEdge(
        string name,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 sizeDelta,
        Vector2 position)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
        RectTransform rect = gameObject.GetComponent<RectTransform>();
        rect.SetParent(transform, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.sizeDelta = sizeDelta;
        rect.anchoredPosition = position;

        Image image = gameObject.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        image.type = Image.Type.Simple;
        edges.Add(image);
    }
}
