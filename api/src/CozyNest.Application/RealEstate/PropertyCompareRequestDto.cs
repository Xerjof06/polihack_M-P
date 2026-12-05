using System.ComponentModel.DataAnnotations;

namespace CozyNest.Application.RealEstate;

public sealed record PropertyCompareRequestDto
{
    [Required]
    public IReadOnlyList<string> PropertyIds { get; init; } = [];
}
