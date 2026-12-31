using ChandorAdmin.Interfaces.Api;
using ChandorProject.Shared.DTOs.Member;
using Microsoft.AspNetCore.Components;

namespace ChandorAdmin.Pages.ncd;

public partial class ResetPassword
{
    private const string DefaultHint =
        "Saisissez le code de récupération qui vous a été envoyé avec votre nouveau mot de passe.";

    private const string InvalidSecretCodeMessage = "Code secret invalide";

    [Parameter]
    public Guid SessionId { get; set; }

    [Inject]
    public IMemberService MemberService { get; set; } = null!;

    [Inject]
    public NavigationManager Navigation { get; set; } = null!;

    public ConfirmResetPasswordDto Request { get; set; } = new();

    public string Hint { get; set; } = DefaultHint;

    public bool HintIsError { get; set; }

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
        Hint = DefaultHint;
        HintIsError = false;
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
                var successMessage = response.Message is { Length: > 0 } message
                    ? message
                    : "Votre mot de passe a été réinitialisé. Vous pouvez maintenant vous connecter.";
                Navigation.NavigateTo($"login?hint={Uri.EscapeDataString(successMessage)}");
                return;
            }

            var errorMessage = response?.Message is { Length: > 0 } error
                ? error
                : "La réinitialisation du mot de passe a échoué. Veuillez recommencer.";

            if (IsInvalidSecretCode(errorMessage))
            {
                Hint = errorMessage;
                HintIsError = true;
                return;
            }

            Navigation.NavigateTo($"forgot-password?hint={Uri.EscapeDataString(errorMessage)}");
        }
        finally
        {
            IsProcessing = false;
        }
    }

    private static bool IsInvalidSecretCode(string message) =>
        string.Equals(message.Trim(), InvalidSecretCodeMessage, StringComparison.OrdinalIgnoreCase);
}
