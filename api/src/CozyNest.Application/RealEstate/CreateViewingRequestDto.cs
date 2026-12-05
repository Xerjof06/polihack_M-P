using System.ComponentModel.DataAnnotations;

namespace CozyNest.Application.RealEstate;

public sealed record CreateViewingRequestDto
{
    [Required]
    public string PropertyId { get; init; } = string.Empty;

    [Required]
    public string UserId { get; init; } = string.Empty;

    public DateTimeOffset ProposedDateTime { get; init; }

    public decimal? ProposedPrice { get; init; }

    [Required]
    [MinLength(5)]
    [MaxLength(1000)]
    public string MessageToOwner { get; init; } = string.Empty;
}
