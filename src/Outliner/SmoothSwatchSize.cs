using UnityEngine;
using UnityEngine.UI;

namespace Outliner;

/// <summary>
/// Smoothly interpolates a swatch's layout size so hover expansion does not
/// snap the settings menu around.
/// </summary>
public sealed class SmoothSwatchSize : MonoBehaviour
{
    private LayoutElement layout;
    private float currentWidth = 26f;
    private float currentHeight = 24f;
    private float targetWidth = 26f;
    private float targetHeight = 24f;

    internal void Initialize(float width, float height)
    {
        layout = GetComponent<LayoutElement>();
        currentWidth = targetWidth = width;
        currentHeight = targetHeight = height;
        Apply();
    }

    internal void SetTarget(float width, float height)
    {
        targetWidth = width;
        targetHeight = height;
    }

    private void Update()
    {
        float speed = 14f * Time.unscaledDeltaTime;
        currentWidth = Mathf.Lerp(currentWidth, targetWidth, speed);
        currentHeight = Mathf.Lerp(currentHeight, targetHeight, speed);
        if (Mathf.Abs(currentWidth - targetWidth) < 0.05f)
        {
            currentWidth = targetWidth;
        }

        if (Mathf.Abs(currentHeight - targetHeight) < 0.05f)
        {
            currentHeight = targetHeight;
        }

        Apply();
    }

    private void Apply()
    {
        if (layout == null)
        {
            return;
        }

        layout.minWidth = currentWidth;
        layout.preferredWidth = currentWidth;
        layout.minHeight = currentHeight;
        layout.preferredHeight = currentHeight;
    }
}
