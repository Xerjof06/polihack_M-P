namespace CozyNest.Domain.RealEstate;

public sealed class PropertyImageEmbedding
{
    private PropertyImageEmbedding()
    {
        Id = string.Empty;
        PropertyId = string.Empty;
        ImageUrl = string.Empty;
        RoomType = "other";
        VisualProfile = string.Empty;
        ImageSha256 = string.Empty;
        Embedding = [];
    }

    public PropertyImageEmbedding(
        string id,
        string propertyId,
        string imageUrl,
        string roomType,
        string visualProfile,
        string imageSha256,
        IReadOnlyList<float> embedding)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(propertyId);
        ArgumentException.ThrowIfNullOrWhiteSpace(imageUrl);
        ArgumentException.ThrowIfNullOrWhiteSpace(roomType);
        ArgumentException.ThrowIfNullOrWhiteSpace(visualProfile);
        ArgumentException.ThrowIfNullOrWhiteSpace(imageSha256);
        ArgumentNullException.ThrowIfNull(embedding);

        if (embedding.Count == 0)
        {
            throw new ArgumentException("Embedding vector must not be empty.", nameof(embedding));
        }

        Id = id;
        PropertyId = propertyId;
        ImageUrl = imageUrl;
        RoomType = roomType;
        VisualProfile = visualProfile;
        ImageSha256 = imageSha256;
        Embedding = embedding;
    }

    public string Id { get; private set; }

    public string PropertyId { get; private set; }

    public string ImageUrl { get; private set; }

    public string RoomType { get; private set; }

    public string VisualProfile { get; private set; }

    public string ImageSha256 { get; private set; }

    public IReadOnlyList<float> Embedding { get; private set; }

    public PropertyListing? Property { get; private set; }
}

