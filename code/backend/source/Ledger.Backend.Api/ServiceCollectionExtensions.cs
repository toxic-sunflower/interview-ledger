using FluentValidation;
using Ledger.Backend.Api.Errors;
using Ledger.Backend.Api.Validation;

namespace Ledger.Backend.Api;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApiValidationAndErrors(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<ApiOptions>(configuration.GetSection(ApiOptions.Section));
        services.AddSingleton<IValidator<Contracts.CreateSuspenseInput>, CreateSuspenseValidator>();
        services.AddSingleton<IValidator<string?>, ReferenceValidator>();
        services.AddSingleton<RequestValidation>();
        services.AddProblemDetails();
        services.AddExceptionHandler<ApiExceptionHandler>();
        return services;
    }
}
