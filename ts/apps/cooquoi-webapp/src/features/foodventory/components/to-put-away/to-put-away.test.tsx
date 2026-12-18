import { expect, it } from 'vitest';
import { renderWithProviders } from '../../../../../test/render';
import { ToPutAway } from './to-put-away';

it('lists the items with a link to the next page', async () => {
  const screen = await renderWithProviders(
    <ToPutAway
      result={{
        page: 1,
        totalPages: 2,
        rows: [{ id: 'a', name: 'Rice', remaining: '2 kg' }],
      }}
    />,
  );
  await expect.element(screen.getByText('Rice')).toBeInTheDocument();
  await expect.element(screen.getByText('Expiry missing')).toBeInTheDocument();
  await expect
    .element(screen.getByRole('link', { name: /2/ }))
    .toHaveAttribute('href', '/stock/to-put-away?page=2');
});

it('says when nothing is left to put away, or shows the error', async () => {
  const empty = await renderWithProviders(
    <ToPutAway result={{ page: 1, totalPages: 1, rows: [] }} />,
  );
  await expect
    .element(empty.getByText('Nothing to put away'))
    .toBeInTheDocument();
  await empty.unmount();
  const failed = await renderWithProviders(
    <ToPutAway result={{ error: { code: 'common.unexpected' } }} />,
  );
  await expect.element(failed.getByRole('alert')).toBeInTheDocument();
});
