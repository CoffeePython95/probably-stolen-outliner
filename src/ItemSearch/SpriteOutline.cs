using System;
using UnityEngine;
using UnityEngine.UI;

namespace ItemSearch;

/// <summary>
/// Draws a glow outline around the actual item sprite. Unity's UI Outline
/// effect repeats the sprite mesh around its alpha silhouette, so irregular
/// item art gets an outline instead of a rectangular slot border.
/// </summary>
internal sealed class SpriteOutline
{
    private readonly TreeNodeRender parent;
    private readonly Outline core;
    private readonly Outline glow;

    private bool visible;
    private Color color = Color.white;
    private float width = 2f;

    internal SpriteOutline(TreeNodeRender parent)
    {
        this.parent = parent;
        core = parent.gameObject.AddComponent<Outline>();
        glow = parent.gameObject.AddComponent<Outline>();
        core.useGraphicAlpha = true;
        glow.useGraphicAlpha = true;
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
        if (core != null)
        {
            core.effectColor = color;
            core.effectDistance = new Vector2(width, -width);
            core.useGraphicAlpha = true;
            core.enabled = true;
        }

        if (glow != null)
        {
            Color glowColor = color;
            glowColor.a *= 0.3f;
            glow.effectColor = glowColor;
            glow.effectDistance = new Vector2(width * 2.4f, -width * 2.4f);
            glow.useGraphicAlpha = true;
            glow.enabled = true;
        }
    }

    internal void Hide()
    {
        visible = false;
        if (core != null)
        {
            core.enabled = false;
        }

        if (glow != null)
        {
            glow.enabled = false;
        }
    }

    internal void Dispose()
    {
        Hide();
        if (core != null)
        {
            UnityEngine.Object.Destroy(core);
        }

        if (glow != null)
        {
            UnityEngine.Object.Destroy(glow);
        }
    }
}
