namespace ChandorAdmin.Helpers;

/// <summary>A code sent to the API paired with the French label shown to the user.</summary>
public sealed record MediaChoice(string Value, string Text);

/// <summary>
/// French display labels for the media module's API codes (statuses, content types, providers…).
/// The codes themselves are never changed: they are what the API expects.
/// </summary>
public static class MediaLabels
{
    static readonly Dictionary<string, string> Labels = new(StringComparer.OrdinalIgnoreCase)
    {
        // Statuts
        ["DRAFT"] = "Brouillon",
        ["PUBLISHED"] = "Publié",
        ["ARCHIVED"] = "Archivé",
        // Types de contenu
        ["ARTICLE"] = "Article",
        ["EPISODE"] = "Épisode",
        ["EVENT"] = "Événement",
        ["QUOTE"] = "Citation",
        ["PRODUCT"] = "Produit",
        ["SERVICE_VIDEO"] = "Vidéo de culte",
        ["SHORT_VIDEO"] = "Vidéo courte",
        // Types de média
        ["IMAGE"] = "Image",
        ["VIDEO"] = "Vidéo",
        ["AUDIO"] = "Audio",
        ["DOCUMENT"] = "Document",
        // Fournisseurs
        ["LOCAL"] = "Local",
        ["YOUTUBE"] = "YouTube",
        ["VIMEO"] = "Vimeo",
        ["CDN"] = "CDN",
        ["EXTERNAL"] = "Externe",
        // Périodes du fil
        ["RECENT"] = "Récents",
        ["THIS_WEEK"] = "Cette semaine",
        ["NEXT_WEEK"] = "La semaine prochaine",
        ["UPCOMING"] = "À venir",
        ["LAST_WEEK"] = "La semaine dernière",
        // Modules de catégorie
        ["CONTENT"] = "Contenu",
        ["COMMERCE"] = "Commerce",
    };

    /// <summary>Returns the French label for a code, or the code itself when it is unknown.</summary>
    public static string Label(string? code) =>
        string.IsNullOrWhiteSpace(code) ? string.Empty
        : Labels.TryGetValue(code.Trim(), out var label) ? label
        : code;

    public static IReadOnlyList<MediaChoice> Choices(IEnumerable<string> codes) =>
        codes.Select(code => new MediaChoice(code, Label(code))).ToList();
}
