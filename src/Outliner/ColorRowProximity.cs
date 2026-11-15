using UnityEngine;
using UnityEngine.UI;

namespace Outliner;

/// <summary>
/// Samples the pointer against the swatch row every frame. Proximity is
/// continuous, so moving between two swatches cannot cause enter/exit flicker.
/// </summary>
public sealed class ColorRowProximity : MonoBehaviour
{
    private RectTransform row;
    private RectTransform[] swatches;
    private float[] centers;
    private bool cached;

    internal void Initialize(RectTransform row, RectTransform[] swatches)
    {
        this.row = row;
        this.swatches = swatches;
        centers = new float[swatches.Length];
    }

    private void Update()
    {
        if (row == null || swatches == null || swatches.Length == 0)
        {
            return;
        }

        Canvas canvas = row.GetComponentInParent<Canvas>();
        Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;

        if (!cached)
        {
            CacheCenters(camera);
        }

        if (!RectTransformUtility.RectangleContainsScreenPoint(row, Input.mousePosition, camera))
        {
            ColorPickerUI.SetProximity(null);
            return;
        }

        Vector2 pointer = Input.mousePosition;
        float first = centers[0] - 30f;
        float last = centers[centers.Length - 1] + 30f;
        if (pointer.x < first || pointer.x > last)
        {
            ColorPickerUI.SetProximity(null);
            return;
        }

        float[] values = new float[centers.Length];
        for (int i = 0; i < centers.Length; i++)
        {
            float distance = Mathf.Abs(pointer.x - centers[i]);
            values[i] = Mathf.Clamp01(1f - (distance / 50f));
        }

        ColorPickerUI.SetProximity(values);
    }

    private void CacheCenters(Camera camera)
    {
        for (int i = 0; i < swatches.Length; i++)
        {
            if (swatches[i] == null)
            {
                continue;
            }

            centers[i] = RectTransformUtility.WorldToScreenPoint(camera, swatches[i].position).x;
        }

        cached = true;
    }
}
