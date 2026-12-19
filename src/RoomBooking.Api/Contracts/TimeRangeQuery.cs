using System.ComponentModel.DataAnnotations;

namespace RoomBooking.Api.Contracts;

/// <summary>Optional half-open time range [From, To). Either side may be left open.</summary>
public record TimeRangeQuery : IValidatableObject
{
    public DateTimeOffset? From { get; init; }

    public DateTimeOffset? To { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (To <= From)
        {
            yield return new ValidationResult("To must be later than From.", [nameof(To)]);
        }
    }
}
