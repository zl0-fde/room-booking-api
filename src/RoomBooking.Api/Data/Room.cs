namespace RoomBooking.Api.Data;

public class Room
{
    public const int NameMaxLength = 100;

    public int Id { get; set; }

    public required string Name { get; set; }

    public int Capacity { get; set; }

    public List<Reservation> Reservations { get; } = [];
}
