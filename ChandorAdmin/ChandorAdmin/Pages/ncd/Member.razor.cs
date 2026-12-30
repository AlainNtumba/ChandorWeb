using ChandorAdmin.Components.GlobalNotification;
using ChandorAdmin.Components.Member;
using ChandorAdmin.Components.Member.Management;
using ChandorAdmin.Interfaces.Api;
using ChandorProject.Shared.DTOs.Member;
using ChandorProject.Shared.DTOs.MemberType;
using Microsoft.AspNetCore.Components;

namespace ChandorAdmin.Pages.ncd;

public partial class Member
{
    [Inject] IMemberTypeService MemberTypeService { get; set; } = null!;
    [Inject] IAgeGroupService AgeGroupService { get; set; } = null!;

    MemberGridPanel? _gridRef;
    MemberEditorDialog? _dialogRef;
    NotificationDialog? _notificationRef;
    MemberTypeGridPanel? _memberTypePanel;
    MemberRoleGridPanel? _memberRolePanel;
    AgeGroupGridPanel? _ageGroupPanel;

    readonly List<FilterOption> _genderFilterItems =
    [
        new FilterOption { Text = "Tous", Value = "All" },
        new FilterOption { Text = "Femme", Value = "Female" },
        new FilterOption { Text = "Homme", Value = "Male" }
    ];

    List<MemberTypeDto> _memberTypes = [];
    List<FilterOption> _ageGroupFilterItems = [new FilterOption { Text = "Tous", Value = "All" }];
    Guid _selectedMemberTypeId = Guid.Empty;
    string _genderFilter = "All";
    string _ageGroupFilter = "All";
    int _selectedTab;
    bool _isDataLoaded;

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

        _gridRef.NotificationRef = _notificationRef;
        _gridRef.ClientFilter = FilterMembers;
        await _gridRef.LoadData();
    }

    async Task OnMembersLoadedAsync()
    {
        await ReloadFilterSourcesAsync(resetAgeGroupFilter: true);
        await ApplyFiltersAsync();
        await InvokeAsync(StateHasChanged);
    }

    async Task LoadAsync()
    {
        await ReloadFilterSourcesAsync(resetAgeGroupFilter: true);
        _isDataLoaded = true;
        await InvokeAsync(StateHasChanged);
    }

    async Task ReloadFilterSourcesAsync(bool resetAgeGroupFilter)
    {
        await LoadMemberTypesAsync();
        await LoadAgeGroupsAsync(resetAgeGroupFilter);
    }

    async Task LoadMemberTypesAsync()
    {
        var types = new List<MemberTypeDto> { new() { Id = Guid.Empty, Name = "Tous" } };

        try
        {
            var response = await MemberTypeService.GetAllMemberTypesAsync();
            if (response is { Success: true, Data: not null })
            {
                types.AddRange(response.Data
                    .Where(t => !string.IsNullOrWhiteSpace(t.Name))
                    .OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase));
            }
        }
        catch
        {
        }

        _memberTypes = types;
        if (_memberTypes.All(t => t.Id != _selectedMemberTypeId))
            _selectedMemberTypeId = Guid.Empty;
    }

    async Task LoadAgeGroupsAsync(bool resetSelection)
    {
        var items = new List<FilterOption> { new() { Text = "Tous", Value = "All" } };

        try
        {
            var response = await AgeGroupService.GetAllAgeGroupsAsync();
            if (response is { Success: true, Data: not null })
            {
                items.AddRange(response.Data
                    .Where(a => !string.IsNullOrWhiteSpace(a.GroupName))
                    .OrderBy(a => a.FromAge)
                    .Select(a => a.GroupName)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Select(name => new FilterOption { Text = name, Value = name }));
            }
        }
        catch
        {
        }

        _ageGroupFilterItems = items;
        if (resetSelection || _ageGroupFilterItems.All(item => item.Value != _ageGroupFilter))
            _ageGroupFilter = "All";
    }

    async Task OnMemberTypeFilterChanged(Guid value)
    {
        _selectedMemberTypeId = value;
        await ApplyFiltersAsync();
    }

    async Task OnGenderFilterChanged(string value)
    {
        _genderFilter = string.IsNullOrEmpty(value) ? "All" : value;
        await ApplyFiltersAsync();
    }

    async Task OnAgeGroupFilterChanged(string value)
    {
        _ageGroupFilter = string.IsNullOrEmpty(value) ? "All" : value;
        await ApplyFiltersAsync();
    }

    async Task OnMemberTypesChangedAsync()
    {
        await LoadMemberTypesAsync();
        if (_gridRef is not null)
            await _gridRef.LoadData();
        await ApplyFiltersAsync();
        await InvokeAsync(StateHasChanged);
    }

    async Task OnAgeGroupsChangedAsync()
    {
        await LoadAgeGroupsAsync(resetSelection: true);
        if (_gridRef is not null)
            await _gridRef.LoadData();
        await ApplyFiltersAsync();
        await InvokeAsync(StateHasChanged);
    }

    async Task ApplyFiltersAsync()
    {
        if (_gridRef is null)
            return;

        await _gridRef.GridRefresh(FilterMembers(_gridRef.AllMembers));
    }

    IEnumerable<MemberDetailsDto> FilterMembers(IReadOnlyList<MemberDetailsDto> rows)
    {
        IEnumerable<MemberDetailsDto> query = rows;

        if (_genderFilter == "Female")
            query = query.Where(m => !m.Gender);
        else if (_genderFilter == "Male")
            query = query.Where(m => m.Gender);

        if (!string.Equals(_ageGroupFilter, "All", StringComparison.OrdinalIgnoreCase))
            query = query.Where(m => string.Equals(m.AgeGroup, _ageGroupFilter, StringComparison.OrdinalIgnoreCase));

        if (_selectedMemberTypeId != Guid.Empty)
        {
            var memberTypeName = _memberTypes.FirstOrDefault(t => t.Id == _selectedMemberTypeId)?.Name;
            if (!string.IsNullOrWhiteSpace(memberTypeName))
                query = query.Where(m => string.Equals(m.MemberType, memberTypeName, StringComparison.OrdinalIgnoreCase));
        }

        return query.ToList();
    }

    public void Dispose()
    {
        _gridRef = null;
        _dialogRef = null;
        _notificationRef = null;
        _memberTypePanel = null;
        _memberRolePanel = null;
        _ageGroupPanel = null;
        _isDataLoaded = false;
    }

    public sealed class FilterOption
    {
        public string Text { get; set; } = "";
        public string Value { get; set; } = "";
    }
}
