'use client';

import { Badge } from '@astryxdesign/core/Badge';
import { Button } from '@astryxdesign/core/Button';
import { DateInput } from '@astryxdesign/core/DateInput';
import { NumberInput } from '@astryxdesign/core/NumberInput';
import { HStack, VStack } from '@astryxdesign/core/Stack';
import { Text } from '@astryxdesign/core/Text';
import type { CommonUnit } from '@cooquoi/api-client';
import { useTranslations } from 'next-intl';
import type { ComponentProps } from 'react';
import type { ApiError } from '@/shared/api';
import { ErrorMessage } from '@/shared/ui';
import type { ProductOption } from '../../models/product-option.view-model';
import {
  applyOption,
  changePackSize,
  type ReviewRow as Row,
  toReviewStatus,
} from '../../models/review-rows.view-model';
import { OtherSize } from '../survey/pack-size-form';
import { FixPicker } from './fix-picker';
import type { ReviewActions } from './use-review-rows';

type Edit = (edit: (row: Row) => Row) => void;

type ReviewRowProps = {
  row: Row;
  error?: ApiError;
  isDisabled: boolean;
  search: ReviewActions['search'];
  onChange: Edit;
  onRemove: () => void;
};

const STATUS_VARIANT = {
  known: 'success',
  new: 'info',
  toFix: 'warning',
} as const;

function PackSizeEdit({
  row,
  isDisabled,
  onChange,
}: {
  row: Row;
  isDisabled: boolean;
  onChange: Edit;
}) {
  const unit: CommonUnit = row.packSize?.unit ?? 'g';
  return (
    <OtherSize
      amount={row.packSize?.amount ?? null}
      unit={unit}
      isDisabled={isDisabled}
      onAmount={(amount) =>
        onChange((r) =>
          changePackSize(
            r,
            amount && amount > 0 ? { amount, unit } : undefined,
          ),
        )
      }
      onUnit={(next) =>
        onChange((r) =>
          changePackSize(
            r,
            r.packSize && { amount: r.packSize.amount, unit: next },
          ),
        )
      }
    />
  );
}

function RowFields({
  row,
  isDisabled,
  onChange,
}: {
  row: Row;
  isDisabled: boolean;
  onChange: Edit;
}) {
  const t = useTranslations('market.add.review');
  return (
    <HStack gap={2} align="end">
      <NumberInput
        label={t('quantity')}
        value={row.quantity ?? null}
        isDisabled={isDisabled}
        onChange={(quantity) =>
          onChange((r) => ({ ...r, quantity: quantity ?? undefined }))
        }
      />
      <DateInput
        label={t('expiry')}
        // The row keeps the ISO date the input gave back.
        value={row.expiry as ComponentProps<typeof DateInput>['value']}
        isDisabled={isDisabled}
        onChange={(expiry) => onChange((r) => ({ ...r, expiry }))}
      />
      <PackSizeEdit row={row} isDisabled={isDisabled} onChange={onChange} />
    </HStack>
  );
}

/** One line: status and remove, then quantity, expiry and pack size; a line to fix gets a search instead. */
export function ReviewRow({
  row,
  error,
  isDisabled,
  search,
  onChange,
  onRemove,
}: ReviewRowProps) {
  const t = useTranslations('market.add.review');
  const status = toReviewStatus(row);
  return (
    <VStack gap={2} align="stretch" as="li">
      <HStack gap={2} align="center">
        <Text weight="bold">{row.name}</Text>
        <Badge variant={STATUS_VARIANT[status]} label={t(status)} />
        <Button
          label={t('remove')}
          variant="ghost"
          isDisabled={isDisabled}
          onClick={onRemove}
        />
      </HStack>
      {status === 'toFix' ? (
        <FixPicker
          search={search}
          onPick={(option: ProductOption) =>
            onChange((r) => applyOption(r, option))
          }
        />
      ) : (
        <RowFields row={row} isDisabled={isDisabled} onChange={onChange} />
      )}
      {error && <ErrorMessage error={error} />}
    </VStack>
  );
}
