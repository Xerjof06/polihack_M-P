namespace Bmw.Application.Diagnostics;

public sealed record McpToolCallItem(
    string ToolName,
    string Arguments,
    string ResultSummary);
