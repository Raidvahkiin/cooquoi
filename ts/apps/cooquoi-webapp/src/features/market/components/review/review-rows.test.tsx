import { expect, it, vi } from 'vitest';
import { userEvent } from 'vitest/browser';
import { renderWithProviders } from '../../../../../test/render';
import { toReviewRows } from '../../models/review-rows.view-model';
import { toSurveyState } from '../../models/survey.view-model';
import { ReviewRows } from './review-rows';
import type { ReviewActions } from './use-review-rows';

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

function setup(
  lines: (typeof known)[] | (typeof unresolved)[],
  over: Partial<ReviewActions> = {},
) {
  const actions: ReviewActions = {
    save: vi.fn(async () => ({
      ok: true as const,
      data: [{ id: 'x', version: 1 }],
    })),
    search: vi.fn(async () => ({
      ok: true as const,
      data: [
        {
          id: 'i9',
          label: 'Rice',
          kind: 'ingredient' as const,
          ingredientId: 'i9',
        },
      ],
    })),
    ...over,
  };
  const initial = toReviewRows(toSurveyState(lines as never));
  return { actions, ui: <ReviewRows initial={initial} actions={actions} /> };
}

it('skips the save call when every product is known', async () => {
  const { actions, ui } = setup([known]);
  const screen = await renderWithProviders(ui);
  await screen.getByRole('button', { name: 'Save products' }).click();
  await expect
    .element(screen.getByText('Nothing new to save.'))
    .toBeInTheDocument();
  expect(actions.save).not.toHaveBeenCalled();
});

it('saves an edited pack size as a new product in one call', async () => {
  const { actions, ui } = setup([known]);
  const screen = await renderWithProviders(ui);
  await screen.getByRole('spinbutton', { name: 'Amount' }).fill('500');
  await userEvent.keyboard('{Tab}');
  await expect.element(screen.getByText('New product')).toBeInTheDocument();
  await screen.getByRole('button', { name: 'Save products' }).click();
  await expect
    .element(screen.getByText('1 product saved.'))
    .toBeInTheDocument();
  expect(actions.save).toHaveBeenCalledOnce();
  expect(vi.mocked(actions.save).mock.calls[0][0].products).toEqual([
    expect.objectContaining({
      name: 'Danette',
      ingredientId: 'i1',
      packSize: { amount: 500, unit: 'g' },
    }),
  ]);
});

it('removes a row', async () => {
  const { ui } = setup([known]);
  const screen = await renderWithProviders(ui);
  await screen.getByRole('button', { name: 'Remove' }).click();
  await expect
    .element(screen.getByText('No product left.'))
    .toBeInTheDocument();
});

it('blocks saving a line to fix until a product or ingredient is picked', async () => {
  const { ui } = setup([unresolved]);
  const screen = await renderWithProviders(ui);
  const save = screen.getByRole('button', { name: 'Save products' });
  await expect.element(save).toBeDisabled();
  await screen
    .getByRole('combobox', { name: 'Find a product or ingredient' })
    .fill('ri');
  await userEvent.keyboard('{ArrowDown}{Enter}');
  await expect.element(screen.getByText('New product')).toBeInTheDocument();
  await expect.element(save).toBeEnabled();
});

it('shows a save problem on the page and keeps the rows', async () => {
  const { ui } = setup([unresolved], {
    save: async () => ({
      ok: false,
      error: { code: 'market.packSizeNeedsIngredient' },
    }),
    search: async () => ({
      ok: true,
      data: [
        { id: 'i9', label: 'Rice', kind: 'ingredient', ingredientId: 'i9' },
      ],
    }),
  });
  const screen = await renderWithProviders(ui);
  await screen
    .getByRole('combobox', { name: 'Find a product or ingredient' })
    .fill('ri');
  await userEvent.keyboard('{ArrowDown}{Enter}');
  await screen.getByRole('button', { name: 'Save products' }).click();
  await expect
    .element(screen.getByText('This pack size needs an ingredient.'))
    .toBeInTheDocument();
});
