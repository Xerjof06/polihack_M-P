using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Mvc.Formatters;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace CozyNest.Api.Errors;

internal sealed class DeepPathJsonFormatter(SystemTextJsonInputFormatter formatter) : IInputFormatter, IApiRequestFormatMetadataProvider
{
    public bool CanRead(InputFormatterContext context) => formatter.CanRead(context);

    public IReadOnlyList<string>? GetSupportedContentTypes(string? contentType, Type objectType) =>
        formatter.GetSupportedContentTypes(contentType, objectType);

    public async Task<InputFormatterResult> ReadAsync(InputFormatterContext context)
    {
        try
        {
            return await formatter.ReadAsync(context);
        }
        catch (InvalidOperationException exception) when (exception.TargetSite?.DeclaringType == typeof(ModelStateDictionary))
        {
            throw new InputFormatterException("The path of the parser's error is too deep for the model state.", exception);
        }
    }
}
