import type { CommonUnit } from '@cooquoi/api-client';

/** Units the add screens offer, a subset of the API's common units. */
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
