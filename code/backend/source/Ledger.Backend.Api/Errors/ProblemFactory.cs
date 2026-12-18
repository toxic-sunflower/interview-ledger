using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Ledger.Backend.Api.Errors;

public static class ErrorCodes
{
    public const string InvalidRequest = "invalid_request";
    public const string NotFound = "not_found";
    public const string ReferenceConflict = "reference_conflict";
    public const string InsufficientFunds = "insufficient_funds";
    public const string FinalStateConflict = "final_state_conflict";
    public const string InternalError = "internal_error";
}

public static class ProblemFactory
{
    public static ProblemDetails Create(int status, string title, string code)
    {
        var problem = new ProblemDetails { Type = "about:blank", Title = title, Status = status };
        problem.Extensions["code"] = code;
        return problem;
    }

    public static IResult Result(int status, string title, string code) =>
        Results.Problem(Create(status, title, code));

    public static IResult InvalidBody() =>
        Result(StatusCodes.Status400BadRequest, "Invalid request", ErrorCodes.InvalidRequest);

    public static IResult Invalid(IReadOnlyDictionary<string, string[]> errors)
    {
        var problem = Create(StatusCodes.Status400BadRequest, "Invalid request", ErrorCodes.InvalidRequest);
        problem.Extensions["errors"] = errors;
        return Results.Problem(problem);
    }

    public static IResult Internal() =>
        Result(StatusCodes.Status500InternalServerError, "Internal error", ErrorCodes.InternalError);
}
