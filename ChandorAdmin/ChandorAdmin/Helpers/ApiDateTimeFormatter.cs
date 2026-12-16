using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using ChandorProject.Shared.DTOs.ChurchProgram;

namespace ChandorAdmin.Helpers;

/// <summary>
/// Parses calendar dates that may arrive in French UI format, then formats them
/// for Chandor API program endpoints. JSON bodies use ISO 8601 because
/// System.Text.Json binds <see cref="DateTime"/> only from that shape.
/// Query values use <c>yyyy-MM-dd HH:mm</c>. Display formatting on the client stays French.
/// </summary>
public static class ApiDateTimeFormatter
{
    public const string ApiFormat = "yyyy-MM-dd HH:mm";
    public const string JsonFormat = "yyyy-MM-dd'T'HH:mm:ss";

    private static readonly CultureInfo FrenchCulture = CultureInfo.GetCultureInfo("fr-FR");

    private static readonly string[] AcceptedFormats =
    [
        ApiFormat,
        "yyyy-MM-dd HH:mm:ss",
        "yyyy-MM-ddTHH:mm",
        "yyyy-MM-ddTHH:mm:ss",
        "yyyy-MM-ddTHH:mm:ss.FFFFFFF",
        "yyyy-MM-ddTHH:mm:ss.FFFFFFFK",
        "o",
        "dd/MM/yyyy HH:mm",
        "dd/MM/yyyy HH:mm:ss",
        "dd/MM/yyyy H:mm",
        "dd/MM/yyyy H:mm:ss",
        "d/M/yyyy HH:mm",
        "d/M/yyyy HH:mm:ss",
        "d/M/yyyy H:mm",
        "dd/MM/yyyy",
        "d/M/yyyy"
    ];

    public static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    /// <summary>
    /// Formats a date/time with the invariant query pattern <c>yyyy-MM-dd HH:mm</c>.
    /// </summary>
    public static string Format(DateTime value)
        => value.ToString(ApiFormat, CultureInfo.InvariantCulture);

    /// <summary>
    /// Formats a date/time as ISO 8601 for JSON bodies deserialized as <see cref="DateTime"/>.
    /// </summary>
    public static string FormatJson(DateTime value)
        => value.ToString(JsonFormat, CultureInfo.InvariantCulture);

    /// <summary>
    /// Formats and URL-encodes a date/time for use as a query-string value.
    /// </summary>
    public static string FormatQueryValue(DateTime value)
        => Uri.EscapeDataString(Format(value));

    /// <summary>
    /// Round-trips a date/time through the API pattern so seconds and culture
    /// cannot leak into the value sent to the endpoint.
    /// </summary>
    public static DateTime ToApiDateTime(DateTime value)
        => DateTime.ParseExact(Format(value), ApiFormat, CultureInfo.InvariantCulture, DateTimeStyles.None);

    public static void Normalize(ChurchProgramDto item)
    {
        item.StartTime = ToApiDateTime(item.StartTime);
        item.EndTime = ToApiDateTime(item.EndTime);
    }

    public static void Normalize(NewChurchProgramDto item)
    {
        item.StartTime = ToApiDateTime(item.StartTime);
        item.EndTime = ToApiDateTime(item.EndTime);
    }

    public static void Normalize(CongregationProgramDto item)
    {
        item.StartTime = ToApiDateTime(item.StartTime);
        item.EndTime = ToApiDateTime(item.EndTime);
    }

    public static bool TryParse(object? value, out DateTime dateTime)
    {
        dateTime = default;
        if (value is null)
            return false;

        switch (value)
        {
            case DateTime dt:
                dateTime = dt;
                return true;
            case DateTimeOffset dto:
                dateTime = dto.DateTime;
                return true;
            case JsonElement element:
                return TryParseJsonElement(element, out dateTime);
            case string text:
                return TryParse(text, out dateTime);
            default:
                var converted = Convert.ToString(value, CultureInfo.InvariantCulture);
                return !string.IsNullOrWhiteSpace(converted) && TryParse(converted, out dateTime);
        }
    }

    public static bool TryParse(string? value, out DateTime dateTime)
    {
        dateTime = default;
        if (string.IsNullOrWhiteSpace(value))
            return false;

        var text = value.Trim();

        if (DateTime.TryParseExact(
                text,
                AcceptedFormats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AllowWhiteSpaces | DateTimeStyles.RoundtripKind,
                out dateTime))
            return true;

        if (DateTime.TryParseExact(
                text,
                AcceptedFormats,
                FrenchCulture,
                DateTimeStyles.AllowWhiteSpaces | DateTimeStyles.AssumeLocal,
                out dateTime))
            return true;

        // French UI strings such as "14/12/2026 09:30" must be parsed as day/month.
        if (DateTime.TryParse(text, FrenchCulture, DateTimeStyles.AllowWhiteSpaces | DateTimeStyles.AssumeLocal, out dateTime))
            return true;

        return DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces | DateTimeStyles.RoundtripKind, out dateTime);
    }

    private static bool TryParseJsonElement(JsonElement element, out DateTime dateTime)
    {
        dateTime = default;
        return element.ValueKind switch
        {
            JsonValueKind.String => TryParse(element.GetString(), out dateTime),
            JsonValueKind.Null or JsonValueKind.Undefined => false,
            _ => element.TryGetDateTime(out dateTime)
        };
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            PropertyNameCaseInsensitive = true
        };
        options.Converters.Add(new ApiDateTimeJsonConverter());
        return options;
    }

    private sealed class ApiDateTimeJsonConverter : JsonConverter<DateTime>
    {
        public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.String && TryParse(reader.GetString(), out var parsed))
                return parsed;

            if (reader.TokenType == JsonTokenType.Null)
                return default;

            if (reader.TryGetDateTime(out var isoDateTime))
                return isoDateTime;

            throw new JsonException("Impossible de lire la date du programme.");
        }

        public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
            => writer.WriteStringValue(FormatJson(value));
    }
}
