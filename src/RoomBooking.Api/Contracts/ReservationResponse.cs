using RoomBooking.Api.Data;

namespace RoomBooking.Api.Contracts;

/// <summary>All timestamps are UTC.</summary>
public record ReservationResponse(int Id, int RoomId, DateTime Start, DateTime End, string Title, DateTime CreatedAt)
{
    public static ReservationResponse From(Reservation reservation) => new(
        reservation.Id,
        reservation.RoomId,
        reservation.StartUtc,
        reservation.EndUtc,
        reservation.Title,
        reservation.CreatedAtUtc);
}
