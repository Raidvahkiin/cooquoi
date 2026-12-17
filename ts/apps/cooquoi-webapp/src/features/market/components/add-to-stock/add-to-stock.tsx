import { Heading } from '@astryxdesign/core/Heading';
import { VStack } from '@astryxdesign/core/Stack';
import { useTranslations } from 'next-intl';
import { ErrorMessage } from '@/shared/ui';
import type { InputExamplesViewModel } from '../../models/input-examples.view-model';
import type { ResolveLinesResult } from '../../queries/resolve-products.query';
import { AddSurvey, type ResolveLine } from '../survey/add-survey';
import { AddListForm } from './add-list-form';
import { ResolvedLines } from './resolved-lines';

type AddToStockProps = {
  /** The typed text of the URL, so the form keeps it after a submit. */
  text: string;
  result: ResolveLinesResult;
  examples: InputExamplesViewModel;
  /** Server action that re-resolves one line for the ingredient the user picked. */
  resolveLine: ResolveLine;
};

/** Add screen: magic input and the read-only resolved lines (Market Q1); the typed text lives in the URL. */
export function AddToStock({
  text,
  result,
  examples,
  resolveLine,
}: AddToStockProps) {
  const t = useTranslations('market.add');
  return (
    <VStack gap={4}>
      <Heading level={1}>{t('title')}</Heading>
      <AddListForm key={text} text={text} examples={examples} />
      {'error' in result ? (
        <ErrorMessage error={result.error} />
      ) : (
        <>
          <ResolvedLines lines={result.lines} />
          {result.lines.some((line) => line.questions.length > 0) && (
            <AddSurvey
              key={text}
              lines={result.lines}
              resolveLine={resolveLine}
            />
          )}
        </>
      )}
    </VStack>
  );
}
