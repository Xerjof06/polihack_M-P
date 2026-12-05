namespace CozyNest.Domain.RealEstate;

public sealed class ViewingRequest
{
    private ViewingRequest()
    {
        PropertyId = string.Empty;
        UserId = string.Empty;
        MessageToOwner = string.Empty;
        Status = ViewingStatuses.PendingApproval;
    }

    public ViewingRequest(
        Guid id,
        string propertyId,
        string userId,
        DateTimeOffset proposedDateTime,
        decimal? proposedPrice,
        string messageToOwner,
        string status,
        DateTimeOffset createdAt)
    {
        Validate(id, propertyId, userId, proposedPrice, messageToOwner, status);

        Id = id;
        PropertyId = propertyId;
        UserId = userId;
        ProposedDateTime = proposedDateTime;
        ProposedPrice = proposedPrice;
        MessageToOwner = messageToOwner;
        Status = status;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public string PropertyId { get; private set; }

    public string UserId { get; private set; }

    public DateTimeOffset ProposedDateTime { get; private set; }

    public decimal? ProposedPrice { get; private set; }

    public string MessageToOwner { get; private set; }

    public string Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public PropertyListing? Property { get; private set; }

    public void Confirm()
    {
        Status = ViewingStatuses.Confirmed;
    }

    public void Cancel()
    {
        Status = ViewingStatuses.Cancelled;
    }

    private static void Validate(
        Guid id,
        string propertyId,
        string userId,
        decimal? proposedPrice,
        string messageToOwner,
        string status)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Viewing ID cannot be empty.", nameof(id));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(propertyId);
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ArgumentException.ThrowIfNullOrWhiteSpace(messageToOwner);
        ArgumentException.ThrowIfNullOrWhiteSpace(status);

        if (proposedPrice is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(proposedPrice));
        }
    }
}
