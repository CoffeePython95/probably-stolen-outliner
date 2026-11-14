using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ItemSearch;

/// <summary>
/// Lets the player grab the search box background (or its magnifier) and drag
/// the box around the inventory grid. The final position is persisted.
/// </summary>
public sealed class SearchDragHandle : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private RectTransform target;
    private Action<Vector2> onDragEnd;

    internal static bool IsDragging { get; private set; }

    internal void Initialize(RectTransform target, Action<Vector2> onDragEnd)
    {
        this.target = target;
        this.onDragEnd = onDragEnd;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        IsDragging = true;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (target == null)
        {
            return;
        }

        Canvas canvas = GetComponentInParent<Canvas>();
        float scale = canvas != null ? Mathf.Max(0.0001f, canvas.scaleFactor) : 1f;
        target.anchoredPosition += eventData.delta / scale;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        IsDragging = false;
        if (target != null && onDragEnd != null)
        {
            onDragEnd(target.anchoredPosition);
        }
    }

    private void OnDisable()
    {
        IsDragging = false;
    }

    private void OnDestroy()
    {
        IsDragging = false;
    }
}
