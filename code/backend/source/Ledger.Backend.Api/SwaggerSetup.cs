using System.Text.Json.Nodes;
using Ledger.Backend.Api.Contracts;
using Ledger.Backend.Domain;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Ledger.Backend.Api;

public static class SwaggerSetup
{
    public static IServiceCollection AddApiSwagger(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(o =>
        {
            o.SwaggerDoc("v1", new OpenApiInfo { Title = "Ledger API", Version = "v1" });
            o.SchemaFilter<ExamplesSchemaFilter>();
            o.OperationFilter<ErrorExamplesOperationFilter>();
            o.OperationFilter<CreateRequestBodyOperationFilter>();
        });
        return services;
    }

    public static WebApplication UseApiSwagger(this WebApplication app)
    {
        app.UseSwagger();
        app.UseSwaggerUI(o => o.SwaggerEndpoint("/swagger/v1/swagger.json", "Ledger API v1"));
        return app;
    }

    private sealed class ExamplesSchemaFilter : ISchemaFilter
    {
        public void Apply(IOpenApiSchema schema, SchemaFilterContext context)
        {
            if (schema is not OpenApiSchema s) return;

            if (context.Type == typeof(TransactionStatus))
            {
                s.Type = JsonSchemaType.String;
                s.Format = null;
                s.Enum = Enum.GetNames<TransactionStatus>().Select(n => (JsonNode)JsonValue.Create(n)!).ToList();
                return;
            }

            if (context.Type == typeof(CreateSuspenseRequest))
                s.Examples = [new JsonObject { ["reference"] = "TX-001", ["amountMinor"] = 20000 }];
            else if (context.Type == typeof(ErrorResponse))
                s.Examples =
                [new JsonObject
                {
                    ["type"] = "about:blank",
                    ["title"] = "Insufficient funds",
                    ["status"] = 409,
                    ["code"] = "insufficient_funds",
                }];
        }
    }

    // The endpoint reads the body itself so that a wrong content type is a 400, not a 415 from `Accepts`; document the body here.
    private sealed class CreateRequestBodyOperationFilter : IOperationFilter
    {
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            if (context.ApiDescription.RelativePath != "api/suspenses" || context.ApiDescription.HttpMethod != "POST") return;
            var schema = context.SchemaGenerator.GenerateSchema(typeof(CreateSuspenseRequest), context.SchemaRepository);
            operation.RequestBody = new OpenApiRequestBody
            {
                Required = true,
                Content = new Dictionary<string, IOpenApiMediaType> { ["application/json"] = new OpenApiMediaType { Schema = schema } },
            };
        }
    }

    private sealed class ErrorExamplesOperationFilter : IOperationFilter
    {
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            if (operation.Responses is null) return;
            foreach (var (status, response) in operation.Responses)
            {
                if (response.Content is null || !response.Content.TryGetValue("application/problem+json", out var media)) continue;
                JsonNode? example = status switch
                {
                    "400" => new JsonObject
                    {
                        ["type"] = "about:blank", ["title"] = "Invalid request", ["status"] = 400, ["code"] = "invalid_request",
                        ["errors"] = new JsonObject { ["amountMinor"] = new JsonArray("amountMinor must be greater than 0") },
                    },
                    "404" => Problem("Not found", 404, "not_found"),
                    "409" => Problem("Insufficient funds", 409, "insufficient_funds"),
                    "500" => Problem("Internal error", 500, "internal_error"),
                    _ => null,
                };
                if (example is not null && media is OpenApiMediaType m) m.Example = example;
                response.Description = status switch
                {
                    "400" => "Invalid input (code invalid_request)",
                    "404" => "Suspense not found (code not_found)",
                    "409" => context.ApiDescription.RelativePath == "api/suspenses"
                        ? "Conflict (code reference_conflict or insufficient_funds)"
                        : "Conflict (code final_state_conflict)",
                    "500" => "Internal error (code internal_error)",
                    _ => response.Description,
                };
            }
        }

        private static JsonObject Problem(string title, int status, string code) =>
            new() { ["type"] = "about:blank", ["title"] = title, ["status"] = status, ["code"] = code };
    }
}
