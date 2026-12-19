using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using RoomBooking.Api.Contracts;

namespace RoomBooking.Api.Tests;

// xUnit creates a new instance per test, so every test starts with an empty schedule.
public sealed class BookingApiTests : IDisposable
{
    private readonly BookingApiFactory _factory = new();
    private readonly HttpClient _client;

    public BookingApiTests() => _client = _factory.CreateClient();

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task Rooms_without_a_range_returns_all_sample_rooms()
    {
        var rooms = await _client.GetFromJsonAsync<List<RoomResponse>>("/api/rooms");

        Assert.Equal(["Small Room", "Conference Room", "Auditorium"], rooms!.Select(r => r.Name));
    }

    [Fact]
    public async Task Rooms_with_a_range_returns_only_rooms_free_for_the_whole_range()
    {
        await BookAsync("10:00", "11:00", roomId: 1);
        await BookAsync("11:00", "12:00", roomId: 2);

        var rooms = await _client.GetFromJsonAsync<List<RoomResponse>>($"/api/rooms?from={At("10:30")}&to={At("11:00")}");

        Assert.Equal([2, 3], rooms!.Select(r => r.Id));
    }

    [Theory]
    [InlineData("?from=2030-01-15T10:00:00Z")]
    [InlineData("?from=2030-01-15T11:00:00Z&to=2030-01-15T10:00:00Z")]
    [InlineData("?from=2030-01-15T10:00:00&to=2030-01-15T11:00:00")]
    public async Task Rooms_rejects_an_invalid_range(string query)
    {
        var response = await _client.GetAsync("/api/rooms" + query);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Booking_a_free_slot_returns_the_reservation_and_its_location()
    {
        var response = await PostAsync("2030-01-15T10:00:00+02:00", "2030-01-15T11:00:00+02:00", "  Planning ");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<ReservationResponse>();
        Assert.Equal("Planning", created!.Title);
        Assert.Equal(new DateTime(2030, 1, 15, 8, 0, 0, DateTimeKind.Utc), created.Start);

        var stored = await _client.GetFromJsonAsync<ReservationResponse>(response.Headers.Location);
        Assert.Equal(created, stored);
        Assert.Equal(DateTimeKind.Utc, stored!.Start.Kind);
    }

    [Theory]
    [InlineData("10:30", "11:30")] // overlaps the end
    [InlineData("09:30", "10:30")] // overlaps the start
    [InlineData("10:15", "10:45")] // inside
    [InlineData("09:00", "12:00")] // around
    [InlineData("10:00", "11:00")] // identical
    public async Task Overlapping_booking_is_rejected_with_the_blocking_slot(string start, string end)
    {
        await BookAsync("10:00", "11:00");

        var response = await PostAsync(At(start), At(end));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        var blocking = problem.GetProperty("conflictingReservation");
        Assert.Equal(At("10:00"), blocking.GetProperty("start").GetString());
        Assert.Equal(At("11:00"), blocking.GetProperty("end").GetString());
    }

    [Fact]
    public async Task Booking_that_spans_a_gap_into_a_later_reservation_is_rejected()
    {
        await BookAsync("08:00", "09:00");
        await BookAsync("13:00", "14:00");
        await BookAsync("11:00", "12:00");

        var response = await PostAsync(At("09:00"), At("11:30"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Back_to_back_bookings_are_allowed()
    {
        await BookAsync("10:00", "11:00");
        await BookAsync("11:00", "12:00");
        await BookAsync("09:00", "10:00");
    }

    [Fact]
    public async Task Same_slot_can_be_booked_in_different_rooms()
    {
        await BookAsync("10:00", "11:00", roomId: 1);
        await BookAsync("10:00", "11:00", roomId: 2);
    }

    [Fact]
    public async Task Concurrent_bookings_of_one_slot_let_exactly_one_through()
    {
        var attempts = Enumerable.Range(0, 20).Select(_ => Task.Run(() => PostAsync(At("10:00"), At("11:00"))));

        var statuses = (await Task.WhenAll(attempts)).Select(r => r.StatusCode).ToList();

        Assert.Equal(1, statuses.Count(s => s == HttpStatusCode.Created));
        Assert.Equal(19, statuses.Count(s => s == HttpStatusCode.Conflict));
    }

    [Theory]
    [InlineData("""{ "end": "2030-01-15T11:00:00Z", "title": "No start" }""")]
    [InlineData("""{ "start": "2030-01-15T10:00:00Z", "end": "2030-01-15T11:00:00Z", "title": "  " }""")]
    [InlineData("""{ "start": "2030-01-15T10:00:00Z", "end": "2030-01-15T10:00:00Z", "title": "Empty" }""")]
    [InlineData("""{ "start": "2030-01-15T10:00:00", "end": "2030-01-15T11:00:00", "title": "No offset" }""")]
    public async Task Invalid_booking_is_rejected(string json)
    {
        var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

        var response = await _client.PostAsync("/api/rooms/1/reservations", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Unknown_room_returns_not_found()
    {
        var list = await _client.GetAsync("/api/rooms/999/reservations");
        var booking = await PostAsync(At("10:00"), At("11:00"), roomId: 999);

        Assert.Equal(HttpStatusCode.NotFound, list.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, booking.StatusCode);
    }

    [Theory]
    [InlineData("", new[] { "08:00", "10:00", "12:00" })]
    [InlineData("?from=2030-01-15T10:30:00Z", new[] { "10:00", "12:00" })]
    [InlineData("?to=2030-01-15T10:00:00Z", new[] { "08:00" })]
    [InlineData("?from=2030-01-15T09:00:00Z&to=2030-01-15T12:00:00Z", new[] { "10:00" })]
    public async Task Reservations_can_be_limited_to_a_range(string query, string[] expectedStarts)
    {
        await BookAsync("12:00", "13:00");
        await BookAsync("08:00", "09:00");
        await BookAsync("10:00", "11:00");
        await BookAsync("10:00", "11:00", roomId: 2);

        var found = await _client.GetFromJsonAsync<List<ReservationResponse>>("/api/rooms/1/reservations" + query);

        Assert.Equal(expectedStarts, found!.Select(r => r.Start.ToString("HH:mm")));
    }

    private static string At(string time) => $"2030-01-15T{time}:00Z";

    private async Task BookAsync(string start, string end, int roomId = 1)
    {
        var response = await PostAsync(At(start), At(end), roomId: roomId);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private Task<HttpResponseMessage> PostAsync(string start, string end, string title = "Meeting", int roomId = 1) =>
        _client.PostAsJsonAsync($"/api/rooms/{roomId}/reservations", new { start, end, title });
}
