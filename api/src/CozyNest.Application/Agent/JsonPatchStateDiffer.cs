using System.Text.Json;

namespace CozyNest.Application.Agent;

internal static class JsonPatchStateDiffer
{
    public static IReadOnlyList<JsonPatchOperationItem> ComputePatch(
        JsonElement previousState,
        JsonElement nextState)
    {
        List<JsonPatchOperationItem> operations = [];
        DiffElements(string.Empty, previousState, nextState, operations);

        return operations;
    }

    private static void DiffElements(
        string path,
        JsonElement previous,
        JsonElement next,
        List<JsonPatchOperationItem> operations)
    {
        if (JsonElement.DeepEquals(previous, next))
        {
            return;
        }

        if (previous.ValueKind == JsonValueKind.Object && next.ValueKind == JsonValueKind.Object)
        {
            Dictionary<string, JsonElement> prevProps = [];

            foreach (JsonProperty prop in previous.EnumerateObject())
            {
                prevProps[prop.Name] = prop.Value;
            }

            Dictionary<string, JsonElement> nextProps = [];

            foreach (JsonProperty prop in next.EnumerateObject())
            {
                nextProps[prop.Name] = prop.Value;
            }

            foreach (KeyValuePair<string, JsonElement> kvp in prevProps)
            {
                string childPath = $"{path}/{EscapePointerToken(kvp.Key)}";

                if (!nextProps.TryGetValue(kvp.Key, out JsonElement nextValue))
                {
                    operations.Add(new JsonPatchOperationItem("remove", childPath));
                }
                else if (kvp.Value.ValueKind != JsonValueKind.Null && nextValue.ValueKind == JsonValueKind.Null)
                {
                    operations.Add(new JsonPatchOperationItem("remove", childPath));
                }
                else if (kvp.Value.ValueKind == JsonValueKind.Null && nextValue.ValueKind != JsonValueKind.Null)
                {
                    operations.Add(new JsonPatchOperationItem("add", childPath, nextValue.Clone()));
                }
                else
                {
                    DiffElements(childPath, kvp.Value, nextValue, operations);
                }
            }

            foreach (KeyValuePair<string, JsonElement> kvp in nextProps)
            {
                if (!prevProps.ContainsKey(kvp.Key) && kvp.Value.ValueKind != JsonValueKind.Null)
                {
                    string childPath = $"{path}/{EscapePointerToken(kvp.Key)}";
                    operations.Add(new JsonPatchOperationItem("add", childPath, kvp.Value.Clone()));
                }
            }

            return;
        }

        if (previous.ValueKind == JsonValueKind.Array && next.ValueKind == JsonValueKind.Array)
        {
            DiffArrays(path, previous, next, operations);

            return;
        }

        if (string.IsNullOrEmpty(path))
        {
            return;
        }

        operations.Add(new JsonPatchOperationItem("replace", path, next.Clone()));
    }

    private static void DiffArrays(
        string path,
        JsonElement previous,
        JsonElement next,
        List<JsonPatchOperationItem> operations)
    {
        List<JsonElement> prevItems = [.. previous.EnumerateArray()];
        List<JsonElement> nextItems = [.. next.EnumerateArray()];
        int commonLength = Math.Min(prevItems.Count, nextItems.Count);

        for (int index = 0; index < commonLength; index++)
        {
            if (!JsonElement.DeepEquals(prevItems[index], nextItems[index]))
            {
                operations.Add(new JsonPatchOperationItem("replace", $"{path}/{index}", nextItems[index].Clone()));
            }
        }

        for (int index = commonLength; index < nextItems.Count; index++)
        {
            operations.Add(new JsonPatchOperationItem("add", $"{path}/-", nextItems[index].Clone()));
        }

        for (int index = prevItems.Count - 1; index >= commonLength; index--)
        {
            operations.Add(new JsonPatchOperationItem("remove", $"{path}/{index}"));
        }
    }

    private static string EscapePointerToken(string token) =>
        token.Replace("~", "~0", StringComparison.Ordinal).Replace("/", "~1", StringComparison.Ordinal);
}

