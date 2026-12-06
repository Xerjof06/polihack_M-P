using CozyNest.Domain.RealEstate;

namespace CozyNest.Domain.Leads;

public sealed class PreQualifiedLead
{
    private PreQualifiedLead()
    {
        Id = string.Empty;
        PropertyId = string.Empty;
        ClientName = string.Empty;
        KeyPreferences = [];
        ReadinessLabel = string.Empty;
        AiSummary = string.Empty;
        ChatTranscript = [];
        Status = LeadStatuses.New;
    }

    public PreQualifiedLead(
        string id,
        string propertyId,
        string clientName,
        string? clientPhone,
        string? clientEmail,
        string? preferredMoveIn,
        string? clientNote,
        decimal? budgetMaxEur,
        int? desiredRooms,
        IReadOnlyList<string> keyPreferences,
        string readinessLabel,
        int matchScore,
        string aiSummary,
        IReadOnlyList<LeadChatMessage> chatTranscript,
        string status,
        DateTimeOffset createdAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(propertyId);
        ArgumentException.ThrowIfNullOrWhiteSpace(clientName);
        ArgumentException.ThrowIfNullOrWhiteSpace(readinessLabel);
        ArgumentException.ThrowIfNullOrWhiteSpace(aiSummary);
        ArgumentNullException.ThrowIfNull(keyPreferences);
        ArgumentNullException.ThrowIfNull(chatTranscript);

        if (!LeadStatuses.IsValid(status))
        {
            throw new ArgumentException("Invalid lead status.", nameof(status));
        }

        if (matchScore is < 0 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(matchScore));
        }

        Id = id;
        PropertyId = propertyId;
        ClientName = clientName;
        ClientPhone = string.IsNullOrWhiteSpace(clientPhone) ? null : clientPhone.Trim();
        ClientEmail = string.IsNullOrWhiteSpace(clientEmail) ? null : clientEmail.Trim();
        PreferredMoveIn = string.IsNullOrWhiteSpace(preferredMoveIn) ? null : preferredMoveIn.Trim();
        ClientNote = string.IsNullOrWhiteSpace(clientNote) ? null : clientNote.Trim();
        BudgetMaxEur = budgetMaxEur;
        DesiredRooms = desiredRooms;
        KeyPreferences = keyPreferences;
        ReadinessLabel = readinessLabel;
        MatchScore = matchScore;
        AiSummary = aiSummary;
        ChatTranscript = chatTranscript;
        Status = status;
        CreatedAtUtc = createdAtUtc;
    }

    public string Id { get; private set; }

    public string PropertyId { get; private set; }

    public string ClientName { get; private set; }

    public string? ClientPhone { get; private set; }

    public string? ClientEmail { get; private set; }

    public string? PreferredMoveIn { get; private set; }

    public string? ClientNote { get; private set; }

    public decimal? BudgetMaxEur { get; private set; }

    public int? DesiredRooms { get; private set; }

    public IReadOnlyList<string> KeyPreferences { get; private set; }

    public string ReadinessLabel { get; private set; }

    public int MatchScore { get; private set; }

    public string AiSummary { get; private set; }

    public IReadOnlyList<LeadChatMessage> ChatTranscript { get; private set; }

    public string Status { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public PropertyListing? Property { get; private set; }

    public void UpdateStatus(string status)
    {
        if (!LeadStatuses.IsValid(status))
        {
            throw new ArgumentException("Invalid lead status.", nameof(status));
        }

        Status = status;
    }
}
