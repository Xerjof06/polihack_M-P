using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Formatters;

namespace CozyNest.Api.Errors;

public static class ErrorResponseExtensions
{
    private const int JsonDepth = 31;
    private const int ValidationDepth = 33;

    public static IServiceCollection AddApiErrorResponses(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.Configure<MvcOptions>(options => options.ModelMetadataDetailsProviders.Add(new ValidationCodeMetadataProvider()));
        services.Configure<MvcOptions>(UseDeepPathJsonFormatter);
        services.Configure<JsonOptions>(options => options.JsonSerializerOptions.MaxDepth = JsonDepth);
        services.Configure<MvcOptions>(options => options.MaxValidationDepth = ValidationDepth);
        services.Configure<ApiBehaviorOptions>(options =>
        {
            options.SuppressMapClientErrors = true;
            options.InvalidModelStateResponseFactory = ValidationRefusals.FromModelState;
        });

        return services;
    }

    private static void UseDeepPathJsonFormatter(MvcOptions options)
    {
        SystemTextJsonInputFormatter formatter = options.InputFormatters.OfType<SystemTextJsonInputFormatter>().Single();

        options.InputFormatters[options.InputFormatters.IndexOf(formatter)] = new DeepPathJsonFormatter(formatter);
    }
}
