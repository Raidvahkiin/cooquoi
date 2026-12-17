'use server';
import {
  type ResolveLinesResult,
  resolveLineInputs,
} from '../queries/resolve-products.query';

/** Re-resolves one line pinned to the ingredient the user picked, to get its pack size choices (Market Q1). */
export async function resolveLineForIngredient(input: {
  text: string;
  ingredientId: string;
}): Promise<ResolveLinesResult> {
  return resolveLineInputs([input]);
}
