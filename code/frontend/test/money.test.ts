import { describe, expect, it } from "vitest";
import { eurosToMinor, minorToEuros } from "../src/money";

describe("eurosToMinor", () => {
  it.each([
    ["200", 20000],
    ["200.5", 20050],
    ["200.00", 20000],
    ["0.01", 1],
    ["0.10", 10],
    ["1000.00", 100000],
    ["007.05", 705],
    ["19.99", 1999],
    ["1.15", 115],
    ["90071992547409.91", 9007199254740991],
  ])("converts %s to %d cents", (input, expected) => {
    expect(eurosToMinor(input)).toBe(expected);
  });

  it.each([
    "",
    " ",
    "abc",
    "1.234",
    "1.",
    ".5",
    "-1",
    "+1",
    "1,00",
    "1e3",
    " 1.00",
    "1.00 ",
    "0",
    "0.00",
    "90071992547409.92",
    "99999999999999999999",
  ])("rejects %j", (input) => {
    expect(() => eurosToMinor(input)).toThrow(RangeError);
  });
});

describe("minorToEuros", () => {
  it.each([
    [0, "€0.00"],
    [1, "€0.01"],
    [10, "€0.10"],
    [99, "€0.99"],
    [100, "€1.00"],
    [20000, "€200.00"],
    [100000, "€1,000.00"],
    [123456789, "€1,234,567.89"],
    [-150, "-€1.50"],
  ])("formats %d as %s", (input, expected) => {
    expect(minorToEuros(input)).toBe(expected);
  });

  it.each([1.5, NaN, Infinity, Number.MAX_SAFE_INTEGER + 1])(
    "rejects %s",
    (input) => {
      expect(() => minorToEuros(input)).toThrow(RangeError);
    },
  );

  it("round-trips with eurosToMinor", () => {
    for (const minor of [1, 5, 99, 100, 101, 12345, 100000]) {
      expect(eurosToMinor(minorToEuros(minor).replace(/[€,]/g, ""))).toBe(minor);
    }
  });
});
