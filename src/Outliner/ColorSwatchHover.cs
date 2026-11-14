using UnityEngine;
using UnityEngine.EventSystems;

namespace Outliner;

/// <summary>
/// Tracks pointer hover for a color swatch so nearby swatches can expand.
/// </summary>
public sealed class ColorSwatchHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private int index;

    internal void Initialize(int index)
    {
        this.index = index;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        ColorPickerUI.SetHovered(index);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        ColorPickerUI.ClearHovered(index);
    }
}
