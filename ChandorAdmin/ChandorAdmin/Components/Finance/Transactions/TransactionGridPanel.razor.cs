using ChandorAdmin.Helpers;
using ChandorAdmin.Interfaces.Api;
using ChandorProject.Shared.DTOs.Currency;
using ChandorProject.Shared.DTOs.Transaction;
using Microsoft.AspNetCore.Components;
using Syncfusion.Blazor.Grids;
using Syncfusion.Blazor.Navigations;

namespace ChandorAdmin.Components.Finance.Transactions;

public partial class TransactionGridPanel
{
    [Inject] public ITransactionService TransactionService { get; set; } = null!;
    [Inject] public ICurrencyService CurrencyService { get; set; } = null!;
    [Inject] public IDepartmentService DepartmentService { get; set; } = null!;

    [Parameter] public EventCallback Ready { get; set; }

    [Parameter] public Guid? DepartmentId { get; set; }

    public SfGrid<TransactionView>? TransactGridRef { get; set; }
    public TransactionEditorDialog? DialogRef { get; set; }
    public Func<IReadOnlyList<TransactionView>, IEnumerable<TransactionView>>? ClientFilter { get; set; }

    readonly ValidationRules _rules = new() { Required = true };
    public IEnumerable<TransactionView> GridData { get; private set; } = Array.Empty<TransactionView>();
    public IReadOnlyList<TransactionView> AllTransactions { get; private set; } = Array.Empty<TransactionView>();
    public DateTime StartDate { get; private set; }
    public DateTime EndDate { get; private set; }
    public Guid? CurrencyId { get; private set; }

    IReadOnlyList<CurrencyDto> _currencies = Array.Empty<CurrencyDto>();
    Guid? _departmentId;
    bool _departmentKeysLoaded;

    public List<object> Toolbaritems { get; private set; } =
    [
        new ItemModel { Text = "Ajouter", PrefixIcon = "e-add e-icons", TooltipText = "Ajouter", Id = "AddTransaction" },
        new ItemModel { Text = "Modifier", PrefixIcon = "e-edit e-icons", TooltipText = "Modifier", Id = "Edit", Disabled = true },
        new ItemModel { Text = "Supprimer", PrefixIcon = "e-delete e-icons", TooltipText = "Supprimer", Id = "Delete", Disabled = true },
        new ItemModel { Text = "Export Excel", PrefixIcon = "e-excelexport e-icons", TooltipText = "Export Excel", Id = "Grid_excelexport" },
        "Search"
    ];

    bool _loading = true;
    bool _hasLoaded;
    bool _readyNotified;
    bool _selectionToolbarInitialized;

    public static (DateTime Start, DateTime End) GetCalendarMonthBounds(DateTime reference)
    {
        var day = reference.Date;
        var start = new DateTime(day.Year, day.Month, 1, 0, 0, 0);
        var end = new DateTime(day.Year, day.Month, DateTime.DaysInMonth(day.Year, day.Month), 23, 59, 59);
        return (start, end);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender && !_readyNotified)
        {
            _readyNotified = true;
            await Ready.InvokeAsync();
        }

