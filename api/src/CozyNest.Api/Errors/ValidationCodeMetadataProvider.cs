using System.ComponentModel.DataAnnotations;

using CozyNest.Application.Errors;

using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace CozyNest.Api.Errors;

internal sealed class ValidationCodeMetadataProvider : IValidationMetadataProvider
{
    private static readonly Dictionary<string, ErrorCode> _codesByMessage = new(StringComparer.Ordinal)
    {
        [ErrorCode.Required.Value] = ErrorCode.Required,
        [ErrorCode.TooLong.Value] = ErrorCode.TooLong,
        [ErrorCode.TooShort.Value] = ErrorCode.TooShort,
    };

    public void CreateValidationMetadata(ValidationMetadataProviderContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        foreach (ValidationAttribute attribute in context.ValidationMetadata.ValidatorMetadata.OfType<ValidationAttribute>())
        {
            if (attribute.ErrorMessageResourceName is null && CodeFor(attribute) is { } code)
            {
                attribute.ErrorMessage = code.Value;
            }
        }
    }

    public static ErrorCode CodeOf(string? message) =>
        message is not null && _codesByMessage.TryGetValue(message, out ErrorCode? code) ? code : ErrorCode.InvalidValue;

    private static ErrorCode? CodeFor(ValidationAttribute attribute) => attribute switch
    {
        RequiredAttribute => ErrorCode.Required,
        MaxLengthAttribute => ErrorCode.TooLong,
        MinLengthAttribute => ErrorCode.TooShort,
        _ => null,
    };
}
