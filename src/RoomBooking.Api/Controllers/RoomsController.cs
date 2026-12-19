using Microsoft.AspNetCore.Mvc;
using RoomBooking.Api.Contracts;
using RoomBooking.Api.Services;

namespace RoomBooking.Api.Controllers;

[ApiController]
[Route("api/rooms")]
public class RoomsController(RoomService rooms) : ControllerBase
{
    /// <summary>All rooms or, when a time range is given, only the rooms that are free for the whole range.</summary>
    [HttpGet]
    public async Task<ActionResult<List<RoomResponse>>> GetRooms(
        [FromQuery] TimeRangeQuery range, CancellationToken cancellationToken)
    {
        switch (range)
        {
            case { From: null, To: null }:
                return await rooms.GetAllAsync(cancellationToken);

            case { From: { } from, To: { } to }:
                return await rooms.GetFreeAsync(from.UtcDateTime, to.UtcDateTime, cancellationToken);

            default:
                ModelState.AddModelError(
                    range.From is null ? nameof(range.From) : nameof(range.To),
                    "Provide both From and To, or neither.");
                return ValidationProblem();
        }
    }
}
