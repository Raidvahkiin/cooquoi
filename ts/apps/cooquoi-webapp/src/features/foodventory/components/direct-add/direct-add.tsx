'use client';

import { Banner } from '@astryxdesign/core/Banner';
import { Button } from '@astryxdesign/core/Button';
import { DateInput } from '@astryxdesign/core/DateInput';
import { Heading } from '@astryxdesign/core/Heading';
import { Link } from '@astryxdesign/core/Link';
import { NumberInput } from '@astryxdesign/core/NumberInput';
import { Selector } from '@astryxdesign/core/Selector';
import { HStack, VStack } from '@astryxdesign/core/Stack';
import { Text } from '@astryxdesign/core/Text';
import { Typeahead } from '@astryxdesign/core/Typeahead';
import type { CommonUnit, FoodventoryRestockResult } from '@cooquoi/api-client';
import { useTranslations } from 'next-intl';
import type { ComponentProps } from 'react';
import { ErrorMessage } from '@/shared/ui';
import { UNITS } from '../../schemas/restock.schema';
import {
  type DirectAddActions,
  useDirectAdd,
  useSearchSource,
} from './use-direct-add';

function AmountFields({ form }: { form: ReturnType<typeof useDirectAdd> }) {
  const t = useTranslations('foodventory.directAdd');
  return (
    <HStack gap={2} align="end">
      <NumberInput
        label={t('amount')}
        value={form.amount}
        onChange={form.setAmount}
      />
      <Selector
        label={t('unit')}
        value={form.unit}
        onChange={(u) => form.setUnit(u as CommonUnit)}
        options={UNITS.map((u) => ({ value: u, label: u }))}
      />
      <DateInput
        label={t('expiry')}
        // The state keeps the ISO date the input gave back.
        value={form.expiry as ComponentProps<typeof DateInput>['value']}
        onChange={form.setExpiry}
      />
    </HStack>
  );
}

function Added({ result }: { result: FoodventoryRestockResult }) {
  const t = useTranslations('foodventory.directAdd');
  return (
    <VStack gap={2} align="stretch" role="status">
      {result.items.map(({ id, ingredientName, entered }) => (
        <Text key={id}>
          {t('added', {
            name: ingredientName,
            amount: `${entered.amount} ${entered.unit}`,
          })}
        </Text>
      ))}
      {result.items.some(({ pantryId }) => !pantryId) && (
        <Link href="/stock/to-put-away">{t('toPutAwayLink')}</Link>
      )}
      {result.conversionProposals.length > 0 && (
        <Banner status="warning" title={t('unnormalized')} />
      )}
    </VStack>
  );
}

/** Adds one loose ingredient (no product) to the stock: Foodventory S1. */
export function DirectAdd({ restock, searchIngredients }: DirectAddActions) {
  const t = useTranslations('foodventory.directAdd');
  const form = useDirectAdd(restock);
  const searchSource = useSearchSource(searchIngredients);
  return (
    <VStack gap={3} align="stretch" as="section" aria-labelledby="direct-add">
      <Heading level={2} id="direct-add">
        {t('title')}
      </Heading>
      <form onSubmit={form.submit}>
        <VStack gap={3} align="start">
          <Typeahead
            label={t('ingredient')}
            searchSource={searchSource}
            value={form.ingredient}
            onChange={form.setIngredient}
            emptySearchText={t('noResult')}
          />
          <AmountFields form={form} />
          <Button
            type="submit"
            label={t('submit')}
            variant="primary"
            isDisabled={!form.ingredient || form.isPending}
          />
        </VStack>
      </form>
      {form.error && <ErrorMessage error={form.error} />}
      {form.result && <Added result={form.result} />}
    </VStack>
  );
}
