using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ItemSearch;

/// <summary>
/// Small native-UI search field anchored to the main inventory window.
/// The input prefab comes from the game's CustomUIManager so it matches the
/// rest of the interface and respects the game's font/localization setup.
/// </summary>
internal static class SearchPanel
{
    private const float PanelHeight = 42f;
    private const float InputPaddingX = 8f;
    private const float InputPaddingY = 7f;
    private const float IconSize = 16f;

    private static GameObject root;
    private static RectTransform rootRect;
    private static TMP_InputField input;
    private static RectTransform inputRect;
    private static Image iconImage;
    private static Outline panelOutline;
    private static RectTransform gridRect;
    private static int focusTries;

    internal static bool IsAlive
    {
        get { return root != null && input != null; }
    }

    internal static bool IsInputFocused
    {
        get { return input != null && input.isFocused; }
    }

    internal static bool ContainsPointer()
    {
        if (root == null || rootRect == null || !root.activeInHierarchy)
        {
            return false;
        }

        Canvas canvas = root.GetComponentInParent<Canvas>();
        Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;
        return RectTransformUtility.RectangleContainsScreenPoint(rootRect, Input.mousePosition, camera);
    }

    internal static bool Open(EmporiumEntry entry)
    {
        if (!Ensure(entry))
        {
            return false;
        }

        root.SetActive(true);
        root.transform.SetAsLastSibling();
        input.SetTextWithoutNotify("");
        focusTries = 4;
        UpdateLayout(entry);
        return true;
    }

    internal static void Update(EmporiumEntry entry)
    {
        if (root == null || input == null || entry == null || entry.invWindow == null)
        {
            return;
        }

        RectTransform parent = PanelParent(entry);
        if (parent == null)
        {
            return;
        }

        if (root.transform.parent != parent)
        {
            root.transform.SetParent(parent, false);
            root.transform.SetAsLastSibling();
        }

        if (!root.activeSelf)
        {
            root.SetActive(true);
            focusTries = 3;
        }

        root.transform.SetAsLastSibling();
        UpdateLayout(entry);
        TryFocus();
    }

    internal static void Hide()
    {
        if (root != null)
        {
            root.SetActive(false);
        }

        Blur();
        focusTries = 0;
    }

    internal static void Close()
    {
        if (input != null)
        {
            input.SetTextWithoutNotify("");
            input.DeactivateInputField();
        }

        Blur();
        focusTries = 0;

        if (root != null)
        {
            root.SetActive(false);
        }
    }

    internal static void Destroy()
    {
        Blur();

        if (root != null)
        {
            UnityEngine.Object.Destroy(root);
        }

        root = null;
        rootRect = null;
        input = null;
        inputRect = null;
        iconImage = null;
        panelOutline = null;
        gridRect = null;
        focusTries = 0;
    }

    private static bool Ensure(EmporiumEntry entry)
    {
        if (entry == null || entry.invWindow == null)
        {
            return false;
        }

        RectTransform parent = PanelParent(entry);
        if (parent == null)
        {
            return false;
        }

        if (root != null && input != null)
        {
            if (root.transform.parent != parent)
            {
                root.transform.SetParent(parent, false);
            }

            return true;
        }

        Destroy();

        CustomUIManager manager = CustomUIManager.Instance;
        if (manager == null)
        {
            ModEntry.WarnOnce("The game's CustomUIManager is not available, so the search box cannot be created.");
            return false;
        }

        root = new GameObject("ItemSearchPanel", typeof(RectTransform), typeof(Image));
        rootRect = root.GetComponent<RectTransform>();
        rootRect.SetParent(parent, false);
        rootRect.localScale = Vector3.one;
        rootRect.localRotation = Quaternion.identity;

        SearchDragHandle drag = root.AddComponent<SearchDragHandle>();
        drag.Initialize(rootRect, SavePosition);

        LayoutElement layout = root.AddComponent<LayoutElement>();
        layout.ignoreLayout = true;

        // The CustomUI input prefab is wider than this compact panel. Clip it
        // to the panel instead of letting it draw over half the inventory.
        root.AddComponent<RectMask2D>();

        Image background = root.GetComponent<Image>();
        background.color = new Color(0.065f, 0.07f, 0.08f, 0.95f);
        background.raycastTarget = true;

        panelOutline = root.AddComponent<Outline>();
        panelOutline.effectColor = new Color(0.78f, 0.72f, 0.55f, 0.9f);
        panelOutline.effectDistance = new Vector2(1f, -1f);
        panelOutline.useGraphicAlpha = true;

        GameObject iconObject = new GameObject("SearchIcon", typeof(RectTransform), typeof(Image));
        RectTransform iconRect = iconObject.GetComponent<RectTransform>();
        iconRect.SetParent(root.transform, false);
        iconRect.anchorMin = new Vector2(0f, 0.5f);
        iconRect.anchorMax = new Vector2(0f, 0.5f);
        iconRect.pivot = new Vector2(0f, 0.5f);
        iconRect.sizeDelta = new Vector2(IconSize, IconSize);
        iconRect.anchoredPosition = new Vector2(10f, 0f);

        iconImage = iconObject.GetComponent<Image>();
        iconImage.sprite = manager.spriteMagnifier;
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = true;
        iconImage.color = new Color(1f, 1f, 1f, 0.85f);
        iconObject.AddComponent<SearchDragHandle>().Initialize(rootRect, SavePosition);
        iconObject.SetActive(iconImage.sprite != null);

        GameObject inputObject = manager.SpawnElement(
            CustomUIManager.ElementKind.Input,
            root.transform,
            null,
            "ItemSearchInput");

        if (inputObject == null)
        {
            Destroy();
            ModEntry.WarnOnce("The game's CustomUI input prefab is not assigned; the search box cannot be created.");
            return false;
        }

        input = inputObject.GetComponentInChildren<TMP_InputField>(includeInactive: true);
        if (input == null)
        {
            Destroy();
            ModEntry.WarnOnce("The CustomUI input prefab does not contain a TMP_InputField.");
            return false;
        }

        inputRect = inputObject.GetComponent<RectTransform>();
        if (inputRect == null)
        {
            inputRect = input.transform as RectTransform;
        }

        RectTransform fieldRect = input.transform as RectTransform;
        if (fieldRect != null && fieldRect != inputRect)
        {
            fieldRect.anchorMin = Vector2.zero;
            fieldRect.anchorMax = Vector2.one;
            fieldRect.pivot = new Vector2(0.5f, 0.5f);
            fieldRect.offsetMin = Vector2.zero;
            fieldRect.offsetMax = Vector2.zero;
        }

        input.lineType = TMP_InputField.LineType.SingleLine;
        input.characterLimit = 64;
        input.restoreOriginalTextOnEscape = false;
        input.onFocusSelectAll = true;

        if (input.placeholder is TMP_Text placeholder)
        {
            placeholder.text = "Search items or tags...";
        }

        input.onValueChanged.AddListener(SearchController.OnQueryChanged);
        input.onSubmit.AddListener(SearchController.OnSubmit);

        root.SetActive(false);
        return true;
    }

