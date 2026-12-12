using System.ComponentModel.DataAnnotations;
using ChandorAdmin.Components.GlobalNotification;
using ChandorAdmin.Configuration;
using ChandorProject.Shared.DTOs.MemberRole;
using Microsoft.AspNetCore.Components;
using Syncfusion.Blazor.Inputs;
using Syncfusion.Blazor.Popups;

namespace ChandorAdmin.Components.DepartmentManagement;

public partial class DepartmentMemberAddDialog
{
    public DepartmentMemberGridPanel? ContentRef { get; set; }
    public NotificationDialog? NotificationRef { get; set; }

    [Parameter] public string DialogTitle { get; set; } = "Ajouter un membre";
    [Parameter] public string? DefaultRoleName { get; set; }
    [Parameter] public IReadOnlyList<string>? AvailableRoleNames { get; set; }
    [Parameter] public bool IsRoleSelectionDisabled { get; set; }
    [Parameter] public IReadOnlyList<MemberRoleDto>? RoleSource { get; set; }
    [Parameter] public string? SuccessMessage { get; set; }
    [Parameter] public int DialogZIndex { get; set; } = 100100;
    [Parameter] public EventCallback OnSaved { get; set; }

    SfDialog? _dialog;
    CustomFormValidator? _customFormValidator;
    AddDepartmentMemberModel _editModel = new();
    List<MemberRoleDto> _roles = [];

    bool _createNewDialog;
    bool _pendingDialogShow;
    bool _saving;
    Guid _departmentId;
    int _openingVersion;
    string _dialogHeader = "Ajouter un membre";
    string _formId = "DepartmentMemberAdd";

    public async Task ShowAddDialog(Guid departmentId)
    {
        _departmentId = departmentId;
        _dialogHeader = string.IsNullOrWhiteSpace(DialogTitle) ? "Ajouter un membre" : DialogTitle.Trim();
        ResetModel();
        await LoadRolesAsync();
        ApplyDefaultRole();
        _openingVersion++;

        var hadShell = _createNewDialog;
        if (!hadShell)
        {
            _createNewDialog = true;
            _pendingDialogShow = true;
            StateHasChanged();
            return;
        }

        StateHasChanged();
        await Task.Yield();
        if (_dialog is not null)
            await _dialog.ShowAsync();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_pendingDialogShow && _dialog is not null)
        {
            _pendingDialogShow = false;
            await _dialog.ShowAsync();
        }

