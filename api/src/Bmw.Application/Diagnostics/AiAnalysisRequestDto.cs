using System.ComponentModel.DataAnnotations;

namespace Bmw.Application.Diagnostics;

public sealed record AiAnalysisRequestDto
{
    [MaxLength(120)]
    public string? VehicleId { get; init; }

    [Required]
    [MinLength(3)]
    [MaxLength(1000)]
    public string SymptomInput { get; init; } = string.Empty;

    [MaxLength(300)]
    public string? ScenarioName { get; init; }
}
