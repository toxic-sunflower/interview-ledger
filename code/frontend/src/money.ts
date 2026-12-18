const EURO_AMOUNT_PATTERN = /^(\d+)(?:\.(\d{1,2}))?$/;

export function eurosToMinor(euros: string): number {
  const match = EURO_AMOUNT_PATTERN.exec(euros);
  if (!match) {
    throw new RangeError("Amount must be a positive decimal with at most two fraction digits.");
  }

  const whole = match[1];
  const fraction = (match[2] ?? "").padEnd(2, "0");
  const minorDigits = `${whole}${fraction}`.replace(/^0+(?=\d)/, "");
  const amountMinor = Number(minorDigits);

  if (!Number.isSafeInteger(amountMinor) || amountMinor <= 0) {
    throw new RangeError("Amount must be a positive safe integer number of cents.");
  }

  return amountMinor;
}

export function minorToEuros(amountMinor: number): string {
  if (!Number.isSafeInteger(amountMinor)) {
    throw new RangeError("Amount must be a safe integer number of cents.");
  }

  const digits = amountMinor.toString();
  const negative = digits.startsWith("-");
  const unsignedDigits = negative ? digits.slice(1) : digits;
  const paddedDigits = unsignedDigits.padStart(3, "0");
  const whole = paddedDigits.slice(0, -2);
  const fraction = paddedDigits.slice(-2);
  const groupedWhole = whole.replace(/\B(?=(\d{3})+(?!\d))/g, ",");

  return `${negative ? "-" : ""}€${groupedWhole}.${fraction}`;
}
