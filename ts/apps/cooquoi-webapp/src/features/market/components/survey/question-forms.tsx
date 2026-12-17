'use client';

import { NumberInput } from '@astryxdesign/core/NumberInput';
import { RadioList, RadioListItem } from '@astryxdesign/core/RadioList';
import type { MarketQuestion } from '@cooquoi/api-client';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import type { SurveyAnswer } from '../../models/survey.view-model';
import { AnswerForm } from './answer-form';
import { PackSizeForm } from './pack-size-form';

type QuestionFormProps = {
  question: MarketQuestion;
  onAnswer: (answer: SurveyAnswer) => void;
};

function IngredientForm({ question, onAnswer }: QuestionFormProps) {
  const t = useTranslations('market.add.survey');
  const choices = question.ingredientChoices ?? [];
  const [value, setValue] = useState(choices[0]?.ingredientId ?? '');
  return (
    <AnswerForm
      isReady={value !== ''}
      onSubmit={() => onAnswer({ kind: 'ingredient', ingredientId: value })}
    >
      <RadioList label={t('ingredient')} value={value} onChange={setValue}>
        {choices.map((c) => (
          <RadioListItem
            key={c.ingredientId}
            value={c.ingredientId}
            label={c.ingredientName}
          />
        ))}
      </RadioList>
    </AnswerForm>
  );
}

function QuantityForm({ onAnswer }: QuestionFormProps) {
  const t = useTranslations('market.add.survey');
  const [quantity, setQuantity] = useState<number | null>(1);
  return (
    <AnswerForm
      isReady={quantity !== null && quantity > 0}
      onSubmit={() =>
        quantity !== null && onAnswer({ kind: 'quantity', quantity })
      }
    >
      <NumberInput
        label={t('quantityLabel')}
        value={quantity}
        onChange={setQuantity}
      />
    </AnswerForm>
  );
}

/** The answer form of a question, picked by its kind; the parent keys it so a new question starts fresh. */
export function QuestionForm(props: QuestionFormProps) {
  switch (props.question.kind) {
    case 'ingredient':
      return <IngredientForm {...props} />;
    case 'packSize':
      return <PackSizeForm {...props} />;
    case 'quantity':
      return <QuantityForm {...props} />;
  }
}
