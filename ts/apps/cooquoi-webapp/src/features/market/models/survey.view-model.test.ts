import { describe, expect, it } from 'vitest';
import type { ResolvedLineViewModel } from './resolved-line.view-model';
import {
  answerStep,
  replaceLine,
  skipStep,
  toSurveyState,
  toSurveySteps,
} from './survey.view-model';

const settled: ResolvedLineViewModel = {
  text: 'danette',
  toFix: false,
  questions: [],
  best: {
    kind: 'product',
    productId: 'p1',
    ingredientId: 'i1',
    packSize: { amount: 125, unit: 'g' },
    confidence: 0.9,
    matchedBy: 'alias',
  },
};
const asking: ResolvedLineViewModel = {
  text: 'milk',
  toFix: false,
  // Out of order on purpose: the survey sorts them.
  questions: [
    { kind: 'quantity' },
    { kind: 'packSize' },
    { kind: 'ingredient' },
  ],
  best: { kind: 'newProduct', confidence: 0.5, matchedBy: 'ingredientSearch' },
};

describe('survey view model', () => {
  it('queues line by line, ingredient then pack size then quantity, none for a settled line', () => {
    const steps = toSurveySteps(toSurveyState([settled, asking, asking]));
    expect(steps.map((s) => `${s.lineIndex}:${s.question.kind}`)).toEqual([
      '1:ingredient',
      '1:packSize',
      '1:quantity',
      '2:ingredient',
      '2:packSize',
      '2:quantity',
    ]);
  });

  it('removes the answered questions and keeps the answers', () => {
    let state = toSurveyState([asking]);
    state = answerStep(state, {
      lineIndex: 0,
      answer: { kind: 'ingredient', ingredientId: 'i2' },
    });
    state = answerStep(state, {
      lineIndex: 0,
      answer: { kind: 'packSize', packSize: { amount: 1, unit: 'l' } },
    });
    expect(state.lines[0].questions).toEqual([{ kind: 'quantity' }]);
    state = answerStep(state, {
      lineIndex: 0,
      answer: { kind: 'quantity', quantity: 2 },
    });
    expect(state.lines[0]).toMatchObject({
      ingredientId: 'i2',
      packSize: { amount: 1, unit: 'l' },
      quantity: 2,
      questions: [],
    });
  });

  it('links the line to a product when a pack size choice is one', () => {
    const state = answerStep(
      toSurveyState([{ ...asking, questions: [{ kind: 'packSize' }] }]),
      {
        lineIndex: 0,
        answer: {
          kind: 'packSize',
          packSize: { amount: 1, unit: 'l' },
          productId: 'p9',
        },
      },
    );
    expect(state.lines[0].productId).toBe('p9');
    expect(toSurveyState([settled]).lines[0].productId).toBe('p1');
  });

  it('keeps a skipped question open: out of the queue, line keeps it', () => {
    let state = toSurveyState([
      { ...asking, questions: [{ kind: 'quantity' }] },
    ]);
    state = skipStep(state, toSurveySteps(state)[0]);
    expect(toSurveySteps(state)).toEqual([]);
    expect(state.lines[0].questions).toEqual([{ kind: 'quantity' }]);
  });

  it('replaces a line after the ingredient is picked, keeping the pick', () => {
    let state = toSurveyState([asking]);
    state = answerStep(state, {
      lineIndex: 0,
      answer: { kind: 'ingredient', ingredientId: 'i2' },
    });
    state = replaceLine(state, {
      lineIndex: 0,
      line: {
        ...asking,
        questions: [{ kind: 'packSize', packSizeChoices: [] }],
      },
    });
    expect(state.lines[0].ingredientId).toBe('i2');
    expect(state.lines[0].questions).toEqual([
      { kind: 'packSize', packSizeChoices: [] },
    ]);
  });
});
