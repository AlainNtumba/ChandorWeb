using ChandorAdmin;
using ChandorAdmin.Configuration;
using ChandorAdmin.Services;
using ChandorAdmin.Services.Auth;
using ChandorAdmin.Data;
using ChandorAdmin.Interfaces.Api;
using ChandorAdmin.Interfaces.Auth;
using ChandorAdmin.Interfaces.ChurchAdmin;
using ChandorAdmin.Services.ChurchAdmin;
using ChandorAdmin.Services.Api;
using Syncfusion.Blazor.Popups;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.AspNetCore.Components.Authorization;
using Syncfusion.Blazor;
using System.Globalization;

Syncfusion.Licensing.SyncfusionLicenseProvider.RegisterLicense("Ngo9BigBOggjHTQxAR8/V1JHaF5cWWdCf1FpRmJGdld5fUVHYVZUTXxaS00DNHVRdkdlWXtednVVRWddWUN3V0dWYEo=");

// Interface entièrement en français : formats de date, nombres et textes Syncfusion.
var frenchCulture = new CultureInfo("fr-FR");
CultureInfo.DefaultThreadCurrentCulture = frenchCulture;
CultureInfo.DefaultThreadCurrentUICulture = frenchCulture;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.Configuration.AddJsonFile("appsettings.json", optional: true, reloadOnChange: false);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");
builder.Services.AddSyncfusionBlazor();
builder.Services.AddSingleton(typeof(ISyncfusionStringLocalizer), typeof(SyncfusionLocalizer));
builder.Services.AddScoped<SfDialogService>();
var chandorApiOptions = builder.Configuration
    .GetSection(ChandorApiOptions.SectionName)
    .Get<ChandorApiOptions>() ?? new ChandorApiOptions();
builder.Services.Configure<ChandorApiOptions>(options =>
{
    options.BaseUrl = chandorApiOptions.BaseUrl;
    options.VersionPathSegment = chandorApiOptions.VersionPathSegment;
});
builder.Services.Configure<AuthOptions>(builder.Configuration.GetSection(AuthOptions.SectionName));
builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<AuthenticationStateProvider, CustomAuthenticationStateProvider>();
builder.Services.AddScoped<InactivityMonitor>();

void ConfigureChandorBase(HttpClient client)
{
    client.BaseAddress = new Uri(chandorApiOptions.BaseUrl.TrimEnd('/') + "/");
    client.DefaultRequestHeaders.Add("Accept", "application/json");
}

builder.Services.AddHttpClient("ChandorApi", ConfigureChandorBase);
builder.Services.AddHttpClient("ChandorApi.Auth", ConfigureChandorBase);

builder.Services.AddScoped<AppNavigation>();
builder.Services.AddScoped<IAuthState, AuthState>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IUserPermissionService, UserPermissionService>();
builder.Services.AddScoped<ChandorApiHttp>();

builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<IAgeGroupService, AgeGroupService>();
builder.Services.AddScoped<IAppUserService, AppUserService>();
builder.Services.AddScoped<IAttendanceService, AttendanceService>();
builder.Services.AddScoped<IBibleVerseApiService, BibleVerseApiService>();
builder.Services.AddScoped<IChurchProgramService, ChurchProgramService>();
builder.Services.AddScoped<IChurchDirectoryService, ChurchDirectoryService>();
builder.Services.AddScoped<ChurchProgramPosterEditorState>();
builder.Services.AddScoped<CalendarDataAdaptor>();
builder.Services.AddScoped<DepartmentCalendarDataAdaptor>();
builder.Services.AddScoped<ICurrencyService, CurrencyService>();
builder.Services.AddScoped<IDepartmentService, DepartmentService>();
builder.Services.AddScoped<IDepartmentTeamService, DepartmentTeamService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IExpensesService, ExpensesService>();
builder.Services.AddScoped<IExpensesTypeService, ExpensesTypeService>();
builder.Services.AddScoped<IIncomeService, IncomeService>();
builder.Services.AddScoped<IIncomeTypeService, IncomeTypeService>();
builder.Services.AddScoped<IMemberActivityService, MemberActivityService>();
builder.Services.AddScoped<IMemberRoleService, MemberRoleService>();
builder.Services.AddScoped<IMemberService, MemberService>();
builder.Services.AddScoped<IMemberRequestService, MemberRequestService>();
builder.Services.AddScoped<IMemberTypeService, MemberTypeService>();
builder.Services.AddScoped<IMediaService, MediaService>();
builder.Services.AddScoped<IMinistryService, MinistryService>();
builder.Services.AddScoped<IMinistiesScheduleService, MinistiesScheduleService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IOutreachesService, OutreachesService>();
builder.Services.AddScoped<IProgramTypeService, ProgramTypeService>();
builder.Services.AddScoped<IRequestTypeService, RequestTypeService>();
builder.Services.AddScoped<ITelephoneService, TelephoneService>();
builder.Services.AddScoped<ITransactionCategoryService, TransactionCategoryService>();
builder.Services.AddScoped<ITransactionService, TransactionService>();
builder.Services.AddScoped<ITransactionTypeService, TransactionTypeService>();
builder.Services.AddScoped<IUserService, UserService>();

builder.Services.AddScoped<IChurchAdminDashboardService, ChurchAdminDashboardMockService>();

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });

await builder.Build().RunAsync();
