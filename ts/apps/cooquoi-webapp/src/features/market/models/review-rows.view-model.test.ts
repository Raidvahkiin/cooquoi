import { describe, expect, it } from 'vitest';
import {
  applyOption,
  changePackSize,
  splitSaveError,
  toReviewRows,
  toReviewStatus,
  toSaveProducts,
} from './review-rows.view-model';
import { toSurveyState } from './survey.view-model';

const known = {
  text: 'danette',
  toFix: false,
  questions: [],
  best: {
    kind: 'product' as const,
    productId: 'p1',
    productName: 'Danette',
    ingredientId: 'i1',
    packSize: { amount: 125, unit: 'g' as const },
    confidence: 0.9,
    matchedBy: 'alias' as const,
  },
};
const unresolved = { text: 'zzz', toFix: true, questions: [] };

describe('review rows', () => {
  const rows = toReviewRows(toSurveyState([known, unresolved]));

  it('builds a known row and a row to fix', () => {
    expect(rows.map(toReviewStatus)).toEqual(['known', 'toFix']);
    expect(rows[0]).toMatchObject({ name: 'Danette', productId: 'p1' });
  });

  it('saves nothing when every row is a known product', () => {
    expect(toSaveProducts([rows[0]])).toEqual([]);
  });

  it('turns a known product into a new one when its pack size changes', () => {
    const edited = changePackSize(rows[0], { amount: 500, unit: 'g' });
    expect(toReviewStatus(edited)).toBe('new');
    expect(toSaveProducts([edited])).toEqual([
      {
        id: rows[0].id,
        name: 'Danette',
        ingredientId: 'i1',
        packSize: { amount: 500, unit: 'g' },
        text: 'danette',
      },
    ]);
  });

  it('makes a new product named after the typed text when an ingredient is picked', () => {
    const picked = applyOption(rows[1], {
      id: 'i9',
      label: 'Rice',
      kind: 'ingredient',
      ingredientId: 'i9',
    });
    expect(toReviewStatus(picked)).toBe('new');
    expect(toSaveProducts([picked])[0]).toMatchObject({
      name: 'zzz',
      ingredientId: 'i9',
    });
  });

  it('picks an existing product as known', () => {
    const picked = applyOption(rows[1], {
      id: 'p5',
      label: 'Basmati',
      kind: 'product',
    });
    expect(toReviewStatus(picked)).toBe('known');
  });
});

describe('splitSaveError', () => {
  it('puts a field error on its row, anything else stays general', () => {
    const fieldError = { code: 'validation.maxLength' };
    const error = {
      code: 'common.validation',
      fieldErrors: { 'products[1].name': [fieldError] },
    };
    expect(splitSaveError(error, ['a', 'b'])).toEqual({
      byRow: { b: fieldError },
      general: undefined,
    });
    expect(
      splitSaveError({ code: 'market.productNotEditable' }, ['a']),
    ).toEqual({ byRow: {}, general: { code: 'market.productNotEditable' } });
  });
});
