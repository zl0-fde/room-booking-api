# Room Booking API

A small REST API for reserving conference rooms, built with .NET 10, ASP.NET Core, EF Core and SQLite.

## Run

Requires the .NET 10 SDK. Run the tests:

```
dotnet test
```

Start the API:

```
dotnet run --project src/RoomBooking.Api
```

The API listens on http://localhost:5080. The first start creates `roombooking.db` with three sample rooms.
To start over, stop the API and delete the `roombooking.db*` files.
`src/RoomBooking.Api/RoomBooking.Api.http` contains ready-to-send requests for Visual Studio, Rider or VS Code.

## Endpoints

| Method and path | Purpose | Responses |
| --- | --- | --- |
| `GET /api/rooms` | All rooms | 200 |
| `GET /api/rooms?from=&to=` | Rooms free for the whole range | 200, 400 |
| `GET /api/rooms/{roomId}/reservations?from=&to=` | Reservations of a room; `from` and `to` are each optional | 200, 400, 404 |
| `GET /api/rooms/{roomId}/reservations/{id}` | One reservation (target of the `Location` header) | 200, 404 |
| `POST /api/rooms/{roomId}/reservations` | Make a reservation | 201, 400, 404, 409 |

```json
{ "start": "2030-01-15T10:00:00Z", "end": "2030-01-15T11:00:00Z", "title": "Sprint planning" }
```

Errors use the standard `application/problem+json` format. A 409 also contains `conflictingReservation`, with the id,
start and end of the reservation in the way, so a client can offer another time.

Timestamps must include an offset (`Z` or `+01:00`). Responses are always in UTC. In a query string, write `+` as `%2B`.

## Assumptions

- **Available rooms.** The task does not say whether this means every room or only the free ones. `GET /api/rooms`
  returns every room. With `from` and `to`, it returns only the rooms that have no reservation during that time.
- **Reservations in a time range.** A reservation is included if any part of it falls within the range. For example,
  asking for 10:00–12:00 also returns a 09:30–10:30 reservation, because the room is in use until 10:30.
- **No extra booking rules.** The task does not mention past dates, opening hours or a maximum length, so the API does
  not restrict them.

## Design decisions

**Time ranges are half-open, `[start, end)`.** Two ranges overlap when `a.start < b.end && a.end > b.start`, which
lets 10:00–11:00 and 11:00–12:00 coexist.

**Conflict check and insert share one transaction.** Otherwise two simultaneous requests could both find the slot free.
On SQLite a serializable transaction takes the write lock before the check runs, so bookings are processed one at a
time. A test sends 20 simultaneous requests for the same slot and expects exactly one to succeed.

**One index, `(RoomId, EndUtc, StartUtc)`, serves all time-based queries.** They all look for reservations of a room
ending after some moment, so the index skips the past, which is the part that keeps growing. Because reservations in a
room never overlap, the conflict check only needs the first one ending after the requested start: a single index seek,
however many reservations exist.

**Timestamps are stored as UTC `DateTime`.** EF Core's SQLite provider cannot compare or sort `DateTimeOffset` in SQL.

**Conflicts are return values, not exceptions.** They are an expected outcome of booking.

**One project, no repository layer.** `DbContext` already fills that role, and more layers would not pay off at this size.

## What I would add for production

- **Migrations.** The schema is created with `EnsureCreated`, which cannot upgrade an existing database.
- **A server database.** SQLite allows one writer at a time across all rooms. On PostgreSQL I would let an exclusion
  constraint on `(room_id, time range)` enforce the rule and translate its violation into the same 409.
- **Pagination** for the reservation list, which is unlimited when no range is given.
- **Cancelling and changing reservations.**
- **Authentication**, and recording who made each reservation.
- **Idempotency keys**, so a client retrying after a timeout does not get a 409 caused by its own first attempt.
- **OpenAPI document, health checks and metrics.**
