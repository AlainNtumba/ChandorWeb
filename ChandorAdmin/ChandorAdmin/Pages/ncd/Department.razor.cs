using ChandorAdmin.Components.Dashboard;
using ChandorAdmin.Components.DepartmentManagement;
using ChandorAdmin.Components.Finance.Transactions;
using ChandorAdmin.Components.GlobalNotification;
using ChandorAdmin.Helpers;
using ChandorAdmin.Interfaces.Api;
using ChandorAdmin.Interfaces.Auth;
using ChandorAdmin.Services.Auth;
using ChandorProject.Shared.DTOs.Currency;
using ChandorProject.Shared.DTOs.Department;
using ChandorProject.Shared.DTOs.Member;
using ChandorProject.Shared.DTOs.Transaction;
using ChandorProject.Shared.Models;
using Microsoft.AspNetCore.Components;
using Syncfusion.Blazor.Calendars;
using Syncfusion.Blazor.DropDowns;

namespace ChandorAdmin.Pages.ncd;

public partial class Department
{
    [Inject] private IDepartmentService DepartmentService { get; set; } = null!;

    [Inject] IUserPermissionService UserPermissionService { get; set; } = null!;

    [Inject] IAgeGroupService AgeGroupService { get; set; } = null!;

    [Inject] ICurrencyService CurrencyService { get; set; } = null!;

    [Parameter] public Guid DepartmentId { get; set; }

    DepartmentMemberGridPanel? _gridRef;
    DepartmentMemberAddDialog? _dialogRef;
    NotificationDialog? _notificationRef;
    TransactionGridPanel? _transactionGridRef;
    TransactionEditorDialog? _transactionDialogRef;
    DepartmentDto? _department;

    readonly List<Presets> _financeDateRangePresets = DashboardDateRangePresets.StandardThreePresets();
    readonly List<FinanceTypeFilterItem> _financeTypeFilterItems =
    [
        new FinanceTypeFilterItem { Text = "Tout", Value = "All" },
        new FinanceTypeFilterItem { Text = "Revenus", Value = "Income" },
        new FinanceTypeFilterItem { Text = "Dépenses", Value = "Expense" }
    ];

    List<CurrencyDto> _financeCurrencies = [];
    string _financeTypeFilter = "All";
    Guid? _financeCurrencyId;
    DateTime _financeStartDate;
    DateTime _financeEndDate;
    DateTime _financePickerMinDate => new(2015, 1, 1, 0, 0, 0);
    DateTime _financePickerMaxDate => new(DateTime.Today.Year + 5, 12, 31, 23, 59, 59);

    string _selectedGenderValue = string.Empty;
    Guid _selectedAgeGroupId = Guid.Empty;
    int _selectedTab;
    bool _isDataLoaded;
    bool _pageLoading;
    string? _pageError;
    bool _invalidDepartmentId;
    bool _isAuthorized;
    bool _canViewFinance;

    readonly List<GenderFilterOption> _genderOptions =
    [
        new() { Value = string.Empty, Name = "Tous" },
        new() { Value = "false", Name = "Femme" },
        new() { Value = "true", Name = "Homme" }
    ];

    List<FilterAgeGroupOption> _ageGroupFilterItems = [new() { Text = "Tous", Value = Guid.Empty }];

    string PageTitleText => _department?.Name is { Length: > 0 } n
        ? $"{n} | Chandelier d'Or"
        : "Département | Chandelier d'Or";

    protected override async Task OnParametersSetAsync()
    {
        if (DepartmentId == Guid.Empty)
        {
            _invalidDepartmentId = true;
            _department = null;
            _pageError = null;
            _pageLoading = false;
            _isDataLoaded = false;
            return;
        }

        _isAuthorized = await UserPermissionService.HasPermissionAsync(
            DepartmentPermissionCodes.Access(DepartmentId));

        if (!_isAuthorized) return;

        _canViewFinance = await UserPermissionService.HasAnyPermissionAsync(
            DepartmentPermissionCodes.SystemAdmin(),
            DepartmentPermissionCodes.FinanceView(DepartmentId),
            DepartmentPermissionCodes.MemberAdmin(DepartmentId));

        _invalidDepartmentId = false;

        await LoadDepartmentDetailsAsync();
        await LoadAgeGroupsAsync(resetSelection: true);
        if (_canViewFinance)
            await LoadFinanceCurrenciesAsync();
        _isDataLoaded = true;
    }

