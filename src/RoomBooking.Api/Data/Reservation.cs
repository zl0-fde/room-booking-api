namespace RoomBooking.Api.Data;

/// <summary>
/// Occupies a room for the half-open interval [StartUtc, EndUtc),
/// so one reservation may start at the exact moment another ends.
/// </summary>
public class Reservation
{
    public const int TitleMaxLength = 200;

    public int Id { get; set; }

    public int RoomId { get; set; }

    public DateTime StartUtc { get; set; }

    public DateTime EndUtc { get; set; }

    public required string Title { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}
