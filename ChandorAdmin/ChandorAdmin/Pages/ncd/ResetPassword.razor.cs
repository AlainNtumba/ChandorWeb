using ChandorAdmin.Interfaces.Api;
using ChandorProject.Shared.DTOs.Member;
using Microsoft.AspNetCore.Components;

namespace ChandorAdmin.Pages.ncd;

public partial class ResetPassword
{
    [Parameter]
    public Guid SessionId { get; set; }

    [Inject]
    public IMemberService MemberService { get; set; } = null!;

    [Inject]
    public NavigationManager Navigation { get; set; } = null!;

    public ConfirmResetPasswordDto Request { get; set; } = new();

    public string StatusMessage { get; set; } = string.Empty;

    public bool StatusIsError { get; set; }

    public bool IsProcessing { get; set; }

    protected override void OnParametersSet()
    {
        Request.SessionId = SessionId;

        if (SessionId == Guid.Empty)
            Navigation.NavigateTo("forgot-password");
    }

    public async Task SubmitAsync()
    {
        StatusMessage = string.Empty;
        StatusIsError = false;
        Request.SessionId = SessionId;

        if (SessionId == Guid.Empty)
        {
            Navigation.NavigateTo("forgot-password");
            return;
        }

        IsProcessing = true;
        try
        {
            var response = await MemberService.ConfirmResetPasswordAsync(Request);
            if (response is { Success: true })
            {
                StatusIsError = false;
                StatusMessage = response.Message is { Length: > 0 } successMessage
                    ? successMessage
                    : "Votre mot de passe a été réinitialisé. Vous pouvez maintenant vous connecter.";
                StateHasChanged();
                await Task.Delay(2500);
                Navigation.NavigateTo("login");
                return;
            }

            StatusIsError = true;
            StatusMessage = response?.Message is { Length: > 0 } errorMessage
                ? errorMessage
                : "La réinitialisation du mot de passe a échoué. Veuillez recommencer.";
            StateHasChanged();
            await Task.Delay(2500);
            Navigation.NavigateTo("forgot-password");
        }
        finally
        {
            IsProcessing = false;
        }
    }
}
