import type { MarketPackSize } from '@cooquoi/api-client';
import type { ApiError } from '@/shared/api';
import type { SaveProductsInput } from '../schemas/save-products.schema';
import type { ProductOption } from './product-option.view-model';
import type { SurveyState } from './survey.view-model';

/** One line of the review: an existing product, a product to create, or a line still to fix. */
export type ReviewRow = {
  /** Client id of the product if it is created; kept across retries so a replay is safe. */
  id: string;
  text: string;
  name: string;
  productId?: string;
  ingredientId?: string;
  packSize?: MarketPackSize;
  quantity?: number;
  /** ISO date typed for the stock (used when adding to the stock). */
  expiry?: string;
};

export type ReviewStatus = 'known' | 'new' | 'toFix';

/** An existing product stays `known` until its pack size changes: then it is a new product. */
export function toReviewStatus(row: ReviewRow): ReviewStatus {
  if (row.productId) return 'known';
  return row.ingredientId ? 'new' : 'toFix';
}

/** At least one row, none still to fix. */
export const canSaveRows = (rows: ReviewRow[]) =>
  rows.length > 0 && rows.every((row) => toReviewStatus(row) !== 'toFix');

/** One row per line; a line whose ingredient is unanswered, or with no candidate, is to fix. */
export function toReviewRows({ lines }: SurveyState): ReviewRow[] {
  return lines.map((line) => {
    const isOpen = line.questions.some((q) => q.kind === 'ingredient');
    return {
      id: crypto.randomUUID(),
      text: line.text,
      name: line.productName ?? line.text,
      productId: isOpen ? undefined : line.productId,
      ingredientId: isOpen ? undefined : line.ingredientId,
      packSize: line.packSize,
      quantity: line.quantity,
    };
  });
}

/** A different pack size is a different product: the existing one is left as it is (shared ones cannot be edited). */
export function changePackSize(
  row: ReviewRow,
  packSize: MarketPackSize | undefined,
): ReviewRow {
  return { ...row, packSize, productId: undefined };
}

/** A pick replaces the line's product; an ingredient has no pack size yet. */
export function applyOption(row: ReviewRow, option: ProductOption): ReviewRow {
  return option.kind === 'product'
    ? {
        ...row,
        name: option.label,
        productId: option.id,
        ingredientId: option.ingredientId,
        packSize: option.packSize,
      }
    : {
        ...row,
        name: row.text,
        productId: undefined,
        ingredientId: option.id,
        packSize: undefined,
      };
}

/** The products to create, in row order; none when every row is a known product. */
export function toSaveProducts(
  rows: ReviewRow[],
): SaveProductsInput['products'] {
  return rows
    .filter((row) => toReviewStatus(row) === 'new')
    .map(({ id, name, ingredientId, packSize, text }) => ({
      id,
      name,
      ingredientId,
      packSize,
      text,
    }));
}

/** Puts a save error on the row its field error names (`products[2]…`); anything else stays general. */
export function splitSaveError(
  error: ApiError,
  ids: string[],
): { byRow: Record<string, ApiError>; general?: ApiError } {
  const byRow: Record<string, ApiError> = {};
  for (const [field, [first]] of Object.entries(error.fieldErrors ?? {})) {
    const id = ids[Number(/^products\D*(\d+)/.exec(field)?.[1])];
    if (id) byRow[id] ??= first;
  }
  return { byRow, general: Object.keys(byRow).length > 0 ? undefined : error };
}
