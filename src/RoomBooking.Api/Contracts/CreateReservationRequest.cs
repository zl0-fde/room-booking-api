using System.ComponentModel.DataAnnotations;
using RoomBooking.Api.Data;

namespace RoomBooking.Api.Contracts;

public record CreateReservationRequest : IValidatableObject
{
    // Nullable so that a missing value is reported as missing instead of silently becoming 0001-01-01.
    [Required]
    public DateTimeOffset? Start { get; init; }

    [Required]
    public DateTimeOffset? End { get; init; }

    [Required]
    [StringLength(Reservation.TitleMaxLength)]
    public string? Title { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (End <= Start)
        {
            yield return new ValidationResult("End must be later than Start.", [nameof(End)]);
        }
    }
}
