import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import {
  ApiError,
  commitSuspense,
  createSuspense,
  getLedger,
  getSuspenses,
  unwindSuspense,
} from "../src/api";

const BASE = "http://localhost:8080";
const GENERIC = "Something went wrong. Try again.";

const fetchMock = vi.fn();

function json(status: number, body: unknown): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { "Content-Type": "application/json" },
  });
}

async function failure(promise: Promise<unknown>): Promise<ApiError> {
  try {
    await promise;
  } catch (error) {
    expect(error).toBeInstanceOf(ApiError);
    return error as ApiError;
  }
  throw new Error("expected the call to reject");
}

beforeEach(() => {
  fetchMock.mockReset();
  vi.stubGlobal("fetch", fetchMock);
});

afterEach(() => {
  vi.unstubAllGlobals();
});

describe("endpoints", () => {
  it("getLedger calls GET /api/ledger", async () => {
    const ledger = { currency: "EUR", bookedMinor: 100000, reservedMinor: 0, availableMinor: 100000 };
    fetchMock.mockResolvedValue(json(200, ledger));
    await expect(getLedger()).resolves.toEqual(ledger);
    expect(fetchMock).toHaveBeenCalledTimes(1);
    expect(fetchMock.mock.calls[0][0]).toBe(`${BASE}/api/ledger`);
    expect(fetchMock.mock.calls[0][1]?.method ?? "GET").toBe("GET");
  });

  it("getSuspenses calls GET /api/suspenses", async () => {
    const list = [{ reference: "TX-1", amountMinor: 100, status: "Suspense" }];
    fetchMock.mockResolvedValue(json(200, list));
    await expect(getSuspenses()).resolves.toEqual(list);
    expect(fetchMock.mock.calls[0][0]).toBe(`${BASE}/api/suspenses`);
    expect(fetchMock.mock.calls[0][1]?.method ?? "GET").toBe("GET");
  });

  it("createSuspense posts the JSON body with integer cents", async () => {
    const created = { reference: "TX-1", amountMinor: 20000, status: "Suspense" };
    fetchMock.mockResolvedValue(json(201, created));
    await expect(createSuspense({ reference: "TX-1", amountMinor: 20000 })).resolves.toEqual(created);
    const [url, init] = fetchMock.mock.calls[0];
    expect(url).toBe(`${BASE}/api/suspenses`);
    expect(init.method).toBe("POST");
    expect(init.headers["Content-Type"]).toBe("application/json");
    expect(JSON.parse(init.body)).toEqual({ reference: "TX-1", amountMinor: 20000 });
  });

  it("createSuspense treats a 200 replay as success", async () => {
    const replay = { reference: "TX-1", amountMinor: 20000, status: "Suspense" };
    fetchMock.mockResolvedValue(json(200, replay));
    await expect(createSuspense({ reference: "TX-1", amountMinor: 20000 })).resolves.toEqual(replay);
  });

  it.each([
    ["commit", commitSuspense],
    ["unwind", unwindSuspense],
  ])("%s posts to the reference path without a body", async (action, fn) => {
    fetchMock.mockResolvedValue(json(200, { reference: "TX-1", amountMinor: 1, status: "Committed" }));
    await fn("TX-1");
    const [url, init] = fetchMock.mock.calls[0];
    expect(url).toBe(`${BASE}/api/suspenses/TX-1/${action}`);
    expect(init.method).toBe("POST");
    expect(init.body).toBeUndefined();
  });

  it.each([
    ["commit", commitSuspense],
    ["unwind", unwindSuspense],
  ])("%s URL-encodes the reference", async (action, fn) => {
    fetchMock.mockResolvedValue(json(200, {}));
    await fn("a/b c?#%");
    expect(fetchMock.mock.calls[0][0]).toBe(
      `${BASE}/api/suspenses/${encodeURIComponent("a/b c?#%")}/${action}`,
    );
  });
});

describe("error normalization (FR-05)", () => {
  it.each([
    [409, "insufficient_funds", "Insufficient funds."],
    [409, "reference_conflict", "This reference already exists with a different amount."],
    [409, "final_state_conflict", "This transaction is already in a final state."],
    [404, "not_found", "Transaction not found."],
    [500, "internal_error", GENERIC],
    [418, "something_new", GENERIC],
  ])("%d %s maps to a meaningful message", async (status, code, message) => {
    fetchMock.mockResolvedValue(json(status, { title: "raw title", status, code, traceId: "t" }));
    const error = await failure(createSuspense({ reference: "TX-1", amountMinor: 1 }));
    expect(error.message).toBe(message);
    expect(error.status).toBe(status);
    expect(error.code).toBe(code);
  });

  it("joins invalid_request messages", async () => {
    fetchMock.mockResolvedValue(
      json(400, {
        code: "invalid_request",
        errors: {
          reference: ["reference must not be empty"],
          amountMinor: ["amountMinor must be greater than 0"],
        },
      }),
    );
    const error = await failure(createSuspense({ reference: "", amountMinor: 0 }));
    expect(error.message).toBe("reference must not be empty amountMinor must be greater than 0");
  });

  it.each([
    ["errors absent", { code: "invalid_request" }],
    ["errors empty", { code: "invalid_request", errors: {} }],
    ["errors malformed", { code: "invalid_request", errors: { reference: "x", amountMinor: [1] } }],
  ])("invalid_request with %s gives Invalid request.", async (_name, body) => {
    fetchMock.mockResolvedValue(json(400, body));
    const error = await failure(createSuspense({ reference: " ", amountMinor: 1 }));
    expect(error.message).toBe("Invalid request.");
  });

  it("does not leak raw bodies, stack traces or exception text", async () => {
    fetchMock.mockResolvedValue(
      json(500, {
        code: "internal_error",
        title: "Internal error",
        detail: "NpgsqlException at Ledger.Engine.Foo() secret-connection-string",
        stackTrace: "at System.Foo",
      }),
    );
    const error = await failure(getLedger());
    expect(error.message).toBe(GENERIC);
    expect(error.message).not.toMatch(/Npgsql|stack|secret|Internal error/i);
  });

  it("maps a network failure to the generic message", async () => {
    fetchMock.mockRejectedValue(new TypeError("fetch failed: ECONNREFUSED 127.0.0.1:8080"));
    const error = await failure(getLedger());
    expect(error.message).toBe(GENERIC);
    expect(error.message).not.toMatch(/ECONNREFUSED/);
  });

  it("maps an unparsable error body to the generic message", async () => {
    fetchMock.mockResolvedValue(new Response("<html>Bad Gateway at nginx</html>", { status: 502 }));
    const error = await failure(getSuspenses());
    expect(error.message).toBe(GENERIC);
    expect(error.status).toBe(502);
  });

  it("maps an unparsable success body to the generic message", async () => {
    fetchMock.mockResolvedValue(new Response("not json", { status: 200 }));
    const error = await failure(getLedger());
    expect(error.message).toBe(GENERIC);
  });

  it.each([null, "text", [1, 2], 42])("maps a non-object error body %j to the generic message", async (body) => {
    fetchMock.mockResolvedValue(json(500, body));
    const error = await failure(getLedger());
    expect(error.message).toBe(GENERIC);
  });

  it.each([
    ["commit", () => commitSuspense("NOPE")],
    ["unwind", () => unwindSuspense("NOPE")],
  ])("%s on a missing reference gives not_found message", async (_n, call) => {
    fetchMock.mockResolvedValue(json(404, { code: "not_found" }));
    const error = await failure(call());
    expect(error.message).toBe("Transaction not found.");
  });
});
