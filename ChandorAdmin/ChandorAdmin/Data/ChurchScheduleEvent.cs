using ChandorProject.Shared.DTOs.ChurchProgram;

namespace ChandorAdmin.Data;

/// <summary>
/// Church schedule row. The all-day checkbox binds to <see cref="IsAllDay"/>.
/// The program API stores the resulting start and end times only.
/// </summary>
public sealed class ChurchScheduleEvent : ChurchProgramDto
{
    public bool? IsAllDay { get; set; }

    public static ChurchScheduleEvent From(ChurchProgramDto source, bool? isAllDay = null) =>
        new()
        {
            Id = source.Id,
            StartTime = source.StartTime,
            EndTime = source.EndTime,
            Theme = source.Theme,
            Lieu = source.Lieu,
            Description = source.Description,
            RecurrenceRule = source.RecurrenceRule ?? "",
            RecurrenceException = source.RecurrenceException ?? "",
            PosterLink = source.PosterLink ?? "",
            VideoLink = source.VideoLink ?? "",
            IsApproved = source.IsApproved,
            ProgramTypeId = source.ProgramTypeId,
            DepartmentId = source.DepartmentId,
            DepartmentTeamId = source.DepartmentTeamId,
            IsAllDay = isAllDay
                ?? (source as ChurchScheduleEvent)?.IsAllDay
                ?? InferAllDay(source)
        };

    public ChurchProgramDto ToProgram() =>
        new()
        {
            Id = Id,
            StartTime = StartTime,
            EndTime = EndTime,
            Theme = Theme,
            Lieu = Lieu,
            Description = Description,
            RecurrenceRule = RecurrenceRule ?? "",
            RecurrenceException = RecurrenceException ?? "",
            PosterLink = PosterLink ?? "",
            VideoLink = VideoLink ?? "",
            IsApproved = true,
            ProgramTypeId = ProgramTypeId,
            DepartmentId = DepartmentId,
            DepartmentTeamId = DepartmentTeamId
        };

    public void ApplyAllDayBounds()
    {
        if (IsAllDay != true)
            return;

        StartTime = StartTime.Date;
        var endDate = EndTime.Date;
        if (endDate <= StartTime.Date)
            endDate = StartTime.Date.AddDays(1);
        EndTime = endDate;
    }

    private static bool InferAllDay(ChurchProgramDto source) =>
        source.StartTime.TimeOfDay == TimeSpan.Zero
        && source.EndTime.TimeOfDay == TimeSpan.Zero
        && source.EndTime.Date > source.StartTime.Date;
}
