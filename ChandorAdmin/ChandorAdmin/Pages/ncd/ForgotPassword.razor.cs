using ChandorAdmin.Interfaces.Api;
using ChandorProject.Shared.DTOs.Member;
using Microsoft.AspNetCore.Components;

namespace ChandorAdmin.Pages.ncd;

public partial class ForgotPassword
{
    private const string DefaultHint =
        "Saisissez votre nom d'utilisateur pour recevoir les instructions de réinitialisation.";

    [Inject]
    public IMemberService MemberService { get; set; } = null!;

    [Inject]
    public NavigationManager Navigation { get; set; } = null!;

    [SupplyParameterFromQuery(Name = "hint")]
    public string? HintFromQuery { get; set; }

    public RequestResetPasswordDto Request { get; set; } = new()
    {
        Email = null,
        PhoneNumber = null
    };

    public string Hint { get; set; } = DefaultHint;

    public bool HintIsError { get; set; }

    public string StatusMessage { get; set; } = string.Empty;

    public bool StatusIsError { get; set; }

    public bool IsProcessing { get; set; }

    private bool _hintFromQuery;

    protected override void OnParametersSet()
    {
        if (!string.IsNullOrWhiteSpace(HintFromQuery))
        {
            Hint = HintFromQuery;
            HintIsError = true;
            _hintFromQuery = true;
            return;
        }

        if (_hintFromQuery)
        {
            Hint = DefaultHint;
            HintIsError = false;
            _hintFromQuery = false;
        }
    }

    public async Task SubmitAsync()
    {
        StatusMessage = string.Empty;
        StatusIsError = false;
        Hint = DefaultHint;
        HintIsError = false;
        _hintFromQuery = false;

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

            HintIsError = true;
            Hint = response?.Message is { Length: > 0 } m
                ? m
                : "Nous n’avons pas pu traiter cette demande. Veuillez réessayer plus tard.";
        }
        finally
        {
            IsProcessing = false;
        }
    }
}
