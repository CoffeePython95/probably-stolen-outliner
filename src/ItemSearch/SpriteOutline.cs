using UnityEngine;
using UnityEngine.UI;

namespace ItemSearch;

/// <summary>
/// Draws a solid outline around the actual item sprite. Unity's UI Outline
/// effect repeats the sprite mesh around its alpha silhouette, so irregular
/// item art gets an outline instead of a rectangular slot border.
/// </summary>
internal sealed class SpriteOutline
{
    private readonly TreeNodeRender parent;
    private readonly Outline outline;

    private bool visible;
    private Color color = Color.white;
    private float width = 3f;

    internal SpriteOutline(TreeNodeRender parent)
    {
        this.parent = parent;
        outline = parent.gameObject.AddComponent<Outline>();
        outline.useGraphicAlpha = true;
        Hide();
    }

    internal void SetStyle(Color value, float valueWidth)
    {
        width = Mathf.Clamp(valueWidth, 0.5f, 6f);
        color = value;
        if (visible)
        {
            Apply();
        }
    }

    internal void Draw()
    {
        if (parent == null || parent.image == null)
        {
            return;
        }

        Apply();
        visible = true;
    }

    private void Apply()
    {
        if (outline == null)
        {
            return;
        }

        outline.effectColor = color;
        outline.effectDistance = new Vector2(width, -width);
        outline.useGraphicAlpha = true;
        outline.enabled = true;
    }

    internal void Hide()
    {
        visible = false;
        if (outline != null)
        {
            outline.enabled = false;
        }
    }

    internal void Dispose()
    {
        Hide();
        if (outline != null)
        {
            UnityEngine.Object.Destroy(outline);
        }
    }
}
