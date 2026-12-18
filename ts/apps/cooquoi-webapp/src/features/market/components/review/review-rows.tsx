'use client';

import { VStack } from '@astryxdesign/core/Stack';
import { Text } from '@astryxdesign/core/Text';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { ErrorMessage } from '@/shared/ui';
import type { ReviewRow as Row } from '../../models/review-rows.view-model';
import {
  type KnownProduct,
  toKnownRow,
} from '../../models/similar-product.view-model';
import { SimilarProducts } from '../similar-products/similar-products';
import { ReviewRow } from './review-row';
import { SaveBar } from './save-bar';
import { type ReviewActions, useReviewRows } from './use-review-rows';

type ReviewRowsProps = {
  initial: Row[];
  /** Rows appended to the review as they come, without losing the edits made so far. */
  added?: Row[];
  actions: ReviewActions;
};

/** A round of review; a similar product tapped after the save starts a new round with that product. */
export function ReviewRows({ initial, added, actions }: ReviewRowsProps) {
  const [round, setRound] = useState({ initial, n: 0 });
  return (
    <ReviewRound
      key={round.n}
      initial={round.initial}
      added={added}
      actions={actions}
      onPick={(product) =>
        setRound({ initial: [toKnownRow(product)], n: round.n + 1 })
      }
    />
  );
}

/** Editable rows of the added lines and the save step: new products go to Market C2, known ones skip it. */
function ReviewRound({
  initial,
  added,
  actions,
  onPick,
}: ReviewRowsProps & { onPick: (product: KnownProduct) => void }) {
  const t = useTranslations('market.add.review');
  const review = useReviewRows({ initial, added }, actions);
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
      <SaveBar review={review} />
      {review.isDone && (
        <SimilarProducts
          productIds={review.rows.map((row) => row.productId ?? row.id)}
          similar={actions.similar}
          onPick={onPick}
        />
      )}
    </VStack>
  );
}
