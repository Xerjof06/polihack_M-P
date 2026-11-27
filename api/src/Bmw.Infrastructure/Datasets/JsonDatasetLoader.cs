using System.Text.Json;

namespace Bmw.Infrastructure.Datasets;

internal static class JsonDatasetLoader
{
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    public static T? Load<T>(string fileName)
    {
        var currentDir = new DirectoryInfo(AppContext.BaseDirectory);

        while (currentDir is not null)
        {
            string candidate = Path.Combine(currentDir.FullName, "shared", "datasets", fileName);

            if (File.Exists(candidate))
            {
                string raw = File.ReadAllText(candidate);

                return JsonSerializer.Deserialize<T>(raw, _jsonOptions);
            }

            currentDir = currentDir.Parent;
        }

        return default;
    }
}
