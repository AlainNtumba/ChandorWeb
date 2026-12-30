using ChandorAdmin.Components.GlobalNotification;
using ChandorAdmin.Interfaces.Api;
using ChandorProject.Shared.DTOs.TransactionType;
using Microsoft.AspNetCore.Components;
using Syncfusion.Blazor.Grids;
using Syncfusion.Blazor.Navigations;
using Syncfusion.Blazor.Popups;

namespace ChandorAdmin.Components.Finance.Management;

public partial class TransactionTypeGridPanel : IDisposable
{
    [Inject] ITransactionTypeService TransactionTypeService { get; set; } = null!;

    [Parameter] public EventCallback Changed { get; set; }
    [Parameter] public bool Embedded { get; set; }

    bool _embeddedStarted;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!Embedded || !firstRender || _embeddedStarted)
            return;

        _embeddedStarted = true;
        await LoadDataAsync();
        _renderGrid = true;
        await InvokeAsync(StateHasChanged);
    }

    public async Task RefreshLayoutAsync()
    {
        if (_gridRef is not null)
            await _gridRef.Refresh();
    }

    SfDialog? _dialog;
    SfGrid<TransactionTypeDto>? _gridRef;
    NotificationDialog? _notificationRef;

    bool _dialogShell;
    bool _renderGrid;
    bool _saving;

    List<TransactionTypeDto> _gridData = [];

    readonly ValidationRules _requiredRules = new() { Required = true };

    readonly List<object> _toolbarItems = FinanceManagementGridSupport.CrudToolbarItems;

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
            var response = await TransactionTypeService.GetAllAsync();
            if (response is { Success: true, Data: not null })
            {
                _gridData = response.Data.ToList();
            }
            else
            {
                _gridData = [];
                await NotifyErrorAsync(
                    FinanceManagementGridSupport.FormatApiErrorMessage(response, "Impossible de charger les enregistrements."));
            }
        }
        catch
        {
            _gridData = [];
            await NotifyErrorAsync("Impossible de charger les enregistrements.");
        }

        if (_renderGrid)
            await InvokeAsync(StateHasChanged);
    }

    async Task OnActionBeginAsync(ActionEventArgs<TransactionTypeDto> args)
    {
        if (args.RequestType != Syncfusion.Blazor.Grids.Action.Save || _saving)
            return;

        args.Cancel = true;

        var row = args.Data;
        if (row is null || string.IsNullOrWhiteSpace(row.Name))
        {
            await NotifyWarningAsync("Veuillez remplir tous les champs obligatoires.");
            return;
        }

        _saving = true;
        try
        {
            if (FinanceManagementGridSupport.IsSaveAddAction(args.Action))
            {
                var request = new NewTransactionTypeDto
                {
                    Name = row.Name.Trim(),
                    Description = row.Description?.Trim() ?? string.Empty
                };

                var response = await TransactionTypeService.CreateAsync(request);
                if (response is { Success: true })
                {
                    await NotifySuccessAsync("Type de transaction créé avec succès.");
                    await LoadDataAsync();
                    await Changed.InvokeAsync();
                    if (_gridRef is not null)
                        await _gridRef.CloseEditAsync();
                }
                else
                {
                    await NotifyErrorAsync(
                        FinanceManagementGridSupport.FormatApiErrorMessage(response, "Impossible d’enregistrer les modifications."));
                }
            }
            else if (FinanceManagementGridSupport.IsSaveEditAction(args.Action))
            {
                row.Name = row.Name.Trim();
                row.Description = row.Description?.Trim() ?? string.Empty;
                var response = await TransactionTypeService.UpdateAsync(row);
                if (response is { Success: true })
                {
                    await NotifySuccessAsync("Type de transaction mis à jour avec succès.");
                    await LoadDataAsync();
                    await Changed.InvokeAsync();
                    if (_gridRef is not null)
                        await _gridRef.CloseEditAsync();
                }
                else
                {
                    await NotifyErrorAsync(
                        FinanceManagementGridSupport.FormatApiErrorMessage(response, "Impossible d’enregistrer les modifications."));
                }
            }
        }
        catch
        {
            await NotifyErrorAsync("Impossible d’enregistrer les modifications.");
        }
        finally
        {
            _saving = false;
        }
    }

    async Task OnToolbarClickAsync(ClickEventArgs args)
    {
        if (_gridRef is null)
            return;

        if (FinanceManagementGridSupport.IsExcelExport(args))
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
            await NotifyWarningAsync("Veuillez sélectionner un enregistrement.");
            return;
        }

        if (_notificationRef is null)
            return;

        _notificationRef.NotificationHeader = "Avertissement";
        _notificationRef.NotificationType = "Warning";
        _notificationRef.NotificationMessage = selected.Count > 1
            ? "Voulez-vous vraiment supprimer les enregistrements sélectionnés ?"
            : "Voulez-vous vraiment supprimer l’enregistrement sélectionné ?";

        if (!await _notificationRef.ShowAlertDialog())
            return;

        var allSucceeded = true;
        string? lastError = null;

        foreach (var record in selected)
        {
            try
            {
                var response = await TransactionTypeService.DeleteAsync(record.Id);
                if (response is not { Success: true })
                {
                    allSucceeded = false;
                    lastError = FinanceManagementGridSupport.FormatApiErrorMessage(response, "Impossible de supprimer l’enregistrement.");
                }
            }
            catch
            {
                allSucceeded = false;
                lastError = "Impossible de supprimer l’enregistrement.";
            }
        }

        await LoadDataAsync();
        await Changed.InvokeAsync();

        if (allSucceeded)
            await NotifySuccessAsync("Type de transaction supprimé avec succès.");
        else
            await NotifyErrorAsync(lastError ?? "Impossible de supprimer l’enregistrement.");
    }

    async Task HandleEditToolbarAsync()
    {
        if (_gridRef is null)
            return;

        var selected = await _gridRef.GetSelectedRecordsAsync();
        if (selected.Count == 0)
        {
            await NotifyWarningAsync("Veuillez sélectionner un enregistrement.");
            return;
        }

        if (selected.Count > 1)
        {
            await NotifyWarningAsync("Veuillez sélectionner un seul enregistrement à modifier.");
            return;
        }

        await _gridRef.StartEditAsync();
    }

    Task NotifySuccessAsync(string message) =>
        _notificationRef?.Notify(message, "Success", "Succès") ?? Task.CompletedTask;

    Task NotifyErrorAsync(string message) =>
        _notificationRef?.Notify(message, "Error", "Erreur") ?? Task.CompletedTask;

    Task NotifyWarningAsync(string message) =>
        _notificationRef?.Notify(message, "Warning", "Avertissement") ?? Task.CompletedTask;

    public void Dispose()
    {
        _dialog = null;
        _gridRef = null;
    }
}
