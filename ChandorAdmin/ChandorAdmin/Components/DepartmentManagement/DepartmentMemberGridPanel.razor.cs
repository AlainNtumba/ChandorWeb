using ChandorAdmin.Components.GlobalNotification;
using ChandorAdmin.Interfaces.Auth;
using ChandorAdmin.Services.Auth;
using ChandorProject.Shared.DTOs.Member;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Syncfusion.Blazor.Grids;
using Syncfusion.Blazor.Navigations;

namespace ChandorAdmin.Components.DepartmentManagement;

public partial class DepartmentMemberGridPanel
{
    [Parameter] public Guid DepartmentId { get; set; }

    [Parameter] public string DepartmentName { get; set; } = string.Empty;

    [Parameter] public EventCallback Ready { get; set; }

    [Parameter] public EventCallback Loaded { get; set; }

    [Inject] IUserPermissionService UserPermissionService { get; set; } = null!;

    [Inject] IJSRuntime JS { get; set; } = null!;

    public IEnumerable<MemberDto> GridData { get; set; } = Array.Empty<MemberDto>();
    public IReadOnlyList<MemberDto> AllMembers { get; private set; } = Array.Empty<MemberDto>();
    public SfGrid<MemberDto>? MemberGridRef { get; set; }
    public DepartmentMemberAddDialog? DialogRef { get; set; }
    public NotificationDialog? NotificationRef { get; set; }
    public Func<IReadOnlyList<MemberDto>, IEnumerable<MemberDto>>? ClientFilter { get; set; }

    public List<object> Toolbaritems { get; private set; } =
    [
        new ItemModel { Text = "Export Excel", PrefixIcon = "e-excelexport e-icons", TooltipText = "Export Excel", Id = "Grid_excelexport" },
        "Search"
    ];

