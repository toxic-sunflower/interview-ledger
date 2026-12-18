import { API_BASE_URL } from "./config";

export type SuspenseStatus = "Suspense" | "Committed" | "Unwound";

export interface Ledger {
  currency: "EUR";
  bookedMinor: number;
  reservedMinor: number;
  availableMinor: number;
}

export interface SuspenseTransaction {
  reference: string;
  amountMinor: number;
  status: SuspenseStatus;
}

export interface CreateSuspenseRequest {
  reference: string;
  amountMinor: number;
}

export class ApiError extends Error {
  readonly status: number;
  readonly code?: string;

  constructor(message: string, status: number, code?: string) {
    super(message);
    this.name = "ApiError";
    this.status = status;
    this.code = code;
  }
}

const GENERIC_ERROR_MESSAGE = "Something went wrong. Try again.";
const API_URL = API_BASE_URL.replace(/\/+$/, "");

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null && !Array.isArray(value);
}

function messageForError(body: unknown): { code?: string; message: string } {
  if (!isRecord(body)) {
    return { message: GENERIC_ERROR_MESSAGE };
  }

  const code = typeof body.code === "string" ? body.code : undefined;
  switch (code) {
    case "insufficient_funds":
      return { code, message: "Insufficient funds." };
    case "reference_conflict":
      return {
        code,
        message: "This reference already exists with a different amount.",
      };
    case "final_state_conflict":
      return { code, message: "This transaction is already in a final state." };
    case "not_found":
      return { code, message: "Transaction not found." };
    case "invalid_request": {
      const errors = isRecord(body.errors) ? Object.values(body.errors) : [];
      const messages = errors.flatMap((fieldErrors) =>
        Array.isArray(fieldErrors)
          ? fieldErrors.filter((message): message is string => typeof message === "string")
          : [],
      );
      return {
        code,
        message: messages.length > 0 ? messages.join(" ") : "Invalid request.",
      };
    }
    default:
      return { code, message: GENERIC_ERROR_MESSAGE };
  }
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  let response: Response;
  try {
    response = await fetch(`${API_URL}${path}`, init);
  } catch {
    throw new ApiError(GENERIC_ERROR_MESSAGE, 0);
  }

  if (!response.ok) {
    let body: unknown;
    try {
      body = await response.json();
    } catch {
      throw new ApiError(GENERIC_ERROR_MESSAGE, response.status);
    }

    const error = messageForError(body);
    throw new ApiError(error.message, response.status, error.code);
  }

  try {
    return (await response.json()) as T;
  } catch {
    throw new ApiError(GENERIC_ERROR_MESSAGE, response.status);
  }
}

export function getLedger(): Promise<Ledger> {
  return request<Ledger>("/api/ledger");
}

export function getSuspenses(): Promise<SuspenseTransaction[]> {
  return request<SuspenseTransaction[]>("/api/suspenses");
}

export function createSuspense(
  suspense: CreateSuspenseRequest,
): Promise<SuspenseTransaction> {
  return request<SuspenseTransaction>("/api/suspenses", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(suspense),
  });
}

export function commitSuspense(reference: string): Promise<SuspenseTransaction> {
  return request<SuspenseTransaction>(
    `/api/suspenses/${encodeURIComponent(reference)}/commit`,
    { method: "POST" },
  );
}

export function unwindSuspense(reference: string): Promise<SuspenseTransaction> {
  return request<SuspenseTransaction>(
    `/api/suspenses/${encodeURIComponent(reference)}/unwind`,
    { method: "POST" },
  );
}
