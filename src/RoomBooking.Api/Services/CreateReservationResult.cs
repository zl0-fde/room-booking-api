using RoomBooking.Api.Data;

namespace RoomBooking.Api.Services;

/// <summary>Expected outcomes of a booking attempt. A conflict is a normal result here, not an exception.</summary>
public abstract record CreateReservationResult
{
    public sealed record Created(Reservation Reservation) : CreateReservationResult;

    public sealed record RoomNotFound : CreateReservationResult;

    public sealed record Conflict(Reservation Existing) : CreateReservationResult;
}
