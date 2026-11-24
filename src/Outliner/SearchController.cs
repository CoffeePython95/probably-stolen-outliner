using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Outliner;

internal static class SearchController
{
    private static bool enabled;
    private static bool open;
    private static string query = "";
    private static bool dirty = true;
    private static float nextRefresh;
    private static bool tickFailureLogged;

    internal static void Enable()
    {
        enabled = true;
        open = false;
        query = "";
        dirty = true;
        nextRefresh = 0f;
        tickFailureLogged = false;
        WarningController.Enable();
    }

    internal static void Disable()
    {
        enabled = false;
        open = false;
        query = "";
        SearchPanel.Close();
        SearchPanel.Destroy();
        HighlightController.Clear();
        WarningController.Clear();
        PhoneCallOutlineController.Clear();
    }

    internal static void Tick(EmporiumEntry entry)
    {
        if (!enabled || entry == null)
        {
            return;
        }

        try
        {
            HandleHotkey(entry);
            ServingVisibility.Update();
            PhoneCallOutlineController.Tick();
            WarningController.Tick(entry);

            if (!open)
            {
                SearchPanel.Hide();
                return;
            }

            if (entry.invWindow == null || entry.invWindow.rectTransform == null)
            {
                Close();
                return;
            }

            if (!entry.invWindow.IsVisible())
            {
                SearchPanel.Hide();
                return;
            }

            SearchPanel.Update(entry);
            if (!SearchPanel.IsAlive)
            {
                Close();
                return;
            }

            // An empty/whitespace query has no search outlines to refresh.
            // Keep the warning/customer refresh running, but do not rescan
            // the whole store every 0.2 seconds while the box is open.
            bool periodicSearch = !string.IsNullOrWhiteSpace(query) &&
                                  Time.unscaledTime >= nextRefresh;
            if (dirty || periodicSearch)
            {
                dirty = false;
                nextRefresh = Time.unscaledTime + 0.2f;
                HighlightController.Refresh(query);
            }
        }
        catch (Exception ex)
        {
            if (!tickFailureLogged)
            {
                tickFailureLogged = true;
                ModEntry.Error(ex, "Search update failed");
            }

            Close();
        }
    }

    internal static void OnQueryChanged(string value)
    {
        query = value ?? "";
        dirty = true;
        nextRefresh = 0f;
    }

    internal static void OnSubmit(string value)
    {
        if (!string.Equals(query, value ?? "", StringComparison.Ordinal))
        {
            OnQueryChanged(value);
        }
    }

    internal static void OnEmporiumDestroyed()
    {
        open = false;
        query = "";
        SearchPanel.Destroy();
        HighlightController.Clear();
        WarningController.Clear();
        PhoneCallOutlineController.Clear();
    }

    internal static void OnStorageTabChanged()
    {
        if (!enabled)
        {
            return;
        }

        // Tab pages are toggled active/inactive without moving every item.
        // Refresh immediately so old-tab rings disappear and new-tab rings
        // appear in the same frame as the tab click.
        ServingVisibility.Update();
        WarningController.ForceRefresh();
        if (!open)
        {
            return;
        }

        try
        {
            dirty = false;
            nextRefresh = Time.unscaledTime + 0.2f;
            HighlightController.Refresh(query);
        }
        catch (Exception ex)
        {
            ModEntry.Error(ex, "Could not refresh outlines after a tab change");
        }
    }

    private static void HandleHotkey(EmporiumEntry entry)
    {
        if (open && Input.GetKeyDown(KeyCode.Escape))
        {
            Close();
            return;
        }

        if (KeyBindHelper.IsCapturing)
        {
            return;
        }

        KeyCode key = ModSettings.ToggleKey;
        if (key == KeyCode.None || !Input.GetKeyDown(key))
        {
            return;
        }

        if (open)
        {
            if (SearchPanel.IsInputFocused && IsTypingKey(key))
            {
                return;
            }

            Close();
            return;
        }

        if (StoreUIManager.IsTextFieldFocused() || HasSelectedSelectable())
        {
            return;
        }

        if (CustomUIManager.Instance != null && CustomUIManager.Instance.HasEscapeTarget())
        {
            return;
        }

        if (entry.invWindow == null || !entry.invWindow.IsVisible())
        {
            return;
        }

        Open(entry);
    }

    private static void Open(EmporiumEntry entry)
    {
        if (!SearchPanel.Open(entry))
        {
            return;
        }

        open = true;
        query = "";
        dirty = true;
        nextRefresh = 0f;
    }

    private static void Close()
    {
        open = false;
        query = "";
        SearchPanel.Close();
        HighlightController.Clear();
    }

    private static bool HasSelectedSelectable()
    {
        if (EventSystem.current == null)
        {
            return false;
        }

        GameObject selected = EventSystem.current.currentSelectedGameObject;
        if (selected == null || !selected.activeInHierarchy)
        {
            return false;
        }

        Transform current = selected.transform;
        while (current != null)
        {
            Selectable selectable = current.GetComponent<Selectable>();
            if (selectable != null)
            {
                return selectable.IsActive() && selectable.IsInteractable();
            }

            current = current.parent;
        }

        return false;
    }

    private static bool IsTypingKey(KeyCode key)
    {
        if (key == KeyCode.BackQuote || key == KeyCode.Space)
        {
            return true;
        }

        if (key >= KeyCode.Alpha0 && key <= KeyCode.Alpha9)
        {
            return true;
        }

        if (key >= KeyCode.Keypad0 && key <= KeyCode.KeypadDivide)
        {
            return true;
        }

        return false;
    }
}
