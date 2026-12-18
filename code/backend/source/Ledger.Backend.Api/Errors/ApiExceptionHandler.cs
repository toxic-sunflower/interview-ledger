using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;

namespace Ledger.Backend.Api.Errors;

public sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger, ICorsService cors, ICorsPolicyProvider policies) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        if (exception is OperationCanceledException && context.RequestAborted.IsCancellationRequested)
            return true;

        logger.LogError(exception, "Unhandled exception in {Method} {Path}", context.Request.Method, context.Request.Path);
        // The exception handler clears the response headers; apply the CORS policy again so the browser can read the 500.
        var policy = await policies.GetPolicyAsync(context, null);
        if (policy is not null) cors.ApplyResult(cors.EvaluatePolicy(context, policy), context.Response);
        await ProblemFactory.Internal().ExecuteAsync(context);
        return true;
    }
}
