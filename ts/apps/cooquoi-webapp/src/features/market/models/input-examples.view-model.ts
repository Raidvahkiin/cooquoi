import type { MarketProductHistoryEntry } from '@cooquoi/api-client';

const MAX_EXAMPLES = 3;

export type InputExamplesViewModel = {
  lines: string[];
  /** No history yet: the screen shows its own translated example instead of `lines`. */
  isGeneric: boolean;
};

/** Up to 3 example lines from the household's last products and pack sizes. */
export function toInputExamples(
  entries: MarketProductHistoryEntry[],
): InputExamplesViewModel {
  const lines = entries
    .slice(0, MAX_EXAMPLES)
    .map(({ product, lastPackSize }) => {
      const pack = lastPackSize ?? product.packSize;
      return pack
        ? `${product.name} ${pack.amount} ${pack.unit}`
        : product.name;
    });
  return { lines, isGeneric: lines.length === 0 };
}
