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

const saveProductSchema = z.object({
  /** Client id of a new product, kept across retries; the existing id of an edit. */
  id: z.uuid(),
  /** Required for an edit, absent for a create. */
  version: z.number().int().optional(),
  name: z.string().trim().min(1).max(120),
  ingredientId: z.uuid().optional(),
  packSize: z
    .object({ amount: z.number().positive(), unit: z.enum(UNITS) })
    .optional(),
  /** The typed line, learned as an alias. */
  text: z.string().max(200).optional(),
});

/** Market C2: 1-50 creates or edits in one call; `key` is the `Idempotency-Key`, kept so a retry replays. */
export const saveProductsSchema = z.object({
  key: z.uuid(),
  products: z.array(saveProductSchema).min(1).max(50),
});

export type SaveProductsInput = z.input<typeof saveProductsSchema>;
