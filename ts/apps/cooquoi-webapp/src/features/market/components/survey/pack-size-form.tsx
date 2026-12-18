'use client';

import { NumberInput } from '@astryxdesign/core/NumberInput';
import { RadioList, RadioListItem } from '@astryxdesign/core/RadioList';
import { Selector } from '@astryxdesign/core/Selector';
import { HStack } from '@astryxdesign/core/Stack';
import type {
  CommonUnit,
  MarketPackSizeChoice,
  MarketQuestion,
} from '@cooquoi/api-client';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import type { SurveyAnswer } from '../../models/survey.view-model';
import { UNITS } from '../../schemas/save-products.schema';
import { AnswerForm } from './answer-form';

const OTHER = 'other';
export function OtherSize({
  amount,
  unit,
  isDisabled,
  onAmount,
  onUnit,
}: {
  amount: number | null;
  unit: CommonUnit;
  isDisabled?: boolean;
  onAmount: (a: number | null) => void;
  onUnit: (u: CommonUnit) => void;
}) {
  const t = useTranslations('market.add.survey');
  return (
    <HStack gap={2} align="end">
      <NumberInput
        label={t('amount')}
        value={amount}
        isDisabled={isDisabled}
        onChange={onAmount}
      />
      <Selector
        label={t('unit')}
        value={unit}
        isDisabled={isDisabled}
        onChange={(u) => onUnit(u as CommonUnit)}
        options={UNITS.map((u) => ({ value: u, label: u }))}
      />
    </HStack>
  );
}

function PackSizeChoices({
  choices,
  value,
  onChange,
}: {
  choices: MarketPackSizeChoice[];
  value: string;
  onChange: (value: string) => void;
}) {
  const t = useTranslations('market.add.survey');
  return (
    <RadioList label={t('packSize')} value={value} onChange={onChange}>
      {choices.map((c, i) => (
        <RadioListItem
          key={i}
          value={String(i)}
          label={`${c.packSize.amount} ${c.packSize.unit}`}
          description={c.productName}
        />
      ))}
      <RadioListItem value={OTHER} label={t('other')} />
    </RadioList>
  );
}

export function PackSizeForm({
  question,
  onAnswer,
}: {
  question: MarketQuestion;
  onAnswer: (answer: SurveyAnswer) => void;
}) {
  const choices = question.packSizeChoices ?? [];
  const [value, setValue] = useState(choices.length > 0 ? '0' : OTHER);
  const [amount, setAmount] = useState<number | null>(null);
  const [unit, setUnit] = useState<CommonUnit>('g');
  const isOther = value === OTHER;
  const submit = () => {
    const answer = isOther
      ? amount !== null && { packSize: { amount, unit } }
      : choices[Number(value)];
    if (answer)
      onAnswer({
        kind: 'packSize',
        packSize: answer.packSize,
        productId: 'productId' in answer ? answer.productId : undefined,
      });
  };
  return (
    <AnswerForm
      isReady={!isOther || (amount !== null && amount > 0)}
      onSubmit={submit}
    >
      <PackSizeChoices choices={choices} value={value} onChange={setValue} />
      {isOther && (
        <OtherSize
          amount={amount}
          unit={unit}
          onAmount={setAmount}
          onUnit={setUnit}
        />
      )}
    </AnswerForm>
  );
}
