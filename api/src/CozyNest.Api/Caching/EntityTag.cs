using System.Security.Cryptography;
using System.Text.Json;

namespace CozyNest.Api.Caching;

/// <summary>
/// The entity tag of a response body: a quoted SHA-256 of the serialised value.
/// </summary>
public static class EntityTag
{
    private static readonly JsonSerializerOptions _serializerOptions = new(JsonSerializerDefaults.Web);

    public static string Compute<T>(T value)
    {
        byte[] payload = JsonSerializer.SerializeToUtf8Bytes(value, _serializerOptions);

        return $"\"{Convert.ToHexString(SHA256.HashData(payload))}\"";
    }
}
