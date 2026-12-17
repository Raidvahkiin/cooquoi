'use client';

import { useState } from 'react';
import type { ResolvedLineViewModel } from '../../models/resolved-line.view-model';
import {
  answerStep,
  replaceLine,
  type SurveyAnswer,
  type SurveyState,
  skipStep,
  toSurveyState,
  toSurveySteps,
} from '../../models/survey.view-model';
import type { ResolveLinesResult } from '../../queries/resolve-products.query';

export type ResolveLine = (input: {
  text: string;
  ingredientId: string;
}) => Promise<ResolveLinesResult>;

type SurveyError = Extract<ResolveLinesResult, { error: unknown }>['error'];

/** Asks the API again for one line pinned to the picked ingredient; `undefined` on an error, kept in `error`. */
function useIngredientLookup(resolveLine: ResolveLine) {
  const [isPending, setIsPending] = useState(false);
  const [error, setError] = useState<SurveyError>();
  const lookup = async (input: Parameters<ResolveLine>[0]) => {
    setIsPending(true);
    setError(undefined);
    const result = await resolveLine(input);
    setIsPending(false);
    if ('error' in result) return setError(result.error);
    return result.lines[0];
  };
  return { isPending, error, lookup };
}

/** Survey state; every answer is a step of `history`, so back just drops one. */
export function useSurvey(
  lines: ResolvedLineViewModel[],
  resolveLine: ResolveLine,
) {
  const [history, setHistory] = useState<SurveyState[]>([toSurveyState(lines)]);
  const { isPending, error, lookup } = useIngredientLookup(resolveLine);
  const state = history[history.length - 1];
  const steps = toSurveySteps(state);
  const step = steps[0];
  const push = (next: SurveyState) => setHistory((h) => [...h, next]);

  const answer = async (value: SurveyAnswer) => {
    if (!step) return;
    const { lineIndex } = step;
    const next = answerStep(state, { lineIndex, answer: value });
    if (value.kind !== 'ingredient') return push(next);
    // The pack size choices depend on the ingredient, so ask the API again for that line.
    const line = await lookup({
      text: state.lines[lineIndex].text,
      ingredientId: value.ingredientId,
    });
    if (line) push(replaceLine(next, { lineIndex, line }));
  };

  return {
    state,
    step,
    error,
    isPending,
    progress: {
      current: history.length,
      total: history.length - 1 + steps.length,
    },
    canGoBack: history.length > 1 && !isPending,
    answer,
    back: () => setHistory((h) => h.slice(0, -1)),
    skip: () => step && push(skipStep(state, step)),
  };
}