    protected override void OnInitialized()
    {
        (_financeStartDate, _financeEndDate) = TransactionGridPanel.GetCalendarMonthBounds(DateTime.Today);
    }

    protected override void OnAfterRender(bool firstRender)
    {
        WireDialog();
        WireFinanceDialog();
    }

    void WireDialog()
    {
        if (_gridRef is null)
            return;

        _gridRef.NotificationRef = _notificationRef;
        _gridRef.ClientFilter = FilterMembers;

        if (_dialogRef is null)
            return;

        _gridRef.DialogRef = _dialogRef;
        _dialogRef.ContentRef = _gridRef;
        _dialogRef.NotificationRef = _notificationRef;
    }

    async Task OnGridReadyAsync()
    {
        if (_gridRef is null)
            return;

        WireDialog();
        await _gridRef.LoadData();
    }

    void WireFinanceDialog()
    {
        if (_transactionGridRef is null)
            return;

        _transactionGridRef.ClientFilter = FilterFinanceTransactions;

        if (_transactionDialogRef is null)
            return;

        _transactionGridRef.DialogRef = _transactionDialogRef;
        _transactionDialogRef.ContentRef = _transactionGridRef;
    }

    async Task OnFinanceGridReadyAsync()
    {
        if (_transactionGridRef is null)
            return;

        WireFinanceDialog();
        await _transactionGridRef.LoadTransactionsAsync(_financeStartDate, _financeEndDate, _financeCurrencyId);
        _transactionGridRef.UpdateTotalBalance();
    }

    async Task LoadFinanceCurrenciesAsync()
    {
        try
        {
            var response = await CurrencyService.GetAllAsync();
            _financeCurrencies = response?.Data?.ToList() ?? [];
        }
        catch
        {
            _financeCurrencies = [];
        }

        if (_financeCurrencyId is { } id && _financeCurrencies.All(c => c.Id != id))
            _financeCurrencyId = null;

        if (_financeCurrencyId is null)
            _financeCurrencyId = FinanceDisplaySupport.SelectDefaultCurrency(_financeCurrencies)?.Id;
    }

    async Task OnFinanceDateRangeChanged(RangePickerEventArgs<DateTime> args)
    {
        _financeStartDate = args.StartDate;
        _financeEndDate = args.EndDate;
        await ReloadFinanceTransactionsAsync();
    }

    async Task OnFinanceCurrencyChanged(ChangeEventArgs<Guid?, CurrencyDto> args)
    {
        _financeCurrencyId = args.Value;
        await ReloadFinanceTransactionsAsync();
    }

    async Task OnFinanceTypeFilterValueChanged(string value)
    {
        _financeTypeFilter = string.IsNullOrEmpty(value) ? "All" : value;
        if (_transactionGridRef is null)
            return;

        await _transactionGridRef.GridRefresh(FilterFinanceTransactions(_transactionGridRef.AllTransactions));
        _transactionGridRef.UpdateTotalBalance();
    }

    async Task ReloadFinanceTransactionsAsync()
    {
        if (_transactionGridRef is null)
            return;

        await _transactionGridRef.LoadTransactionsAsync(_financeStartDate, _financeEndDate, _financeCurrencyId);
        _transactionGridRef.UpdateTotalBalance();
    }

    IEnumerable<TransactionView> FilterFinanceTransactions(IReadOnlyList<TransactionView> rows)
    {
        IEnumerable<TransactionView> query = rows;
        if (_financeTypeFilter == "Income")
            query = query.Where(s => FinanceDisplaySupport.IsIncome(s.TransactionType));
        else if (_financeTypeFilter == "Expense")
            query = query.Where(s => FinanceDisplaySupport.IsExpense(s.TransactionType));

        return query.OrderByDescending(e => e.TransactionDate).ToList();
    }

