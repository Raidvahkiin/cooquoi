import { expect, it } from 'vitest';
import { renderWithProviders } from '../../../../test/render';
import { AppFrame } from './app-frame';

it('shows the to put away count in the nav when above zero', async () => {
  const screen = await renderWithProviders(
    <AppFrame endContent={null} toPutAwayCount={3}>
      page
    </AppFrame>,
  );
  await expect.element(screen.getByText('To put away (3)')).toBeInTheDocument();
});

it('shows no count when there is nothing to put away', async () => {
  const screen = await renderWithProviders(
    <AppFrame endContent={null}>page</AppFrame>,
  );
  await expect
    .element(screen.getByText('To put away', { exact: true }))
    .toBeInTheDocument();
});
