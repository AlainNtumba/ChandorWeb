using System.Globalization;

namespace ChandorAdmin.Helpers;

/// <summary>
/// French display formatting for numbers shown in the UI.
/// The app culture is fr-FR, and every visible count uses that same culture.
/// </summary>
public static class FrenchDisplayFormat
{
    public static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("fr-FR");

    public static string Integer(int value) => value.ToString("N0", Culture);

    public static string Integer(decimal value) => value.ToString("N0", Culture);
}
