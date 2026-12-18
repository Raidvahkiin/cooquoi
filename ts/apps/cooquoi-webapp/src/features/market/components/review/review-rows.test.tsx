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
    addToStock: vi.fn(async () => ({
      ok: true as const,
      data: {
        id: 'a',
        lines: [
          {
            productId: 'p1',
            ingredientLine: {
              ingredientId: 'i1',
              amount: 4,
              unit: 'piece' as const,
            },
          },
          { productId: 'p2', notStocked: 'noIngredient' as const },
        ],
        stock: [
          {
            stockVersion: 1,
            items: [
              {
                ingredientName: 'Danette',
                remaining: { amount: 4, unit: 'piece' },
              },
              {
                ingredientName: 'Danette',
                remaining: { amount: 2, unit: 'piece' },
                pantryId: 'pan',
              },
            ],
          },
        ],
      } as never,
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
    similar: vi.fn(async () => ({ ok: true as const, data: [] })),
    ...over,
  };
  const initial = toReviewRows(toSurveyState(lines as never));
  return { actions, ui: <ReviewRows initial={initial} actions={actions} /> };
}

it('skips the save call when every product is known', async () => {
  const { actions, ui } = setup([known]);
  const screen = await renderWithProviders(ui);
  await screen.getByRole('switch', { name: 'Add to stock' }).click();
  await screen.getByRole('button', { name: /^Save/ }).click();
  await expect
    .element(screen.getByText('Nothing new to save.'))
    .toBeInTheDocument();
  expect(actions.save).not.toHaveBeenCalled();
  expect(actions.addToStock).not.toHaveBeenCalled();
});

it('saves an edited pack size as a new product in one call', async () => {
  const { actions, ui } = setup([known]);
  const screen = await renderWithProviders(ui);
  await screen.getByRole('spinbutton', { name: 'Amount' }).fill('500');
  await userEvent.keyboard('{Tab}');
  await expect.element(screen.getByText('New product')).toBeInTheDocument();
  await screen.getByRole('switch', { name: 'Add to stock' }).click();
  await screen.getByRole('button', { name: /^Save/ }).click();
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
  const save = screen.getByRole('button', { name: /^Save/ });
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
  await screen.getByRole('button', { name: /^Save/ }).click();
  await expect
    .element(screen.getByText('This pack size needs an ingredient.'))
    .toBeInTheDocument();
});

it('adds to stock after the save and shows the returned stock', async () => {
  const { actions, ui } = setup([known]);
  const screen = await renderWithProviders(ui);
  await screen.getByRole('button', { name: 'Save and add to stock' }).click();
  await expect.element(screen.getByText('Added to stock')).toBeInTheDocument();
  await expect
    .element(screen.getByText('Danette: 4 piece added.'))
    .toBeInTheDocument();
  await expect
    .element(screen.getByText('Danette: 6 piece in stock.'))
    .toBeInTheDocument();
  await expect
    .element(screen.getByText('1 item to put away.'))
    .toBeInTheDocument();
  expect(vi.mocked(actions.addToStock).mock.calls[0][0].lines).toEqual([
    expect.objectContaining({ productId: 'p1', text: 'danette' }),
  ]);
});

it('keeps the saved products and retries only the stock step after it failed', async () => {
  let isFirst = true;
  const { actions, ui } = setup([unresolved], {
    addToStock: vi.fn(async () => {
      if (!isFirst)
        return { ok: true as const, data: { id: 'a', lines: [], stock: [] } };
      isFirst = false;
      return { ok: false as const, error: { code: 'common.unexpected' } };
    }),
  });
  const screen = await renderWithProviders(ui);
  await screen
    .getByRole('combobox', { name: 'Find a product or ingredient' })
    .fill('ri');
  await userEvent.keyboard('{ArrowDown}{Enter}');
  await screen.getByRole('button', { name: 'Save and add to stock' }).click();
  await expect
    .element(screen.getByText('Something went wrong. Try again later.'))
    .toBeInTheDocument();
  await screen.getByRole('button', { name: 'Save and add to stock' }).click();
  await expect.element(screen.getByText('Added to stock')).toBeInTheDocument();
  expect(actions.save).toHaveBeenCalledOnce();
  expect(actions.addToStock).toHaveBeenCalledTimes(2);
  const [first, second] = vi.mocked(actions.addToStock).mock.calls;
  expect(second[0].id).toBe(first[0].id);
});

const flan = {
  id: 'p2',
  name: 'Flan',
  reason: 'sameCategory' as const,
  ingredientId: 'i2',
};

async function saveKnown(over: Partial<ReviewActions>) {
  const { actions, ui } = setup([known], over);
  const screen = await renderWithProviders(ui);
  await screen.getByRole('switch', { name: 'Add to stock' }).click();
  await screen.getByRole('button', { name: /^Save/ }).click();
  return { actions, screen };
}

it('starts a new round with a similar product', async () => {
  const similar = vi.fn(async () => ({ ok: true as const, data: [flan] }));
  const { actions, screen } = await saveKnown({ similar });
  expect(similar).toHaveBeenCalledWith({ productIds: ['p1'] });
  await screen.getByRole('button', { name: 'Add Flan' }).click();
  await expect.element(screen.getByText('Flan')).toBeInTheDocument();
  await expect
    .element(screen.getByRole('button', { name: /^Save/ }))
    .toBeEnabled();
  expect(actions.save).not.toHaveBeenCalled();
});

it('shows no suggestion when the lookup fails', async () => {
  const similar = vi.fn(async () => ({
    ok: false as const,
    error: { code: 'common.unexpected' },
  }));
  const { screen } = await saveKnown({ similar });
  await expect
    .element(screen.getByText('Nothing new to save.'))
    .toBeInTheDocument();
  expect(similar).toHaveBeenCalled();
  await expect
    .element(screen.getByText('You may also add'))
    .not.toBeInTheDocument();
});
