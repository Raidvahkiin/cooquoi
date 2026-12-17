import { z } from 'zod';

/** E04-OQ8: the most lines one submit resolves (the API accepts 1-50). */
export const MAX_ADD_LINES = 50;

const MAX_TEXT_LENGTH = 5000;

const firstValue = (value: unknown) =>
  Array.isArray(value) ? value[0] : value;

// Invalid input falls back to empty instead of failing the page: the URL is user-editable.
const addSearchSchema = z.object({
  q: z.preprocess(firstValue, z.string().max(MAX_TEXT_LENGTH)).catch(''),
});

/** Parses the page's `searchParams` (`?q=` holds the typed text). */
export function parseAddSearchParams(
  searchParams: Record<string, string | string[] | undefined>,
): { text: string } {
  return { text: addSearchSchema.parse(searchParams).q };
}

/** Splits typed text on newlines, commas and semicolons; trims, drops empties, keeps the first 50. */
export function parseAddList(text: string): string[] {
  return text
    .split(/[\n,;]/)
    .map((line) => line.trim())
    .filter(Boolean)
    .slice(0, MAX_ADD_LINES);
}