        await base.OnAfterRenderAsync(firstRender);
    }

    async Task LoadRolesAsync()
    {
        IReadOnlyList<MemberRoleDto> source;
        if (RoleSource is not null)
        {
            source = RoleSource;
        }
        else
        {
            try
            {
                var response = await MemberRoleService.GetAllMemberRolesAsync();
                source = response is { Success: true, Data: not null }
                    ? response.Data.ToList()
                    : [];
            }
            catch
            {
                source = [];
            }
        }

        _roles = SelectRoles(source);
    }

    List<MemberRoleDto> SelectRoles(IReadOnlyList<MemberRoleDto> source)
    {
        if (AvailableRoleNames is not { Count: > 0 })
        {
            return source
                .OrderBy(role => role.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        var selected = new List<MemberRoleDto>(AvailableRoleNames.Count);
        foreach (var name in AvailableRoleNames)
        {
            var match = source.FirstOrDefault(role =>
                DepartmentMemberRoleNames.Matches(role.Name, name)
                && selected.All(existing => existing.Id != role.Id));
            if (match is not null)
                selected.Add(match);
        }

        return selected;
    }

    void ApplyDefaultRole()
    {
        if (string.IsNullOrWhiteSpace(DefaultRoleName))
            return;

        var match = _roles.FirstOrDefault(role => DepartmentMemberRoleNames.Matches(role.Name, DefaultRoleName));
        if (match is not null)
            _editModel.RoleId = match.Id;
    }

    void ResetModel()
    {
        _editModel = new AddDepartmentMemberModel();
        _customFormValidator?.ClearFormErrors();
    }

    async Task OnUsernameChangedAsync(ChangedEventArgs args)
    {
        var username = args.Value?.Trim() ?? string.Empty;
        _editModel.Username = username;
        _editModel.MemberId = Guid.Empty;
        _customFormValidator?.ClearFormErrors();

        if (string.IsNullOrWhiteSpace(username))
            return;

        try
        {
            var response = await MemberService.GetMemberByUsernameAsync(username);
            if (response is { Success: true, Data: not null })
            {
                _editModel.MemberId = response.Data.Id;
                _editModel.Username = response.Data.Username;
                await InvokeAsync(StateHasChanged);
            }
            else
            {
                _editModel.MemberId = Guid.Empty;
                _customFormValidator?.DisplayFormErrors(new Dictionary<string, List<string>>
                {
                    [nameof(AddDepartmentMemberModel.Username)] =
                    [
                        string.IsNullOrWhiteSpace(response?.Message)
                            ? "Aucun membre trouvé pour ce nom d'utilisateur."
                            : response.Message
                    ]
                });
            }
        }
        catch
        {
            _editModel.MemberId = Guid.Empty;
            _customFormValidator?.DisplayFormErrors(new Dictionary<string, List<string>>
            {
                [nameof(AddDepartmentMemberModel.Username)] =
                    ["Une erreur est survenue lors de la validation du nom d'utilisateur."]
            });
        }
    }

    async Task OnValidSubmitAsync()
    {
        _customFormValidator?.ClearFormErrors();

        var errors = new Dictionary<string, List<string>>();

        if (string.IsNullOrWhiteSpace(_editModel.Username) || _editModel.MemberId == Guid.Empty)
        {
            errors[nameof(AddDepartmentMemberModel.Username)] =
                ["Un nom d'utilisateur valide est requis."];
        }

        if (_editModel.RoleId == Guid.Empty || _roles.All(role => role.Id != _editModel.RoleId))
        {
            errors[nameof(AddDepartmentMemberModel.RoleId)] =
                ["Veuillez sélectionner un rôle."];
        }

        if (errors.Count > 0)
        {
            _customFormValidator?.DisplayFormErrors(errors);
            return;
        }

        if (_departmentId == Guid.Empty)
            return;

        _saving = true;
        try
        {
            await SaveMemberAsync();
        }
        catch
        {
            if (NotificationRef is not null)
                await NotificationRef.Notify("Une erreur est survenue lors de l'ajout du membre.", "Error", "Erreur");
        }
        finally
        {
            _saving = false;
        }
    }

    async Task SaveMemberAsync()
    {
        var response = await DepartmentService.AddDepartmentMemberAsync(
            _departmentId,
            _editModel.MemberId,
            _editModel.RoleId);

        if (response is { Success: true })
        {
            var fallback = string.IsNullOrWhiteSpace(SuccessMessage)
                ? "Membre ajouté au département avec succès."
                : SuccessMessage;
            await NotifySuccessAsync(response.Message, fallback);
            await FinishSaveAsync();
            return;
        }

        var errorMessage = response?.Message;
        if (string.IsNullOrWhiteSpace(errorMessage))
            errorMessage = "Une erreur est survenue lors de l'ajout du membre.";

        if (NotificationRef is not null)
            await NotificationRef.Notify(errorMessage, "Error", "Erreur");
    }

    async Task NotifySuccessAsync(string? apiMessage, string fallback)
    {
        if (NotificationRef is null)
            return;

        var message = string.IsNullOrWhiteSpace(apiMessage) ? fallback : apiMessage;
        await NotificationRef.Notify(message, "Success", "Succès");
    }

    async Task FinishSaveAsync()
    {
        if (ContentRef is not null)
            await ContentRef.LoadData();

        if (OnSaved.HasDelegate)
            await OnSaved.InvokeAsync();

        if (_dialog is not null)
            await _dialog.HideAsync();
    }

    async Task OnClickCancelAsync()
    {
        _customFormValidator?.ClearFormErrors();
        if (_createNewDialog && _dialog is not null)
            await _dialog.HideAsync();
    }

    public sealed class AddDepartmentMemberModel
    {
        [Required(ErrorMessage = "Ce champ est obligatoire.")]
        [EmailAddress(ErrorMessage = "Le nom d'utilisateur doit être une adresse e-mail valide.")]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ce champ est obligatoire.")]
        public Guid RoleId { get; set; }

        public Guid MemberId { get; set; }
    }
}
