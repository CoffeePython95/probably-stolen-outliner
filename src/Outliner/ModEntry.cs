using System;
using UnityEngine;

namespace Outliner;

/// <summary>
/// Built-in Probably Stolen mod entry point.
/// </summary>
public sealed class ModEntry : IMod
{
    internal const string ModId = "outliner";

    internal static bool Enabled { get; private set; }

    internal static ModLog Log { get; private set; }

    private static string lastWarning;

    public void Init(ModManifest manifest)
    {
        Log = new ModLog(manifest);
        try
        {
            ModSettings.Initialize();
        }
        catch (Exception ex)
        {
            Log.Error("Could not initialize settings: " + ex);
        }
    }

    public void OnEnable()
    {
        Enabled = true;
        SearchController.Enable();
        Log.Log("Outliner enabled. Default toggle key: " + ModSettings.HotkeyName + ".");
    }

    public void OnDisable()
    {
        Enabled = false;
        SearchController.Disable();
        ServingVisibility.Reset();
        CustomerOutlineController.Clear();
        OutlineController.Clear();
        WarningStyle.ClearCache();
        OutlineIcons.ClearCache();
        OutlineIconBounds.ClearCache();
        SpriteOutline.ClearCache();
        GridOutline.ClearCache();
        Log.Log("Outliner disabled.");
    }

    internal static void WarnOnce(string message)
    {
        if (lastWarning == message)
        {
            return;
        }

        lastWarning = message;
        if (Log != null)
        {
            Log.Warning(message);
        }
    }

    internal static void Error(Exception ex, string context)
    {
        if (Log != null)
        {
            Log.Error(context + ": " + ex);
        }
        else
        {
            Debug.LogError("[Outliner] " + context + ": " + ex);
        }
    }
}
