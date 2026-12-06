using CozyNest.Application.Errors;
using CozyNest.Application.RealEstate;
using CozyNest.Domain.Leads;
using CozyNest.Domain.RealEstate;

namespace CozyNest.Application.Leads;

internal sealed class LeadService(
    ILeadRepository leadRepository,
    IPropertyRepository propertyRepository,
    INeighborhoodRepository neighborhoodRepository,
    ILeadQualificationLlmClient qualificationLlmClient) : ILeadService
{
    private const int MaxTranscriptMessages = 25;
    private const int MaxMessageLength = 1000;

    public async Task<Outcome<IReadOnlyList<PreQualifiedLeadResponseDto>>> GetAll(
        string? status = null,
        CancellationToken cancellationToken = default)
    {
        string? normalizedStatus = string.IsNullOrWhiteSpace(status) || string.Equals(status, "all", StringComparison.OrdinalIgnoreCase)
            ? null
            : status.Trim().ToLowerInvariant();

        if (normalizedStatus is not null && !LeadStatuses.IsValid(normalizedStatus))
        {
            return new(new Refusal(
                ErrorCode.InvalidLeadStatus,
                [new FieldError("status", ErrorCode.InvalidLeadStatus)]));
        }

        IReadOnlyList<PreQualifiedLead> leads = await leadRepository.GetAllAsync(normalizedStatus, cancellationToken);
        IReadOnlyList<Neighborhood> neighborhoods = await neighborhoodRepository.GetAllAsync(cancellationToken);
        Dictionary<string, string> neighborhoodNames = neighborhoods.ToDictionary(n => n.Id, n => n.Name, StringComparer.OrdinalIgnoreCase);

        List<PreQualifiedLeadResponseDto> dtos =
        [
            .. leads.Select(lead => ToResponseDto(lead, lead.Property, neighborhoodNames)),
        ];

        return new(dtos);
    }

    public async Task<Outcome<PreQualifiedLeadResponseDto>> Create(
        CreateLeadRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        List<FieldError> fieldErrors = ValidateCreateRequest(request);

        if (fieldErrors.Count > 0)
        {
            return new(new Refusal(fieldErrors[0].Code, fieldErrors));
        }

        string propertyId = request.PropertyId.Trim();
        PropertyListing? property = await propertyRepository.GetByIdAsync(propertyId, cancellationToken);

        if (property is null)
        {
            return new(new Refusal(
                ErrorCode.PropertyNotFound,
                [new FieldError(nameof(CreateLeadRequestDto.PropertyId), ErrorCode.PropertyNotFound)]));
        }

        Neighborhood? neighborhood = await neighborhoodRepository.GetByIdAsync(property.NeighborhoodId, cancellationToken);

        if (neighborhood is null)
        {
            return new(new Refusal(ErrorCode.NeighborhoodNotFound));
        }

        IReadOnlyList<LeadChatMessage> sanitizedTranscript = SanitizeTranscript(request.ChatTranscript);
        LeadQualificationResult fallback = LeadDeterministicQualifier.Qualify(property, neighborhood, request, sanitizedTranscript);
        LeadQualificationResult? llmResult = await qualificationLlmClient.QualifyLeadAsync(
            property,
            neighborhood,
            request,
            sanitizedTranscript,
            cancellationToken);

        LeadQualificationResult finalQualification = MergeQualification(llmResult, fallback);

        var entity = new PreQualifiedLead(
            id: $"lead-{Guid.NewGuid():N}",
            propertyId: property.Id,
            clientName: request.ClientName.Trim(),
            clientPhone: request.ClientPhone,
            clientEmail: request.ClientEmail,
            preferredMoveIn: finalQualification.MoveInTimeline ?? request.PreferredMoveIn,
            clientNote: request.ClientNote,
            budgetMaxEur: finalQualification.BudgetMaxEur,
            desiredRooms: finalQualification.DesiredRooms,
            keyPreferences: finalQualification.KeyPreferences,
            readinessLabel: finalQualification.ReadinessLabel,
            matchScore: Math.Clamp(finalQualification.MatchScore, 0, 100),
            aiSummary: finalQualification.Summary,
            chatTranscript: sanitizedTranscript,
            status: LeadStatuses.New,
            createdAtUtc: DateTimeOffset.UtcNow);

        await leadRepository.AddAsync(entity, cancellationToken);
        await leadRepository.SaveChangesAsync(cancellationToken);

        Dictionary<string, string> neighborhoodLookup = new(StringComparer.OrdinalIgnoreCase)
        {
            [neighborhood.Id] = neighborhood.Name,
        };

        return new(ToResponseDto(entity, property, neighborhoodLookup));
    }

    public async Task<Outcome<PreQualifiedLeadResponseDto>> UpdateStatus(
        string id,
        UpdateLeadStatusRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(id))
        {
            return new(new Refusal(ErrorCode.LeadNotFound));
        }

        string normalizedStatus = request.Status?.Trim().ToLowerInvariant() ?? string.Empty;

        if (!LeadStatuses.IsValid(normalizedStatus))
        {
            return new(new Refusal(
                ErrorCode.InvalidLeadStatus,
                [new FieldError(nameof(UpdateLeadStatusRequestDto.Status), ErrorCode.InvalidLeadStatus)]));
        }

        PreQualifiedLead? lead = await leadRepository.GetByIdAsync(id.Trim(), cancellationToken);

        if (lead is null)
        {
            return new(new Refusal(ErrorCode.LeadNotFound));
        }

        lead.UpdateStatus(normalizedStatus);
        await leadRepository.SaveChangesAsync(cancellationToken);

        IReadOnlyList<Neighborhood> neighborhoods = await neighborhoodRepository.GetAllAsync(cancellationToken);
        Dictionary<string, string> neighborhoodNames = neighborhoods.ToDictionary(n => n.Id, n => n.Name, StringComparer.OrdinalIgnoreCase);

        return new(ToResponseDto(lead, lead.Property, neighborhoodNames));
    }

    private static List<FieldError> ValidateCreateRequest(CreateLeadRequestDto request)
    {
        List<FieldError> errors = [];

        if (string.IsNullOrWhiteSpace(request.PropertyId))
        {
            errors.Add(new FieldError(nameof(CreateLeadRequestDto.PropertyId), ErrorCode.Required));
        }

        string trimmedName = request.ClientName?.Trim() ?? string.Empty;

        if (trimmedName.Length == 0)
        {
            errors.Add(new FieldError(nameof(CreateLeadRequestDto.ClientName), ErrorCode.Required));
        }
        else if (trimmedName.Length > 120)
        {
            errors.Add(new FieldError(nameof(CreateLeadRequestDto.ClientName), ErrorCode.TooLong));
        }

        string trimmedPhone = request.ClientPhone?.Trim() ?? string.Empty;
        string trimmedEmail = request.ClientEmail?.Trim() ?? string.Empty;

        if (trimmedPhone.Length == 0 && trimmedEmail.Length == 0)
        {
            errors.Add(new FieldError(nameof(CreateLeadRequestDto.ClientPhone), ErrorCode.ContactRequired));
        }
        else
        {
            if (trimmedPhone.Length > 40)
            {
                errors.Add(new FieldError(nameof(CreateLeadRequestDto.ClientPhone), ErrorCode.TooLong));
            }

            if (trimmedEmail.Length > 160)
            {
                errors.Add(new FieldError(nameof(CreateLeadRequestDto.ClientEmail), ErrorCode.TooLong));
            }
            else if (trimmedEmail.Length > 0 && (!trimmedEmail.Contains('@', StringComparison.Ordinal) || trimmedEmail.StartsWith('@') || trimmedEmail.EndsWith('@')))
            {
                errors.Add(new FieldError(nameof(CreateLeadRequestDto.ClientEmail), ErrorCode.InvalidValue));
            }
        }

        if ((request.PreferredMoveIn?.Trim().Length ?? 0) > 120)
        {
            errors.Add(new FieldError(nameof(CreateLeadRequestDto.PreferredMoveIn), ErrorCode.TooLong));
        }

        if ((request.ClientNote?.Trim().Length ?? 0) > 600)
        {
            errors.Add(new FieldError(nameof(CreateLeadRequestDto.ClientNote), ErrorCode.TooLong));
        }

        if (!request.ConsentToShareChat)
        {
            errors.Add(new FieldError(nameof(CreateLeadRequestDto.ConsentToShareChat), ErrorCode.ConsentRequired));
        }

        return errors;
    }

    private static IReadOnlyList<LeadChatMessage> SanitizeTranscript(IReadOnlyList<LeadChatMessageDto>? transcript)
    {
        if (transcript is null || transcript.Count == 0)
        {
            return [];
        }

        return
        [
            .. transcript
                .Where(item => !string.IsNullOrWhiteSpace(item.Content))
                .Select(item => new LeadChatMessage(
                    Role: string.Equals(item.Role, "assistant", StringComparison.OrdinalIgnoreCase) ? "assistant" : "user",
                    Content: Truncate(item.Content.Trim(), MaxMessageLength),
                    Timestamp: item.Timestamp))
                .TakeLast(MaxTranscriptMessages),
        ];
    }

    private static LeadQualificationResult MergeQualification(
        LeadQualificationResult? llm,
        LeadQualificationResult fallback)
    {
        if (llm is null)
        {
            return fallback;
        }

        IReadOnlyList<string> prefs = llm.KeyPreferences.Count > 0
            ? [.. llm.KeyPreferences.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Take(6)]
            : fallback.KeyPreferences;

        string summary = !string.IsNullOrWhiteSpace(llm.Summary)
            ? Truncate(llm.Summary.Trim(), 500)
            : fallback.Summary;

        string readiness = !string.IsNullOrWhiteSpace(llm.ReadinessLabel)
            ? Truncate(llm.ReadinessLabel.Trim(), 80)
            : fallback.ReadinessLabel;

        int score = llm.MatchScore is >= 1 and <= 100
            ? llm.MatchScore
            : fallback.MatchScore;

        return new LeadQualificationResult(
            BudgetMaxEur: llm.BudgetMaxEur is > 0 ? llm.BudgetMaxEur : fallback.BudgetMaxEur,
            DesiredRooms: llm.DesiredRooms is > 0 and <= 10 ? llm.DesiredRooms : fallback.DesiredRooms,
            MoveInTimeline: !string.IsNullOrWhiteSpace(llm.MoveInTimeline) ? Truncate(llm.MoveInTimeline.Trim(), 120) : fallback.MoveInTimeline,
            KeyPreferences: prefs,
            ReadinessLabel: readiness,
            MatchScore: score,
            Summary: summary);
    }

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];

    private static PreQualifiedLeadResponseDto ToResponseDto(
        PreQualifiedLead lead,
        PropertyListing? property,
        Dictionary<string, string> neighborhoodNames)
    {
        string neighborhoodName = property is not null && neighborhoodNames.TryGetValue(property.NeighborhoodId, out string? name)
            ? name
            : property?.Neighborhood?.Name ?? string.Empty;

        return new PreQualifiedLeadResponseDto(
            Id: lead.Id,
            PropertyId: lead.PropertyId,
            PropertyTitle: property?.Title ?? lead.PropertyId,
            PropertyNeighborhood: neighborhoodName,
            PropertyMode: property?.Mode ?? ListingModes.Rent,
            PropertyPrice: property?.Price ?? 0m,
            ClientName: lead.ClientName,
            ClientPhone: lead.ClientPhone,
            ClientEmail: lead.ClientEmail,
            PreferredMoveIn: lead.PreferredMoveIn,
            ClientNote: lead.ClientNote,
            BudgetMaxEur: lead.BudgetMaxEur,
            DesiredRooms: lead.DesiredRooms,
            KeyPreferences: lead.KeyPreferences,
            ReadinessLabel: lead.ReadinessLabel,
            MatchScore: lead.MatchScore,
            AiSummary: lead.AiSummary,
            ChatTranscript:
            [
                .. lead.ChatTranscript.Select(m => new LeadChatMessageDto(m.Role, m.Content, m.Timestamp)),
            ],
            Status: lead.Status,
            CreatedAtUtc: lead.CreatedAtUtc);
    }
}
