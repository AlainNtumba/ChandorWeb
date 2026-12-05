using System.Resources;
using Syncfusion.Blazor;

namespace ChandorAdmin.Services;

/// <summary>
/// Supplies French text for Syncfusion built-in UI (grid toolbar, pager, scheduler, dialogs…).
/// <c>Resources/SfResources.resx</c> holds the French strings as the neutral resource, so the
/// interface stays in French whatever the browser language is.
/// </summary>
public sealed class SyncfusionLocalizer : ISyncfusionStringLocalizer
{
    private static readonly ResourceManager Resources =
        new("ChandorAdmin.Resources.SfResources", typeof(SyncfusionLocalizer).Assembly);

    public ResourceManager ResourceManager => Resources;

    // Returning null for an unknown key lets Syncfusion fall back to its built-in text instead of a blank label.
    public string GetText(string key) => Resources.GetString(key)!;
}
