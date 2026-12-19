using Microsoft.AspNetCore.Mvc;
using RoomBooking.Api.Contracts;
using RoomBooking.Api.Data;
using RoomBooking.Api.Services;

namespace RoomBooking.Api.Controllers;

[ApiController]
[Route("api/rooms/{roomId:int}/reservations")]
public class ReservationsController(ReservationService reservations) : ControllerBase
{
    /// <summary>Reservations of a room, optionally limited to those overlapping a time range.</summary>
    [HttpGet]
    public async Task<ActionResult<List<ReservationResponse>>> GetReservations(
        int roomId, [FromQuery] TimeRangeQuery range, CancellationToken cancellationToken)
    {
        var found = await reservations.GetForRoomAsync(
            roomId, range.From?.UtcDateTime, range.To?.UtcDateTime, cancellationToken);

        return found is null
            ? RoomNotFound(roomId)
            : found.Select(ReservationResponse.From).ToList();
    }

    [HttpGet("{reservationId:int}")]
    public async Task<ActionResult<ReservationResponse>> GetReservation(
        int roomId, int reservationId, CancellationToken cancellationToken)
    {
        var reservation = await reservations.GetAsync(roomId, reservationId, cancellationToken);

        return reservation is null ? NotFound() : ReservationResponse.From(reservation);
    }

    [HttpPost]
    [ProducesResponseType<ReservationResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReservationResponse>> CreateReservation(
        int roomId, CreateReservationRequest request, CancellationToken cancellationToken)
    {
        // [ApiController] has already rejected requests with missing values.
        var result = await reservations.CreateAsync(
            roomId,
            request.Start!.Value.UtcDateTime,
            request.End!.Value.UtcDateTime,
            request.Title!.Trim(),
            cancellationToken);

        return result switch
        {
            CreateReservationResult.Created(var reservation) => CreatedAtAction(
                nameof(GetReservation),
                new { roomId, reservationId = reservation.Id },
                ReservationResponse.From(reservation)),
            CreateReservationResult.RoomNotFound => RoomNotFound(roomId),
            CreateReservationResult.Conflict(var existing) => ReservationConflict(existing),
            _ => throw new InvalidOperationException($"Unexpected result {result.GetType().Name}."),
        };
    }

    private ObjectResult RoomNotFound(int roomId) =>
        Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Room not found",
            detail: $"Room {roomId} does not exist.");

    /// <summary>Includes the blocking time slot so that clients can suggest another time.</summary>
    private ObjectResult ReservationConflict(Reservation existing) =>
        Problem(
            statusCode: StatusCodes.Status409Conflict,
            title: "Reservation conflict",
            detail: "The room is already reserved during the requested time.",
            extensions: new Dictionary<string, object?>
            {
                ["conflictingReservation"] = new { existing.Id, Start = existing.StartUtc, End = existing.EndUtc },
            });
}
