using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Outliner;

/// <summary>
/// Small, dependency-free hover callback used by the custom color controls.
/// It deliberately does not use Selectable colour transitions, which would
/// overwrite the chosen colours on hover.
/// </summary>
public sealed class HoverTintBehaviour : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler
{
    internal Action<bool> HoverChanged;

    public void OnPointerEnter(PointerEventData eventData)
    {
        HoverChanged?.Invoke(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        HoverChanged?.Invoke(false);
    }
}
