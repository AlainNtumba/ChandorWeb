using ChandorAdmin.Configuration;
using ChandorAdmin.Interfaces.Api;
using ChandorAdmin.Models.Member;
using ChandorProject.Shared.DTOs.AgeGroup;
using ChandorProject.Shared.DTOs.Member;
using ChandorProject.Shared.DTOs.MemberType;
using Syncfusion.Blazor.Popups;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Options;
using Microsoft.JSInterop;

namespace ChandorAdmin.Components.Member;

public partial class MemberEditorDialog
{
    private const long MaximumSourceProfileImageSize = 20 * 1024 * 1024;
    private const long MaximumProfileImageSize = 5 * 1024 * 1024;
    private const long TargetProfileImageSize = 200 * 1024;
    private const int MaximumProfileImageDimension = 1024;

    [Inject] private IMemberService MemberService { get; set; } = default!;
    [Inject] private IOptions<ChandorApiOptions> ApiOptions { get; set; } = default!;
    [Inject] private IJSRuntime JS { get; set; } = default!;

    [Parameter] public EventCallback<MemberDto> ProfileSaved { get; set; }

    public MemberGridPanel? ContentRef { get; set; }
    SfDialog? _memberDialog;
    CustomFormValidator? _customFormValidator;
    MemberDto? _selectedRecord;
    MemberDto _editModel = new();
    List<MemberDto> _gridSelectedRecords = new();
    IEnumerable<AgeGroupDto> _ageGroups = Array.Empty<AgeGroupDto>();
    IEnumerable<MemberTypeDto> _memberTypes = Array.Empty<MemberTypeDto>();

    bool _isAdd;
    bool _isProfile;
    bool _createNewDialog;
    bool _pendingDialogShow;
    bool _isSaving;
    bool _isOptimizingProfileImage;
    bool _deleteProfileImage;
    int _profileInputKey;
    string _buttonContent = "Ajouter";
    string _dialogHeader = "";
    string _formId = "Member";
    string? _email1;
    string? _email2;
    string? _phone1;
    string? _phone2;
    string? _existingProfileImageUrl;
    string? _profileError;
    string? _saveError;
    MemberProfileImageUpload? _selectedProfileImage;

    List<Gender> _genders = [];

    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();

        _genders = [new Gender { Name = "Femme", Sex = false }, new Gender { Name = "Homme", Sex = true }];

        var types = await _typeServ.GetAllMemberTypesAsync();

        var groups = await _ageServ.GetAllAgeGroupsAsync();

        if (types != null && types.Success && types.Data != null) _memberTypes = types.Data.OrderBy(t => t.Name);

