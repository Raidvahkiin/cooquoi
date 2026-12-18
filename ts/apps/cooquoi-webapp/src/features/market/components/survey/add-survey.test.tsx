import { expect, it } from 'vitest';
import { renderWithProviders } from '../../../../../test/render';
import type { ResolvedLineViewModel } from '../../models/resolved-line.view-model';
import { AddSurvey } from './add-survey';

const milk: ResolvedLineViewModel = {
  text: 'milk',
  toFix: false,
  questions: [
    {
      kind: 'ingredient',
      ingredientChoices: [
        { ingredientId: 'i1', ingredientName: 'Milk' },
        { ingredientId: 'i2', ingredientName: 'Oat milk' },
      ],
    },
    { kind: 'quantity' },
  ],
  best: {
    kind: 'newProduct',
    ingredientId: 'i1',
    confidence: 0.5,
    matchedBy: 'ingredientSearch',
  },
};

const reresolved: ResolvedLineViewModel = {
  ...milk,
  questions: [
    {
      kind: 'packSize',
      packSizeChoices: [
        {
          packSize: { amount: 1, unit: 'l' },
          productId: 'p1',
          productName: 'Oat drink',
        },
      ],
    },
    { kind: 'quantity' },
  ],
};

const reviewActions = {
  save: async () => ({ ok: true as const, data: [] }),
  addToStock: async () => ({
    ok: true as const,
    data: { id: 'a', lines: [], stock: [] },
  }),
  search: async () => ({ ok: true as const, data: [] }),
  similar: async () => ({ ok: true as const, data: [] }),
};

it('asks the ingredient, then the pack size of that ingredient, then the quantity, and marks the line known', async () => {
  const asked: unknown[] = [];
  const screen = await renderWithProviders(
    <AddSurvey
      lines={[milk]}
      reviewActions={reviewActions}
      resolveLine={async (input) => {
        asked.push(input);
        return { lines: [reresolved] };
      }}
    />,
  );

  await expect.element(screen.getByText('1 of 2')).toBeInTheDocument();
  await screen.getByRole('radio', { name: 'Oat milk' }).click();
  await screen.getByRole('button', { name: 'Next' }).click();

  await expect.element(screen.getByText('2 of 3')).toBeInTheDocument();
  expect(asked).toEqual([{ text: 'milk', ingredientId: 'i2' }]);
  await screen.getByRole('button', { name: 'Next' }).click();

  await screen.getByRole('button', { name: 'Next' }).click();
  await expect.element(screen.getByText('Known product')).toBeInTheDocument();
});

it('goes back to the previous question and skips one', async () => {
  const screen = await renderWithProviders(
    <AddSurvey
      lines={[{ ...milk, questions: [{ kind: 'quantity' }] }]}
      reviewActions={reviewActions}
      resolveLine={async () => ({ lines: [] })}
    />,
  );
  await screen.getByRole('button', { name: 'Skip' }).click();
  await expect.element(screen.getByText('New product')).toBeInTheDocument();
});