    bool _loading = true;
    bool _hasLoaded;
    bool _readyNotified;
    bool _selectionToolbarInitialized;
    bool _canAdd;
    bool _canDelete;
    Guid _loadedDepartmentId;
    string? _lastSearch;
    IJSObjectReference? _searchModule;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender && !_readyNotified)
        {
            _readyNotified = true;
            await Ready.InvokeAsync();
        }

        if (MemberGridRef is not null && !_selectionToolbarInitialized)
        {
            _selectionToolbarInitialized = true;
            if (_canDelete)
                await MemberGridRef.EnableToolbarItemsAsync(["Delete"], false);
        }

        if (MemberGridRef is not null)
            await ApplySearchPlaceholderAsync();
    }

    protected override async Task OnParametersSetAsync()
    {
        if (DepartmentId == Guid.Empty || DepartmentId == _loadedDepartmentId)
            return;

        if (_hasLoaded)
            await LoadData();
    }

    public async Task LoadData()
    {
        if (DepartmentId == Guid.Empty)
        {
            AllMembers = [];
            _hasLoaded = true;
            _loading = false;
            await GridRefresh(AllMembers);
            return;
        }

        _loading = true;
        await InvokeAsync(StateHasChanged);

        try
        {
            await AccessControlAsync();
            var data = await srv.GetDepartmentMembersAsync(DepartmentId);
            if (data is { Success: true, Data: not null })
                AllMembers = data.Data.ToList();
            else
                AllMembers = [];
        }
        catch
        {
            AllMembers = [];
        }

        _loadedDepartmentId = DepartmentId;
        _hasLoaded = true;
        _loading = false;
        await GridRefresh(ApplyClientFilter(AllMembers));

        if (!string.IsNullOrWhiteSpace(_lastSearch))
            await SearchAsync(_lastSearch);

        await Loaded.InvokeAsync();
    }

    IEnumerable<MemberDto> ApplyClientFilter(IReadOnlyList<MemberDto> rows) =>
        ClientFilter?.Invoke(rows) ?? rows;

    async Task AccessControlAsync()
    {
        _canAdd = await UserPermissionService.HasAnyPermissionAsync(
            DepartmentPermissionCodes.MemberCreate(DepartmentId),
            DepartmentPermissionCodes.MemberAdmin(DepartmentId));

        _canDelete = await UserPermissionService.HasPermissionAsync(
            DepartmentPermissionCodes.MemberDelete(DepartmentId));

        var items = new List<object>();
        if (_canAdd)
            items.Add(new ItemModel { Text = "Ajouter", PrefixIcon = "e-add e-icons", TooltipText = "Ajouter", Id = "AddMember" });
        if (_canDelete)
            items.Add(new ItemModel { Text = "Retirer", PrefixIcon = "e-delete e-icons", TooltipText = "Retirer", Id = "Delete", Disabled = true });
        items.Add(new ItemModel { Text = "Export Excel", PrefixIcon = "e-excelexport e-icons", TooltipText = "Export Excel", Id = "Grid_excelexport" });
        items.Add("Search");
        Toolbaritems = items;
    }

    public async Task RemoveMember(MemberDto member)
    {
        if (!await UserPermissionService.HasPermissionAsync(DepartmentPermissionCodes.MemberDelete(DepartmentId)))
            return;

        var delete = await srv.RemoveDepartmentMemberAsync(DepartmentId, member.Id);

        if (delete is not null && NotificationRef is not null)
        {
            var status = delete.Success ? "Success" : "Error";
            var message = delete.Success
                ? delete.Message
                : $"Une erreur s’est produite lors du retrait du membre.\nErreur : {delete.Message}";
            var checkedMsg = string.IsNullOrWhiteSpace(message) ? string.Empty : message;
            var responseMessage = delete.Success
                ? $"Le membre {member.Name} a été retiré du département avec succès."
                : checkedMsg;

            await NotificationRef.Notify(responseMessage, status, status);

            if (delete.Success)
                await LoadData();
        }
    }

    public async Task SearchAsync(string? value)
    {
        _lastSearch = value;
        await (MemberGridRef?.SearchAsync(value ?? string.Empty) ?? Task.CompletedTask);
    }

    public async Task GridRefresh(IEnumerable<MemberDto> rows)
    {
        GridData = rows.ToList();
        await InvokeAsync(StateHasChanged);
        if (MemberGridRef is not null)
            await MemberGridRef.Refresh();
    }

    public async Task ToolbarClickHandler(ClickEventArgs args)
    {
        if (MemberGridRef is null || args.Item is null)
            return;

        if (IsToolbarItem(args, "AddMember", "Ajouter"))
        {
            if (!await UserPermissionService.HasAnyPermissionAsync(
                    DepartmentPermissionCodes.MemberCreate(DepartmentId),
                    DepartmentPermissionCodes.MemberAdmin(DepartmentId)))
                return;

            if (DialogRef is not null)
                await DialogRef.ShowAddDialog(DepartmentId);
            return;
        }

        if (IsToolbarItem(args, "Grid_excelexport")
            || IsToolbarItem(args, "ExcelExport")
            || args.Item.Text?.Contains("Excel", StringComparison.OrdinalIgnoreCase) == true)
        {
            ExcelExportProperties prop = new();
            prop.FileName = string.Concat("Membre du département_", DepartmentName, "_.xlsx");
            await MemberGridRef.ExportToExcelAsync(prop);
            return;
        }

        if (!IsToolbarItem(args, "Delete", "Retirer") || NotificationRef is null)
            return;

        if (!await UserPermissionService.HasPermissionAsync(DepartmentPermissionCodes.MemberDelete(DepartmentId)))
            return;

        var selectedRecords = await MemberGridRef.GetSelectedRecordsAsync();
        NotificationRef.NotificationHeader = "Avertissement";
        NotificationRef.NotificationType = "Warning";
        NotificationRef.NotificationMessage = "Voulez-vous vraiment retirer le membre sélectionné de ce département ?";
        var confirm = await NotificationRef.ShowAlertDialog();

        var member = selectedRecords.FirstOrDefault();
        if (member != null && confirm)
            await RemoveMember(member);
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

    Task OnRowSelectChanged(RowSelectEventArgs<MemberDto> _) => RefreshToolbarFromSelectionAsync();

    Task OnRowDeselectChanged(RowDeselectEventArgs<MemberDto> _) => RefreshToolbarFromSelectionAsync();

    public async Task RefreshToolbarFromSelectionAsync()
    {
        if (MemberGridRef is null || !_canDelete)
            return;

        var selected = await MemberGridRef.GetSelectedRecordsAsync();
        var enabled = selected.Count > 0;
        SetToolbarItemDisabled("Delete", !enabled);
        await MemberGridRef.EnableToolbarItemsAsync(["Delete"], enabled);
        await ApplySearchPlaceholderAsync();
    }

    void SetToolbarItemDisabled(string id, bool disabled)
    {
        var item = Toolbaritems.OfType<ItemModel>().FirstOrDefault(i => i.Id == id);
        if (item is null || item.Disabled == disabled)
            return;

        item.Disabled = disabled;
        Toolbaritems = [.. Toolbaritems];
    }

    async Task ApplySearchPlaceholderAsync()
    {
        try
        {
            _searchModule ??= await JS.InvokeAsync<IJSObjectReference>("import", "./js/member-grid.js");
            await _searchModule.InvokeVoidAsync("setSearchPlaceholder", "departmentMembersGrid", "Recherche...");
        }
        catch
        {
        }
    }

    public void Dispose()
    {
        MemberGridRef = null;
        if (_searchModule is not null)
            _ = _searchModule.DisposeAsync();
    }
}
