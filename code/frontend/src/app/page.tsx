"use client";

import { useEffect, useRef, useState, type FormEvent } from "react";
import {
  ApiError,
  commitSuspense,
  createSuspense,
  getLedger,
  getSuspenses,
  type Ledger,
  type SuspenseTransaction,
  unwindSuspense,
} from "../api";
import { eurosToMinor, minorToEuros } from "../money";

const GENERIC_ERROR_MESSAGE = "Something went wrong. Try again.";

async function fetchPageData(): Promise<{
  ledger: Ledger;
  transactions: SuspenseTransaction[];
}> {
  const [ledger, transactions] = await Promise.all([getLedger(), getSuspenses()]);
  return { ledger, transactions };
}

export default function Home() {
  const [ledger, setLedger] = useState<Ledger | null>(null);
  const [transactions, setTransactions] = useState<SuspenseTransaction[]>([]);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [reference, setReference] = useState("");
  const [amount, setAmount] = useState("");
  const [referenceError, setReferenceError] = useState<string | null>(null);
  const [amountError, setAmountError] = useState<string | null>(null);
  // Serialize mutations through their readback so stale GETs cannot win a race.
  const mutationLock = useRef(false);
  const [isMutating, setIsMutating] = useState(false);

  useEffect(() => {
    let active = true;

    fetchPageData()
      .then((data) => {
        if (active) {
          setLedger(data.ledger);
          setTransactions(data.transactions);
        }
      })
      .catch(() => {
        if (active) {
          setErrorMessage(GENERIC_ERROR_MESSAGE);
        }
      })
      .finally(() => {
        if (active) {
          setIsLoading(false);
        }
      });

    return () => {
      active = false;
    };
  }, []);

  async function retryLoad() {
    setIsLoading(true);
    setErrorMessage(null);

    try {
      const data = await fetchPageData();
      setLedger(data.ledger);
      setTransactions(data.transactions);
    } catch {
      setErrorMessage(GENERIC_ERROR_MESSAGE);
    } finally {
      setIsLoading(false);
    }
  }

  async function handleCreateSuspense(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (mutationLock.current) {
      return;
    }

    setErrorMessage(null);
    const nextReferenceError = reference.trim()
      ? null
      : "Reference is required.";
    let amountMinor: number | null = null;
    let nextAmountError: string | null = null;
    try {
      amountMinor = eurosToMinor(amount);
    } catch {
      nextAmountError = "Enter a positive amount with up to two decimal places.";
    }

    setReferenceError(nextReferenceError);
    setAmountError(nextAmountError);
    if (nextReferenceError || nextAmountError || amountMinor === null) {
      return;
    }

    mutationLock.current = true;
    setIsMutating(true);

    let operationError: string | null = null;
    try {
      try {
        await createSuspense({ reference, amountMinor });
        setReference("");
        setAmount("");
      } catch (error) {
        operationError =
          error instanceof ApiError ? error.message : GENERIC_ERROR_MESSAGE;
      }

      try {
        const data = await fetchPageData();
        setLedger(data.ledger);
        setTransactions(data.transactions);
      } catch {
        operationError ??= GENERIC_ERROR_MESSAGE;
      }

      setErrorMessage(operationError);
    } finally {
      mutationLock.current = false;
      setIsMutating(false);
    }
  }

  async function handleTransactionAction(
    reference: string,
    action: "commit" | "unwind",
  ) {
    if (mutationLock.current) {
      return;
    }

    mutationLock.current = true;
    setIsMutating(true);
    setErrorMessage(null);

    let operationError: string | null = null;
    try {
      try {
        if (action === "commit") {
          await commitSuspense(reference);
        } else {
          await unwindSuspense(reference);
        }
      } catch (error) {
        operationError =
          error instanceof ApiError ? error.message : GENERIC_ERROR_MESSAGE;
      }

      try {
        const data = await fetchPageData();
        setLedger(data.ledger);
        setTransactions(data.transactions);
      } catch {
        operationError ??= GENERIC_ERROR_MESSAGE;
      }

      setErrorMessage(operationError);
    } finally {
      mutationLock.current = false;
      setIsMutating(false);
    }
  }

  return (
    <main className="page-shell">
      <h1>Ledger</h1>

      {errorMessage && <p role="alert">{errorMessage}</p>}

      {ledger === null &&
        (isLoading ? (
          <p>Loading...</p>
        ) : (
          <button type="button" onClick={retryLoad}>
            Retry
          </button>
        ))}

      {
        <>
          <section aria-labelledby="create-heading" className="panel">
            <h2 id="create-heading">Create suspense</h2>
            <form className="create-form" onSubmit={handleCreateSuspense}>
              <div className="form-field">
                <label htmlFor="reference">Reference</label>
                <input
                  autoComplete="off"
                  disabled={isMutating}
                  id="reference"
                  name="reference"
                  onChange={(event) => {
                    setReference(event.target.value);
                    setReferenceError(null);
                  }}
                  type="text"
                  value={reference}
                  aria-describedby={referenceError ? "reference-error" : undefined}
                />
                {referenceError && (
                  <p className="field-error" id="reference-error">
                    {referenceError}
                  </p>
                )}
              </div>
              <div className="form-field">
                <label htmlFor="amount">Amount</label>
                <div className="amount-input">
                  <input
                    disabled={isMutating}
                    id="amount"
                    inputMode="decimal"
                    name="amount"
                    onChange={(event) => {
                      setAmount(event.target.value);
                      setAmountError(null);
                    }}
                    placeholder="0.00"
                    type="text"
                    value={amount}
                    aria-describedby={amountError ? "amount-error" : undefined}
                  />
                  <span>EUR</span>
                </div>
                {amountError && (
                  <p className="field-error" id="amount-error">
                    {amountError}
                  </p>
                )}
              </div>
              <button disabled={isMutating || ledger === null} type="submit">
                Create suspense
              </button>
            </form>
          </section>

          <section aria-labelledby="balances-heading" className="panel">
            <h2 id="balances-heading">Balances</h2>
            <dl className="balances">
              <div>
                <dt>Booked balance</dt>
                <dd>{ledger ? minorToEuros(ledger.bookedMinor) : "—"}</dd>
              </div>
              <div>
                <dt>Reserved balance</dt>
                <dd>{ledger ? minorToEuros(ledger.reservedMinor) : "—"}</dd>
              </div>
              <div>
                <dt>Available balance</dt>
                <dd>{ledger ? minorToEuros(ledger.availableMinor) : "—"}</dd>
              </div>
            </dl>
          </section>

          <section aria-labelledby="transactions-heading" className="panel">
            <h2 id="transactions-heading">Transactions</h2>
            {transactions.length === 0 ? (
              <p>No transactions</p>
            ) : (
              <div className="table-scroll">
                <table>
                  <thead>
                    <tr>
                      <th scope="col">Reference</th>
                      <th scope="col">Amount</th>
                      <th scope="col">Status</th>
                      <th scope="col">Actions</th>
                    </tr>
                  </thead>
                  <tbody>
                    {transactions.map((transaction) => {
                      const canAct = transaction.status === "Suspense";

                      return (
                        <tr key={transaction.reference}>
                          <td>{transaction.reference}</td>
                          <td>{minorToEuros(transaction.amountMinor)}</td>
                          <td>{transaction.status}</td>
                          <td>
                            {canAct && (
                              <div className="row-actions">
                                <button
                                  type="button"
                                  disabled={isMutating}
                                  onClick={() =>
                                    void handleTransactionAction(
                                      transaction.reference,
                                      "commit",
                                    )
                                  }
                                >
                                  Commit
                                </button>
                                <button
                                  type="button"
                                  disabled={isMutating}
                                  onClick={() =>
                                    void handleTransactionAction(
                                      transaction.reference,
                                      "unwind",
                                    )
                                  }
                                >
                                  Unwind
                                </button>
                              </div>
                            )}
                          </td>
                        </tr>
                      );
                    })}
                  </tbody>
                </table>
              </div>
            )}
          </section>
        </>
      }
    </main>
  );
}
