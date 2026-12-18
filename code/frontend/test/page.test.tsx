// @vitest-environment jsdom
import { cleanup, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import Home from "../src/app/page";

type Tx = { reference: string; amountMinor: number; status: string };
type Ledger = { currency: string; bookedMinor: number; reservedMinor: number; availableMinor: number };

const GENERIC = "Something went wrong. Try again.";
const fetchMock = vi.fn();

let ledger: Ledger;
let txs: Tx[];

function json(status: number, body: unknown): Response {
  return new Response(JSON.stringify(body), { status, headers: { "Content-Type": "application/json" } });
}

function setLedger(booked: number, reserved: number) {
  ledger = { currency: "EUR", bookedMinor: booked, reservedMinor: reserved, availableMinor: booked - reserved };
}

function calls(method: string, suffix: string): unknown[][] {
  return fetchMock.mock.calls.filter(
    ([url, init]) => (init?.method ?? "GET") === method && String(url).endsWith(suffix),
  );
}

function deferred<T>() {
  let resolve!: (value: T) => void;
  const promise = new Promise<T>((r) => (resolve = r));
  return { promise, resolve };
}

function balance(label: string): string {
  const term = screen.getByText(label);
  return term.nextElementSibling?.textContent ?? "";
}

function row(reference: string): HTMLElement {
  return screen.getByRole("cell", { name: reference }).closest("tr") as HTMLElement;
}

async function loaded() {
  await waitFor(() => expect(screen.queryByText("Loading...")).toBeNull());
}

beforeEach(() => {
  setLedger(100000, 0);
  txs = [];
  fetchMock.mockReset();
  fetchMock.mockImplementation(async (url: string, init?: RequestInit) => {
    const method = init?.method ?? "GET";
    if (method === "GET" && url.endsWith("/api/ledger")) return json(200, ledger);
    if (method === "GET" && url.endsWith("/api/suspenses")) return json(200, txs);
    return json(500, { code: "internal_error" });
  });
  vi.stubGlobal("fetch", fetchMock);
});

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

describe("load states", () => {
  it("shows Loading... first, then balances in euros", async () => {
    const gate = deferred<void>();
    fetchMock.mockImplementation(async (url: string) => {
      await gate.promise;
      return json(200, url.endsWith("/api/ledger") ? ledger : txs);
    });
    render(<Home />);
    expect(screen.getByText("Loading...")).toBeTruthy();
    gate.resolve();
    await waitFor(() => expect(balance("Booked balance")).toBe("€1,000.00"));
    expect(balance("Reserved balance")).toBe("€0.00");
    expect(balance("Available balance")).toBe("€1,000.00");
  });

  it("shows No transactions for an empty list", async () => {
    render(<Home />);
    await loaded();
    expect(screen.getByText("No transactions")).toBeTruthy();
  });

  it("shows a table with reference, amount and status", async () => {
    txs = [{ reference: "TX-1", amountMinor: 20000, status: "Suspense" }];
    render(<Home />);
    expect(await screen.findByText("TX-1")).toBeTruthy();
    const r = row("TX-1");
    expect(within(r).getByText("€200.00")).toBeTruthy();
    expect(within(r).getByText("Suspense")).toBeTruthy();
  });

  it("shows Commit/Unwind only for Suspense rows", async () => {
    txs = [
      { reference: "A", amountMinor: 100, status: "Suspense" },
      { reference: "B", amountMinor: 100, status: "Committed" },
      { reference: "C", amountMinor: 100, status: "Unwound" },
    ];
    render(<Home />);
    await screen.findByText("A");
    expect(within(row("A")).getByRole("button", { name: "Commit" })).toBeTruthy();
    expect(within(row("A")).getByRole("button", { name: "Unwind" })).toBeTruthy();
    expect(within(row("B")).queryByRole("button")).toBeNull();
    expect(within(row("C")).queryByRole("button")).toBeNull();
  });

  it("initial load failure shows the generic alert and Retry, which recovers", async () => {
    fetchMock.mockRejectedValue(new TypeError("ECONNREFUSED"));
    render(<Home />);
    expect((await screen.findByRole("alert")).textContent).toBe(GENERIC);
    const retry = screen.getByRole("button", { name: "Retry" });
    fetchMock.mockImplementation(async (url: string) =>
      json(200, url.endsWith("/api/ledger") ? ledger : txs),
    );
    await userEvent.click(retry);
    await waitFor(() => expect(balance("Booked balance")).toBe("€1,000.00"));
    expect(screen.queryByRole("alert")).toBeNull();
    expect(screen.queryByRole("button", { name: "Retry" })).toBeNull();
  });

  it("does not use localStorage or cookies", async () => {
    render(<Home />);
    await loaded();
    expect(localStorage.length).toBe(0);
    expect(document.cookie).toBe("");
  });
});

describe("create form", () => {
  async function fill(reference: string, amount: string) {
    const user = userEvent.setup();
    await user.type(screen.getByLabelText("Reference"), reference);
    await user.type(screen.getByLabelText("Amount"), amount);
    return user;
  }

  it("has the EUR unit and 0.00 placeholder", async () => {
    render(<Home />);
    await loaded();
    expect(screen.getByText("EUR")).toBeTruthy();
    expect(screen.getByLabelText("Amount").getAttribute("placeholder")).toBe("0.00");
  });

  it("sends integer cents, clears the form and reloads data", async () => {
    render(<Home />);
    await loaded();
    fetchMock.mockImplementation(async (url: string, init?: RequestInit) => {
      if (init?.method === "POST") {
        setLedger(100000, 20000);
        txs = [{ reference: "TX-1", amountMinor: 20000, status: "Suspense" }];
        return json(201, txs[0]);
      }
      return json(200, url.endsWith("/api/ledger") ? ledger : txs);
    });
    const user = await fill("TX-1", "200.00");
    await user.click(screen.getByRole("button", { name: "Create suspense" }));
    expect(await screen.findByText("TX-1")).toBeTruthy();
    const post = calls("POST", "/api/suspenses")[0];
    expect(JSON.parse((post[1] as RequestInit).body as string)).toEqual({ reference: "TX-1", amountMinor: 20000 });
    expect((screen.getByLabelText("Reference") as HTMLInputElement).value).toBe("");
    expect((screen.getByLabelText("Amount") as HTMLInputElement).value).toBe("");
    expect(balance("Reserved balance")).toBe("€200.00");
    expect(balance("Available balance")).toBe("€800.00");
    expect(screen.queryByRole("alert")).toBeNull();
  });

  it("blank reference shows a field error and sends nothing", async () => {
    render(<Home />);
    await loaded();
    const user = await fill("   ", "10.00");
    await user.click(screen.getByRole("button", { name: "Create suspense" }));
    expect(screen.getByText("Reference is required.")).toBeTruthy();
    expect(calls("POST", "/api/suspenses")).toHaveLength(0);
    expect((screen.getByLabelText("Amount") as HTMLInputElement).value).toBe("10.00");
  });

  it.each(["", "abc", "1.234", "-5", "0", "0.00", "1e3", "1,00"])(
    "invalid amount %j shows a field error and sends nothing",
    async (amount) => {
      render(<Home />);
      await loaded();
      const user = userEvent.setup();
      await user.type(screen.getByLabelText("Reference"), "TX-1");
      if (amount) await user.type(screen.getByLabelText("Amount"), amount);
      await user.click(screen.getByRole("button", { name: "Create suspense" }));
      expect(screen.getByText(/positive amount/i)).toBeTruthy();
      expect(calls("POST", "/api/suspenses")).toHaveLength(0);
      expect((screen.getByLabelText("Reference") as HTMLInputElement).value).toBe("TX-1");
    },
  );

  it("field error clears when the field is edited", async () => {
    render(<Home />);
    await loaded();
    const user = await fill("TX-1", "abc");
    await user.click(screen.getByRole("button", { name: "Create suspense" }));
    expect(screen.getByText(/positive amount/i)).toBeTruthy();
    await user.type(screen.getByLabelText("Amount"), "1");
    expect(screen.queryByText(/positive amount/i)).toBeNull();
  });

  it.each([
    [409, "insufficient_funds", "Insufficient funds."],
    [409, "reference_conflict", "This reference already exists with a different amount."],
    [500, "internal_error", GENERIC],
  ])("API %d %s shows the message, keeps the form and reloads", async (status, code, message) => {
    render(<Home />);
    await loaded();
    const before = calls("GET", "/api/ledger").length;
    fetchMock.mockImplementation(async (url: string, init?: RequestInit) =>
      init?.method === "POST" ? json(status, { code }) : json(200, url.endsWith("/api/ledger") ? ledger : txs),
    );
    const user = await fill("TX-1", "5000.00");
    await user.click(screen.getByRole("button", { name: "Create suspense" }));
    expect((await screen.findByRole("alert")).textContent).toBe(message);
    expect(calls("GET", "/api/ledger").length).toBeGreaterThan(before);
    expect((screen.getByLabelText("Reference") as HTMLInputElement).value).toBe("TX-1");
    expect(balance("Booked balance")).toBe("€1,000.00");
  });

  it("400 shows the API messages joined", async () => {
    render(<Home />);
    await loaded();
    fetchMock.mockImplementation(async (url: string, init?: RequestInit) =>
      init?.method === "POST"
        ? json(400, { code: "invalid_request", errors: { reference: ["reference is too long"] } })
        : json(200, url.endsWith("/api/ledger") ? ledger : txs),
    );
    const user = await fill("TX-1", "1.00");
    await user.click(screen.getByRole("button", { name: "Create suspense" }));
    expect((await screen.findByRole("alert")).textContent).toBe("reference is too long");
  });

  it("the alert stays until the next operation, then is cleared", async () => {
    render(<Home />);
    await loaded();
    fetchMock.mockImplementation(async (url: string, init?: RequestInit) =>
      init?.method === "POST" ? json(409, { code: "insufficient_funds" }) : json(200, url.endsWith("/api/ledger") ? ledger : txs),
    );
    const user = await fill("TX-1", "5000.00");
    await user.click(screen.getByRole("button", { name: "Create suspense" }));
    await screen.findByRole("alert");
    fetchMock.mockImplementation(async (url: string, init?: RequestInit) =>
      init?.method === "POST" ? json(201, {}) : json(200, url.endsWith("/api/ledger") ? ledger : txs),
    );
    await user.click(screen.getByRole("button", { name: "Create suspense" }));
    await waitFor(() => expect(screen.queryByRole("alert")).toBeNull());
  });

  it("prevents double submit while a request is in flight", async () => {
    render(<Home />);
    await loaded();
    const gate = deferred<Response>();
    fetchMock.mockImplementation(async (url: string, init?: RequestInit) =>
      init?.method === "POST" ? gate.promise : json(200, url.endsWith("/api/ledger") ? ledger : txs),
    );
    const user = await fill("TX-1", "1.00");
    const button = screen.getByRole("button", { name: "Create suspense" });
    await user.dblClick(button);
    await waitFor(() => expect((button as HTMLButtonElement).disabled).toBe(true));
    expect((screen.getByLabelText("Reference") as HTMLInputElement).disabled).toBe(true);
    expect((screen.getByLabelText("Amount") as HTMLInputElement).disabled).toBe(true);
    expect(calls("POST", "/api/suspenses")).toHaveLength(1);
    gate.resolve(json(201, {}));
    await waitFor(() => expect((button as HTMLButtonElement).disabled).toBe(false));
    expect(calls("POST", "/api/suspenses")).toHaveLength(1);
  });

  it("a network failure shows the generic message", async () => {
    render(<Home />);
    await loaded();
    fetchMock.mockImplementation(async (url: string, init?: RequestInit) => {
      if (init?.method === "POST") throw new TypeError("ECONNREFUSED");
      return json(200, url.endsWith("/api/ledger") ? ledger : txs);
    });
    const user = await fill("TX-1", "1.00");
    await user.click(screen.getByRole("button", { name: "Create suspense" }));
    expect((await screen.findByRole("alert")).textContent).toBe(GENERIC);
  });
});

describe("row actions", () => {
  beforeEach(() => {
    txs = [
      { reference: "A/1", amountMinor: 500, status: "Suspense" },
      { reference: "B", amountMinor: 700, status: "Suspense" },
    ];
    setLedger(100000, 1200);
  });

  it.each(["Commit", "Unwind"])("%s calls the encoded path and reloads", async (label) => {
    render(<Home />);
    await screen.findByText("A/1");
    fetchMock.mockImplementation(async (url: string, init?: RequestInit) => {
      if (init?.method === "POST") {
        txs = [{ reference: "A/1", amountMinor: 500, status: label === "Commit" ? "Committed" : "Unwound" }, txs[1]];
        return json(200, txs[0]);
      }
      return json(200, url.endsWith("/api/ledger") ? ledger : txs);
    });
    await userEvent.click(within(row("A/1")).getByRole("button", { name: label }));
    await waitFor(() =>
      expect(within(row("A/1")).queryByRole("button")).toBeNull(),
    );
    expect(calls("POST", `/api/suspenses/${encodeURIComponent("A/1")}/${label.toLowerCase()}`)).toHaveLength(1);
  });

  it.each([
    [409, "final_state_conflict", "This transaction is already in a final state."],
    [404, "not_found", "Transaction not found."],
    [500, "internal_error", GENERIC],
  ])("API %d %s shows the message and reloads", async (status, code, message) => {
    render(<Home />);
    await screen.findByText("B");
    const before = calls("GET", "/api/suspenses").length;
    fetchMock.mockImplementation(async (url: string, init?: RequestInit) =>
      init?.method === "POST" ? json(status, { code }) : json(200, url.endsWith("/api/ledger") ? ledger : txs),
    );
    await userEvent.click(within(row("B")).getByRole("button", { name: "Commit" }));
    expect((await screen.findByRole("alert")).textContent).toBe(message);
    expect(calls("GET", "/api/suspenses").length).toBeGreaterThan(before);
  });

  it("disables all controls while in flight and ignores a second click", async () => {
    render(<Home />);
    await screen.findByText("B");
    const gate = deferred<Response>();
    fetchMock.mockImplementation(async (url: string, init?: RequestInit) =>
      init?.method === "POST" ? gate.promise : json(200, url.endsWith("/api/ledger") ? ledger : txs),
    );
    const user = userEvent.setup();
    const commit = within(row("B")).getByRole("button", { name: "Commit" });
    await user.dblClick(commit);
    await waitFor(() => expect((commit as HTMLButtonElement).disabled).toBe(true));
    expect((within(row("B")).getByRole("button", { name: "Unwind" }) as HTMLButtonElement).disabled).toBe(true);
    expect((within(row("A/1")).getByRole("button", { name: "Commit" }) as HTMLButtonElement).disabled).toBe(true);
    expect(calls("POST", "/api/suspenses/B/commit")).toHaveLength(1);
    gate.resolve(json(200, {}));
    await waitFor(() => expect((commit as HTMLButtonElement).disabled).toBe(false));
    expect(calls("POST", "/api/suspenses/B/commit")).toHaveLength(1);
  });

  it("when the reload fails after a successful operation, the generic alert shows", async () => {
    render(<Home />);
    await screen.findByText("B");
    fetchMock.mockImplementation(async (_url: string, init?: RequestInit) => {
      if (init?.method === "POST") return json(200, {});
      throw new TypeError("down");
    });
    await userEvent.click(within(row("B")).getByRole("button", { name: "Unwind" }));
    expect((await screen.findByRole("alert")).textContent).toBe(GENERIC);
    expect(screen.getByText("B")).toBeTruthy();
  });
});
