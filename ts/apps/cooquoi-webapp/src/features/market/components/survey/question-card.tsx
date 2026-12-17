'use client';

import { Button } from '@astryxdesign/core/Button';
import { Card } from '@astryxdesign/core/Card';
import { Heading } from '@astryxdesign/core/Heading';
import { HStack, VStack } from '@astryxdesign/core/Stack';
import { Text } from '@astryxdesign/core/Text';
import { useTranslations } from 'next-intl';
import type { SurveyAnswer, SurveyStep } from '../../models/survey.view-model';
import { QuestionForm } from './question-forms';

type QuestionCardProps = {
  step: SurveyStep;
  /** The line text. */
  title: string;
  progress: { current: number; total: number };
  canGoBack: boolean;
  onAnswer: (answer: SurveyAnswer) => void;
  onBack: () => void;
  onSkip: () => void;
};

/** One question at a time: the line as title, the answer form, then back and skip. */
export function QuestionCard({
  step,
  title,
  progress,
  canGoBack,
  onAnswer,
  onBack,
  onSkip,
}: QuestionCardProps) {
  const t = useTranslations('market.add.survey');
  return (
    <Card padding={4}>
      <VStack gap={3} align="start">
        <Text>{t('progress', progress)}</Text>
        <Heading level={2}>{title}</Heading>
        <QuestionForm
          key={`${step.lineIndex}:${step.question.kind}`}
          question={step.question}
          onAnswer={onAnswer}
        />
        <HStack gap={2}>
          <Button label={t('back')} onClick={onBack} isDisabled={!canGoBack} />
          <Button label={t('skip')} onClick={onSkip} />
        </HStack>
      </VStack>
    </Card>
  );
}
