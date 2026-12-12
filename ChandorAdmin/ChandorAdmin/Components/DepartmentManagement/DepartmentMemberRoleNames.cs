using System.Globalization;
using System.Text;

namespace ChandorAdmin.Components.DepartmentManagement;

/// <summary>
/// Display names used to resolve API role records. Identifiers always come from <c>MemberRoleDto.Id</c>.
/// </summary>
public static class DepartmentMemberRoleNames
{
    public const string Member = "Membre";

    public static IReadOnlyList<string> MemberOnly { get; } = [Member];

    public static IReadOnlyList<string> Leadership { get; } =
    [
        "Président",
        "Responsable",
        "Vice-président",
        "Secrétaire"
    ];

    public static bool Matches(string? actual, string expected) =>
        string.Equals(Canonical(actual), Canonical(expected), StringComparison.Ordinal);

    public static string Canonical(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return string.Empty;

        var decomposed = name.Trim().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        var previousWasSpace = false;

        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
                continue;

            var current = char.ToLowerInvariant(character);
            if (current is '-' or '\'' or '’' or '_' or '/')
                current = ' ';

            if (char.IsWhiteSpace(current))
            {
                if (previousWasSpace)
                    continue;

                builder.Append(' ');
                previousWasSpace = true;
                continue;
            }

            previousWasSpace = false;
            builder.Append(current);
        }

        return builder.ToString().Trim();
    }
}
