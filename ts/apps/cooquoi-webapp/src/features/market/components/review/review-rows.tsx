'use client';

import { Button } from '@astryxdesign/core/Button';
import { VStack } from '@astryxdesign/core/Stack';
import { Text } from '@astryxdesign/core/Text';
import { useTranslations } from 'next-intl';
import { ErrorMessage } from '@/shared/ui';
import type { ReviewRow as Row } from '../../models/review-rows.view-model';
import { ReviewRow } from './review-row';
import { type ReviewActions, useReviewRows } from './use-review-rows';

type ReviewRowsProps = {
  initial: Row[];
  actions: ReviewActions;
};

/** Editable rows of the added lines and the save step: new products go to Market C2, known ones skip it. */
export function ReviewRows({ initial, actions }: ReviewRowsProps) {
  const t = useTranslations('market.add.review');
  const review = useReviewRows(initial, actions.save);
  return (
    <VStack gap={3} align="stretch">
      {review.errors?.general && <ErrorMessage error={review.errors.general} />}
      <VStack gap={3} align="stretch" as="ul" aria-label={t('label')}>
        {review.rows.map((row) => (
          <ReviewRow
            key={row.id}
            row={row}
            error={review.errors?.byRow[row.id]}
            isDisabled={review.isLocked}
            search={actions.search}
            onChange={(edit) => review.update(row.id, edit)}
            onRemove={() => review.remove(row.id)}
          />
        ))}
      </VStack>
      {review.rows.length === 0 && <Text>{t('empty')}</Text>}
      {review.saved ? (
        <Text role="status">{t('saved', { count: review.saved.length })}</Text>
      ) : (
        <Button
          label={t('save')}
          variant="primary"
          isDisabled={!review.canSave}
          onClick={review.submit}
        />
      )}
    </VStack>
  );
}
