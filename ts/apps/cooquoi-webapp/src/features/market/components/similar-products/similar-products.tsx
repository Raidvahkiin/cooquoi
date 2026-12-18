'use client';

import { Button } from '@astryxdesign/core/Button';
import { HStack, VStack } from '@astryxdesign/core/Stack';
import { Text } from '@astryxdesign/core/Text';
import { useTranslations } from 'next-intl';
import { useEffect, useState } from 'react';
import type { ActionResult } from '@/shared/actions';
import type { SimilarProductViewModel } from '../../models/similar-product.view-model';

export type SimilarAction = (input: {
  productIds: string[];
}) => Promise<ActionResult<SimilarProductViewModel[]>>;

type SimilarProductsProps = {
  productIds: string[];
  similar: SimilarAction;
  onPick: (product: SimilarProductViewModel) => void;
};

/** "You may also add" (Market Q5); empty or failed shows nothing, the result never waits on it. */
export function SimilarProducts({
  productIds,
  similar,
  onPick,
}: SimilarProductsProps) {
  const t = useTranslations('market.add.similar');
  const [items, setItems] = useState<SimilarProductViewModel[]>([]);
  useEffect(() => {
    similar({ productIds }).then((r) => r.ok && setItems(r.data));
  }, []);
  if (items.length === 0) return null;
  return (
    <VStack gap={2} align="stretch">
      <Text weight="bold">{t('title')}</Text>
      <HStack gap={2} wrap="wrap" as="ul" aria-label={t('title')}>
        {items.map((item) => (
          <HStack as="li" key={item.id} gap={1} align="center">
            <Button
              label={t('add', { name: item.name })}
              onClick={() => onPick(item)}
            />
            <Text>{t(`reason.${item.reason}`)}</Text>
          </HStack>
        ))}
      </HStack>
    </VStack>
  );
}
