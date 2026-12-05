using Microsoft.Net.Http.Headers;

namespace CozyNest.Api.Caching;

public static class EntityTagRequestExtensions
{
    public static bool MatchesEntityTag(this HttpRequest request, string entityTag)
    {
        ArgumentNullException.ThrowIfNull(request);

        var current = EntityTagHeaderValue.Parse(entityTag);

        return request.GetTypedHeaders().IfNoneMatch.Any(candidate =>
            candidate.Equals(EntityTagHeaderValue.Any) || candidate.Compare(current, useStrongComparison: false));
    }
}
