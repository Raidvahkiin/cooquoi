import { z } from 'zod';

const addToStockLineSchema = z.object({
  productId: z.uuid(),
  quantity: z.number().positive().optional(),
  expiry: z.string().optional(),
  /** The typed line, learned as an alias of a known product. */
  text: z.string().max(200).optional(),
});

/** Market C1: 1-50 product lines; `id` is the client id of the addition and the `Idempotency-Key`, kept so a retry replays. */
export const addToStockSchema = z.object({
  id: z.uuid(),
  lines: z.array(addToStockLineSchema).min(1).max(50),
});

export type AddToStockInput = z.input<typeof addToStockSchema>;
