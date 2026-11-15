using System.Collections.Generic;
using UnityEngine;

namespace Outliner;

/// <summary>
/// The single outline owned by one item. It can render either the sprite-alpha
/// contour or the occupied-grid mesh, but never both at the same time.
/// </summary>
internal sealed class ItemOutline
{
    private readonly GameItemElement element;
    private SpriteOutline contour;
    private GridOutline grid;

    internal ItemOutline(GameItemElement element)
    {
        this.element = element;
    }

    internal bool Visible { get; private set; }

    internal OutlineKind Kind { get; private set; }

    internal void Draw(
        OutlineKind kind,
        Color color,
        int width,
        bool gridStyle,
        List<RectTransform> badgeRects)
    {
        if (element == null || element.IsDestroyed())
        {
            Hide();
            return;
        }

        Kind = kind;
        if (gridStyle)
        {
            if (grid == null)
            {
                grid = new GridOutline(element);
            }

            if (contour != null)
            {
                contour.Hide();
            }

            grid.SetGap(GridOutline.DefaultGap);
            grid.SetStyle(color, width);
            grid.Draw(badgeRects);
            Visible = grid.Visible;
        }
        else
        {
            if (contour == null)
            {
                contour = new SpriteOutline(element.background);
            }

            if (grid != null)
            {
                grid.Hide();
            }

            contour.SetExtraGap(0);
            contour.SetStyle(color, width);
            contour.Draw(badgeRects);
            Visible = contour.Visible;
        }
    }

    internal void Hide()
    {
        Visible = false;
        Kind = OutlineKind.None;
        if (contour != null)
        {
            contour.Hide();
        }

        if (grid != null)
        {
            grid.Hide();
        }
    }

    internal void BringToFront()
    {
        if (!Visible)
        {
            return;
        }

        if (grid != null && grid.Visible)
        {
            grid.BringToFront();
        }
        else if (contour != null)
        {
            contour.BringToFront();
        }
    }

    internal void Dispose()
    {
        Hide();
        if (contour != null)
        {
            contour.Dispose();
            contour = null;
        }

        if (grid != null)
        {
            grid.Dispose();
            grid = null;
        }
    }
}
