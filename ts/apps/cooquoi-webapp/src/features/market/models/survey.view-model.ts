import type { MarketPackSize, MarketQuestion } from '@cooquoi/api-client';
import type { ResolvedLineViewModel } from './resolved-line.view-model';

/** A line in the survey: what is known so far and the questions still open. */
type SurveyLine = {
  text: string;
  ingredientId?: string;
  productId?: string;
  packSize?: MarketPackSize;
  quantity?: number;
  questions: MarketQuestion[];
};

export type SurveyState = {
  lines: SurveyLine[];
  /** `lineIndex:kind` of the questions the user skipped. */
  skipped: string[];
};

export type SurveyStep = { lineIndex: number; question: MarketQuestion };

export type SurveyAnswer =
  | { kind: 'ingredient'; ingredientId: string }
  | { kind: 'packSize'; packSize: MarketPackSize; productId?: string }
  | { kind: 'quantity'; quantity: number };

/** A settled line: `known` is an existing product, `new` still needs its product created. */
export type SurveyResultLine = {
  text: string;
  ingredientId?: string;
  productId?: string;
  packSize?: MarketPackSize;
  quantity?: number;
  status: 'new' | 'known';
};

const KIND_ORDER = ['ingredient', 'packSize', 'quantity'];

function toSurveyLine(line: ResolvedLineViewModel): SurveyLine {
  return {
    text: line.text,
    ingredientId: line.best?.ingredientId,
    productId: line.best?.productId,
    packSize: line.best?.packSize ?? line.packSizeHint,
    quantity: line.quantity,
    questions: line.questions,
  };
}

const stepKey = (lineIndex: number, kind: string) => `${lineIndex}:${kind}`;

export function toSurveyState(lines: ResolvedLineViewModel[]): SurveyState {
  return { lines: lines.map(toSurveyLine), skipped: [] };
}

/** Open questions in order: line by line, per line ingredient, pack size, then quantity. */
export function toSurveySteps({ lines, skipped }: SurveyState): SurveyStep[] {
  return lines.flatMap((line, lineIndex) =>
    line.questions
      .filter((q) => !skipped.includes(stepKey(lineIndex, q.kind)))
      .sort((a, b) => KIND_ORDER.indexOf(a.kind) - KIND_ORDER.indexOf(b.kind))
      .map((question) => ({ lineIndex, question })),
  );
}

function applyAnswer(line: SurveyLine, answer: SurveyAnswer): SurveyLine {
  const open = line.questions.filter((q) => q.kind !== answer.kind);
  switch (answer.kind) {
    // A new ingredient drops the product and size of the first guess.
    case 'ingredient':
      return {
        ...line,
        ingredientId: answer.ingredientId,
        productId: undefined,
        packSize: undefined,
        questions: open,
      };
    // A typed size has no product: it becomes a new one.
    case 'packSize':
      return {
        ...line,
        packSize: answer.packSize,
        productId: answer.productId,
        questions: open,
      };
    case 'quantity':
      return { ...line, quantity: answer.quantity, questions: open };
  }
}

export function answerStep(
  state: SurveyState,
  { lineIndex, answer }: { lineIndex: number; answer: SurveyAnswer },
): SurveyState {
  return {
    ...state,
    lines: state.lines.map((line, i) =>
      i === lineIndex ? applyAnswer(line, answer) : line,
    ),
  };
}

/** A skipped question stays open on its line, so the line is not settled. */
export function skipStep(state: SurveyState, step: SurveyStep): SurveyState {
  return {
    ...state,
    skipped: [...state.skipped, stepKey(step.lineIndex, step.question.kind)],
  };
}

/** Takes the pack size choices the API built for the picked ingredient; the ingredient question is done. */
export function replaceLine(
  state: SurveyState,
  { lineIndex, line }: { lineIndex: number; line: ResolvedLineViewModel },
): SurveyState {
  const old = state.lines[lineIndex];
  const next = toSurveyLine(line);
  return {
    lines: state.lines.map((l, i) =>
      i === lineIndex
        ? {
            ...next,
            ingredientId: old.ingredientId,
            quantity: old.quantity ?? next.quantity,
            questions: next.questions.filter((q) => q.kind !== 'ingredient'),
          }
        : l,
    ),
    skipped: state.skipped.filter((k) => !k.startsWith(`${lineIndex}:`)),
  };
}

/** Lines with nothing left to ask and something to add. */
export function toSurveyResult({ lines }: SurveyState): SurveyResultLine[] {
  return lines
    .filter((l) => l.questions.length === 0 && (l.productId || l.ingredientId))
    .map(({ text, ingredientId, productId, packSize, quantity }) => ({
      text,
      ingredientId,
      productId,
      packSize,
      quantity,
      status: productId ? 'known' : 'new',
    }));
}
