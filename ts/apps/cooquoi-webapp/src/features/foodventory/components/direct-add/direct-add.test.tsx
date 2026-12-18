import { expect, it, vi } from 'vitest';
import { userEvent } from 'vitest/browser';
import { renderWithProviders } from '../../../../../test/render';
import { DirectAdd } from './direct-add';

const result = (conversionProposals: unknown[]) => ({
  ok: true as const,
  data: {
    items: [
      {
        id: 'x',
        ingredientName: 'Rice',
        entered: { amount: 2, unit: 'kg' },
      },
    ],
    conversionProposals,
  },
});

async function setup(conversionProposals: unknown[] = []) {
  const restock = vi.fn(async () => result(conversionProposals)) as never;
  const searchIngredients = vi.fn(async () => ({
    ok: true as const,
    data: [{ id: '0198f0a0-0000-7000-8000-0000000000a2', label: 'Rice' }],
  }));
  const screen = await renderWithProviders(
    <DirectAdd restock={restock} searchIngredients={searchIngredients} />,
  );
  return { screen, restock: restock as ReturnType<typeof vi.fn> };
}

async function pickRice(
  screen: Awaited<ReturnType<typeof renderWithProviders>>,
) {
  await screen.getByRole('combobox', { name: 'Ingredient' }).fill('ri');
  await userEvent.keyboard('{ArrowDown}{Enter}');
  await screen.getByLabelText('Amount').fill('2');
  await userEvent.keyboard('{Tab}');
}

it('adds an ingredient with its amount and shows what was added', async () => {
  const { screen, restock } = await setup();
  const submit = screen.getByRole('button', { name: 'Add to stock' });
  await expect.element(submit).toBeDisabled();

  await pickRice(screen);
  await userEvent.click(submit);

  expect(restock).toHaveBeenCalledWith(
    expect.objectContaining({
      lines: [
        expect.objectContaining({
          ingredientId: '0198f0a0-0000-7000-8000-0000000000a2',
          amount: 2,
          unit: 'g',
        }),
      ],
    }),
  );
  await expect
    .element(screen.getByText('Rice: 2 kg added to stock.'))
    .toBeVisible();
});

it('warns when a line has a conversion proposal', async () => {
  const { screen } = await setup([
    { ingredientId: 'i', unit: 'cup', baseUnit: 'g' },
  ]);
  await pickRice(screen);
  await userEvent.click(screen.getByRole('button', { name: 'Add to stock' }));
  await expect.element(screen.getByText(/cannot be compared/)).toBeVisible();
});
