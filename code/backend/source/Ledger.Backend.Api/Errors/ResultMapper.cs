using Ledger.Backend.Api.Contracts;
using Ledger.Backend.Domain;
using Microsoft.AspNetCore.Http;

namespace Ledger.Backend.Api.Errors;

public static class ResultMapper
{
    public static IResult Map(SuspenseResult r) => r switch
    {
        Created c => Results.Json(TransactionResponse.From(c.Transaction), statusCode: StatusCodes.Status201Created),
        Replayed p => Ok(p.Transaction),
        LedgerNotFound => ProblemFactory.Internal(),
        Conflict k => Map(k),
        _ => throw new InvalidOperationException("Unexpected engine result"),
    };

    public static IResult Map(CommitResult r) => r switch
    {
        Done d => Ok(d.Transaction),
        Replayed p => Ok(p.Transaction),
        LedgerNotFound => ProblemFactory.Internal(),
        NotFound => NotFoundProblem(),
        Conflict k => Map(k),
        _ => throw new InvalidOperationException("Unexpected engine result"),
    };

    public static IResult Map(UnwindResult r) => r switch
    {
        Done d => Ok(d.Transaction),
        Replayed p => Ok(p.Transaction),
        LedgerNotFound => ProblemFactory.Internal(),
        NotFound => NotFoundProblem(),
        Conflict k => Map(k),
        _ => throw new InvalidOperationException("Unexpected engine result"),
    };

    public static IResult Map(LedgerQueryResult r) => r switch
    {
        LedgerSnapshot s => Results.Ok(LedgerResponse.From(s)),
        LedgerNotFound => ProblemFactory.Internal(),
        _ => throw new InvalidOperationException("Unexpected engine result"),
    };

    public static IResult Map(TransactionsQueryResult r) => r switch
    {
        TransactionList l => Results.Ok(l.Items.Select(TransactionResponse.From).ToArray()),
        LedgerNotFound => ProblemFactory.Internal(),
        _ => throw new InvalidOperationException("Unexpected engine result"),
    };

    private static IResult Ok(Transaction t) => Results.Ok(TransactionResponse.From(t));

    private static IResult NotFoundProblem() =>
        ProblemFactory.Result(StatusCodes.Status404NotFound, "Not found", ErrorCodes.NotFound);

    private static IResult Map(Conflict k) => k.Reason switch
    {
        ConflictReason.ReferenceReuse => ProblemFactory.Result(StatusCodes.Status409Conflict, "Reference conflict", ErrorCodes.ReferenceConflict),
        ConflictReason.InsufficientFunds => ProblemFactory.Result(StatusCodes.Status409Conflict, "Insufficient funds", ErrorCodes.InsufficientFunds),
        ConflictReason.FinalState => ProblemFactory.Result(StatusCodes.Status409Conflict, "Final state conflict", ErrorCodes.FinalStateConflict),
        _ => throw new InvalidOperationException("Unexpected conflict reason"),
    };
}
