using OpenAI.Chat;

namespace CozyNest.Infrastructure.Ai;

internal static class OpenAiImagePartParser
{
    public static bool TryCreateImagePart(string? imageSource, out ChatMessageContentPart? imagePart)
    {
        imagePart = null;

        if (string.IsNullOrWhiteSpace(imageSource))
        {
            return false;
        }

        string trimmed = imageSource.Trim();

        if (trimmed.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            return TryParseDataUrl(trimmed, out imagePart);
        }

        if (Uri.TryCreate(trimmed, UriKind.Absolute, out Uri? imageUri)
            && (string.Equals(imageUri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
                || string.Equals(imageUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)))
        {
            imagePart = ChatMessageContentPart.CreateImagePart(imageUri);

            return true;
        }

        return false;
    }

    private static bool TryParseDataUrl(string dataUrl, out ChatMessageContentPart? imagePart)
    {
        imagePart = null;
        int commaIndex = dataUrl.IndexOf(',', StringComparison.Ordinal);

        if (commaIndex <= 5)
        {
            return false;
        }

        string header = dataUrl[5..commaIndex];
        string payload = dataUrl[(commaIndex + 1)..].Trim();

        if (string.IsNullOrWhiteSpace(payload))
        {
            return false;
        }

        string[] headerParts = header.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (headerParts.Length < 2
            || !headerParts.Any(part => string.Equals(part, "base64", StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        string mediaType = headerParts[0];

        if (!mediaType.StartsWith("image/", StringComparison.OrdinalIgnoreCase)
            || mediaType.Length <= "image/".Length
            || mediaType.Any(char.IsWhiteSpace))
        {
            return false;
        }

        try
        {
            byte[] bytes = Convert.FromBase64String(payload);

            if (bytes.Length == 0)
            {
                return false;
            }

            imagePart = ChatMessageContentPart.CreateImagePart(BinaryData.FromBytes(bytes), mediaType.ToLowerInvariant());

            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}

