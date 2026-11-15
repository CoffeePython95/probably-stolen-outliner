using UnityEngine;

namespace Outliner;

/// <summary>
/// Search outline. It uses the same sprite-silhouette contour as the customer
/// and warning outlines, so it follows the item art instead of drawing a
/// rectangle around the occupied grid cells.
/// </summary>
internal sealed class SearchFrame
{
    internal const float DefaultGap = 0f;

    private readonly SpriteOutline outline;
    private float gap = DefaultGap;
    private Color color = Color.white;
    private float width = 1f;

    internal SearchFrame(TreeNodeRender background)
    {
        outline = new SpriteOutline(background);
        Hide();
    }

    internal void SetStyle(Color value, float valueWidth)
    {
        color = value;
        width = Mathf.Clamp(valueWidth, 1f, 3f);
        if (outline != null)
        {
            outline.SetStyle(color, width);
        }
    }

    internal void SetGap(float value)
    {
        value = Mathf.Clamp(value, 0f, 24f);
        if (Mathf.Abs(gap - value) < 0.01f)
        {
            return;
        }

        gap = value;
        if (outline != null)
        {
            outline.SetExtraGap(Mathf.RoundToInt(gap));
        }
    }

    internal void Draw()
    {
        if (outline == null)
        {
            return;
        }

        outline.SetStyle(color, width);
        outline.Draw();
    }

    internal void BringToFront()
    {
        if (outline != null)
        {
            outline.BringToFront();
        }
    }

    internal void Hide()
    {
        if (outline != null)
        {
            outline.Hide();
        }
    }

    internal void Dispose()
    {
        outline?.Dispose();
    }
}
