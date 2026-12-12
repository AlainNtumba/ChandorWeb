using System.Security.Claims;

namespace ChandorAdmin.Services.Auth;

public static class PermissionClaimMatcher
{
    public static bool IsPermissionClaim(string claimType) =>
        string.Equals(claimType, "role", StringComparison.OrdinalIgnoreCase)
        || string.Equals(claimType, ClaimTypes.Role, StringComparison.Ordinal);

    public static bool Matches(string? claimValue, string code)
    {
        if (string.IsNullOrWhiteSpace(claimValue) || string.IsNullOrWhiteSpace(code))
            return false;

        if (string.Equals(claimValue, code, StringComparison.OrdinalIgnoreCase))
            return true;

        var separator = claimValue.LastIndexOf('.');
        return separator >= 0
            && separator < claimValue.Length - 1
            && string.Equals(claimValue[(separator + 1)..], code, StringComparison.OrdinalIgnoreCase);
    }

    public static bool UserHasPermission(ClaimsPrincipal? user, string permission)
    {
        if (user is null || string.IsNullOrWhiteSpace(permission))
            return false;

        return user.Claims.Any(claim =>
            IsPermissionClaim(claim.Type) && Matches(claim.Value, permission));
    }
}
