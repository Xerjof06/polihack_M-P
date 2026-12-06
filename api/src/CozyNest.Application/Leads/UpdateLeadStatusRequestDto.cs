namespace CozyNest.Application.Leads;

public sealed record UpdateLeadStatusRequestDto
{
    public string Status { get; init; } = string.Empty;
}
