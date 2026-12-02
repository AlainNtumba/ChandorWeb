using ChandorAdmin.Components.GlobalNotification;
using ChandorProject.Shared.DTOs.Member;
using Mapster;
using Syncfusion.Blazor.Grids;
using Syncfusion.Blazor.Navigations;

namespace ChandorAdmin.Components.Member;

public partial class MemberGridPanel
{
    public IEnumerable<MemberDetailsDto> GridData { get; set; } = Array.Empty<MemberDetailsDto>();
    public IReadOnlyList<MemberDetailsDto> AllMembers { get; private set; } = Array.Empty<MemberDetailsDto>();
    public SfGrid<MemberDetailsDto>? MemberGridRef { get; set; }
    public MemberEditorDialog? DialogRef { get; set; }
    public MemberFilterSidebar? FilterRef { get; set; }
    public NotificationDialog? NotificationRef { get; set; }

    public List<ItemModel> Toolbaritems { get; } =
    [
        new ItemModel { Text = "Modifier", PrefixIcon = "e-edit e-icons", TooltipText = "Modifier", Id = "Edit", Disabled = true },
        new ItemModel { Text = "Supprimer", PrefixIcon = "e-delete e-icons", TooltipText = "Supprimer", Id = "Delete", Disabled = true },
        new ItemModel { Text = "Export Excel", PrefixIcon = "e-excelexport e-icons", TooltipText = "Export Excel", Id = "Grid_excelexport" }
    ];

    bool _renderGrid;

