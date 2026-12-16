using ChandorAdmin.Helpers;
using ChandorAdmin.Interfaces.Api;
using ChandorAdmin.Services;
using ChandorProject.Shared.DTOs.ChurchProgram;
using ChandorProject.Shared.Models;
using Syncfusion.Blazor;
using Syncfusion.Blazor.Data;
using System.Text.Json;

namespace ChandorAdmin.Data;

public sealed class CalendarDataAdaptor(
    IChurchProgramService churchPrograms,
    IDepartmentService _departmentService,
    IProgramTypeService programTypeService,
    ChurchProgramPosterEditorState posterEditor,
    ILogger<CalendarDataAdaptor> logger) : DataAdaptor
{
    private static readonly JsonSerializerOptions JsonOptions = ApiDateTimeFormatter.JsonOptions;

    /// <summary>Extra buffer so periodic queries include the edited occurrence.</summary>
    private static readonly TimeSpan MergeQueryPadding = TimeSpan.FromDays(14);

    public override async Task<object> ReadAsync(DataManagerRequest dataManagerRequest, string? key = null)
    {
        await Task.Delay(100);

        var (start, end) = TryGetRange(dataManagerRequest);
        start = ApiDateTimeFormatter.ToApiDateTime(start);
        end = ApiDateTimeFormatter.ToApiDateTime(end);

        var response = await churchPrograms.GetPeriodicCongregationProgramsAsync(start, end).ConfigureAwait(false);

        if (response is not null && !response.Success)
        {
            logger.LogWarning("Calendar read failed: {Message}. Errors: {Errors}", response.Message, FormatApiErrors(response));
            throw new InvalidOperationException(string.IsNullOrWhiteSpace(response.Message)
                ? "Impossible de charger le calendrier."
                : response.Message!);
        }

        var data = (response?.Data ?? []).Select(static item => ChurchScheduleEvent.From(item)).ToList();

        return dataManagerRequest.RequiresCounts
            ? new DataResult { Result = data, Count = data.Count }
            : data;
    }

    public override async Task<object> InsertAsync(DataManager dm, object data, string key)
    {
        await Task.Delay(100);

        var item = CoerceToEvent(data);
        return await CreateCongregationEventAsync(item).ConfigureAwait(false);
    }

    public override async Task<object> UpdateAsync(DataManager dm, object data, string keyField, string key)
    {
        await Task.Delay(100); 

        var item = CoerceToEvent(data);

        if (item.Id == Guid.Empty && !string.IsNullOrWhiteSpace(key) && Guid.TryParse(key, out var keyId))
            item.Id = keyId;
        if (item.Id == Guid.Empty)
        {
            logger.LogError("Update rejected: event Id is empty after coercion. Key: {Key}, keyField: {KeyField}.", key, keyField);
            
            throw new InvalidOperationException("Identifiant d’événement manquant : impossible d’enregistrer les modifications.");
        }

        item.IsApproved = true;
        item.ApplyAllDayBounds();
        item.RecurrenceRule = item.RecurrenceRule ?? "";

        item.RecurrenceException = item.RecurrenceException ?? "";
        ApiDateTimeFormatter.Normalize(item);

        var response = await churchPrograms.UpdateProgramAsync(item.ToProgram()).ConfigureAwait(false);

        ThrowIfApiFailed(response);

        if (response?.Data is null)
        {
            logger.LogError("Update program returned success but null data. Id: {Id}", item.Id);
            throw new InvalidOperationException("Le serveur n'a pas renvoyé l'événement mis à jour.");
        }

        var saved = response.Data;
        await ApplyPosterChangeAfterUpdateAsync(saved).ConfigureAwait(false);
        posterEditor.Reset();
        return ChurchScheduleEvent.From(saved, item.IsAllDay);
    }

    public override async Task<object> BatchUpdateAsync(DataManager dataManager, object changedRecords, object addedRecords, object deletedRecords, string primaryColumnName, string key, int? dropIndex)
    {
        // Delete
        var deletedItems = AsEvents(deletedRecords);
        if (deletedItems.Count > 0)
        {
            foreach (var item in deletedItems)
            {
                await churchPrograms.DeleteProgramAsync(item.Id).ConfigureAwait(false);
            }
        }

        // Add
        var addedItems = AsEvents(addedRecords);
        if (addedItems.Count > 0)
        {
            var created = new List<ChurchScheduleEvent>(addedItems.Count);
            foreach (var item in addedItems)
                created.Add(await CreateCongregationEventAsync(item).ConfigureAwait(false));

            return created;
        }

        // Update
        var updatedItems = AsEvents(changedRecords);
        if (updatedItems.Count > 0)
        {
            foreach (var data in updatedItems)
            {
                data.IsApproved = true;
                data.ApplyAllDayBounds();
                data.RecurrenceException = data.RecurrenceException ?? "";
                data.RecurrenceRule = data.RecurrenceRule ?? "";
                var item = CoerceToEvent(data);
                ApiDateTimeFormatter.Normalize(item);
                var response = await churchPrograms.UpdateProgramAsync(item.ToProgram()).ConfigureAwait(false);
                ThrowIfApiFailed(response);
                if (response?.Data is null)
                    throw new InvalidOperationException("Le serveur n'a pas renvoyé l'événement mis à jour.");
                await ApplyPosterChangeAfterUpdateAsync(response.Data).ConfigureAwait(false);
                posterEditor.Reset();
            }

            return updatedItems;
        }

        return null!;
    }

    public override async Task<object> RemoveAsync(DataManager dm, object data, string keyField, string key)
    {
        var id = TryGetId(data, keyField, key);
        if (id == Guid.Empty)
        {
            logger.LogError(
                "Delete rejected: could not resolve event id. keyField: {KeyField}, key: {Key}, dataType: {Type}",
                keyField, key, data?.GetType().FullName ?? "null");
            throw new InvalidOperationException("Identifiant d’événement introuvable : suppression impossible.");
        }

        var response = await churchPrograms.DeleteProgramAsync((Guid)id).ConfigureAwait(false);
        ThrowIfApiFailed(response);
        return true;
    }

    private async Task<ChurchScheduleEvent> CreateCongregationEventAsync(ChurchScheduleEvent item)
    {
        item.IsApproved = true;
        item.ApplyAllDayBounds();
        item.RecurrenceRule ??= "";
        item.RecurrenceException ??= "";
        ApiDateTimeFormatter.Normalize(item);

        var keys = await ResolveCongregationKeysAsync().ConfigureAwait(false);
        var poster = posterEditor.SelectedPoster;
        DataResponse<ChurchProgramDto>? response;
        if (poster is not null)
        {
            var dto = ToCongregationDto(item, keys);
            ApiDateTimeFormatter.Normalize(dto);
            response = await churchPrograms.CreateCongregationProgramAsync(dto, poster).ConfigureAwait(false);
        }
        else
        {
            var dto = ToNewProgramDto(item, keys);
            ApiDateTimeFormatter.Normalize(dto);
            response = await churchPrograms.AddCongregationProgramAsync(dto).ConfigureAwait(false);
        }

        ThrowIfApiFailed(response);
        if (response?.Data is null)
        {
            logger.LogError("Add congregation program returned success but null data.");
            throw new InvalidOperationException("Le serveur n'a pas renvoyé l'événement créé.");
        }

        var created = response.Data;
        if (poster is null && !string.IsNullOrWhiteSpace(item.VideoLink))
        {
            created.VideoLink = item.VideoLink;
            created.IsApproved = true;
            var videoResponse = await churchPrograms.UpdateProgramAsync(created).ConfigureAwait(false);
            ThrowIfApiFailed(videoResponse);
            if (videoResponse?.Data is null)
            {
                throw new InvalidOperationException(
                    "Le programme a été créé, mais le lien vidéo n’a pas pu être enregistré.");
            }

            created = videoResponse.Data;
        }

        posterEditor.Reset();
        return ChurchScheduleEvent.From(created, item.IsAllDay);
    }

    private async Task<CongregationKeys> ResolveCongregationKeysAsync()
    {
        var keys = await _departmentService.GetChurchDepartmentKeysAsync().ConfigureAwait(false);
        ThrowIfApiFailed(keys);
        if (keys?.Data is null)
        {
            logger.LogError("Church department keys returned success but null data.");
            throw new InvalidOperationException("Le serveur n’a pas renvoyé les identifiants requis.");
        }

        var types = await programTypeService.GetAllProgramTypesAsync().ConfigureAwait(false);
        ThrowIfApiFailed(types);

        var congregation = types?.Data?.FirstOrDefault(type =>
            string.Equals(type.Name, "Congrégation", StringComparison.OrdinalIgnoreCase));
        if (congregation is null || congregation.Id == Guid.Empty)
        {
            logger.LogError("Program type 'Congrégation' was not found.");
            throw new InvalidOperationException("Le type de programme Congrégation est introuvable.");
        }

        return new CongregationKeys(keys.Data.DepartmentId, keys.Data.DepartmentTeamId, congregation.Id);
    }

    private static CongregationProgramDto ToCongregationDto(ChurchScheduleEvent item, CongregationKeys keys) =>
        new()
        {
            StartTime = item.StartTime,
            EndTime = item.EndTime,
            Theme = item.Theme,
            Lieu = item.Lieu,
            Description = item.Description,
            RecurrenceRule = item.RecurrenceRule ?? "",
            RecurrenceException = item.RecurrenceException ?? "",
            PosterLink = item.PosterLink ?? "",
            VideoLink = item.VideoLink ?? "",
            IsApproved = true,
            ProgramTypeId = keys.ProgramTypeId,
            DepartmentId = keys.DepartmentId,
            DepartmentTeamId = keys.DepartmentTeamId
        };

    private static NewChurchProgramDto ToNewProgramDto(ChurchScheduleEvent item, CongregationKeys keys) =>
        new()
        {
            StartTime = item.StartTime,
            EndTime = item.EndTime,
            Theme = item.Theme,
            Lieu = item.Lieu,
            Description = item.Description,
            RecurrenceRule = item.RecurrenceRule ?? "",
            RecurrenceException = item.RecurrenceException ?? "",
            PosterLink = "",
            IsApproved = true,
            ProgramTypeId = keys.ProgramTypeId,
            DepartmentId = keys.DepartmentId,
            DepartmentTeamId = keys.DepartmentTeamId
        };

    private readonly record struct CongregationKeys(Guid DepartmentId, Guid DepartmentTeamId, Guid ProgramTypeId);

    private async Task ApplyPosterChangeAfterUpdateAsync(ChurchProgramDto program)
    {
        if (posterEditor.SelectedPoster is { } poster)
        {
            var posterResponse = await churchPrograms
                .AddOrReplacePosterAsync(program.Id, poster)
                .ConfigureAwait(false);
            if (posterResponse is null || !posterResponse.Success)
            {
                throw new InvalidOperationException(
                    "Le programme a été modifié, mais la nouvelle affiche n’a pas pu être enregistrée. Vous pouvez réessayer l’envoi de l’affiche.");
            }

            program.PosterLink = posterResponse.Data?.PosterLink ?? program.PosterLink;
        }
        else if (posterEditor.DeleteExistingPoster)
        {
            var deleteResponse = await churchPrograms.DeletePosterAsync(program.Id).ConfigureAwait(false);
            if (deleteResponse is null || !deleteResponse.Success)
            {
                throw new InvalidOperationException(
                    "Le programme a été modifié, mais l’affiche n’a pas pu être supprimée. Vous pouvez réessayer la suppression.");
            }

            program.PosterLink = string.Empty;
        }
    }

    private static void ThrowIfApiFailed<T>(DataResponse<T>? response)
    {
        if (response is not null && response.Success)
            return;

        if (response is null)
        {
            throw new InvalidOperationException(
                "Aucune réponse du serveur (connectivité, session ou format de réponse inattendu).");
        }

        var message = string.IsNullOrWhiteSpace(response.Message)
            ? "L'opération a échoué."
            : response.Message;
        var detail = string.Join(" ", (response.Error ?? []).Where(s => !string.IsNullOrWhiteSpace(s))!);
        if (!string.IsNullOrEmpty(detail))
            message = $"{message} {detail}";

        throw new InvalidOperationException(message);
    }

    private static string FormatApiErrors<T>(DataResponse<T> response)
    {
        if (response.Error is null)
            return string.Empty;
        return string.Join(" | ", response.Error.Where(s => !string.IsNullOrWhiteSpace(s))!);
    }

    private static (DateTime start, DateTime end) TryGetRange(DataManagerRequest dm)
    {
        if (dm.Params is IDictionary<string, object> p)
        {
            var start = TryGetDateTime(p, "StartDate") ?? TryGetDateTime(p, "startDate") ?? TryGetDateTime(p, "StartTime");
            var end = TryGetDateTime(p, "EndDate") ?? TryGetDateTime(p, "endDate") ?? TryGetDateTime(p, "EndTime");
            if (start is { } s && end is { } e)
                return (s, e);
        }

        var now = DateTime.UtcNow;
        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var monthEnd = monthStart.AddMonths(1).AddTicks(-1);
        return (monthStart, monthEnd);
    }

    private static DateTime? TryGetDateTime(IDictionary<string, object> p, string name)
    {
        if (!p.TryGetValue(name, out var v) || v is null)
            return null;

        return ApiDateTimeFormatter.TryParse(v, out var parsed) ? parsed : null;
    }

    private static List<ChurchScheduleEvent> AsEvents(object? records)
    {
        if (records is IEnumerable<ChurchScheduleEvent> events)
            return events.ToList();

        if (records is IEnumerable<ChurchProgramDto> programs)
            return programs.Select(static item => ChurchScheduleEvent.From(item)).ToList();

        return [];
    }

    private static ChurchScheduleEvent CoerceToEvent(object data)
    {
        if (data is ChurchScheduleEvent scheduleEvent)
            return scheduleEvent;

        if (data is ChurchProgramDto program)
            return ChurchScheduleEvent.From(program);

        return CoerceTo<ChurchScheduleEvent>(data);
    }

    private static T CoerceTo<T>(object data) where T : new()
    {
        if (data is T t)
            return t;

        var json = JsonSerializer.Serialize(data, JsonOptions);
        return JsonSerializer.Deserialize<T>(json, JsonOptions) ?? new T();
    }

    private static Guid TryGetId(object? data, string keyField, string? key)
    {
        if (data is Guid g)
            return g;

        if (data is string s && Guid.TryParse(s, out var fromString))
            return fromString;

        if (!string.IsNullOrWhiteSpace(key) && Guid.TryParse(key, out var fromKey))
            return fromKey;

        if (data is ChurchProgramDto dto && dto.Id != Guid.Empty)
            return dto.Id;

        try
        {
            if (data is null)
                return Guid.Empty;

            var json = JsonSerializer.Serialize(data, JsonOptions);
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind == JsonValueKind.Object
                && TryGetGuidFromJsonObject(doc.RootElement, keyField, out var fromJson))
                return fromJson;
        }
        catch
        {
            // Malformed payload — leave empty so caller can throw a clear error.
        }

        return Guid.Empty;
    }

    private static bool TryGetGuidFromJsonObject(JsonElement obj, string? keyField, out Guid id)
    {
        id = Guid.Empty;
        if (obj.ValueKind != JsonValueKind.Object)
            return false;

        var tryNames = new[] { keyField, "Id", "id", "ID" };
        foreach (var n in tryNames)
        {
            if (string.IsNullOrEmpty(n))
                continue;
            if (obj.TryGetProperty(n, out var el) && el.ValueKind == JsonValueKind.String && Guid.TryParse(el.GetString(), out id))
                return true;
        }

        foreach (var p in obj.EnumerateObject())
        {
            if (!p.Name.Equals("id", StringComparison.OrdinalIgnoreCase))
                continue;
            if (p.Value.ValueKind == JsonValueKind.String && Guid.TryParse(p.Value.GetString(), out id))
                return true;
        }

        return false;
    }
}
