using System.ClientModel;
using System.Security.Cryptography;
using System.Text.Json;

using CozyNest.Application.Agent;
using CozyNest.Application.RealEstate;
using CozyNest.Domain.RealEstate;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

using OpenAI;
using OpenAI.Chat;
using OpenAI.Embeddings;

namespace CozyNest.Infrastructure.Ai;

internal sealed class PropertyImageMatcher : IPropertyImageMatcher
{
    private const string DefaultGeminiVisionModel = "gemini-3.5-flash-lite";
    private const string DefaultGeminiEmbeddingModel = "gemini-embedding-001";
    private const string DefaultGeminiEndpoint = "https://generativelanguage.googleapis.com/v1beta/openai/";
    private const int EmbeddingDimensions = 768;

    private readonly IPropertyImageEmbeddingRepository _embeddingRepository;
    private readonly ILogger<PropertyImageMatcher> _logger;
    private readonly string _apiKey;
    private readonly string _visionModel;
    private readonly string _embeddingModel;
    private readonly Uri? _endpoint;

    public PropertyImageMatcher(
        IPropertyImageEmbeddingRepository embeddingRepository,
        IConfiguration configuration,
        ILogger<PropertyImageMatcher> logger)
    {
        ArgumentNullException.ThrowIfNull(embeddingRepository);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(logger);

        _embeddingRepository = embeddingRepository;
        _logger = logger;

        string? configuredGeminiKey = configuration["Gemini:ApiKey"];
        string geminiKey = configuredGeminiKey is not null
            ? configuredGeminiKey
            : Environment.GetEnvironmentVariable("GEMINI_API_KEY") ?? string.Empty;

        if (IsUsableApiKey(geminiKey))
        {
            _apiKey = geminiKey.Trim();
            _visionModel = string.IsNullOrWhiteSpace(configuration["Gemini:Model"])
                ? DefaultGeminiVisionModel
                : configuration["Gemini:Model"]!.Trim();
            _embeddingModel = string.IsNullOrWhiteSpace(configuration["Gemini:EmbeddingModel"])
                ? DefaultGeminiEmbeddingModel
                : configuration["Gemini:EmbeddingModel"]!.Trim();
            string endpointValue = string.IsNullOrWhiteSpace(configuration["Gemini:Endpoint"])
                ? DefaultGeminiEndpoint
                : configuration["Gemini:Endpoint"]!.Trim();
            _endpoint = new Uri(endpointValue);
        }
        else
        {
            _apiKey = string.Empty;
            _visionModel = DefaultGeminiVisionModel;
            _embeddingModel = DefaultGeminiEmbeddingModel;
            _endpoint = null;
        }
    }

    public async Task<ImageVisualSearchResult> RankEligiblePropertiesAsync(
        string? imageDataUrl,
        IReadOnlyCollection<string> eligiblePropertyIds,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(imageDataUrl) || eligiblePropertyIds.Count == 0)
        {
            return new ImageVisualSearchResult(null, []);
        }

        if (!TryDecodeDataUrlBytes(imageDataUrl, out byte[] uploadedBytes))
        {
            return new ImageVisualSearchResult(null, []);
        }

        IReadOnlyList<PropertyImageEmbedding> candidates = await _embeddingRepository.GetByPropertyIdsAsync(
            eligiblePropertyIds,
            cancellationToken);

        if (candidates.Count == 0)
        {
            return new ImageVisualSearchResult(null, []);
        }

        string uploadedSha256 = Convert.ToHexString(SHA256.HashData(uploadedBytes));

        // 1. Fast-path: exact SHA-256 match among eligible properties (100% match + cosine ranking using its stored vector).
        PropertyImageEmbedding? exactCandidate = candidates.FirstOrDefault(c =>
            string.Equals(c.ImageSha256, uploadedSha256, StringComparison.OrdinalIgnoreCase));

        if (exactCandidate is not null && exactCandidate.Embedding.Count > 0)
        {
            IReadOnlyList<ImageVisualMatch> ranked = ScoreAndAggregateByProperty(
                candidates,
                exactCandidate.Embedding,
                uploadedSha256);

            return new ImageVisualSearchResult(exactCandidate.VisualProfile, ranked);
        }