    readonly ValidationRules _rules = new() { Required = true };

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await base.OnAfterRenderAsync(firstRender);
            await InvokeAsync(async () =>
            {
                await Task.Delay(1);
                _renderGrid = true;
                StateHasChanged();
            });
        }
    }

    public async Task LoadData()
    {
        try
        {
            var detailsTask = srv.GetMembersAsync();
            var membersTask = srv.GetAllMembersAsync();
            await Task.WhenAll(detailsTask, membersTask);
            var details = await detailsTask;
            var members = await membersTask;
            if (details is { Success: true, Data: not null })
            {
                var imageByMemberId = members is { Success: true, Data: not null }
                    ? members.Data.ToDictionary(member => member.Id)
                    : new Dictionary<Guid, MemberDto>();
                var rows = details.Data.ToList();
                foreach (var row in rows)
                {
                    if (!imageByMemberId.TryGetValue(row.Id, out var member))
                        continue;
                    row.ProfileImageKey = member.ProfileImageKey;
                    row.ProfileImageUrl = member.ProfileImageUrl;
                }
                AllMembers = rows;
            }
            else
                AllMembers = [];
        }
        catch
        {
            AllMembers = [];
        }

        GridRefresh(FilterRef?.RefreshData() ?? AllMembers);
        if (FilterRef is not null)
            await FilterRef.RebuildFilterListsAsync();
        StateHasChanged();
    }

    public async Task<MemberDto?> AddMember(NewMemberDto member)
    {
        var insert = await srv.AddSimpleMemberAsync(member);

        string responseMessage = string.Empty;
        string responseType = string.Empty;
        string responseHeader = string.Empty;

        if (insert is not null && NotificationRef is not null)
        {
            var status = insert.Success ? "Success" : "Error";
            var message = insert.Success ? insert.Message : $"Une erreur s’est produite lors de l’ajout du membre.\nErreur : {insert.Message}";
            var checkedMsg = string.IsNullOrWhiteSpace(message) ? string.Empty : message;
            responseHeader = status;
            responseType = status;
            responseMessage = insert.Success ? $"Le membre {member.Name} a été ajouté avec succès." : checkedMsg;

            await NotificationRef.Notify(responseMessage, responseType, responseHeader);

            await LoadData();

            StateHasChanged();
        }

        return insert is { Success: true, Data: not null } ? insert.Data : null;
    }

    public async Task<MemberDto?> EditMember(UpdateMemberDto member)
    {
        var edit = await srv.UpdateMemberAsync(member);

        string responseMessage = string.Empty;
        string responseType = string.Empty;
        string responseHeader = string.Empty;

        if (edit is not null && NotificationRef is not null)
        {
            var editMem = edit.Data;
            var status = edit.Success ? "Success" : "Error";
            var message = edit.Success ? edit.Message : $"Une erreur s’est produite lors de la mise à jour du membre.\nErreur : {edit.Message}";
            var checkedMsg = string.IsNullOrWhiteSpace(message) ? string.Empty : message;
            responseHeader = status;
            responseType = status;
            responseMessage = edit.Success ? $"Le membre {member.Name} a été mis à jour avec succès." : checkedMsg;

            await NotificationRef.Notify(responseMessage, responseType, responseHeader);
            await LoadData();
        }

        return edit is { Success: true, Data: not null } ? edit.Data : null;
    }

    public async Task DeleteMember(MemberDetailsDto member)
    {
        var delete = await srv.DeleteMemberAsync(member.Id);

        string responseMessage = string.Empty;
        string responseType = string.Empty;
        string responseHeader = string.Empty;

        if (delete is not null && NotificationRef is not null)
        {
            var status = delete.Success ? "Success" : "Error";
            var message = delete.Success ? delete.Message : $"Une erreur s’est produite lors de la suppression du membre.\nErreur : {delete.Message}";
            var checkedMsg = string.IsNullOrWhiteSpace(message) ? string.Empty : message;
            responseHeader = status;
            responseType = status;
            responseMessage = delete.Success ? $"Le membre {member.Name} a été supprimé avec succès." : checkedMsg;

            await NotificationRef.Notify(responseMessage, responseType, responseHeader);

            await LoadData();
        }
    }

    public async Task SearchAsync(string? value) => await (MemberGridRef?.SearchAsync(value ?? string.Empty) ?? Task.CompletedTask);

    public void GridRefresh(IEnumerable<MemberDetailsDto> rows)
    {
        GridData = rows;
        StateHasChanged();
    }

    public async Task ToolbarClickHandler(ClickEventArgs args)
    {
        if (MemberGridRef is null)
            return;

        if (string.Equals(args.Item.Id, "Grid_excelexport", StringComparison.OrdinalIgnoreCase)
            || args.Item.Text?.Contains("Excel", StringComparison.OrdinalIgnoreCase) == true)
        {
            await MemberGridRef.ExportToExcelAsync();
            return;
        }

        var selectedRecords = await MemberGridRef.GetSelectedRecordsAsync();

        if (args.Item.Id == "Edit" && DialogRef is not null)
        {
            if (selectedRecords.Count == 1) 
                await DialogRef.ShowEditDialog(GetMemberDto(selectedRecords[0]));
        }
        else if (args.Item.Id == "Delete" && NotificationRef is not null)
        {
            //await DialogRef.ShowAlertDialog(selectedRecords.ToList());
            NotificationRef.NotificationHeader = "Avertissement";
            NotificationRef.NotificationType = "Warning";
            NotificationRef.NotificationMessage = "Voulez-vous vraiment supprimer le membre sélectionné ?";
            var confirm = await NotificationRef.ShowAlertDialog();

            var member = selectedRecords.FirstOrDefault();

            if (member != null && confirm)
                await DeleteMember(member);
        }
    }

    Task OnRowSelectChanged(RowSelectEventArgs<MemberDetailsDto> _) => RefreshToolbarFromSelectionAsync();

    Task OnRowDeselectChanged(RowDeselectEventArgs<MemberDetailsDto> _) => RefreshToolbarFromSelectionAsync();

    public async Task RefreshToolbarFromSelectionAsync()
    {
        if (MemberGridRef is null)
            return;

        var selected = await MemberGridRef.GetSelectedRecordsAsync();
        var count = selected.Count;
        if (count > 1)
        {
            Toolbaritems[0].Disabled = true;
            Toolbaritems[1].Disabled = false;
        }
        else if (count == 0)
        {
            Toolbaritems[0].Disabled = true;
            Toolbaritems[1].Disabled = true;
        }
        else
        {
            Toolbaritems[0].Disabled = false;
            Toolbaritems[1].Disabled = false;
        }
    }

    public void Dispose() => MemberGridRef = null;

    private MemberDto GetMemberDto(MemberDetailsDto member)
    {
        return new MemberDto
        {
            Id = member.Id,
            Username = member.Username,
            Name = member.Name,
            Surname = member.Surname,
            Postname = member.Postname,
            Birthday = member.Birthday,
            Gender = member.Gender,
            Country = member.Country,
            Town = member.Town,
            Suburb = member.Suburb,
            Address = member.Address,
            Note = member.Note,
            AgeGroupId = member.AgeGroupId,
            MemberTypeId = member.MemberTypeId,
            ProfileImageKey = member.ProfileImageKey,
            ProfileImageUrl = member.ProfileImageUrl,
        };
    }

    private string GetProfileImageUrl(string value)
    {
        if (Uri.TryCreate(value, UriKind.Absolute, out var absolute))
            return absolute.ToString();
        var configuredBase = new Uri(ApiOptions.Value.BaseUrl.TrimEnd('/') + "/");
        var origin = new Uri(configuredBase.GetLeftPart(UriPartial.Authority) + "/");
        return new Uri(origin, value.TrimStart('/')).ToString();
    }

    private static string GetInitials(string? name, string? surname)
    {
        var first = string.IsNullOrWhiteSpace(name) ? null : name.Trim()[0].ToString();
        var second = string.IsNullOrWhiteSpace(surname) ? null : surname.Trim()[0].ToString();
        var initials = string.Concat(first, second).ToUpperInvariant();
        return initials.Length > 0 ? initials : "?";
    }
}
