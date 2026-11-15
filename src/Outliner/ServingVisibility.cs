namespace Outliner;

/// <summary>
/// Keeps the non-customer overlay layers hidden while a customer is being
/// served. The store being open and a current client being present are both
/// required, so outlines return before opening, after closing, and in the gap
/// after one customer leaves but before the next one is called.
/// </summary>
internal static class ServingVisibility
{
    internal static bool HideOtherOutlines { get; private set; }

    internal static void Update()
    {
        bool hidden = ShouldHide();
        if (hidden == HideOtherOutlines)
        {
            return;
        }

        HideOtherOutlines = hidden;
        WarningController.SetOtherOutlinesHidden(hidden);
        HighlightController.SetOutlinesHidden(hidden);
        TabHighlighter.SetHidden(hidden);
        if (!hidden)
        {
            CustomerOutlineController.BringToFront();
            HighlightController.BringAllMatchedFramesToFront();
            WarningController.BringBadgesToFront();
        }
    }

    internal static void Reset()
    {
        HideOtherOutlines = false;
        WarningController.SetOtherOutlinesHidden(false);
        HighlightController.SetOutlinesHidden(false);
        TabHighlighter.SetHidden(false);
    }

    private static bool ShouldHide()
    {
        if (!ModEntry.Enabled || !ModSettings.HideOtherOutlinesWhileServing ||
            !PlayerStore.HasInstance)
        {
            return false;
        }

        try
        {
            PlayerStore store = PlayerStore.Instance;
            return store.storeState == PlayerStore.StoreState.OPEN &&
                   store.currentClientInstance != null;
        }
        catch
        {
            return false;
        }
    }
}
