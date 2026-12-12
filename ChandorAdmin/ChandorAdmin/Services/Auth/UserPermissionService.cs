using ChandorAdmin.Interfaces.Auth;
using Microsoft.AspNetCore.Components.Authorization;
using System.Security.Claims;

namespace ChandorAdmin.Services.Auth;

public sealed class UserPermissionService : IUserPermissionService
{
    private readonly AuthenticationStateProvider _authenticationStateProvider;

    public UserPermissionService(AuthenticationStateProvider authenticationStateProvider)
    {
        _authenticationStateProvider = authenticationStateProvider;
    }

    public Task<bool> HasPermissionAsync(string permission) =>
        EvaluateAsync(user => PermissionClaimMatcher.UserHasPermission(user, permission));

    public Task<bool> HasAnyPermissionAsync(params string[] permissions) =>
        EvaluateAsync(user =>
            permissions is { Length: > 0 }
            && permissions.Any(code => PermissionClaimMatcher.UserHasPermission(user, code)));

    public Task<bool> HasAllPermissionsAsync(params string[] permissions) =>
        EvaluateAsync(user =>
            permissions is { Length: > 0 }
            && permissions.All(code => PermissionClaimMatcher.UserHasPermission(user, code)));

    async Task<bool> EvaluateAsync(Func<ClaimsPrincipal, bool> predicate)
    {
        try
        {
            var authState = await _authenticationStateProvider.GetAuthenticationStateAsync();
            return predicate(authState.User);
        }
        catch
        {
            return false;
        }
    }
}
