namespace Ledger.Backend.Domain;

public union SuspenseResult(Created, Replayed, LedgerNotFound, Conflict);

public union CommitResult(Done, Replayed, LedgerNotFound, NotFound, Conflict);

public union UnwindResult(Done, Replayed, LedgerNotFound, NotFound, Conflict);

public union LedgerQueryResult(LedgerSnapshot, LedgerNotFound);

public union TransactionsQueryResult(TransactionList, LedgerNotFound);
