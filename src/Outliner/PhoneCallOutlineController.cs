using System;
using System.Collections.Generic;
using UnityEngine;

namespace Outliner;

/// <summary>
/// Keeps the wall phone outlined while at least one enabled caller can be
/// reached. The outline is a world-space silhouette generated from the phone
/// sprite, with an extra one-pixel gap so the game's own hover outline stays
/// visible.
/// </summary>
internal static class PhoneCallOutlineController
{
    private const int ExtraGapPixels = 1;

    private static StorePhoneObject phone;
    private static SpriteRenderer phoneRenderer;
    private static GameObject outlineObject;
    private static SpriteRenderer outlineRenderer;
    private static Sprite sourceSprite;
    private static Sprite outlineSprite;
    private static int outlineThickness = -1;
    private static int outlineGap = -1;
    private static float nextRefresh;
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
        DestroyOutline();
        phone = null;
        phoneRenderer = null;
        sourceSprite = null;
        outlineSprite = null;
        outlineThickness = -1;
        outlineGap = -1;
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
            if (client == null || !ModSettings.PhoneCallerEnabled(pair.Key))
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
        if (phoneRenderer == null || phoneRenderer.sprite == null)
        {
            return;
        }

        EnsureOutlineObject();
        if (outlineRenderer == null ||
            outlineObject == null ||
            !EnsureOutlineSprite(
                ModSettings.WarningWidth(WarningKind.OutputReady),
                ExtraGapPixels))
        {
            return;
        }

        ApplySorting();
        outlineRenderer.color = ModSettings.WarningColor(WarningKind.OutputReady);
        outlineRenderer.enabled = true;
        outlineObject.SetActive(true);
    }

    private static void Hide()
    {
        if (outlineRenderer != null)
        {
            outlineRenderer.enabled = false;
        }

        if (outlineObject != null)
        {
            outlineObject.SetActive(false);
        }
    }

    private static void EnsurePhone()
    {
        if (phone != null && phoneRenderer != null)
        {
            return;
        }

        StorePhoneObject found = UnityEngine.Object.FindObjectOfType<StorePhoneObject>();
        if (found != phone)
        {
            DestroyOutline();
            phone = found;
        }

        if (phone == null)
        {
            phoneRenderer = null;
            return;
        }

        SpriteRenderer renderer = phone.GetComponent<SpriteRenderer>();
        if (renderer == null)
        {
            renderer = phone.GetComponentInChildren<SpriteRenderer>(true);
        }

        if (renderer != phoneRenderer)
        {
            DestroyOutline();
            phoneRenderer = renderer;
        }

        if (phoneRenderer != null)
        {
            EnsureOutlineObject();
        }
    }

    private static void EnsureOutlineObject()
    {
        if (outlineObject != null && outlineRenderer != null)
        {
            return;
        }

        outlineObject = new GameObject("OutlinerPhoneOutline");
        outlineObject.layer = phoneRenderer.gameObject.layer;
        outlineObject.transform.SetParent(phoneRenderer.transform, false);
        outlineObject.transform.localPosition = Vector3.zero;
        outlineObject.transform.localRotation = Quaternion.identity;
        outlineObject.transform.localScale = Vector3.one;

        outlineRenderer = outlineObject.AddComponent<SpriteRenderer>();
        outlineRenderer.sharedMaterial = phoneRenderer.sharedMaterial;
        outlineRenderer.flipX = phoneRenderer.flipX;
        outlineRenderer.flipY = phoneRenderer.flipY;
        outlineRenderer.enabled = false;
        outlineObject.SetActive(false);
    }

    private static bool EnsureOutlineSprite(int thickness, int extraGap)
    {
        Sprite source = phoneRenderer != null ? phoneRenderer.sprite : null;
        if (source == null)
        {
            return false;
        }

        if (outlineSprite != null &&
            sourceSprite == source &&
            outlineThickness == thickness &&
            outlineGap == extraGap)
        {
            return true;
        }

        Sprite generated = SpriteOutline.GetGeneratedPreview(
            source,
            thickness,
            extraGap,
            out int margin);
        if (generated == null)
        {
            return false;
        }

        sourceSprite = source;
        outlineSprite = generated;
        outlineThickness = thickness;
        outlineGap = extraGap;
        outlineRenderer.sprite = generated;

        // The generated texture is centered on the source rect. Phone sprites
        // normally use a centered pivot; this keeps custom pivots aligned too.
        Rect rect = source.rect;
        Vector2 pivot = source.pivot;
        float pixelsPerUnit = source.pixelsPerUnit > 0f
            ? source.pixelsPerUnit
            : 100f;
        outlineObject.transform.localPosition = new Vector3(
            (rect.width * 0.5f - pivot.x) / pixelsPerUnit,
            (rect.height * 0.5f - pivot.y) / pixelsPerUnit,
            0f);
        return true;
    }

    private static void ApplySorting()
    {
        if (outlineRenderer == null || phoneRenderer == null)
        {
            return;
        }

        outlineRenderer.sortingLayerID = phoneRenderer.sortingLayerID;
        outlineRenderer.sortingOrder = phoneRenderer.sortingOrder + 1;
        outlineRenderer.flipX = phoneRenderer.flipX;
        outlineRenderer.flipY = phoneRenderer.flipY;
    }

    private static void DestroyOutline()
    {
        if (outlineObject != null)
        {
            UnityEngine.Object.Destroy(outlineObject);
        }

        outlineObject = null;
        outlineRenderer = null;
        outlineSprite = null;
        sourceSprite = null;
        outlineThickness = -1;
        outlineGap = -1;
    }
}
