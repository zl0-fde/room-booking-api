using System.Data;
using Microsoft.EntityFrameworkCore;
using RoomBooking.Api.Data;

namespace RoomBooking.Api.Services;

public class ReservationService(BookingDbContext db, TimeProvider clock)
{
    /// <summary>
    /// Reservations overlapping the given range, ordered by start. Returns null if the room does not exist.
    /// </summary>
    public async Task<List<Reservation>?> GetForRoomAsync(
        int roomId, DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken)
    {
        if (!await RoomExistsAsync(roomId, cancellationToken))
        {
            return null;
        }

        var query = db.Reservations.AsNoTracking().Where(r => r.RoomId == roomId);

        if (fromUtc is { } from)
        {
            query = query.Where(r => r.EndUtc > from);
        }

        if (toUtc is { } to)
        {
            query = query.Where(r => r.StartUtc < to);
        }

        return await query.OrderBy(r => r.StartUtc).ToListAsync(cancellationToken);
    }

    public Task<Reservation?> GetAsync(int roomId, int reservationId, CancellationToken cancellationToken) =>
        db.Reservations
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == reservationId && r.RoomId == roomId, cancellationToken);

    public async Task<CreateReservationResult> CreateAsync(
        int roomId, DateTime startUtc, DateTime endUtc, string title, CancellationToken cancellationToken)
    {
        if (!await RoomExistsAsync(roomId, cancellationToken))
        {
            return new CreateReservationResult.RoomNotFound();
        }

        // The check and the insert must be atomic, or two concurrent requests could both find the slot free.
        // On SQLite a serializable transaction takes the write lock up front (BEGIN IMMEDIATE), so a second
        // request waits here and then sees the first one's reservation.
        await using var transaction =
            await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var conflict = await FindConflictAsync(roomId, startUtc, endUtc, cancellationToken);
        if (conflict is not null)
        {
            return new CreateReservationResult.Conflict(conflict);
        }

        var reservation = new Reservation
        {
            RoomId = roomId,
            StartUtc = startUtc,
            EndUtc = endUtc,
            Title = title,
            CreatedAtUtc = clock.GetUtcNow().UtcDateTime,
        };

        db.Reservations.Add(reservation);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new CreateReservationResult.Created(reservation);
    }

    /// <summary>
    /// Existing reservations in a room never overlap, so ordering them by end also orders them by start.
    /// The first one ending after our start is therefore the only candidate we need to look at:
    /// if it starts at or after our end, so do all later ones. This is a single index seek.
    /// </summary>
    private async Task<Reservation?> FindConflictAsync(
        int roomId, DateTime startUtc, DateTime endUtc, CancellationToken cancellationToken)
    {
        var candidate = await db.Reservations
            .AsNoTracking()
            .Where(r => r.RoomId == roomId && r.EndUtc > startUtc)
            .OrderBy(r => r.EndUtc)
            .FirstOrDefaultAsync(cancellationToken);

        return candidate is not null && candidate.StartUtc < endUtc ? candidate : null;
    }

    private Task<bool> RoomExistsAsync(int roomId, CancellationToken cancellationToken) =>
        db.Rooms.AnyAsync(room => room.Id == roomId, cancellationToken);
}
