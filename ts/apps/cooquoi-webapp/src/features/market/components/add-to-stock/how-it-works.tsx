'use client';

import { Button } from '@astryxdesign/core/Button';
import { List, ListItem } from '@astryxdesign/core/List';
import { Popover } from '@astryxdesign/core/Popover';
import { useTranslations } from 'next-intl';

/** The three steps of the magic input, in a popover. */
export function HowItWorks() {
  const t = useTranslations('market.add.howItWorks');
  return (
    <Popover
      label={t('label')}
      content={
        <List listStyle="decimal" aria-label={t('label')}>
          <ListItem label={t('step1')} />
          <ListItem label={t('step2')} />
          <ListItem label={t('step3')} />
        </List>
      }
    >
      {(props) => (
        <Button {...props} type="button" label={t('trigger')} variant="ghost" />
      )}
    </Popover>
  );
}
