using Microsoft.AspNetCore.Components;
using Syncfusion.Blazor.Schedule;
using Syncfusion.Blazor.DropDowns;
using ChandorProject.Shared.DTOs.ChurchProgram;

namespace ChandorAdmin.Pages.ncd;

public partial class ChurchCalendar
{
    [Inject] private ILogger<ChurchCalendar> Logger { get; set; } = default!;

    private string? _userMessage;
    private bool _isError;
    private string? _editorMessage;
    private string _editorTab = "INFORMATION";

    public View CurrentView { get; set; } = View.Month;
    public DateTime SelectedDate { get; set; } = DateTime.Today;

    // Form validation
    static readonly Dictionary<string, object> ValidationMessages = new() { { "regex", "Caractères spéciaux non autorisés dans ce champ" } };
    ValidationRules ValidationRules { get; set; } = new ValidationRules { Required = true };
    readonly ValidationRules LocationValidationRules = new ValidationRules { Required = true, RegexPattern = "^[A-Za-zÀ-ÖØ-öø-ÿ0-9\\-,()*+./&'’° ]{5,80}$", Messages = ValidationMessages };
    readonly ValidationRules DescriptionValidationRules = new ValidationRules { Required = true, MinLength = 5, MaxLength = 500 };

    // Recurrence rule options (human-readable label -> RRULE frequency value)
    private readonly List<RecurrenceOption> RecurrenceOptions = new()
    {
        new() { Label = "Aucune", Value = "" },
        new() { Label = "Journalier", Value = "FREQ=DAILY" },
        new() { Label = "Hebdomadaire", Value = "FREQ=WEEKLY" },
        new() { Label = "Mensuel (jour du mois)", Value = "FREQ=MONTHLY" },
        new() { Label = "Mensuel (jour de la semaine)", Value = "FREQ=MONTHLY;BYDAY=MO,TU,WE,TH,FR,SA,SU" },
        new() { Label = "Annuel", Value = "FREQ=YEARLY" },
        new() { Label = "Personnalisé…", Value = "CUSTOM" }
    };

    // Local property for the exception date picker (not in DTO)
    private DateTime? RecurrenceExceptionDate { get; set; }

    private string EditorTabClass(string tab) =>
        _editorTab == tab ? "church-program-editor__tab active" : "church-program-editor__tab";

    private void SelectEditorTab(string tab)
    {
        _editorTab = tab;
        _editorMessage = null;
    }

    private void OnSchedulePopupOpen(PopupOpenEventArgs<ChurchProgramDto> args)
    {
        if (args.Type != PopupType.Editor || args.Data is null)
            return;

        // Ensure StartTime and EndTime are valid (not DateTime.MinValue) for new events
        if (args.Data.StartTime == default)
            args.Data.StartTime = SelectedDate;
        if (args.Data.EndTime == default)
            args.Data.EndTime = SelectedDate.AddHours(1);

        // Initialize recurrence dropdown from existing rule
        var option = MapRuleToOption(args.Data.RecurrenceRule);
        // Binding is direct to program.RecurrenceRule, no need for separate variable

        // Initialize exception date from existing exception string (first date only)
        RecurrenceExceptionDate = ParseFirstExceptionDate(args.Data.RecurrenceException);

        _editorTab = "INFORMATION";
        _editorMessage = null;
        PosterEditor.Begin(args.Data);
    }

    private void OnRecurrenceChange(ChangeEventArgs<string, RecurrenceOption> args)
    {
        if (args.Value == "CUSTOM")
        {
            // Keep existing custom rule or allow manual entry
            return;
        }
    }

    private RecurrenceOption? MapRuleToOption(string? rule)
    {
        if (string.IsNullOrWhiteSpace(rule))
            return RecurrenceOptions.First(o => o.Value == "");
        
        // Try exact match first
        var exact = RecurrenceOptions.FirstOrDefault(o => o.Value == rule);
        if (exact != null)
            return exact;

        // Try partial match for common patterns
        if (rule.Contains("FREQ=DAILY", StringComparison.OrdinalIgnoreCase))
            return RecurrenceOptions.First(o => o.Value == "FREQ=DAILY");
        if (rule.Contains("FREQ=WEEKLY", StringComparison.OrdinalIgnoreCase))
            return RecurrenceOptions.First(o => o.Value == "FREQ=WEEKLY");
        if (rule.Contains("FREQ=MONTHLY", StringComparison.OrdinalIgnoreCase))
            return RecurrenceOptions.First(o => o.Value.StartsWith("FREQ=MONTHLY"));
        if (rule.Contains("FREQ=YEARLY", StringComparison.OrdinalIgnoreCase))
            return RecurrenceOptions.First(o => o.Value == "FREQ=YEARLY");

        return RecurrenceOptions.First(o => o.Value == "CUSTOM");
    }

    private DateTime? ParseFirstExceptionDate(string? exceptionString)
    {
        if (string.IsNullOrWhiteSpace(exceptionString))
            return null;

        // Try parsing first date from comma-separated list
        var parts = exceptionString.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length > 0 && DateTime.TryParse(parts[0], out var dt))
            return dt;

        return null;
    }

    private void SyncExceptionDateToString(ChurchProgramDto program)
    {
        if (RecurrenceExceptionDate.HasValue)
        {
            program.RecurrenceException = RecurrenceExceptionDate.Value.ToString("yyyyMMddTHHmmssZ");
        }
        else
        {
            program.RecurrenceException = "";
        }
    }

    private void OnSchedulePopupClose(PopupCloseEventArgs<ChurchProgramDto> args)
    {
        if (args.Type == PopupType.Editor && args.CurrentAction == CurrentAction.Cancel)
        {
            PosterEditor.Reset();
            _editorMessage = null;
            _editorTab = "INFORMATION";
        }
    }

    private void OnScheduleActionBegin(ActionEventArgs<ChurchProgramDto> args)
    {
        if (args.ActionType == ActionType.EventCreate && PosterEditor.SelectedPoster is null)
        {
            args.Cancel = true;
            _editorTab = "POSTER";
            _editorMessage = "L'affiche est obligatoire pour créer un programme.";
        }

        // Sync exception date to string field before save
        if (args.ActionType is ActionType.EventCreate or ActionType.EventChange)
        {
            var record = args.ActionType == ActionType.EventCreate 
                ? args.AddedRecords?.FirstOrDefault() 
                : args.ChangedRecords?.FirstOrDefault();
            if (record != null)
                SyncExceptionDateToString(record);
        }
    }

    private void OnScheduleActionFailure(ActionEventArgs<ChurchProgramDto> args)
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

    private void OnScheduleActionCompleted(ActionEventArgs<ChurchProgramDto> args)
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

    public class RecurrenceOption
    {
        public string Label { get; set; } = "";
        public string Value { get; set; } = "";
    }
}