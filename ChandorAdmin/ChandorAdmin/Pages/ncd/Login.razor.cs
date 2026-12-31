using ChandorAdmin.Configuration;
using ChandorAdmin.Interfaces.Auth;
using ChandorAdmin.Services;
using ChandorProject.Shared.DTOs.User;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

namespace ChandorAdmin.Pages.ncd;

public partial class Login
{
    [Inject] public AppNavigation AppNavigation { get; set; } = null!;
    [Inject] public IAuthService AuthService { get; set; } = null!;
    [Inject] public AuthenticationStateProvider AuthenticationStateProvider { get; set; } = null!;
    public LoginRequestDto User { get; set; } = new();
    public CustomFormValidator? FormValidator { get; set; }
    public Dictionary<string, List<string>> Errors { get; set; } = new();
    public string LoginForm { get; set; } = "login-form";
    public string ErrorMsg { get; set; } = string.Empty;
    public bool IsProcessing { get; set; } = false;
    public string Hint { get; set; } = DefaultHint;
    public bool HintIsSuccess { get; set; }

    private const string DefaultHint = "Saisissez votre nom d’utilisateur et mot de passe pour vous connecter";

    [SupplyParameterFromQuery(Name = "hint")]
    public string? HintFromQuery { get; set; }

    protected override async Task OnInitializedAsync()
    {
        var s = await AuthenticationStateProvider.GetAuthenticationStateAsync();
        if (s.User.Identity is { IsAuthenticated: true })
            AppNavigation.NavigateToHome();
    }

    protected override void OnParametersSet()
    {
        if (!string.IsNullOrWhiteSpace(HintFromQuery))
        {
            Hint = HintFromQuery;
            HintIsSuccess = true;
            return;
        }

        Hint = DefaultHint;
        HintIsSuccess = false;
    }

    public async Task AuthenticateUser()
    {
        ErrorMsg = "";
        Errors.Clear();
        FormValidator?.ClearFormErrors();

        if (string.IsNullOrEmpty(User.Username) || string.IsNullOrEmpty(User.Password))
        {
            ErrorMsg = "Identifiant ou mot de passe incorrect.";
            Errors.Add(nameof(User.Username), new List<string> { "" });
            Errors.Add(nameof(User.Password), new List<string> { "" });
            FormValidator?.DisplayFormErrors(Errors);
            StateHasChanged();
        }
        else
        {
            IsProcessing = true;

            var authUser = await AuthService.LoginAsync(User);

            IsProcessing = false;

            if (authUser != null)
            {
                if (authUser.Success)
                {
                    AppNavigation.NavigateToHome();
                }
                else
                {
                    ErrorMsg = authUser.Message is not null ? authUser.Message : "Échec de l’authentification.";
                    Errors.Add(nameof(User.Username), new List<string> { "" });
                    Errors.Add(nameof(User.Password), new List<string> { "" });
                    FormValidator?.DisplayFormErrors(Errors);
                    StateHasChanged();
                }
            }
            else
            {
                ErrorMsg = "Échec de l’authentification.";
                Errors.Add(nameof(User.Username), new List<string> { "" });
                Errors.Add(nameof(User.Password), new List<string> { "" });
                FormValidator?.DisplayFormErrors(Errors);
                StateHasChanged();
            }
        }
    }

    public void CaptureValidator(CustomFormValidator validator)
    {
        FormValidator = validator;
    }
}