        // 2. Semantic path: Gemini Vision (extract visual concepts) -> Gemini Embedding -> Cosine Similarity.
        if (string.IsNullOrWhiteSpace(_apiKey) || _endpoint is null)
        {
            return new ImageVisualSearchResult(null, []);
        }

        try
        {
            string? visualProfile = await ExtractVisualProfileAsync(imageDataUrl, cancellationToken);

            if (string.IsNullOrWhiteSpace(visualProfile))
            {
                return new ImageVisualSearchResult(null, []);
            }

            IReadOnlyList<float>? queryVector = await GenerateEmbeddingAsync(visualProfile, cancellationToken);

            if (queryVector is null || queryVector.Count == 0)
            {
                return new ImageVisualSearchResult(visualProfile, []);
            }

            IReadOnlyList<ImageVisualMatch> ranked = ScoreAndAggregateByProperty(
                candidates,
                queryVector,
                uploadedSha256);

            return new ImageVisualSearchResult(visualProfile, ranked);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.OpenAiCompletionFailed(ex);

            return new ImageVisualSearchResult(null, []);
        }
    }

    internal static IReadOnlyList<ImageVisualMatch> ScoreAndAggregateByProperty(
        IReadOnlyList<PropertyImageEmbedding> candidates,
        IReadOnlyList<float> queryVector,
        string? uploadedSha256 = null)
    {
        Dictionary<string, ImageVisualMatch> bestPerProperty = new(StringComparer.OrdinalIgnoreCase);

        foreach (PropertyImageEmbedding candidate in candidates)
        {
            bool isExact = !string.IsNullOrWhiteSpace(uploadedSha256)
                && string.Equals(candidate.ImageSha256, uploadedSha256, StringComparison.OrdinalIgnoreCase);

            int similarityPercent = isExact
                ? 100
                : ConvertCosineToPercent(ComputeCosineSimilarity(queryVector, candidate.Embedding));

            var match = new ImageVisualMatch(
                PropertyId: candidate.PropertyId,
                MatchedImageUrl: candidate.ImageUrl,
                MatchedRoomType: candidate.RoomType,
                SimilarityPercent: similarityPercent,
                IsExactMatch: isExact);

            if (!bestPerProperty.TryGetValue(candidate.PropertyId, out ImageVisualMatch? existing)
                || (match.IsExactMatch && !existing.IsExactMatch)
                || (match.IsExactMatch == existing.IsExactMatch && match.SimilarityPercent > existing.SimilarityPercent))
            {
                bestPerProperty[candidate.PropertyId] = match;
            }
        }

        return
        [
            .. bestPerProperty.Values
                .OrderByDescending(m => m.IsExactMatch)
                .ThenByDescending(m => m.SimilarityPercent)
                .ThenBy(m => m.PropertyId, StringComparer.OrdinalIgnoreCase),
        ];
    }

    internal static double ComputeCosineSimilarity(IReadOnlyList<float> first, IReadOnlyList<float> second)
    {
        int length = Math.Min(first.Count, second.Count);

        if (length == 0)
        {
            return 0.0;
        }

        double dot = 0.0;
        double normA = 0.0;
        double normB = 0.0;

        for (int i = 0; i < length; i++)
        {
            double a = first[i];
            double b = second[i];
            dot += a * b;
            normA += a * a;
            normB += b * b;
        }

        if (normA <= 0.0 || normB <= 0.0)
        {
            return 0.0;
        }

        return Math.Clamp(dot / (Math.Sqrt(normA) * Math.Sqrt(normB)), -1.0, 1.0);
    }

    private static int ConvertCosineToPercent(double cosine) =>
        Math.Clamp((int)Math.Round(Math.Max(0.0, cosine) * 100.0), 0, 99);

    private async Task<string?> ExtractVisualProfileAsync(string imageDataUrl, CancellationToken cancellationToken)
    {
        if (!OpenAiImagePartParser.TryCreateImagePart(imageDataUrl, out ChatMessageContentPart? imagePart)
            || imagePart is null)
        {
            return null;
        }

        var chatClient = new ChatClient(
            _visionModel,
            new ApiKeyCredential(_apiKey),
            new OpenAIClientOptions { Endpoint = _endpoint });

        List<ChatMessage> messages =
        [
            new UserChatMessage(
                ChatMessageContentPart.CreateTextPart(
                    "Analizează fotografia imobiliară și returnează STRICT un obiect JSON (fără markdown, fără text suplimentar) cu aceste câmpuri:\n" +
                    "{\"roomType\":\"living|kitchen|bedroom|bathroom|balcony|exterior|other\",\"style\":\"modern|minimalist|scandinav|rustic|clasic|industrial|vechi\",\"brightness\":\"foarte luminos|luminos|mediu|intunecat\",\"furniture\":\"descriere scurta mobilier in romana\",\"flooring\":\"tip parchet/pardoseala in romana\",\"palette\":\"culori dominante in romana\"}"),
                imagePart),
        ];

        ChatCompletion completion = await chatClient.CompleteChatAsync(
            messages,
            new ChatCompletionOptions { Temperature = 0.1f },
            cancellationToken);

        string raw = completion.Content.FirstOrDefault()?.Text?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        raw = StripCodeFences(raw);

        try
        {
            using JsonDocument doc = JsonDocument.Parse(raw);
            JsonElement root = doc.RootElement;

            string roomType = ReadString(root, "roomType", "living").ToLowerInvariant();
            string style = ReadString(root, "style", "modern");
            string brightness = ReadString(root, "brightness", "luminos");
            string furniture = ReadString(root, "furniture", "mobilier modern");
            string flooring = ReadString(root, "flooring", "parchet");
            string palette = ReadString(root, "palette", "tonuri neutre");

            return $"Camera: {roomType}; Stil: {style}; Luminozitate: {brightness}; Mobilier: {furniture}; Pardoseala: {flooring}; Paleta: {palette}";
        }
        catch (JsonException)
        {
            return raw;
        }
    }

    private async Task<IReadOnlyList<float>?> GenerateEmbeddingAsync(string visualProfile, CancellationToken cancellationToken)
    {
        var embeddingClient = new EmbeddingClient(
            _embeddingModel,
            new ApiKeyCredential(_apiKey),
            new OpenAIClientOptions { Endpoint = _endpoint });

        ClientResult<OpenAIEmbedding> result = await embeddingClient.GenerateEmbeddingAsync(
            visualProfile,
            new EmbeddingGenerationOptions { Dimensions = EmbeddingDimensions },
            cancellationToken);

        ReadOnlyMemory<float> vector = result.Value.ToFloats();

        return vector.Length > 0 ? vector.ToArray() : null;
    }

    private static string ReadString(JsonElement root, string propertyName, string fallback) =>
        root.ValueKind == JsonValueKind.Object
        && root.TryGetProperty(propertyName, out JsonElement el)
        && el.ValueKind == JsonValueKind.String
        && !string.IsNullOrWhiteSpace(el.GetString())
            ? el.GetString()!.Trim()
            : fallback;

    private static string StripCodeFences(string value)
    {
        string trimmed = value.Trim();

        if (trimmed.StartsWith("```json", StringComparison.OrdinalIgnoreCase))
        {
            trimmed = trimmed[7..];
        }
        else if (trimmed.StartsWith("```", StringComparison.Ordinal))
        {
            trimmed = trimmed[3..];
        }

        if (trimmed.EndsWith("```", StringComparison.Ordinal))
        {
            trimmed = trimmed[..^3];
        }

        return trimmed.Trim();
    }

    private static bool IsUsableApiKey(string? key) =>
        !string.IsNullOrWhiteSpace(key)
        && !string.Equals(key.Trim(), "your_gemini_api_key_here", StringComparison.OrdinalIgnoreCase)
        && !key.Trim().StartsWith("PUNE_", StringComparison.OrdinalIgnoreCase);

    private static bool TryDecodeDataUrlBytes(string imageDataUrl, out byte[] bytes)
    {
        bytes = [];

        if (!imageDataUrl.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        int commaIndex = imageDataUrl.IndexOf(',', StringComparison.Ordinal);

        if (commaIndex <= 0 || commaIndex >= imageDataUrl.Length - 1)
        {
            return false;
        }

        string header = imageDataUrl[..commaIndex];

        if (!header.Contains(";base64", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        try
        {
            bytes = Convert.FromBase64String(imageDataUrl[(commaIndex + 1)..]);

            return bytes.Length > 0;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}