    private static void UpdateLayout(EmporiumEntry entry)
    {
        if (rootRect == null || entry == null || entry.invWindow == null)
        {
            return;
        }

        gridRect = ParentFor(entry);

        float width = Mathf.Clamp(ModSettings.PanelWidth, 200, 700);
        rootRect.sizeDelta = new Vector2(width, PanelHeight);
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.zero;
        rootRect.pivot = Vector2.zero;

        if (!SearchDragHandle.IsDragging)
        {
            if (gridRect != null && rootRect.parent != gridRect)
            {
                // The panel lives on the top overlay, but its saved position
                // is relative to the inventory grid so it stays useful when
                // the inventory moves or resizes.
                Vector3 world = gridRect.TransformPoint(new Vector3(
                    gridRect.rect.min.x + ModSettings.PanelX,
                    gridRect.rect.min.y + ModSettings.PanelY,
                    0f));
                rootRect.position = world;
            }
            else
            {
                rootRect.anchoredPosition = new Vector2(ModSettings.PanelX, ModSettings.PanelY);
            }
        }

        if (panelOutline != null)
        {
            Color preview = ModSettings.BorderColor;
            preview.a = 0.9f;
            panelOutline.effectColor = preview;
        }

        if (inputRect != null)
        {
            bool hasIcon = iconImage != null && iconImage.sprite != null;
            float left = InputPaddingX + (hasIcon ? IconSize + 6f : 0f);
            inputRect.anchorMin = Vector2.zero;
            inputRect.anchorMax = Vector2.one;
            inputRect.pivot = new Vector2(0.5f, 0.5f);
            inputRect.offsetMin = new Vector2(left, InputPaddingY);
            inputRect.offsetMax = new Vector2(-InputPaddingX, -InputPaddingY);
        }
    }

    private static RectTransform PanelParent(EmporiumEntry entry)
    {
        RenderHandler renderHandler = RenderHandler.current;
        if (renderHandler != null && renderHandler.overlayRoot != null)
        {
            return renderHandler.overlayRoot.rectTransform;
        }

        return ParentFor(entry);
    }

    private static RectTransform ParentFor(EmporiumEntry entry)
    {
        if (entry != null && entry.invElement != null && entry.invElement.inner != null)
        {
            return entry.invElement.inner.rectTransform;
        }

        if (entry != null && entry.invElement != null && entry.invElement.handler != null)
        {
            return entry.invElement.handler.rectTransform;
        }

        return entry != null && entry.invWindow != null ? entry.invWindow.rectTransform : null;
    }

    private static void SavePosition(Vector2 position)
    {
        if (rootRect != null && gridRect != null)
        {
            Vector3 world = rootRect.TransformPoint(rootRect.rect.min);
            Vector3 local = gridRect.InverseTransformPoint(world);
            ModSettings.SetPanelPosition(new Vector2(
                local.x - gridRect.rect.min.x,
                local.y - gridRect.rect.min.y));
        }
        else
        {
            ModSettings.SetPanelPosition(position);
        }

        focusTries = 3;
    }

    private static void TryFocus()
    {
        if (input == null || root == null || !root.activeInHierarchy || focusTries <= 0)
        {
            return;
        }

        if (input.isFocused)
        {
            focusTries = 0;
            return;
        }

        focusTries--;
        input.Select();
        input.ActivateInputField();
    }

    private static void Blur()
    {
        if (input == null)
        {
            return;
        }

        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == input.gameObject)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

}
