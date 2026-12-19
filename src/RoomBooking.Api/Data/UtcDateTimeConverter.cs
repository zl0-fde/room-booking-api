using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace RoomBooking.Api.Data;

/// <summary>
/// SQLite does not store DateTime.Kind. Every timestamp we save is UTC, so mark it as UTC when reading it back.
/// </summary>
public class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    value => value,
    value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
