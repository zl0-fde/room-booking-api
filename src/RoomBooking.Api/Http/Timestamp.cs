using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace RoomBooking.Api.Http;

/// <summary>
/// Parses ISO 8601 timestamps and insists on an explicit offset. By default .NET reads "2026-01-15T10:00:00"
/// in the server's local time zone, which would book a different time depending on where the API is hosted.
/// </summary>
public static class Timestamp
{
    public const string FormatError =
        "Use an ISO 8601 timestamp with an explicit offset, e.g. 2026-01-15T10:00:00Z or 2026-01-15T10:00:00+01:00.";

    private static readonly string[] Formats =
    [
        "yyyy-MM-dd'T'HH:mmK",
        "yyyy-MM-dd'T'HH:mm:ssK",
        "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK",
    ];

    public static bool TryParse(string? text, out DateTimeOffset value)
    {
        value = default;

        // With RoundtripKind, a missing offset gives Kind.Unspecified instead of being guessed.
        return DateTime.TryParseExact(
                   text, Formats, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsed)
               && parsed.Kind != DateTimeKind.Unspecified
               && DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, out value);
    }
}

public class TimestampJsonConverter : JsonConverter<DateTimeOffset>
{
    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType == JsonTokenType.String && Timestamp.TryParse(reader.GetString(), out var value)
            ? value
            : throw new JsonException(Timestamp.FormatError);

    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value);
}

public class TimestampModelBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext context)
    {
        var result = context.ValueProvider.GetValue(context.ModelName);
        if (string.IsNullOrEmpty(result.FirstValue))
        {
            return Task.CompletedTask;
        }

        context.ModelState.SetModelValue(context.ModelName, result);

        if (Timestamp.TryParse(result.FirstValue, out var value))
        {
            context.Result = ModelBindingResult.Success(value);
        }
        else
        {
            context.ModelState.TryAddModelError(context.ModelName, Timestamp.FormatError);
        }

        return Task.CompletedTask;
    }
}

public class TimestampModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context) =>
        context.Metadata.UnderlyingOrModelType == typeof(DateTimeOffset) ? new TimestampModelBinder() : null;
}
