import type { MarketResolvedLine } from '@cooquoi/api-client';
import { expect, it } from 'vitest';
import { toResolvedLineViewModel } from './resolved-line.view-model';

const base: MarketResolvedLine = {
  text: 'danette 4',
  normalizedText: 'danette 4',
  candidates: [],
  questions: [],
};

it('labels the best candidate with quantity and pack size', () => {
  const line = toResolvedLineViewModel({
    ...base,
    quantity: 4,
    candidates: [
      {
        kind: 'product',
        productName: 'Danette',
        packSize: { amount: 125, unit: 'g' },
        confidence: 0.9,
        matchedBy: 'alias',
      },
      {
        kind: 'newProduct',
        ingredientName: 'Cream',
        confidence: 0.2,
        matchedBy: 'ai',
      },
    ],
  });
  expect(line).toMatchObject({ label: 'Danette ×4 · 125 g', toFix: false });
});

it('falls back to the ingredient name and the typed pack size hint', () => {
  const line = toResolvedLineViewModel({
    ...base,
    packSizeHint: { amount: 1, unit: 'l' },
    candidates: [
      {
        kind: 'newProduct',
        ingredientName: 'Milk',
        confidence: 0.5,
        matchedBy: 'ingredientSearch',
      },
    ],
  });
  expect(line.label).toBe('Milk · 1 l');
});

it('marks a line without candidate as to fix and carries its questions', () => {
  const questions = [{ kind: 'ingredient' as const }];
  expect(toResolvedLineViewModel({ ...base, questions })).toEqual({
    text: 'danette 4',
    label: undefined,
    toFix: true,
    questions,
  });
});
