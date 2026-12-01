using System.Security.Claims;
using ChandorAdmin.Interfaces.Api;
using ChandorProject.Shared.DTOs.MemberRole;
using ChandorProject.Shared.DTOs.Permission;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Forms;

namespace ChandorAdmin.Components.Member.Management;

public partial class MemberRoleForm : IDisposable
{
    static readonly Guid EmptyRoleId = new("00000000-0000-0000-0000-000000000000");

    static readonly HashSet<string> StandardPermissionCodes = new(StringComparer.Ordinal)
    {
        "Créer",
        "Modifier",
        "Supprimer",
        "Voir"
    };

    const string SystemPermissionCode = "System";

    [Inject] IMemberRoleService MemberRoleService { get; set; } = null!;
    [Inject] AuthenticationStateProvider AuthenticationStateProvider { get; set; } = null!;

    [Parameter]
    public Guid RoleId { get; set; } = new("00000000-0000-0000-0000-000000000000");

    [Parameter] public EventCallback<string> OnSaved { get; set; }
    [Parameter] public EventCallback OnCancelled { get; set; }
    [Parameter] public EventCallback<string> OnError { get; set; }
    [Parameter] public EventCallback<string> OnWarning { get; set; }

    RoleDto? _role;
    EditContext? _editContext;
    bool _loading = true;
    bool _submitting;
    bool _isSystemUser;
    bool _disposed;
    string? _loadError;
    Guid? _activeRoleId;
    int _loadVersion;
    CancellationTokenSource? _cts;

    bool IsCreate => RoleId == EmptyRoleId;

    IEnumerable<AssignedPermissionDto> VisiblePermissions
    {
        get
        {
            var permissions = _role?.RolePermissions ?? [];
            if (_isSystemUser)
                return permissions;

            return permissions.Where(permission =>
                !string.IsNullOrEmpty(permission.Code)
                && StandardPermissionCodes.Contains(permission.Code));
        }
    }

    protected override async Task OnParametersSetAsync()
    {
        if (_activeRoleId == RoleId)
            return;

        _activeRoleId = RoleId;
        await LoadAsync();
    }

    public async Task SubmitAsync()
    {
        if (_submitting || _loading || _disposed || _editContext is null || _role is null)
            return;

        if (!_editContext.Validate())
        {
            await OnInvalidSubmitAsync();
            return;
        }

        await OnValidSubmitAsync();
    }

    async Task LoadAsync()
    {
        var version = ++_loadVersion;
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        Guid roleId;
        if (RoleId == EmptyRoleId)
            roleId = new Guid("00000000-0000-0000-0000-000000000000");
        else
            roleId = RoleId;

        _loading = true;
        _loadError = null;
        _role = null;
        _editContext = null;

        try
        {
            _isSystemUser = await CurrentUserHasSystemPermissionAsync();
            if (IsStale(version, token))
                return;

            var response = await MemberRoleService.GetRoleWithPermissionsByIdAsync(roleId, token);
            if (IsStale(version, token))
                return;

            if (response is not { Success: true, Data: not null })
            {
                _loadError = MemberManagementGridSupport.FormatApiErrorMessage(response, "Échec du chargement des enregistrements.");
                await OnError.InvokeAsync(_loadError);
                return;
            }

            var role = response.Data;
            role.Name ??= string.Empty;
            role.Description ??= string.Empty;
            role.RolePermissions = (role.RolePermissions ?? []).ToList();
            _role = role;
            _editContext = new EditContext(_role);
        }
        catch (OperationCanceledException)
        {
        }
        catch
        {
            if (IsStale(version, token))
                return;

            _loadError = "Échec du chargement des enregistrements.";
            await OnError.InvokeAsync(_loadError);
        }
        finally
        {
            if (version == _loadVersion && !_disposed)
                _loading = false;
        }
    }

    async Task OnValidSubmitAsync()
    {
        if (_submitting || _disposed || _role is null)
            return;

        if (!IsCreate && _role.Id == Guid.Empty)
        {
            await OnError.InvokeAsync("Échec du chargement des enregistrements.");
            return;
        }

        _submitting = true;
        var token = _cts?.Token ?? CancellationToken.None;

        try
        {
            _role.Name = _role.Name.Trim();
            _role.Description = _role.Description.Trim();

            if (IsCreate)
            {
                var request = new NewRoleDto
                {
                    Name = _role.Name,
                    Description = _role.Description,
                    AssignedPermissions = (_role.RolePermissions ?? []).Where(permission => permission.IsAssigned).ToList()
                };

                var response = await MemberRoleService.CreateMemberRoleWithPermissionsAsync(request, token);
                if (IsStale(_loadVersion, token))
                    return;

                if (response is { Success: true })
                {
                    await OnSaved.InvokeAsync("Rôle de membre créé avec succès.");
                    return;
                }

                await OnError.InvokeAsync(
                    MemberManagementGridSupport.FormatApiErrorMessage(response, "Échec de l’enregistrement des modifications."));
            }
            else
            {
                var response = await MemberRoleService.UpdateMemberRoleWithPermissionsAsync(_role, token);
                if (IsStale(_loadVersion, token))
                    return;

                if (response is { Success: true })
                {
                    await OnSaved.InvokeAsync("Rôle de membre mis à jour avec succès.");
                    return;
                }

                await OnError.InvokeAsync(
                    MemberManagementGridSupport.FormatApiErrorMessage(response, "Échec de l’enregistrement des modifications."));
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch
        {
            if (!_disposed)
                await OnError.InvokeAsync("Échec de l’enregistrement des modifications.");
        }
        finally
        {
            if (!_disposed)
                _submitting = false;
        }
    }

    Task OnInvalidSubmitAsync() => OnWarning.InvokeAsync("Veuillez remplir tous les champs obligatoires.");

    Task OnCancelClickAsync()
    {
        _cts?.Cancel();
        return OnCancelled.InvokeAsync();
    }

    async Task<bool> CurrentUserHasSystemPermissionAsync()
    {
        try
        {
            var authState = await AuthenticationStateProvider.GetAuthenticationStateAsync();
            return authState.User.Claims.Any(claim =>
                IsPermissionClaim(claim.Type) && PermissionCodeMatches(claim.Value, SystemPermissionCode));
        }
        catch
        {
            return false;
        }
    }

    static bool IsPermissionClaim(string claimType) =>
        string.Equals(claimType, "role", StringComparison.OrdinalIgnoreCase)
        || string.Equals(claimType, ClaimTypes.Role, StringComparison.Ordinal);

    static bool PermissionCodeMatches(string? claimValue, string code)
    {
        if (string.IsNullOrWhiteSpace(claimValue))
            return false;

        if (string.Equals(claimValue, code, StringComparison.Ordinal))
            return true;

        var separator = claimValue.LastIndexOf('.');
        return separator >= 0
            && separator < claimValue.Length - 1
            && string.Equals(claimValue[(separator + 1)..], code, StringComparison.Ordinal);
    }

    static string? PermissionTooltip(AssignedPermissionDto permission) =>
        string.IsNullOrWhiteSpace(permission.Description) ? null : permission.Description;

    bool IsStale(int version, CancellationToken token) =>
        _disposed || version != _loadVersion || token.IsCancellationRequested;

    public void Dispose()
    {
        _disposed = true;
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
    }
}
