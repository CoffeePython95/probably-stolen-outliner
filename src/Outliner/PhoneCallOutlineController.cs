using System;
using System.Collections.Generic;
using EPOOutline;
using UnityEngine;

namespace Outliner;

/// <summary>
/// Keeps the wall phone outlined while at least one supplier can be called.
/// The phone uses the game's sprite-alpha outline, so the outline follows the
/// handset shape instead of drawing the inventory grid silhouette.
/// </summary>
internal static class PhoneCallOutlineController
{
    private static StorePhoneObject phone;
    private static Outlinable outlinable;
    private static float nextRefresh;
    private static bool visible;
    private static bool failureLogged;

    internal static void Tick()
    {
        if (!ModEntry.Enabled || !PlayerStore.HasInstance)
        {
            Hide();
            return;
        }

        if (Time.unscaledTime < nextRefresh)
        {
            return;
        }

        nextRefresh = Time.unscaledTime + 0.25f;

        try
        {
            if (ShouldShow())
            {
                Show();
            }
            else
            {
                Hide();
            }
        }
        catch (Exception ex)
        {
            if (!failureLogged)
            {
                failureLogged = true;
                ModEntry.WarnOnce("Could not update the phone outline: " + ex.Message);
            }

            Hide();
        }
    }

    internal static void Clear()
    {
        if (outlinable != null && visible)
        {
            outlinable.enabled = false;
        }

        phone = null;
        outlinable = null;
        visible = false;
        nextRefresh = 0f;
        failureLogged = false;
    }

    internal static void SettingsChanged()
    {
        nextRefresh = 0f;
        Tick();
    }

    private static bool ShouldShow()
    {
        if (ServingVisibility.HideOtherOutlines ||
            !ModSettings.PhoneCallsOutlineEnabled ||
            !PlayerStore.HasInstance ||
            PlayerStore.Instance.PhoneClientDict == null)
        {
            return false;
        }

        foreach (KeyValuePair<long, StorePhoneClient> pair in
                 PlayerStore.Instance.PhoneClientDict)
        {
            StorePhoneClient client = pair.Value;
            if (pair.Key == StorePhoneClient.WILD_CLIENT_NUMBER || client == null)
            {
                continue;
            }

            // Only Introduction and Regular are actionable calls. Cooldown
            // contacts only repeat their cooldown message, and NotResponding
            // contacts cannot be reached.
            if (client.phoneState != StorePhoneClient.PhoneState.Introduction &&
                client.phoneState != StorePhoneClient.PhoneState.Regular)
            {
                continue;
            }

            if (!PhoneUIManager.WillAnswerCall(pair.Key))
            {
                continue;
            }

            return true;
        }

        return false;
    }

    private static void Show()
    {
        EnsurePhone();
        if (outlinable == null)
        {
            return;
        }

        Color color = ModSettings.WarningColor(WarningKind.OutputReady);
        int width = ModSettings.WarningWidth(WarningKind.OutputReady);
        float thickness = Mathf.Clamp(width * 2f, 2f, 6f);

        outlinable.OutlineParameters.Color = color;
        outlinable.OutlineParameters.Enabled = true;
        outlinable.OutlineParameters.DilateShift = 1f;
        outlinable.OutlineParameters.BlurShift = 0f;
        ApplyThickness(thickness);

        if (!outlinable.enabled)
        {
            outlinable.enabled = true;
        }

        visible = true;
    }

    private static void Hide()
    {
        visible = false;
        if (outlinable == null)
        {
            return;
        }

        // Leave the game's normal hover/selection outline alone. Otherwise
        // moving the pointer off the phone would make the ring flicker while
        // the controller tries to keep it hidden.
        if (IsHoveredOrSelected())
        {
            return;
        }

        outlinable.enabled = false;
    }

    private static void EnsurePhone()
    {
        if (phone != null && outlinable != null)
        {
            return;
        }

        phone = UnityEngine.Object.FindObjectOfType<StorePhoneObject>();
        if (phone == null)
        {
            outlinable = null;
            return;
        }

        outlinable = phone.GetComponent<Outlinable>();
        if (outlinable == null)
        {
            outlinable = phone.gameObject.AddComponent<Outlinable>();
        }

        EnsureTarget();
    }

    private static void EnsureTarget()
    {
        if (outlinable == null)
        {
            return;
        }

        IReadOnlyList<OutlineTarget> targets = outlinable.OutlineTargets;
        for (int i = 0; i < targets.Count; i++)
        {
            OutlineTarget target = targets[i];
            if (target != null && target.Renderer != null)
            {
                return;
            }
        }

        SpriteRenderer renderer = phone != null
            ? phone.GetComponentInChildren<SpriteRenderer>(true)
            : null;
        if (renderer == null)
        {
            return;
        }

        outlinable.TryAddTarget(new OutlineTarget(renderer));
    }

    private static void ApplyThickness(float value)
    {
        IReadOnlyList<OutlineTarget> targets = outlinable != null
            ? outlinable.OutlineTargets
            : null;
        if (targets == null)
        {
            return;
        }

        for (int i = 0; i < targets.Count; i++)
        {
            OutlineTarget target = targets[i];
            if (target == null)
            {
                continue;
            }

            target.EdgeDilateAmount = value;
            target.FrontEdgeDilateAmount = value;
            target.BackEdgeDilateAmount = value;
        }
    }

    private static bool IsHoveredOrSelected()
    {
        if (phone == null)
        {
            return false;
        }

        Interactable interactable = phone.GetComponent<Interactable>();
        if (interactable != null &&
            ReferenceEquals(
                Interactable.currentHoveringInteractable,
                interactable))
        {
            return true;
        }

        List<GameObject> selected = RTSController.selectedObjects;
        return selected != null && selected.Contains(phone.gameObject);
    }
}