        if (groups != null && groups.Success && groups.Data != null) _ageGroups = groups.Data.OrderBy(a => a.FromAge);
    }

    public async Task ShowEditDialog(MemberDto selected)
    {
        _isAdd = false;
        _isProfile = false;
        var fullMember = await MemberService.GetMemberAsync(selected.Id);
        _selectedRecord = fullMember is { Success: true, Data: not null }
            ? fullMember.Data
            : selected;
        var hadShell = _createNewDialog;

        OnCreate();

        if (!hadShell)
        {
            _createNewDialog = true;
            _pendingDialogShow = true;
            StateHasChanged();
            return;
        }

        StateHasChanged();
        await Task.Yield();
        if (_memberDialog is not null)
            await _memberDialog.ShowAsync();
    }

    public async Task ShowProfileDialog(MemberDto selected)
    {
        _isAdd = false;
        _isProfile = true;
        var fullMember = await MemberService.GetMemberAsync(selected.Id);
        _selectedRecord = fullMember is { Success: true, Data: not null }
            ? fullMember.Data
            : selected;
        var hadShell = _createNewDialog;

        OnCreate();

        if (!hadShell)
        {
            _createNewDialog = true;
            _pendingDialogShow = true;
            StateHasChanged();
            return;
        }

        StateHasChanged();
        await Task.Yield();
        if (_memberDialog is not null)
            await _memberDialog.ShowAsync();
    }

    public async Task ShowAddDialog()
    {
        _isAdd = true;
        _isProfile = false;
        var hadShell = _createNewDialog;

        OnCreate();

        if (!hadShell)
        {
            _createNewDialog = true;
            _pendingDialogShow = true;
            StateHasChanged();
            return;
        }

        StateHasChanged();
        await Task.Yield();
        if (_memberDialog is not null)
            await _memberDialog.ShowAsync();
    }

    async Task OnClickCancel()
    {
        _customFormValidator?.ClearFormErrors();
        ResetPendingProfileImage();
        if (_createNewDialog && _memberDialog is not null)
            await _memberDialog.HideAsync();
    }

    void UpdateAddDialog()
    {
        _dialogHeader = "Nouveau membre";
        _buttonContent = "Ajouter";
        _editModel = new();
        _email1 = null;
        _email2 = null;
        _phone1 = null;
        _phone2 = null;
        _existingProfileImageUrl = null;
        _saveError = null;
        ResetPendingProfileImage();
    }

    void UpdateEditDialog()
    {
        _dialogHeader = _isProfile ? "Modifier mon profil." : "Modifier le membre";
        _buttonContent = "Enregistrer";
        _saveError = null;
        if (_selectedRecord is null)
            return;

        _editModel.Id = _selectedRecord.Id;
        _editModel.Username = _selectedRecord.Username;
        _editModel.Name = _selectedRecord.Name;
        _editModel.Surname = _selectedRecord.Surname;
        _editModel.Postname = _selectedRecord.Postname;
        _editModel.Birthday = _selectedRecord.Birthday;
        _editModel.Gender = _selectedRecord.Gender;
        _editModel.Country = _selectedRecord.Country;
        _editModel.Town = _selectedRecord.Town;
        _editModel.Suburb = _selectedRecord.Suburb;
        _editModel.Address = _selectedRecord.Address;
        _editModel.Note = _selectedRecord.Note;
        _editModel.AgeGroupId = _selectedRecord.AgeGroupId;
        _editModel.MemberTypeId = _selectedRecord.MemberTypeId;
        _email1 = _selectedRecord.Emails.ElementAtOrDefault(0);
        _email2 = _selectedRecord.Emails.ElementAtOrDefault(1);
        _phone1 = _selectedRecord.PhoneNumbers.ElementAtOrDefault(0);
        _phone2 = _selectedRecord.PhoneNumbers.ElementAtOrDefault(1);
        _existingProfileImageUrl = _selectedRecord.ProfileImageUrl;
        ResetPendingProfileImage(keepExistingUrl: true);
    }

    void OnCreate()
    {
        if (_isAdd)
            UpdateAddDialog();
        else
            UpdateEditDialog();
    }

    async Task OnValidSubmitAsync()
    {
        if (_isSaving)
            return;

        _customFormValidator?.ClearFormErrors();
        _profileError = null;
        _saveError = null;

        if (_editModel is null)
            return;

        if (!_isProfile && ContentRef is null)
            return;

        _isSaving = true;
        try
        {
            MemberDto? savedMember;
            if (_isAdd)
            {
                savedMember = await ContentRef!.AddMember(SetNewMember());
                if (savedMember is null)
                    return;

                _editModel.Id = savedMember.Id;
                _isAdd = false;
                _buttonContent = "Enregistrer";
                _dialogHeader = "Modifier le membre";
            }
            else if (_isProfile)
            {
                savedMember = await SaveProfileAsync();
                if (savedMember is null)
                    return;
            }
            else
            {
                savedMember = await ContentRef!.EditMember(SetEditMember());
                if (savedMember is null)
                    return;
            }

            if (!await ApplyPendingProfileImageAsync(savedMember.Id))
                return;

            if (_isProfile)
                await ProfileSaved.InvokeAsync(savedMember);
            else if (ContentRef is not null)
                await ContentRef.LoadData();

            if (_memberDialog is not null)
                await _memberDialog.HideAsync();
        }
        finally
        {
            _isSaving = false;
        }
    }

    async Task<MemberDto?> SaveProfileAsync()
    {
        var update = SetEditMember();
        if (_selectedRecord is not null)
            update.Username = _selectedRecord.Username;

        var response = await MemberService.UpdateMemberAsync(update);
        if (response is { Success: true, Data: not null })
            return response.Data;

        _saveError = FormatApiError(response, "Impossible d’enregistrer le profil.");
        return null;
    }

    NewMemberDto SetNewMember()
    {
        var newMember = new NewMemberDto
        {
            Username = _editModel.Username,
            Name = _editModel.Name,
            Surname = _editModel.Surname,
            Postname = _editModel.Postname,
            Birthday = _editModel.Birthday,
            Gender = _editModel.Gender,
            Country = _editModel.Country,
            Town = _editModel.Town,
            Suburb = _editModel.Suburb,
            Address = _editModel.Address,
            Note = _editModel.Note,
            AgeGroupId = _editModel.AgeGroupId,
            MemberTypeId = _editModel.MemberTypeId,
            UserId = null,
            Email1 = NullIfWhiteSpace(_email1),
            Email2 = NullIfWhiteSpace(_email2),
            NumPhone1 = NullIfWhiteSpace(_phone1),
            NumPhone2 = NullIfWhiteSpace(_phone2),
        };

        return newMember;
    }

    UpdateMemberDto SetEditMember()
    {
        var member = new UpdateMemberDto
        {
            Id = _editModel.Id,
            Username = _editModel.Username,
            Name = _editModel.Name,
            Surname = _editModel.Surname,
            Postname = _editModel.Postname,
            Birthday = _editModel.Birthday,
            Gender = _editModel.Gender,
            Country = _editModel.Country,
            Town = _editModel.Town,
            Suburb = _editModel.Suburb,
            Address = _editModel.Address,
            Note = _editModel.Note,
            AgeGroupId = _editModel.AgeGroupId,
            MemberTypeId = _editModel.MemberTypeId,
            Email1 = NullIfWhiteSpace(_email1),
            Email2 = NullIfWhiteSpace(_email2),
            NumPhone1 = NullIfWhiteSpace(_phone1),
            NumPhone2 = NullIfWhiteSpace(_phone2),
        };

        return member;
    }

    private string? ProfilePreviewUrl
    {
        get
        {
            if (_selectedProfileImage is { } selected)
                return $"data:{selected.ContentType};base64,{Convert.ToBase64String(selected.Content)}";
            return !_deleteProfileImage && !string.IsNullOrWhiteSpace(_existingProfileImageUrl)
                ? GetProfileImageUrl(_existingProfileImageUrl)
                : null;
        }
    }

    private bool HasExistingProfileImage => !string.IsNullOrWhiteSpace(_existingProfileImageUrl);
    private bool HasVisibleProfileImage => _selectedProfileImage is not null || (HasExistingProfileImage && !_deleteProfileImage);

    private string MemberInitials
    {
        get
        {
            var first = string.IsNullOrWhiteSpace(_editModel.Name) ? null : _editModel.Name.Trim()[0].ToString();
            var second = string.IsNullOrWhiteSpace(_editModel.Surname) ? null : _editModel.Surname.Trim()[0].ToString();
            return string.Concat(first, second).ToUpperInvariant() is { Length: > 0 } initials ? initials : "?";
        }
    }

    private async Task OnProfileImageSelectedAsync(InputFileChangeEventArgs args)
    {
        if (_isOptimizingProfileImage)
            return;

        _profileError = null;
        var file = args.File;
        if (file.Size <= 0)
        {
            _profileError = "Le fichier sélectionné est vide.";
            return;
        }
        if (file.Size > MaximumSourceProfileImageSize)
        {
            _profileError = "La photo source ne peut pas dépasser 20 Mo.";
            return;
        }

        try
        {
            await using var source = file.OpenReadStream(MaximumSourceProfileImageSize);
            using var destination = new MemoryStream((int)file.Size);
            await source.CopyToAsync(destination);
            var content = destination.ToArray();
            var contentType = DetectImageContentType(content);
            if (contentType is null)
            {
                _profileError = "Sélectionnez une image JPEG, PNG ou WebP valide.";
                return;
            }

            _isOptimizingProfileImage = true;
            StateHasChanged();

            var sourceDataUrl = $"data:{contentType};base64,{Convert.ToBase64String(content)}";
            var optimized = await JS.InvokeAsync<CompressedImageResult>(
                "chandorImageCompression.compress",
                sourceDataUrl,
                TargetProfileImageSize,
                MaximumProfileImageDimension);

            var optimizedContent = Convert.FromBase64String(optimized.Base64);
            var useOptimizedImage = optimizedContent.Length < content.Length;
            var selectedContent = useOptimizedImage ? optimizedContent : content;
            var selectedContentType = useOptimizedImage ? optimized.ContentType : contentType;
            var selectedFileName = useOptimizedImage
                ? CreateOptimizedFileName(file.Name, selectedContentType)
                : file.Name;

            if (selectedContent.Length > MaximumProfileImageSize)
            {
                _profileError = "La photo optimisée dépasse encore la limite de 5 Mo.";
                return;
            }

            _selectedProfileImage = new MemberProfileImageUpload(
                selectedFileName,
                selectedContentType,
                selectedContent);
            _deleteProfileImage = false;
        }
        catch (IOException)
        {
            _profileError = "Impossible de lire la photo sélectionnée.";
        }
        catch (JSException)
        {
            _profileError = "Impossible de compresser la photo sélectionnée.";
        }
        catch (FormatException)
        {
            _profileError = "Le résultat de la compression de la photo est invalide.";
        }
        finally
        {
            _isOptimizingProfileImage = false;
        }
    }

    private static string CreateOptimizedFileName(string originalFileName, string contentType)
    {
        var baseName = Path.GetFileNameWithoutExtension(originalFileName);
        var extension = contentType.Equals("image/png", StringComparison.OrdinalIgnoreCase)
            ? ".png"
            : contentType.Equals("image/jpeg", StringComparison.OrdinalIgnoreCase)
                ? ".jpg"
                : ".webp";
        return $"{baseName}-optimized{extension}";
    }

    private void RemoveSelectedProfileImage()
    {
        _selectedProfileImage = null;
        _profileError = null;
        _profileInputKey++;
    }

    private void MarkProfileImageForDeletion()
    {
        _selectedProfileImage = null;
        _deleteProfileImage = true;
        _profileError = null;
    }

    private void CancelProfileImageDeletion() => _deleteProfileImage = false;

    private async Task<bool> ApplyPendingProfileImageAsync(Guid memberId)
    {
        if (_selectedProfileImage is { } selected)
        {
            var response = await MemberService.UploadProfileImageAsync(memberId, selected);
            if (response is null || !response.Success)
            {
                _profileError = FormatApiError(response, "Impossible d’enregistrer la photo de profil.");
                return false;
            }
            _existingProfileImageUrl = response.Data?.ProfileImageUrl;
        }
        else if (_deleteProfileImage)
        {
            var response = await MemberService.DeleteProfileImageAsync(memberId);
            if (response is null || !response.Success)
            {
                _profileError = FormatApiError(response, "Impossible de supprimer la photo de profil.");
                return false;
            }
            _existingProfileImageUrl = null;
        }

        ResetPendingProfileImage(keepExistingUrl: true);
        return true;
    }

    private void ResetPendingProfileImage(bool keepExistingUrl = false)
    {
        _selectedProfileImage = null;
        _deleteProfileImage = false;
        _profileError = null;
        _profileInputKey++;
        if (!keepExistingUrl)
            _existingProfileImageUrl = null;
    }

    private static string? DetectImageContentType(ReadOnlySpan<byte> content)
    {
        if (content.Length >= 3 && content[0] == 0xFF && content[1] == 0xD8 && content[2] == 0xFF)
            return "image/jpeg";
        ReadOnlySpan<byte> png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        if (content.Length >= png.Length && content[..png.Length].SequenceEqual(png))
            return "image/png";
        if (content.Length >= 12 && content[..4].SequenceEqual("RIFF"u8) && content.Slice(8, 4).SequenceEqual("WEBP"u8))
            return "image/webp";
        return null;
    }

    private static string? NullIfWhiteSpace(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private string GetProfileImageUrl(string value)
    {
        if (Uri.TryCreate(value, UriKind.Absolute, out var absolute))
            return absolute.ToString();
        var configuredBase = new Uri(ApiOptions.Value.BaseUrl.TrimEnd('/') + "/");
        var origin = new Uri(configuredBase.GetLeftPart(UriPartial.Authority) + "/");
        return new Uri(origin, value.TrimStart('/')).ToString();
    }

    private static string FormatApiError<T>(ChandorProject.Shared.Models.DataResponse<T>? response, string fallback)
    {
        if (response is null)
            return fallback;
        var detail = string.Join(" ", (response.Error ?? []).Where(value => !string.IsNullOrWhiteSpace(value))!);
        return string.IsNullOrWhiteSpace(detail)
            ? response.Message ?? fallback
            : $"{response.Message ?? fallback} {detail}";
    }

    public async Task ShowAlertDialog(List<MemberDto> selectedRecords)
    {
        _gridSelectedRecords = selectedRecords;
        var confirm = await DialogService.ConfirmAsync(
            "Voulez-vous vraiment supprimer le ou les membres sélectionnés ?",
            "Supprimer",
            new DialogOptions
            {
                ShowCloseIcon = true,
                Width = "40%",
                PrimaryButtonOptions = new DialogButtonOptions { Content = "Oui" },
                CancelButtonOptions = new DialogButtonOptions { Content = "Non" }
            });

        if (!confirm || ContentRef is null)
            return;

        await OnClickDeleteAsync();
        ContentRef.DisableSelectionActions();
        StateHasChanged();
    }

    async Task OnClickDeleteAsync()
    {
        if (ContentRef is null)
            return;

        var ids = _gridSelectedRecords.Select(s => s.Id).ToList();
        //ContentRef.RemoveRecord(ids);
        //ContentRef.UpdateTotalBalance();
        await ContentRef.RefreshToolbarFromSelectionAsync();
    }

    private class Gender
    {
        public bool Sex { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    private sealed class CompressedImageResult
    {
        public CompressedImageResult()
        {
        }

        public string Base64 { get; set; } = string.Empty;
        public string ContentType { get; set; } = "image/webp";
        public long Size { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
    }
}
