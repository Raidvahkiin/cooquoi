'use client';

import { VStack } from '@astryxdesign/core/Stack';
import { Text } from '@astryxdesign/core/Text';
import { useTranslations } from 'next-intl';
import { ErrorMessage } from '@/shared/ui';
import type { ResolvedLineViewModel } from '../../models/resolved-line.view-model';
import { toReviewRows } from '../../models/review-rows.view-model';
import { ReviewRows } from '../review/review-rows';
import type { ReviewActions } from '../review/use-review-rows';
import { QuestionCard } from './question-card';
import { type ResolveLine, useSurvey } from './use-survey';

export type { ResolveLine };

type AddSurveyProps = {
  lines: ResolvedLineViewModel[];
  resolveLine: ResolveLine;
  reviewActions: ReviewActions;
};

/** Asks the open questions one at a time, then shows the lines as rows to review and save. */
export function AddSurvey({
  lines,
  resolveLine,
  reviewActions,
}: AddSurveyProps) {
  const t = useTranslations('market.add.survey');
  const survey = useSurvey(lines, resolveLine);
  const { step, state } = survey;
  return (
    <VStack gap={3} align="stretch">
      {survey.error && <ErrorMessage error={survey.error} />}
      {step ? (
        <QuestionCard
          step={step}
          title={state.lines[step.lineIndex].text}
          progress={survey.progress}
          canGoBack={survey.canGoBack}
          onAnswer={survey.answer}
          onBack={survey.back}
          onSkip={survey.skip}
        />
      ) : (
        <ReviewRows initial={toReviewRows(state)} actions={reviewActions} />
      )}
      {survey.isPending && <Text>{t('pending')}</Text>}
    </VStack>
  );
}
