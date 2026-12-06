namespace CozyNest.Domain.Leads;

public static class LeadStatuses
{
    public const string New = "new";
    public const string Contacted = "contacted";
    public const string Scheduled = "scheduled";
    public const string Archived = "archived";

    public static bool IsValid(string? status) =>
        string.Equals(status, New, StringComparison.Ordinal)
        || string.Equals(status, Contacted, StringComparison.Ordinal)
        || string.Equals(status, Scheduled, StringComparison.Ordinal)
        || string.Equals(status, Archived, StringComparison.Ordinal);
}
