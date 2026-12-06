using System.Security.Cryptography;

using CozyNest.Api.Tests.Infrastructure;
using CozyNest.Application.Agent;
using CozyNest.Application.RealEstate;
using CozyNest.Domain.RealEstate;
using CozyNest.Infrastructure.Ai;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace CozyNest.Api.Tests.Agent;

public sealed class PropertyImageMatcherTests
{
    [Fact]
    public void ComputeCosineSimilarityReturnsExpectedValuesForIdenticalAndOrthogonalVectors()
    {
        double identical = PropertyImageMatcher.ComputeCosineSimilarity([1f, 2f, 3f], [2f, 4f, 6f]);
        double orthogonal = PropertyImageMatcher.ComputeCosineSimilarity([1f, 0f, 0f], [0f, 1f, 0f]);

        Assert.InRange(identical, 0.9999, 1.0001);
        Assert.InRange(orthogonal, -0.0001, 0.0001);
    }

    [Fact]
    public void ScoreAndAggregateByPropertyUsesMaxCosineSimilarityAcrossMultipleRoomPhotos()
    {
        List<PropertyImageEmbedding> candidates =
        [
            new("prop-a#0", "prop-a", "/img/a-bed.jpg", "bedroom", "Dormitor clasic", "SHA_A0", [0f, 1f, 0f]),
            new("prop-a#1", "prop-a", "/img/a-kitchen.jpg", "kitchen", "Bucătărie modernă albă", "SHA_A1", [0.99f, 0.1f, 0f]),
            new("prop-b#0", "prop-b", "/img/b-living.jpg", "living", "Living rustic", "SHA_B0", [0.5f, 0.5f, 0.7f]),
        ];

        float[] clientKitchenQuery = [1f, 0f, 0f];
        IReadOnlyList<ImageVisualMatch> ranked = PropertyImageMatcher.ScoreAndAggregateByProperty(candidates, clientKitchenQuery);

        Assert.Equal(2, ranked.Count);
        Assert.Equal("prop-a", ranked[0].PropertyId);
        Assert.Equal("kitchen", ranked[0].MatchedRoomType);
        Assert.Equal("/img/a-kitchen.jpg", ranked[0].MatchedImageUrl);
        Assert.True(ranked[0].SimilarityPercent > ranked[1].SimilarityPercent);
    }

    [Fact]
    public async Task ExactSha256MatchRanksFirstAmongEligibleAndRespectsHardPreFilter()
    {
        string repoRoot = ApiTestHost.FindRepositoryRoot();
        string samplePath = Path.Combine(repoRoot, "web", "public", "images", "properties", "prop-cj-12.jpg");
        byte[] bytes = File.ReadAllBytes(samplePath);
        string sha256 = Convert.ToHexString(SHA256.HashData(bytes));
        string dataUrl = "data:image/jpeg;base64," + Convert.ToBase64String(bytes);

        var repo = new InMemoryEmbeddingRepo(
        [
            new("prop-cj-12#0", "prop-cj-12", "/images/properties/prop-cj-12.jpg", "kitchen", "Bucătărie modernă", sha256, [1f, 0f, 0f]),
            new("prop-cj-01#0", "prop-cj-01", "/images/properties/prop-cj-01.jpg", "living", "Living luminos", "OTHER_1", [0.8f, 0.2f, 0f]),
            new("prop-cj-05#0", "prop-cj-05", "/images/properties/prop-cj-05.jpg", "living", "Mobilă veche", "OTHER_2", [0.1f, 0.9f, 0f]),
        ]);

        IConfiguration emptyConfig = new ConfigurationBuilder().Build();
        var matcher = new PropertyImageMatcher(repo, emptyConfig, NullLogger<PropertyImageMatcher>.Instance);

        // When prop-cj-12 IS eligible -> 100% exact match #1, followed by prop-cj-01 (higher cosine) then prop-cj-05.
        ImageVisualSearchResult eligibleResult = await matcher.RankEligiblePropertiesAsync(
            dataUrl,
            ["prop-cj-12", "prop-cj-01", "prop-cj-05"]);

        Assert.Equal(3, eligibleResult.Matches.Count);
        Assert.Equal("prop-cj-12", eligibleResult.Matches[0].PropertyId);
        Assert.Equal(100, eligibleResult.Matches[0].SimilarityPercent);
        Assert.True(eligibleResult.Matches[0].IsExactMatch);
        Assert.Equal("prop-cj-01", eligibleResult.Matches[1].PropertyId);
        Assert.Equal("prop-cj-05", eligibleResult.Matches[2].PropertyId);

        // When prop-cj-12 is excluded by hard pre-filter (e.g. price > 500 EUR) -> NEVER returned!
        ImageVisualSearchResult filteredOutResult = await matcher.RankEligiblePropertiesAsync(
            dataUrl,
            ["prop-cj-01", "prop-cj-05"]);

        Assert.DoesNotContain(filteredOutResult.Matches, m => m.PropertyId == "prop-cj-12");
    }

    private sealed class InMemoryEmbeddingRepo(IReadOnlyList<PropertyImageEmbedding> items) : IPropertyImageEmbeddingRepository
    {
        public Task<IReadOnlyList<PropertyImageEmbedding>> GetByPropertyIdsAsync(
            IReadOnlyCollection<string> propertyIds,
            CancellationToken cancellationToken = default)
        {
            HashSet<string> set = propertyIds.ToHashSet(StringComparer.OrdinalIgnoreCase);

            return Task.FromResult<IReadOnlyList<PropertyImageEmbedding>>(
                [.. items.Where(item => set.Contains(item.PropertyId))]);
        }
    }
}

