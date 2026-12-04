namespace ChandorAdmin.Helpers;

/// <summary>French display labels for church-directory API codes. The codes are never changed.</summary>
public static class DirectoryLabels
{
    public static string DisplayKind(string? code) => code?.Trim().ToUpperInvariant() switch
    {
        "LOCATION" => "Lieu",
        "ORGANIZATION" => "Organisation",
        null or "" => string.Empty,
        _ => code
    };
}
