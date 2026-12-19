using Microsoft.EntityFrameworkCore;
using RoomBooking.Api.Contracts;
using RoomBooking.Api.Data;

namespace RoomBooking.Api.Services;

public class RoomService(BookingDbContext db)
{
    public Task<List<RoomResponse>> GetAllAsync(CancellationToken cancellationToken) =>
        ListAsync(db.Rooms, cancellationToken);

    /// <summary>Rooms with no reservation overlapping [fromUtc, toUtc).</summary>
    public Task<List<RoomResponse>> GetFreeAsync(
        DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken) =>
        ListAsync(
            db.Rooms.Where(room => !room.Reservations.Any(r => r.EndUtc > fromUtc && r.StartUtc < toUtc)),
            cancellationToken);

    private static Task<List<RoomResponse>> ListAsync(IQueryable<Room> rooms, CancellationToken cancellationToken) =>
        rooms
            .OrderBy(room => room.Id)
            .Select(room => new RoomResponse(room.Id, room.Name, room.Capacity))
            .ToListAsync(cancellationToken);
}
