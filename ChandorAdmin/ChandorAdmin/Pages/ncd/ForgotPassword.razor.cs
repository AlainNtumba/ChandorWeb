using ChandorAdmin.Interfaces.Api;
using ChandorProject.Shared.DTOs.Member;
using Microsoft.AspNetCore.Components;

namespace ChandorAdmin.Pages.ncd;

public partial class ForgotPassword
{
    [Inject]
    public IMemberService MemberService { get; set; } = null!;

    [Inject]
    public NavigationManager Navigation { get; set; } = null!;

    public RequestResetPasswordDto Request { get; set; } = new()
    {
        Email = null,
        PhoneNumber = null
    };

    public string StatusMessage { get; set; } = string.Empty;

    public bool StatusIsError { get; set; }

    public bool IsProcessing { get; set; }

    public async Task SubmitAsync()
    {
        StatusMessage = string.Empty;
        StatusIsError = false;

        var hasEmail = !string.IsNullOrWhiteSpace(Request.Email);
        var hasPhone = !string.IsNullOrWhiteSpace(Request.PhoneNumber);
        if (hasEmail == hasPhone)
        {
            StatusIsError = true;
            StatusMessage = hasEmail
                ? "Veuillez saisir soit une adresse e-mail, soit un numéro de téléphone."
                : "Veuillez saisir une adresse e-mail ou un numéro de téléphone.";
            return;
        }

        if (hasEmail)
            Request.PhoneNumber = null;
        else
            Request.Email = null;

        IsProcessing = true;
        try
        {
            var response = await MemberService.RequestResetPasswordAsync(Request);
            if (response is { Success: true, Data.SessionId: var sessionId } && sessionId != Guid.Empty)
            {
                Navigation.NavigateTo($"reset-password/{sessionId:D}");
                return;
            }

            StatusIsError = true;
            StatusMessage = response?.Message is { Length: > 0 } m
                ? m
                : "Nous n’avons pas pu traiter cette demande. Veuillez réessayer plus tard.";
        }
        finally
        {
            IsProcessing = false;
        }
    }
}
