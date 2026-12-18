using Microsoft.AspNetCore.Components;
using Syncfusion.Blazor.Schedule;
using ChandorAdmin.Data;

namespace ChandorAdmin.Pages.ncd;

public partial class ChurchCalendar
{
    [Inject] private ILogger<ChurchCalendar> Logger { get; set; } = default!;

    private string? _userMessage;
    private bool _isError;
    private string? _editorMessage;

    public View CurrentView { get; set; } = View.Month;
    public DateTime SelectedDate { get; set; } = DateTime.Today;

    // Form validation
    static readonly Dictionary<string, object> ValidationMessages = new() { { "regex", "Caractères spéciaux non autorisés dans ce champ" } };
    ValidationRules ValidationRules { get; set; } = new ValidationRules { Required = true };
    readonly ValidationRules LocationValidationRules = new ValidationRules { Required = true, RegexPattern = "^[A-Za-zÀ-ÖØ-öø-ÿ0-9\\-,()*+./&'’° ]{5,80}$", Messages = ValidationMessages };
    readonly ValidationRules DescriptionValidationRules = new ValidationRules { Required = true, MinLength = 5, MaxLength = 500 };

    private static bool IsChecked(ChangeEventArgs args) =>
        args.Value switch
        {
            bool value => value,
            string text => text is "true" or "on",
            _ => false
        };

    private static void SetAllDay(ChurchScheduleEvent program, bool allDay)
    {
        program.IsAllDay = allDay;
        if (!allDay)
            return;

        program.StartTime = program.StartTime.Date;
        if (program.EndTime.Date <= program.StartTime.Date)
            program.EndTime = program.StartTime.Date.AddDays(1);
        else
            program.EndTime = program.EndTime.Date;
    }

    private static void SetStartDate(ChurchScheduleEvent program, DateTime date)
    {
        program.StartTime = date.Date;
        if (program.EndTime.Date <= program.StartTime.Date)
            program.EndTime = program.StartTime.Date.AddDays(1);
    }

    private static void SetEndDate(ChurchScheduleEvent program, DateTime date)
    {
        var end = date.Date;
        program.EndTime = end <= program.StartTime.Date ? program.StartTime.Date.AddDays(1) : end;
    }

    private void OnSchedulePopupOpen(PopupOpenEventArgs<ChurchScheduleEvent> args)
    {
        if (args.Type != PopupType.Editor || args.Data is null)
            return;

        _editorMessage = null;
        PosterEditor.Begin(args.Data);
    }

    private void OnSchedulePopupClose(PopupCloseEventArgs<ChurchScheduleEvent> args)
    {
        if (args.Type == PopupType.Editor && args.CurrentAction == CurrentAction.Cancel)
        {
            PosterEditor.Reset();
            _editorMessage = null;
        }
    }

    private void OnScheduleActionFailure(ActionEventArgs<ChurchScheduleEvent> args)
    {
        var ex = args.Error;
        if (ex is not null)
            Logger.LogError(ex, "Calendar OnActionFailure. Action: {Action}", args.ActionType);
        _isError = true;
        _editorMessage = ex?.Message;
        _userMessage = ex?.Message
            ?? "Une erreur s'est produite sur le calendrier.";
        StateHasChanged();
    }

    private void OnScheduleActionCompleted(ActionEventArgs<ChurchScheduleEvent> args)
    {
        if (args.ActionType is ActionType.EventCreate or ActionType.EventChange or ActionType.EventRemove)
        {
            _isError = false;
            _userMessage = null;
            _editorMessage = null;
            PosterEditor.Reset();
            StateHasChanged();
        }
    }
}