    async Task OnMembersLoadedAsync()
    {
        await LoadAgeGroupsAsync(resetSelection: true);
        await ApplyFiltersAsync();
        await InvokeAsync(StateHasChanged);
    }

    async Task LoadAgeGroupsAsync(bool resetSelection)
    {
        var items = new List<FilterAgeGroupOption> { new() { Text = "Tous", Value = Guid.Empty } };

        try
        {
            var response = await AgeGroupService.GetAllAgeGroupsAsync();
            if (response is { Success: true, Data: not null })
            {
                items.AddRange(response.Data
                    .Where(a => !string.IsNullOrWhiteSpace(a.GroupName))
                    .OrderBy(a => a.FromAge)
                    .Select(a => new FilterAgeGroupOption { Text = a.GroupName, Value = a.Id }));
            }
        }
        catch
        {
        }

        _ageGroupFilterItems = items;
        if (resetSelection || _ageGroupFilterItems.All(item => item.Value != _selectedAgeGroupId))
            _selectedAgeGroupId = Guid.Empty;
    }

    async Task OnGenderFilterChanged(string value)
    {
        _selectedGenderValue = value ?? string.Empty;
        await ApplyFiltersAsync();
    }

    async Task OnAgeGroupFilterChanged(Guid value)
    {
        _selectedAgeGroupId = value;
        await ApplyFiltersAsync();
    }

    async Task ApplyFiltersAsync()
    {
        if (_gridRef is null)
            return;

        await _gridRef.GridRefresh(FilterMembers(_gridRef.AllMembers));
    }

    IEnumerable<MemberDto> FilterMembers(IReadOnlyList<MemberDto> rows)
    {
        IEnumerable<MemberDto> query = rows;

        if (string.Equals(_selectedGenderValue, "false", StringComparison.OrdinalIgnoreCase))
            query = query.Where(m => !m.Gender);
        else if (string.Equals(_selectedGenderValue, "true", StringComparison.OrdinalIgnoreCase))
            query = query.Where(m => m.Gender);

        if (_selectedAgeGroupId != Guid.Empty)
            query = query.Where(m => m.AgeGroupId == _selectedAgeGroupId);

        return query.ToList();
    }

    async Task LoadDepartmentDetailsAsync()
    {
        _pageLoading = true;
        _pageError = null;
        _department = null;
        _isDataLoaded = false;
        await InvokeAsync(StateHasChanged);

        try
        {
            var response = await DepartmentService.GetDepartmentAsync(DepartmentId);
            if (response is { Success: true, Data: not null } && response.Data.Id != Guid.Empty)
            {
                _department = response.Data;
            }
            else
            {
                _pageError = FormatDepartmentPageError(response);
            }
        }
        catch (Exception)
        {
            _pageError = "Impossible de charger ce département. Veuillez réessayer plus tard.";
        }
        finally
        {
            _pageLoading = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    static string FormatDepartmentPageError(DataResponse<DepartmentDto>? response)
    {
        if (response?.Message is { Length: > 0 } msg)
            return msg;

        if (response?.Error is { Length: > 0 } errs)
        {
            var parts = errs.Where(static e => !string.IsNullOrWhiteSpace(e)).ToArray();
            if (parts.Length > 0)
                return string.Join(" ", parts);
        }

        return "Ce département est introuvable ou n’a pas pu être chargé.";
    }

    public void Dispose()
    {
        _gridRef = null;
        _dialogRef = null;
        _notificationRef = null;
        _transactionGridRef = null;
        _transactionDialogRef = null;
        _isDataLoaded = false;
    }

    public sealed class GenderFilterOption
    {
        public string Value { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
    }

    public sealed class FilterAgeGroupOption
    {
        public string Text { get; set; } = "";
        public Guid Value { get; set; }
    }

    public sealed class FinanceTypeFilterItem
    {
        public string Text { get; set; } = "";
        public string Value { get; set; } = "";
    }
}
