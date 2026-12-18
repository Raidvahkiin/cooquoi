import { Heading } from '@astryxdesign/core/Heading';
import { VStack } from '@astryxdesign/core/Stack';
import { useTranslations } from 'next-intl';
import { ErrorMessage } from '@/shared/ui';
import type { InputExamplesViewModel } from '../../models/input-examples.view-model';
import type { KnownProduct } from '../../models/similar-product.view-model';
import type { ResolveLinesResult } from '../../queries/resolve-products.query';
import type { ReviewActions } from '../review/use-review-rows';
import { AddSurvey, type ResolveLine } from '../survey/add-survey';
import { AddAgain } from './add-again';
import { AddListForm } from './add-list-form';
import { ResolvedLines } from './resolved-lines';

type AddToStockProps = {
  /** The typed text of the URL, so the form keeps it after a submit. */
  text: string;
  result: ResolveLinesResult;
  examples: InputExamplesViewModel;
  /** Recent products (Market Q4) to add again. */
  history: KnownProduct[];
  /** Server action that re-resolves one line for the ingredient the user picked. */
  resolveLine: ResolveLine;
  /** Server actions of the review: save products (C2) and search a product for a line to fix. */
  reviewActions: ReviewActions;
};

/** Add screen: magic input, the resolved lines (Market Q1), the questions and the rows to review and save; the typed text lives in the URL. */
export function AddToStock({
  text,
  result,
  examples,
  history,
  resolveLine,
  reviewActions,
}: AddToStockProps) {
  const t = useTranslations('market.add');
  return (
    <VStack gap={4}>
      <Heading level={1}>{t('title')}</Heading>
      <AddListForm key={text} text={text} examples={examples} />
      <AddAgain products={history} reviewActions={reviewActions} />
      {'error' in result ? (
        <ErrorMessage error={result.error} />
      ) : (
        <>
          <ResolvedLines lines={result.lines} />
          {result.lines.length > 0 && (
            <AddSurvey
              key={text}
              lines={result.lines}
              resolveLine={resolveLine}
              reviewActions={reviewActions}
            />
          )}
        </>
      )}
    </VStack>
  );
}
