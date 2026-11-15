using UnityEngine;

namespace Outliner;

/// <summary>
/// Stable draw order for overlays that may touch or cross. Screen position is
/// used instead of collection iteration order so repeated refreshes cannot
/// make overlapping rings swap places and flicker.
/// </summary>
internal static class OutlineOrder
{
    internal static int Compare(GameItemElement first, GameItemElement second)
    {
        if (ReferenceEquals(first, second))
        {
            return 0;
        }

        if (first == null)
        {
            return -1;
        }

        if (second == null)
        {
            return 1;
        }

        RectTransform firstRect = first.background != null
            ? first.background.rectTransform
            : null;
        RectTransform secondRect = second.background != null
            ? second.background.rectTransform
            : null;

        if (firstRect != null && secondRect != null)
        {
            Vector3 firstPosition = firstRect.position;
            Vector3 secondPosition = secondRect.position;
            int byY = secondPosition.y.CompareTo(firstPosition.y);
            if (byY != 0)
            {
                return byY;
            }

            int byX = firstPosition.x.CompareTo(secondPosition.x);
            if (byX != 0)
            {
                return byX;
            }
        }
        else if (firstRect == null && secondRect != null)
        {
            return -1;
        }
        else if (firstRect != null && secondRect == null)
        {
            return 1;
        }

        return first.GetHashCode().CompareTo(second.GetHashCode());
    }
}
