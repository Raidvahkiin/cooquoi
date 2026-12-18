'use client';

import { Button } from '@astryxdesign/core/Button';
import { HStack, VStack } from '@astryxdesign/core/Stack';
import { Text } from '@astryxdesign/core/Text';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import type { ReviewRow } from '../../models/review-rows.view-model';
import {
  type KnownProduct,
  toKnownRow,
} from '../../models/similar-product.view-model';
import { ReviewRows } from '../review/review-rows';
import type { ReviewActions } from '../review/use-review-rows';

type AddAgainProps = {
  products: KnownProduct[];
  reviewActions: ReviewActions;
};

/** Recent products (Market Q4): a tap puts the product, with its last pack size, in a review that skips Q1 and C2. */
export function AddAgain({ products, reviewActions }: AddAgainProps) {
  const t = useTranslations('market.add.again');
  const [picked, setPicked] = useState<ReviewRow[]>([]);
  return (
    <VStack gap={2} align="stretch">
      <Text weight="bold">{t('title')}</Text>
      {products.length === 0 ? (
        <Text>{t('empty')}</Text>
      ) : (
        <HStack gap={2} wrap="wrap" as="ul" aria-label={t('title')}>
          {products.map((product) => (
            <HStack as="li" key={product.id}>
              <Button
                label={t('add', { name: product.name })}
                onClick={() =>
                  setPicked((all) =>
                    all.some((row) => row.productId === product.id)
                      ? all
                      : [...all, toKnownRow(product)],
                  )
                }
              />
            </HStack>
          ))}
        </HStack>
      )}
      {picked.length > 0 && (
        <ReviewRows
          initial={picked.slice(0, 1)}
          added={picked}
          actions={reviewActions}
        />
      )}
    </VStack>
  );
}
