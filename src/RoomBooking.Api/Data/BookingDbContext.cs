using Microsoft.EntityFrameworkCore;

namespace RoomBooking.Api.Data;

public class BookingDbContext(DbContextOptions<BookingDbContext> options) : DbContext(options)
{
    public DbSet<Room> Rooms => Set<Room>();

    public DbSet<Reservation> Reservations => Set<Reservation>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configuration)
    {
        configuration.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Room>(room =>
        {
            room.Property(r => r.Name).HasMaxLength(Room.NameMaxLength);
            room.HasIndex(r => r.Name).IsUnique();

            room.HasMany(r => r.Reservations)
                .WithOne()
                .HasForeignKey(r => r.RoomId)
                .OnDelete(DeleteBehavior.Restrict);

            room.HasData(
                new Room { Id = 1, Name = "Small Room", Capacity = 4 },
                new Room { Id = 2, Name = "Conference Room", Capacity = 10 },
                new Room { Id = 3, Name = "Auditorium", Capacity = 50 });
        });

        modelBuilder.Entity<Reservation>(reservation =>
        {
            reservation.Property(r => r.Title).HasMaxLength(Reservation.TitleMaxLength);

            // Every time-based query asks for "this room, ending after X". Leading with EndUtc rather than
            // StartUtc lets the index skip past reservations, which are the part that keeps growing.
            reservation.HasIndex(r => new { r.RoomId, r.EndUtc, r.StartUtc });

            reservation.ToTable(table => table.HasCheckConstraint(
                "CK_Reservations_EndAfterStart", "\"EndUtc\" > \"StartUtc\""));
        });
    }
}
