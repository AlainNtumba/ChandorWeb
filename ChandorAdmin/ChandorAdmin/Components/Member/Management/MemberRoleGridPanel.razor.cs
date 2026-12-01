using ChandorAdmin.Components.GlobalNotification;
using ChandorAdmin.Interfaces.Api;
using ChandorProject.Shared.DTOs.MemberRole;
using Microsoft.AspNetCore.Components;
using Syncfusion.Blazor.Grids;
using Syncfusion.Blazor.Navigations;
using Syncfusion.Blazor.Popups;

namespace ChandorAdmin.Components.Member.Management;

public partial class MemberRoleGridPanel : IDisposable
{
    [Inject] IMemberRoleService MemberRoleService { get; set; } = null!;

    SfDialog? _dialog;
    SfGrid<MemberRoleDto>? _gridRef;
    MemberRoleForm? _roleForm;
    NotificationDialog? _notificationRef;

    bool _dialogShell;
    bool _renderGrid;

    List<MemberRoleDto> _gridData = [];

    readonly List<object> _toolbarItems = MemberManagementGridSupport.CrudToolbarItems;

    readonly DialogSettings _editDialogSettings = new()
    {
        Width = "520px",
        MinHeight = "280px",
        ZIndex = 100150,
        ShowCloseIcon = true,
        CloseOnEscape = false
    };

    public async Task ShowAsync()
    {
        if (!_dialogShell)
        {
            _dialogShell = true;
            await InvokeAsync(StateHasChanged);
            await Task.Yield();
        }

        await LoadDataAsync();

        if (_dialog is not null)
            await _dialog.ShowAsync();
    }

    async Task OnDialogOpenedAsync(OpenEventArgs _)
    {
        if (_renderGrid)
            return;

        _renderGrid = true;
        await InvokeAsync(StateHasChanged);
    }

    Task OnDialogClosedAsync(CloseEventArgs _) => Task.CompletedTask;

    async Task LoadDataAsync()
    {
        try
        {
            var response = await MemberRoleService.GetAllMemberRolesAsync();
            if (response is { Success: true, Data: not null })
            {
                _gridData = response.Data.ToList();
            }
            else
            {
                _gridData = [];
                await NotifyErrorAsync(
                    MemberManagementGridSupport.FormatApiErrorMessage(response, "Failed to load records."));
            }
        }
        catch
        {
            _gridData = [];
            await NotifyErrorAsync("Failed to load records.");
        }

        if (_renderGrid)
            await InvokeAsync(StateHasChanged);
    }

    async Task OnActionBeginAsync(ActionEventArgs<MemberRoleDto> args)
    {
        if (args.RequestType != Syncfusion.Blazor.Grids.Action.Save)
            return;

        args.Cancel = true;

        if (_roleForm is not null)
            await _roleForm.SubmitAsync();
    }

    async Task OnRoleFormSavedAsync(string message)
    {
        await LoadDataAsync();
        if (_gridRef is not null)
            await _gridRef.CloseEditAsync();
        await NotifySuccessAsync(message);
    }

    async Task OnRoleFormCancelledAsync()
    {
        if (_gridRef is not null)
            await _gridRef.CloseEditAsync();
    }

    Task OnRoleFormErrorAsync(string message) => NotifyErrorAsync(message);

    Task OnRoleFormWarningAsync(string message) => NotifyWarningAsync(message);

    async Task OnToolbarClickAsync(ClickEventArgs args)
    {
        if (_gridRef is null)
            return;

        if (MemberManagementGridSupport.IsExcelExport(args))
        {
            await _gridRef.ExportToExcelAsync();
            return;
        }

        if (string.Equals(args.Item.Id, "Edit", StringComparison.OrdinalIgnoreCase))
        {
            await HandleEditToolbarAsync();
            return;
        }

        if (!string.Equals(args.Item.Id, "Delete", StringComparison.OrdinalIgnoreCase))
            return;

        var selected = await _gridRef.GetSelectedRecordsAsync();
        if (selected.Count == 0)
        {
            await NotifyWarningAsync("Please select a record.");
            return;
        }

        if (_notificationRef is null)
            return;

        _notificationRef.NotificationHeader = "Warning";
        _notificationRef.NotificationType = "Warning";
        _notificationRef.NotificationMessage = selected.Count > 1
            ? "Are you sure you want to delete the selected records?"
            : "Are you sure you want to delete the selected record?";

        if (!await _notificationRef.ShowAlertDialog())
            return;

        var allSucceeded = true;
        string? lastError = null;

        foreach (var record in selected)
        {
            try
            {
                var response = await MemberRoleService.DeleteMemberRoleAsync(record.Id);
                if (response is not { Success: true })
                {
                    allSucceeded = false;
                    lastError = MemberManagementGridSupport.FormatApiErrorMessage(response, "Failed to delete record.");
                }
            }
            catch
            {
                allSucceeded = false;
                lastError = "Failed to delete record.";
            }
        }

        await LoadDataAsync();

        if (allSucceeded)
            await NotifySuccessAsync("Rôle de membre supprimé avec succès.");
        else
            await NotifyErrorAsync(lastError ?? "Failed to delete record.");
    }

    async Task HandleEditToolbarAsync()
    {
        if (_gridRef is null)
            return;

        var selected = await _gridRef.GetSelectedRecordsAsync();
        if (selected.Count == 0)
        {
            await NotifyWarningAsync("Please select a record.");
            return;
        }

        if (selected.Count > 1)
        {
            await NotifyWarningAsync("Please select only one record to edit.");
            return;
        }

        await _gridRef.StartEditAsync();
    }

    Task NotifySuccessAsync(string message) =>
        _notificationRef?.Notify(message, "Success", "Success") ?? Task.CompletedTask;

    Task NotifyErrorAsync(string message) =>
        _notificationRef?.Notify(message, "Error", "Error") ?? Task.CompletedTask;

    Task NotifyWarningAsync(string message) =>
        _notificationRef?.Notify(message, "Warning", "Warning") ?? Task.CompletedTask;

    public void Dispose()
    {
        _dialog = null;
        _gridRef = null;
        _roleForm = null;
    }
}
