/**
 * SSN input helpers.
 *
 * The field keeps digits-only state (e.g. "111223333") while the displayed
 * value is formatted XXX-XX-XXXX with all but the last four digits masked,
 * e.g. "•••-••-3333". The full, unmasked value is what gets submitted to
 * the API — masking is display-only, never a substitute for HTTPS.
 */

export const SSN_DIGIT_COUNT = 9;

/** Strips non-digits and truncates to at most 9 digits. */
export function sanitizeSsn(value: string): string {
  return value.replace(/\D/g, "").slice(0, SSN_DIGIT_COUNT);
}

/** Formats 3-2-4 digit groups as XXX-XX-XXXX, e.g. "111-22-3333". */
export function formatSsn(digits: string): string {
  const first = digits.slice(0, 3);
  const middle = digits.slice(3, 5);
  const last = digits.slice(5, 9);
  if (last) return `${first}-${middle}-${last}`;
  if (middle) return `${first}-${middle}`;
  return first;
}

/**
 * Masks all but the last four digits while preserving the formatted layout,
 * e.g. "111223333" -> "•••-••-3333". The mask characters stand in for the
 * hidden digits, so the formatted length stays stable while typing.
 */
export function maskSsn(digits: string): string {
  const visible = digits.slice(-4);
  const maskedCount = Math.max(digits.length - 4, 0);
  const maskedValue = "•".repeat(maskedCount) + visible;
  return formatSsn(maskedValue);
}
