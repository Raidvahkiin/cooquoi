import type { ReactNode } from 'react';
import { getPantryList } from '@/features/foodventory';
import { getMe, UserMenu } from '@/features/household';
import { requireAccessToken } from '@/shared/auth';
import { AppFrame } from '@/shared/ui';

export default async function AppLayout({ children }: { children: ReactNode }) {
  await requireAccessToken();
  const [me, pantries] = await Promise.all([getMe(), getPantryList()]);
  return (
    <AppFrame
      endContent={<UserMenu displayName={me.displayName} />}
      toPutAwayCount={'error' in pantries ? 0 : pantries.toPutAwayCount}
    >
      {children}
    </AppFrame>
  );
}
