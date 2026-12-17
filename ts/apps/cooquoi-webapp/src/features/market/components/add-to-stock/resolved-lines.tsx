import { Badge } from '@astryxdesign/core/Badge';
import { EmptyState } from '@astryxdesign/core/EmptyState';
import { List, ListItem } from '@astryxdesign/core/List';
import { HStack } from '@astryxdesign/core/Stack';
import { useTranslations } from 'next-intl';
import type { ResolvedLineViewModel } from '../../models/resolved-line.view-model';

type ResolvedLinesProps = {
  lines: ResolvedLineViewModel[];
};

/** Read-only resolution of each typed line: best candidate, or "to fix" / "has questions" (answered later). */
export function ResolvedLines({ lines }: ResolvedLinesProps) {
  const t = useTranslations('market.add.results');
  if (lines.length === 0) {
    return (
      <EmptyState
        title={t('empty.title')}
        description={t('empty.description')}
      />
    );
  }
  return (
    <List aria-label={t('label')}>
      {lines.map((line, index) => (
        <ListItem
          key={index}
          label={line.label ?? line.text}
          description={line.label ? line.text : undefined}
          endContent={
            <HStack gap={1}>
              {line.toFix && <Badge variant="error" label={t('toFix')} />}
              {line.questions.length > 0 && (
                <Badge variant="warning" label={t('hasQuestions')} />
              )}
            </HStack>
          }
        />
      ))}
    </List>
  );
}
