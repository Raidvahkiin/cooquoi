import { expect, it } from 'vitest';
import { userEvent } from 'vitest/browser';
import { renderWithProviders } from '../../../../../test/render';
import type { ResolveLinesResult } from '../../queries/resolve-products.query';
import { AddToStock } from './add-to-stock';

const resolveLine = async () => ({ lines: [] });
const reviewActions = {
  save: async () => ({ ok: true as const, data: [] }),
  addToStock: async () => ({
    ok: true as const,
    data: { id: 'a', lines: [], stock: [] },
  }),
  search: async () => ({ ok: true as const, data: [] }),
  similar: async () => ({ ok: true as const, data: [] }),
};

const result: ResolveLinesResult = {
  lines: [
    {
      text: 'danette 4',
      label: 'Danette ×4 · 125 g',
      toFix: false,
      questions: [],
    },
    {
      text: 'milk',
      label: 'Milk',
      toFix: false,
      questions: [{ kind: 'packSize' }],
    },
    { text: 'zzz', toFix: true, questions: [] },
  ],
};

it('shows three results, one to fix and one with questions', async () => {
  const screen = await renderWithProviders(
    <AddToStock
      text={'danette 4\nmilk\nzzz'}
      result={result}
      resolveLine={resolveLine}
      reviewActions={reviewActions}
      history={[]}
      examples={{ lines: [], isGeneric: true }}
    />,
  );

  await expect.element(screen.getByRole('listitem').nth(2)).toBeInTheDocument();
  await expect
    .element(screen.getByText('Danette ×4 · 125 g'))
    .toBeInTheDocument();
  await expect.element(screen.getByText('To fix')).toBeInTheDocument();
  await expect.element(screen.getByText('Has questions')).toBeInTheDocument();
  await expect
    .element(screen.getByRole('textbox', { name: 'What did you buy?' }))
    .toHaveValue('danette 4\nmilk\nzzz');
});

it('uses the history as placeholder, or a generic example when it is empty', async () => {
  const withHistory = await renderWithProviders(
    <AddToStock
      text=""
      result={{ lines: [] }}
      resolveLine={resolveLine}
      reviewActions={reviewActions}
      history={[]}
      examples={{ lines: ['Danette 125 g', 'Riz'], isGeneric: false }}
    />,
  );
  await expect
    .element(withHistory.getByRole('textbox'))
    .toHaveAttribute('placeholder', 'Danette 125 g\nRiz');
  await withHistory.unmount();

  const generic = await renderWithProviders(
    <AddToStock
      text=""
      result={{ lines: [] }}
      resolveLine={resolveLine}
      reviewActions={reviewActions}
      history={[]}
      examples={{ lines: [], isGeneric: true }}
    />,
  );
  await expect
    .element(generic.getByRole('textbox'))
    .toHaveAttribute('placeholder', '2 yoghurts\nrice 1 kg\nmilk');
});

it('opens the how it works popover from the keyboard and closes it with Escape', async () => {
  const screen = await renderWithProviders(
    <AddToStock
      text=""
      result={{ lines: [] }}
      resolveLine={resolveLine}
      reviewActions={reviewActions}
      history={[]}
      examples={{ lines: [], isGeneric: true }}
    />,
  );
  const trigger = screen.getByRole('button', { name: 'How it works' });
  await trigger.element().focus();
  await userEvent.keyboard('{Enter}');
  await expect
    .element(screen.getByText('Type what you bought, one product per line.'))
    .toBeInTheDocument();
  await userEvent.keyboard('{Escape}');
  await expect
    .element(screen.getByText('Type what you bought, one product per line.'))
    .not.toBeVisible();
});

it('adds a recent product to the review with its last pack size', async () => {
  const screen = await renderWithProviders(
    <AddToStock
      text=""
      result={{ lines: [] }}
      resolveLine={resolveLine}
      reviewActions={reviewActions}
      examples={{ lines: [], isGeneric: true }}
      history={[
        {
          id: 'p1',
          name: 'Danette',
          packSize: { amount: 125, unit: 'g' },
        },
      ]}
    />,
  );
  await screen.getByRole('button', { name: 'Add Danette' }).click();
  await expect
    .element(screen.getByRole('list', { name: 'Products to save' }))
    .toBeInTheDocument();
});

it('says when there is no history yet', async () => {
  const screen = await renderWithProviders(
    <AddToStock
      text=""
      result={{ lines: [] }}
      resolveLine={resolveLine}
      reviewActions={reviewActions}
      examples={{ lines: [], isGeneric: true }}
      history={[]}
    />,
  );
  await expect
    .element(screen.getByText('Nothing bought yet', { exact: false }))
    .toBeInTheDocument();
});

it('keeps the edits and removals of earlier rows when another product is added again', async () => {
  const screen = await renderWithProviders(
    <AddToStock
      text=""
      result={{ lines: [] }}
      resolveLine={resolveLine}
      reviewActions={reviewActions}
      history={[
        { id: 'p1', name: 'Milk' },
        { id: 'p2', name: 'Rice' },
        { id: 'p3', name: 'Salt' },
      ]}
      examples={{ lines: [], isGeneric: true }}
    />,
  );
  const rows = screen.getByRole('list', { name: 'Products to save' });
  await screen.getByRole('button', { name: 'Add Milk' }).click();
  await screen.getByRole('button', { name: 'Add Rice' }).click();
  await expect.element(rows.getByRole('listitem').nth(1)).toBeInTheDocument();
  await rows
    .getByRole('button', { name: /^Remove/ })
    .first()
    .click();
  await screen.getByRole('button', { name: 'Add Salt' }).click();
  await expect.element(rows.getByRole('listitem').nth(1)).toBeInTheDocument();
  await expect
    .element(rows.getByRole('listitem').nth(2))
    .not.toBeInTheDocument();
});