        if (TransactGridRef is not null && !_selectionToolbarInitialized)
        {
            _selectionToolbarInitialized = true;
            await TransactGridRef.EnableToolbarItemsAsync(["Edit", "Delete"], false);
        }
    }

    public async Task LoadTransactionsAsync(DateTime start, DateTime end, Guid? currencyId = null)
    {
        _loading = true;
        await InvokeAsync(StateHasChanged);

        StartDate = start;
        EndDate = end;
        CurrencyId = currencyId;

        await EnsureLookupsLoadedAsync();

        try
        {
            var response = await TransactionService.GetTransactionsAsync(start, end, currencyId, _departmentId);
            AllTransactions = response?.Data?.ToList() ?? [];
        }
        catch
        {
            AllTransactions = [];
        }

        _hasLoaded = true;
        _loading = false;
        await GridRefresh(ApplyClientFilter(AllTransactions));
    }

    IEnumerable<TransactionView> ApplyClientFilter(IReadOnlyList<TransactionView> rows) =>
        ClientFilter?.Invoke(rows) ?? rows.OrderByDescending(t => t.TransactionDate);

    async Task EnsureLookupsLoadedAsync()
    {
        if (_currencies.Count == 0)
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
        }

        if (DepartmentId is { } suppliedDepartmentId && suppliedDepartmentId != Guid.Empty)
        {
            _departmentId = suppliedDepartmentId;
            _departmentKeysLoaded = true;
            return;
        }

        if (_departmentKeysLoaded)
            return;

        try
        {
            var keys = await DepartmentService.GetChurchDepartmentKeysAsync();
            if (keys is { Success: true, Data: not null } && keys.Data.DepartmentId != Guid.Empty)
                _departmentId = keys.Data.DepartmentId;
        }
        catch
        {
            _departmentId = null;
        }
        finally
        {
            _departmentKeysLoaded = true;
        }
    }

    public async Task RefreshCurrenciesAsync()
    {
        _currencies = [];
        await EnsureLookupsLoadedAsync();
        StateHasChanged();
    }

    public string FormatRowAmount(TransactionView row) =>
        FinanceDisplaySupport.FormatAmount(row.Amount, ResolveSymbol(row.CurrencyId));

    public string CashflowCss(TransactionView row) =>
        FinanceDisplaySupport.CssClass(row.TransactionType);

    string? ResolveSymbol(Guid currencyId) =>
        _currencies.FirstOrDefault(c => c.Id == currencyId)?.Symbol;

    Task OnRowSelectChanged(RowSelectEventArgs<TransactionView> _) => RefreshToolbarFromSelectionAsync();

    Task OnRowDeselectChanged(RowDeselectEventArgs<TransactionView> _) => RefreshToolbarFromSelectionAsync();

    public async Task RefreshToolbarFromSelectionAsync()
    {
        if (TransactGridRef is null)
            return;

        var selected = await TransactGridRef.GetSelectedRecordsAsync();
        var count = selected.Count;
        if (count > 1)
            await SetSelectionToolbarAsync(editEnabled: false, deleteEnabled: true);
        else if (count == 0)
            await SetSelectionToolbarAsync(editEnabled: false, deleteEnabled: false);
        else
            await SetSelectionToolbarAsync(editEnabled: true, deleteEnabled: true);
    }

    public void DisableSelectionActions() =>
        _ = SetSelectionToolbarAsync(editEnabled: false, deleteEnabled: false);

    async Task SetSelectionToolbarAsync(bool editEnabled, bool deleteEnabled)
    {
        SetToolbarItemDisabled("Edit", !editEnabled);
        SetToolbarItemDisabled("Delete", !deleteEnabled);
        if (TransactGridRef is null)
            return;

        await TransactGridRef.EnableToolbarItemsAsync(["Edit"], editEnabled);
        await TransactGridRef.EnableToolbarItemsAsync(["Delete"], deleteEnabled);
    }

    void SetToolbarItemDisabled(string id, bool disabled)
    {
        var item = Toolbaritems.OfType<ItemModel>().FirstOrDefault(i => i.Id == id);
        if (item is null || item.Disabled == disabled)
            return;

        item.Disabled = disabled;
        Toolbaritems = [.. Toolbaritems];
    }

    public async Task ToolbarClickHandler(ClickEventArgs args)
    {
        if (TransactGridRef is null || args.Item is null)
            return;

        if (IsToolbarItem(args, "AddTransaction", "Ajouter"))
        {
            if (DialogRef is not null)
                await DialogRef.ShowAddDialog();
            return;
        }

        if (IsToolbarItem(args, "Grid_excelexport")
            || IsToolbarItem(args, "ExcelExport")
            || args.Item.Text?.Contains("Excel", StringComparison.OrdinalIgnoreCase) == true)
        {
            await TransactGridRef.ExportToExcelAsync();
            return;
        }

        var selectedRecords = await TransactGridRef.GetSelectedRecordsAsync();

        if (IsToolbarItem(args, "Edit", "Modifier"))
        {
            if (DialogRef is not null && selectedRecords.Count == 1)
                await DialogRef.ShowEditDialog(selectedRecords[0]);
        }
        else if (IsToolbarItem(args, "Delete", "Supprimer"))
        {
            if (DialogRef is not null && selectedRecords.Count > 0)
                await DialogRef.ShowAlertDialog(selectedRecords.ToList());
        }
    }

    static bool IsToolbarItem(ClickEventArgs args, string id, string? text = null)
    {
        var itemId = args.Item?.Id;
        if (!string.IsNullOrEmpty(itemId)
            && (itemId.Equals(id, StringComparison.OrdinalIgnoreCase)
                || itemId.EndsWith("_" + id, StringComparison.OrdinalIgnoreCase)))
            return true;

        return text is not null && string.Equals(args.Item?.Text, text, StringComparison.OrdinalIgnoreCase);
    }

    public async Task ReloadAsync()
    {
        if (StartDate == default || EndDate == default)
        {
            (StartDate, EndDate) = GetCalendarMonthBounds(DateTime.Today);
        }

        await LoadTransactionsAsync(StartDate, EndDate, CurrencyId);
        UpdateTotalBalance();
    }

    public async Task GridRefresh(IEnumerable<TransactionView> rows)
    {
        GridData = rows.ToList();
        await InvokeAsync(StateHasChanged);
        if (TransactGridRef is not null)
            await TransactGridRef.Refresh();
    }

    public void UpdateTotalBalance()
    {
        var commonData = GridData.ToList();
        if (commonData.Count == 0)
            return;

        var currencyIds = commonData.Select(s => s.CurrencyId).Distinct().ToList();
        if (currencyIds.Count != 1)
            return;

        var incomeSum = commonData.Where(s => FinanceDisplaySupport.IsIncome(s.TransactionType)).Sum(s => s.Amount);
        var expenseSum = commonData.Where(s => FinanceDisplaySupport.IsExpense(s.TransactionType)).Sum(s => s.Amount);
        _ = FormatBalance(incomeSum, expenseSum, ResolveSymbol(currencyIds[0]));
    }

    public static string FormatBalance(decimal incomeSum, decimal expenseSum, string? symbol = null)
    {
        var n = incomeSum - expenseSum;
        var sign = n < 0 ? "-" : "";
        n = Math.Abs(n);
        var body = FrenchDisplayFormat.Integer(n);
        return string.IsNullOrWhiteSpace(symbol)
            ? sign + "$" + body
            : sign + symbol + body;
    }

    public void Dispose() => TransactGridRef = null;
}
