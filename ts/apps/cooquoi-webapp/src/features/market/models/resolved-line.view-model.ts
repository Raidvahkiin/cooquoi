import type {
  MarketCandidate,
  MarketPackSize,
  MarketResolvedLine,
} from '@cooquoi/api-client';

export type ResolvedLineViewModel = {
  text: string;
  /** "Danette ×4 · 125 g" for the best candidate, `undefined` when there is none. */
  label?: string;
  /** No candidate: the line needs fixing. */
  toFix: boolean;
  /** Follow-up questions, answered one at a time by the question flow. */
  questions: MarketResolvedLine['questions'];
  /** What the survey starts from: the best candidate and the quantity and pack size typed. */
  best?: MarketCandidate;
  quantity?: number;
  packSizeHint?: MarketPackSize;
};

function toLabel(candidate: MarketCandidate, line: MarketResolvedLine): string {
  const name = candidate.productName ?? candidate.ingredientName ?? line.text;
  const quantity = line.quantity ? ` ×${line.quantity}` : '';
  const pack = candidate.packSize ?? line.packSizeHint;
  // shortcut: the unit shows as its code (g, ml, pack); translate it when T03 edits pack sizes.
  return `${name}${quantity}${pack ? ` · ${pack.amount} ${pack.unit}` : ''}`;
}

/** The API ranks candidates: the first is the best. */
export function toResolvedLineViewModel(
  line: MarketResolvedLine,
): ResolvedLineViewModel {
  const best = line.candidates[0];
  return {
    text: line.text,
    label: best ? toLabel(best, line) : undefined,
    toFix: !best,
    questions: line.questions,
    best,
    quantity: line.quantity,
    packSizeHint: line.packSizeHint,
  };
}
