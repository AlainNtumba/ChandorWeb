namespace ChandorAdmin.Interfaces.Auth;

/// <summary>
/// Checks the signed-in user's role and permission claims. Failures are treated as denied.
/// </summary>
public interface IUserPermissionService
{
    Task<bool> HasPermissionAsync(string permission);

    Task<bool> HasAnyPermissionAsync(params string[] permissions);

    Task<bool> HasAllPermissionsAsync(params string[] permissions);
}
