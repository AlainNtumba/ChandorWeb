using ChandorProject.Shared.DTOs.ChurchProgram;

namespace ChandorAdmin.Data;

/// <summary>
/// Department schedule row. The all-day checkbox binds to <see cref="IsAllDay"/>.
/// The program API stores the resulting start and end times only.
/// </summary>
public sealed class DepartmentScheduleEvent : ChurchProgramDto
{
    public bool? IsAllDay { get; set; }

    public static DepartmentScheduleEvent From(ChurchProgramDto source, bool? isAllDay = null) =>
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
            IsAllDay = isAllDay ?? (source as DepartmentScheduleEvent)?.IsAllDay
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
            IsApproved = IsApproved,
            ProgramTypeId = ProgramTypeId,
            DepartmentId = DepartmentId,
            DepartmentTeamId = DepartmentTeamId
        };
}
