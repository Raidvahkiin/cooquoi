'use client';

import { Button } from '@astryxdesign/core/Button';
import { Switch } from '@astryxdesign/core/Switch';
import { Text } from '@astryxdesign/core/Text';
import { useTranslations } from 'next-intl';
import { toStockResult } from '../../models/stock-result.view-model';
import { StockResult } from './stock-result';
import type { useReviewRows } from './use-review-rows';

/** The "Add to stock" toggle and the save button; after the steps, what was saved or stocked. */
export function SaveBar({
  review,
}: {
  review: ReturnType<typeof useReviewRows>;
}) {
  const t = useTranslations('market.add.review');
  if (review.stock) {
    return <StockResult result={toStockResult(review.stock, review.rows)} />;
  }
  if (review.isDone) {
    return (
      <Text role="status">
        {t('saved', { count: review.saved?.length ?? 0 })}
      </Text>
    );
  }
  return (
    <>
      <Switch
        label={t('addToStock')}
        value={review.isStocking}
        isDisabled={review.isLocked}
        onChange={review.setIsStocking}
      />
      <Button
        label={t(review.isStocking ? 'saveAndStock' : 'save')}
        variant="primary"
        isDisabled={!review.canSave}
        onClick={review.submit}
      />
    </>
  );
}
