using TMPro;
using UnityEngine;

namespace Outliner;

/// <summary>
/// Adds the Outliner toggle key to the game's keyboard-shortcut overlay.
/// </summary>
internal static class ShortcutHintUI
{
    private static GameObject ownerOverlay;
    private static GameObject labelObject;
    private static TMP_Text labelText;

    internal static void Ensure(GameObject overlay)
    {
        if (overlay == null)
        {
            return;
        }

        if (labelObject == null || ownerOverlay != overlay)
        {
            if (labelObject != null)
            {
                UnityEngine.Object.Destroy(labelObject);
            }

            Create(overlay);
        }

        if (labelText != null)
        {
            labelText.text = "Search items / tags: " + ModSettings.HotkeyName;
        }
    }

    private static void Create(GameObject overlay)
    {
        TMP_Text sample = null;
        float lowest = float.MaxValue;
        TMP_Text[] texts = overlay.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            TMP_Text text = texts[i];
            if (text == null || text.rectTransform == null)
            {
                continue;
            }

            if (text.rectTransform.position.y < lowest)
            {
                lowest = text.rectTransform.position.y;
                sample = text;
            }
        }

        if (sample == null)
        {
            return;
        }

        ownerOverlay = overlay;
        labelObject = UnityEngine.Object.Instantiate(sample.gameObject, sample.transform.parent);
        labelObject.name = "OutlinerSearchShortcut";
        labelText = labelObject.GetComponent<TMP_Text>();
        if (labelText == null)
        {
            return;
        }

        RectTransform rect = labelObject.GetComponent<RectTransform>();
        rect.anchoredPosition = sample.rectTransform.anchoredPosition + new Vector2(0f, -28f);
        labelText.text = "Search items / tags: " + ModSettings.HotkeyName;
    }
}
