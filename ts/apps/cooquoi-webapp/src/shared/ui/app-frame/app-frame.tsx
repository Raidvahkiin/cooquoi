import { AppShell } from '@astryxdesign/core/AppShell';
import { TopNav, TopNavHeading, TopNavItem } from '@astryxdesign/core/TopNav';
import { useTranslations } from 'next-intl';
import type { ReactNode } from 'react';

type AppFrameProps = {
  /** End of the top bar, typically the user menu. */
  endContent: ReactNode;
  /** Items with no pantry yet; the nav shows it when above 0. */
  toPutAwayCount?: number;
  children: ReactNode;
};

/** Frame of every signed-in page: top navigation and the main content area. */
export function AppFrame({
  endContent,
  toPutAwayCount = 0,
  children,
}: AppFrameProps) {
  const t = useTranslations('common');
  return (
    <AppShell
      contentPadding={4}
      topNav={
        <TopNav
          label={t('nav.label')}
          heading={<TopNavHeading heading={t('appName')} headingHref="/" />}
          startContent={
            <>
              <TopNavItem label={t('nav.add')} href="/stock/add" />
              <TopNavItem
                label={`${t('nav.toPutAway')}${toPutAwayCount > 0 ? ` (${toPutAwayCount})` : ''}`}
                href="/stock/to-put-away"
              />
              <TopNavItem label={t('nav.foodpedia')} href="/foodpedia" />
            </>
          }
          endContent={endContent}
        />
      }
    >
      {children}
    </AppShell>
  );
}
