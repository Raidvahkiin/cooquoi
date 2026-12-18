import { expect, it } from 'vitest';
import { renderWithProviders } from '../../../../../test/render';
import type { StockResultViewModel } from '../../models/stock-result.view-model';
import { StockResult } from './stock-result';

const result = (toPutAway: number): StockResultViewModel => ({
  lines: [{ key: 'a', name: 'Rice', amount: { amount: 2, unit: 'kg' } }],
  ingredients: [],
  toPutAway,
});

it('links to the items to put away when there are some', async () => {
  const screen = await renderWithProviders(<StockResult result={result(2)} />);
  await expect
    .element(screen.getByRole('link', { name: 'See what to put away' }))
    .toHaveAttribute('href', '/stock/to-put-away');
});

it('shows no link when nothing is to put away', async () => {
  const screen = await renderWithProviders(<StockResult result={result(0)} />);
  await expect
    .element(screen.getByText('Nothing to put away.'))
    .toBeInTheDocument();
  await expect
    .element(screen.getByRole('link', { name: 'See what to put away' }))
    .not.toBeInTheDocument();
});
