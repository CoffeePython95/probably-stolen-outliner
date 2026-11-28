using System;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Outliner;

/// <summary>
/// Adds a small Notify toggle next to each known caller in the phone book.
/// The toggle writes through to the same ModConfig entries used by the Mods
/// screen, so the choice persists and updates the phone outline immediately.
/// </summary>
[HarmonyPatch(typeof(ContactElement), "OnInit", new Type[] { typeof(long) })]
internal static class ContactElementOnInitPatch
{
    [HarmonyPostfix]
    private static void Postfix(ContactElement __instance, long targetNumber)
    {
        PhoneCallerToggleUI.Attach(__instance, targetNumber);
    }
}

internal static class PhoneCallerToggleUI
{
    private const string ToggleObjectName = "OutlinerPhoneNotify";
    private const float ToggleWidth = 34f;
    private const float ToggleHeight = 18f;

    private static readonly Color OnColor = new Color(0.26f, 0.52f, 0.28f, 1f);
    private static readonly Color OffColor = new Color(0.32f, 0.32f, 0.32f, 1f);

    internal static void Attach(ContactElement contact, long number)
    {
        if (!ModEntry.Enabled || contact == null ||
            !ModSettings.IsKnownPhoneCaller(number))
        {
            return;
        }

        try
        {
            Transform existing = contact.transform.Find(ToggleObjectName);
            if (existing != null)
            {
                UpdateLabel(existing.gameObject, number);
                return;
            }

            CreateToggle(contact, number);
        }
        catch (Exception ex)
        {
            ModEntry.WarnOnce("Could not add a phone caller toggle: " + ex.Message);
        }
    }

    private static void CreateToggle(ContactElement contact, long number)
    {
        GameObject root = new GameObject(
            ToggleObjectName,
            typeof(RectTransform),
            typeof(Image),
            typeof(Button),
            typeof(LayoutElement));
        root.transform.SetParent(contact.transform, false);
        root.transform.SetAsLastSibling();

        RectTransform rect = root.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(4f, -3f);
        rect.sizeDelta = new Vector2(ToggleWidth, ToggleHeight);

        // The contact row may use a layout group. Keep this overlay out of it
        // so the small button stays at the left edge instead of being reflowed.
        LayoutElement layout = root.GetComponent<LayoutElement>();
        layout.ignoreLayout = true;

        Image background = root.GetComponent<Image>();
        background.raycastTarget = true;

        Outline border = root.AddComponent<Outline>();
        border.effectColor = new Color(0f, 0f, 0f, 0.9f);
        border.effectDistance = new Vector2(1f, -1f);
        border.useGraphicAlpha = false;

        PhoneNotifyVisual visual = root.AddComponent<PhoneNotifyVisual>();
        visual.Configure(background, border, OnColor, OffColor);

        Button button = root.GetComponent<Button>();
        button.targetGraphic = background;
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(delegate
        {
            bool enabled = !ModSettings.PhoneCallerEnabled(number);
            ModSettings.SetPhoneCallerEnabled(number, enabled);
            PhoneCallOutlineController.SettingsChanged();
            UpdateLabel(root, number);
        });

        GameObject textObject = new GameObject(
            "Label",
            typeof(RectTransform),
            typeof(TextMeshProUGUI));
        textObject.transform.SetParent(root.transform, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(2f, 0f);
        textRect.offsetMax = new Vector2(-2f, 0f);

        TextMeshProUGUI label = textObject.GetComponent<TextMeshProUGUI>();
        if (contact.titleTMP != null)
        {
            label.font = contact.titleTMP.font;
        }
        else
        {
            label.font = TMP_Settings.defaultFontAsset;
        }

        label.fontSize = 9f;
        label.enableAutoSizing = false;
        label.enableWordWrapping = false;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        label.raycastTarget = false;

        UpdateLabel(root, number);
    }

    private static void UpdateLabel(GameObject root, long number)
    {
        if (root == null)
        {
            return;
        }

        bool enabled = ModSettings.PhoneCallerEnabled(number);
        PhoneNotifyVisual visual = root.GetComponent<PhoneNotifyVisual>();
        if (visual != null)
        {
            visual.SetEnabled(enabled);
        }
        else
        {
            Image background = root.GetComponent<Image>();
            if (background != null)
            {
                background.color = enabled ? OnColor : OffColor;
            }
        }

        TextMeshProUGUI label = root.GetComponentInChildren<TextMeshProUGUI>();
        if (label != null)
        {
            label.text = enabled ? "ON" : "OFF";
        }
    }
}

/// <summary>
/// Lightens the small Notify button slightly on hover and keeps its border
/// visible. The button itself only changes the caller setting; this component
/// is presentation-only.
/// </summary>
public sealed class PhoneNotifyVisual : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler
{
    private Image background;
    private Outline border;
    private Color onColor;
    private Color offColor;
    private bool isEnabled;
    private bool hovered;

    internal void Configure(
        Image image,
        Outline outline,
        Color enabledColor,
        Color disabledColor)
    {
        background = image;
        border = outline;
        onColor = enabledColor;
        offColor = disabledColor;
        Apply();
    }

    internal void SetEnabled(bool value)
    {
        isEnabled = value;
        Apply();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        hovered = true;
        Apply();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovered = false;
        Apply();
    }

    private void OnDisable()
    {
        hovered = false;
    }

    private void Apply()
    {
        Color normal = isEnabled ? onColor : offColor;
        if (background != null)
        {
            background.color = hovered
                ? Color.Lerp(normal, Color.white, 0.18f)
                : normal;
        }

        if (border != null)
        {
            border.effectColor = hovered
                ? new Color(1f, 1f, 1f, 0.9f)
                : new Color(0f, 0f, 0f, 0.9f);
        }
    }
}
