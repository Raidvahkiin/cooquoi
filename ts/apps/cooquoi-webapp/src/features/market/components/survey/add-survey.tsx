'use client';

import { Badge } from '@astryxdesign/core/Badge';
import { List, ListItem } from '@astryxdesign/core/List';
import { VStack } from '@astryxdesign/core/Stack';
import { Text } from '@astryxdesign/core/Text';
import { useTranslations } from 'next-intl';
import { ErrorMessage } from '@/shared/ui';
import type { ResolvedLineViewModel } from '../../models/resolved-line.view-model';
import {
  type SurveyResultLine,
  toSurveyResult,
} from '../../models/survey.view-model';
import { QuestionCard } from './question-card';
import { type ResolveLine, useSurvey } from './use-survey';

export type { ResolveLine };

type AddSurveyProps = {
  lines: ResolvedLineViewModel[];
  resolveLine: ResolveLine;
};

function SurveyResults({ lines }: { lines: SurveyResultLine[] }) {
  const t = useTranslations('market.add.survey');
  return (
    <List aria-label={t('done')}>
      {lines.map((line, i) => (
        <ListItem
          key={i}
          label={line.text}
          endContent={
            <Badge
              variant={line.status === 'known' ? 'success' : 'info'}
              label={t(line.status)}
            />
          }
        />
      ))}
    </List>
  );
}

/** Asks the open questions one at a time, then lists the settled lines as new or known. */
export function AddSurvey({ lines, resolveLine }: AddSurveyProps) {
  const t = useTranslations('market.add.survey');
  const survey = useSurvey(lines, resolveLine);
  const { step, state } = survey;
  const results = toSurveyResult(state);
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
      ) : results.length === 0 ? (
        <Text>{t('nothing')}</Text>
      ) : (
        <SurveyResults lines={results} />
      )}
      {survey.isPending && <Text>{t('pending')}</Text>}
    </VStack>
  );
}
