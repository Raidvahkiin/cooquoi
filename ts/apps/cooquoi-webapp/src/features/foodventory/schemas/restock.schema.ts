import type { CommonUnit } from '@cooquoi/api-client';
import { z } from 'zod';

export const UNITS = [
  'g',
  'kg',
  'ml',
  'l',
  'tsp',
  'tbsp',
  'cup',
  'piece',
  'pack',
  'can',
  'bottle',
  'slice',
  'fillet',
  'clove',
  'bunch',
  'pinch',
] as const satisfies readonly CommonUnit[];

const restockLineSchema = z.object({
  /** Client id of the stock item, kept across retries so a replay creates it once. */
  stockItemId: z.uuid(),
  ingredientId: z.uuid(),
  amount: z
    .number()
    .positive()
    .refine((n) => Math.round(n * 1000) / 1000 === n, 'max 3 decimals'),
  unit: z.enum(UNITS),
  expiry: z.string().optional(),
});

/** Foodventory S1: 1-50 ingredient lines; `key` is the `Idempotency-Key`, kept so a retry replays. */
export const restockSchema = z.object({
  key: z.uuid(),
  lines: z.array(restockLineSchema).min(1).max(50),
});

export type RestockInput = z.input<typeof restockSchema>;
