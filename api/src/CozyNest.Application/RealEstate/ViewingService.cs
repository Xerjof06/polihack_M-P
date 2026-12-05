using CozyNest.Application.Errors;
using CozyNest.Domain.RealEstate;

namespace CozyNest.Application.RealEstate;

internal sealed class ViewingService(
    IViewingRequestRepository viewingRequestRepository,
    IPropertyRepository propertyRepository) : IViewingService
{
    public async Task<IReadOnlyList<ViewingRequestResponseDto>> GetAll(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<ViewingRequest> requests = await viewingRequestRepository.GetAllAsync(cancellationToken);
        IReadOnlyList<PropertyListing> properties = await propertyRepository.GetAllAsync(cancellationToken);
        Dictionary<string, string> titleById = properties.ToDictionary(p => p.Id, p => p.Title, StringComparer.OrdinalIgnoreCase);

        return [.. requests.Select(req => new ViewingRequestResponseDto(
            Id: req.Id,
            PropertyId: req.PropertyId,
            PropertyTitle: titleById.GetValueOrDefault(req.PropertyId, req.PropertyId),
            UserId: req.UserId,
            ProposedDateTime: req.ProposedDateTime,
            ProposedPrice: req.ProposedPrice,
            MessageToOwner: req.MessageToOwner,
            Status: req.Status,
            CreatedAt: req.CreatedAt))];
    }

    public async Task<Outcome<ViewingRequestResponseDto>> Create(
        CreateViewingRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.UserId))
        {
            return new(new Refusal(
                ErrorCode.Required,
                [new FieldError(nameof(CreateViewingRequestDto.UserId), ErrorCode.Required)]));
        }

        string trimmedMessage = request.MessageToOwner?.Trim() ?? string.Empty;

        if (trimmedMessage.Length < 5)
        {
            return new(new Refusal(
                ErrorCode.TooShort,
                [new FieldError(nameof(CreateViewingRequestDto.MessageToOwner), ErrorCode.TooShort)]));
        }

        PropertyListing? property = await propertyRepository.GetByIdAsync(request.PropertyId, cancellationToken);

        if (property is null)
        {
            return new(new Refusal(
                ErrorCode.PropertyNotFound,
                [new FieldError(nameof(CreateViewingRequestDto.PropertyId), ErrorCode.PropertyNotFound)]));
        }

        if (request.ProposedPrice is <= 0)
        {
            return new(new Refusal(
                ErrorCode.InvalidValue,
                [new FieldError(nameof(CreateViewingRequestDto.ProposedPrice), ErrorCode.InvalidValue)]));
        }

        var entity = new ViewingRequest(
            id: Guid.NewGuid(),
            propertyId: property.Id,
            userId: request.UserId.Trim(),
            proposedDateTime: request.ProposedDateTime,
            proposedPrice: request.ProposedPrice,
            messageToOwner: trimmedMessage,
            status: ViewingStatuses.Confirmed,
            createdAt: DateTimeOffset.UtcNow);

        await viewingRequestRepository.AddAsync(entity, cancellationToken);

        return new(new ViewingRequestResponseDto(
            Id: entity.Id,
            PropertyId: entity.PropertyId,
            PropertyTitle: property.Title,
            UserId: entity.UserId,
            ProposedDateTime: entity.ProposedDateTime,
            ProposedPrice: entity.ProposedPrice,
            MessageToOwner: entity.MessageToOwner,
            Status: entity.Status,
            CreatedAt: entity.CreatedAt));
    }

    public Task ResetAll(CancellationToken cancellationToken = default) =>
        viewingRequestRepository.DeleteAllAsync(cancellationToken);
}
