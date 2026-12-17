import type {
  MarketProductHistoryEntry,
  MarketResolvedLine,
} from '@cooquoi/api-client';

/** Line text decides the outcome: "danette" resolves, "milk" has a question, anything else has no candidate. */
export function resolvedLine(text: string): MarketResolvedLine {
  const base = { text, normalizedText: text.toLowerCase(), questions: [] };
  if (text.startsWith('danette')) {
    return {
      ...base,
      quantity: 4,
      candidates: [
        {
          kind: 'product',
          productId: '0198f0a0-0000-7000-8000-0000000000b1',
          productName: 'Danette',
          packSize: { amount: 125, unit: 'g' },
          confidence: 0.9,
          matchedBy: 'alias',
        },
      ],
    };
  }
  if (text.startsWith('milk')) {
    return {
      ...base,
      candidates: [
        {
          kind: 'newProduct',
          ingredientName: 'Milk',
          confidence: 0.6,
          matchedBy: 'ingredientSearch',
        },
      ],
      questions: [{ kind: 'packSize' }],
    };
  }
  return { ...base, candidates: [] };
}

export const productHistoryFixture: MarketProductHistoryEntry[] = [
  {
    product: {
      id: '0198f0a0-0000-7000-8000-0000000000b1',
      scope: 'household',
      name: 'Danette',
      ingredientRetired: false,
    },
    lastAddedOn: '2026-12-01',
    count: 3,
    lastPackSize: { amount: 125, unit: 'g' },
  },
];
