namespace Ledger.Backend.Domain;

public enum TransactionStatus { Suspense, Committed, Unwound }

public enum ConflictReason { ReferenceReuse, InsufficientFunds, FinalState }

public sealed record Transaction(string Reference, long AmountMinor, TransactionStatus Status);

public sealed record Created(Transaction Transaction);

public sealed record Replayed(Transaction Transaction);

public sealed record Done(Transaction Transaction);

public sealed record LedgerNotFound();

public sealed record NotFound();

public sealed record Conflict(ConflictReason Reason);

public sealed record LedgerSnapshot(string Currency, long BookedMinor, long ReservedMinor, long AvailableMinor);

public sealed record TransactionList(IReadOnlyList<Transaction> Items);
