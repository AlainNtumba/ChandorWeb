using ChandorAdmin.Components.Dashboard;
using ChandorAdmin.Components.Finance.Management;
using ChandorAdmin.Components.Finance.Transactions;
using ChandorAdmin.Helpers;
using ChandorAdmin.Interfaces.Api;
using ChandorAdmin.Interfaces.Auth;
using ChandorProject.Shared.DTOs.Currency;
using ChandorProject.Shared.DTOs.Transaction;
using Microsoft.AspNetCore.Components;
using Syncfusion.Blazor.Calendars;
using Syncfusion.Blazor.DropDowns;

namespace ChandorAdmin.Pages.ncd;

public partial class Transactions
{
    [Inject] ICurrencyService CurrencyService { get; set; } = null!;
    [Inject] IUserPermissionService UserPermissionService { get; set; } = null!;

    TransactionGridPanel? _gridRef;
    TransactionEditorDialog? _dialogRef;
    AccountGridPanel? _accountPanel;
    CurrencyGridPanel? _currencyPanel;
    TransactionTypeGridPanel? _transactionTypePanel;
    TransactionCategoryGridPanel? _categoryPanel;

    readonly List<Presets> _transactionDateRangePresets = DashboardDateRangePresets.StandardThreePresets();
    readonly List<TypeFilterItem> _typeFilterItems =
    [
        new TypeFilterItem { Text = "Tout", Value = "All" },
        new TypeFilterItem { Text = "Revenus", Value = "Income" },
        new TypeFilterItem { Text = "Dépenses", Value = "Expense" }
    ];

    List<CurrencyDto> _currencies = [];
    int _selectedTab;
    bool _isDataLoaded;
    bool _isSystemAdmin;
    string _typeFilter = "All";

    public DateTime StartDate { get; private set; }
    public DateTime EndDate { get; private set; }
    public Guid? CurrencyId { get; private set; }

    DateTime _pickerMinDate => new(2015, 1, 1, 0, 0, 0);
    DateTime _pickerMaxDate => new(DateTime.Today.Year + 5, 12, 31, 23, 59, 59);

    protected override void OnInitialized()
    {
        (StartDate, EndDate) = TransactionGridPanel.GetCalendarMonthBounds(DateTime.Today);
    }

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender)
            _ = LoadAsync();
    }

    async Task OnGridReadyAsync()
    {
        if (_gridRef is null)
            return;

        if (_dialogRef is not null)
        {
            _gridRef.DialogRef = _dialogRef;
            _dialogRef.ContentRef = _gridRef;
        }

        _gridRef.ClientFilter = FilterTransactions;
        await _gridRef.LoadTransactionsAsync(StartDate, EndDate, CurrencyId);
        _gridRef.UpdateTotalBalance();
    }

    async Task LoadAsync()
    {
        _isSystemAdmin = await UserPermissionService.HasPermissionAsync("System");
        await LoadCurrenciesAsync();
        _isDataLoaded = true;
        await InvokeAsync(StateHasChanged);
    }

    async Task LoadCurrenciesAsync()
    {
        try
        {
            var response = await CurrencyService.GetAllAsync();
            _currencies = response?.Data?.ToList() ?? [];
        }
        catch
        {
            _currencies = [];
        }

        if (CurrencyId is { } id && _currencies.All(c => c.Id != id))
            CurrencyId = null;

        if (CurrencyId is null)
            CurrencyId = FinanceDisplaySupport.SelectDefaultCurrency(_currencies)?.Id;
    }

    async Task OnCurrenciesChangedAsync()
    {
        await LoadCurrenciesAsync();
        if (_gridRef is not null)
            await _gridRef.RefreshCurrenciesAsync();
        await OnLookupsChangedAsync();
        StateHasChanged();
    }

    async Task OnLookupsChangedAsync()
    {
        if (_dialogRef is not null)
            await _dialogRef.RefreshLookupsAsync();
    }

    async Task DateRangeChanged(RangePickerEventArgs<DateTime> args)
    {
        StartDate = args.StartDate;
        EndDate = args.EndDate;
        await ReloadTransactionsAsync();
    }

    async Task OnCurrencyChanged(ChangeEventArgs<Guid?, CurrencyDto> args)
    {
        CurrencyId = args.Value;
        await ReloadTransactionsAsync();
    }

    async Task OnTypeFilterValueChanged(string value)
    {
        _typeFilter = string.IsNullOrEmpty(value) ? "All" : value;
        if (_gridRef is null)
            return;

        await _gridRef.GridRefresh(FilterTransactions(_gridRef.AllTransactions));
        _gridRef.UpdateTotalBalance();
    }

    async Task ReloadTransactionsAsync()
    {
        if (_gridRef is null)
            return;

        await _gridRef.LoadTransactionsAsync(StartDate, EndDate, CurrencyId);
        _gridRef.UpdateTotalBalance();
    }

    IEnumerable<TransactionView> FilterTransactions(IReadOnlyList<TransactionView> rows)
    {
        IEnumerable<TransactionView> query = rows;
        if (_typeFilter == "Income")
            query = query.Where(s => FinanceDisplaySupport.IsIncome(s.TransactionType));
        else if (_typeFilter == "Expense")
            query = query.Where(s => FinanceDisplaySupport.IsExpense(s.TransactionType));

        return query.OrderByDescending(e => e.TransactionDate).ToList();
    }

    public void Dispose()
    {
        _gridRef = null;
        _dialogRef = null;
        _accountPanel = null;
        _currencyPanel = null;
        _transactionTypePanel = null;
        _categoryPanel = null;
        _isDataLoaded = false;
    }

    private sealed class TypeFilterItem
    {
        public string Text { get; set; } = "";
        public string Value { get; set; } = "";
    }
}
