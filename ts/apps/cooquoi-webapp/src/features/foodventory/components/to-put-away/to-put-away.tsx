import { EmptyState } from '@astryxdesign/core/EmptyState';
import { Heading } from '@astryxdesign/core/Heading';
import { VStack } from '@astryxdesign/core/Stack';
import {
  Table,
  TableBody,
  TableCell,
  TableHeader,
  TableHeaderCell,
  TableRow,
} from '@astryxdesign/core/Table';
import { useTranslations } from 'next-intl';
import { ErrorMessage } from '@/shared/ui';
import type { ToPutAwayResult } from '../../queries/list-stock-items.query';
import { ToPutAwayPagination } from './to-put-away-pagination';

/** The stock items with no pantry yet (Foodventory Q2), page by page. */
export function ToPutAway({ result }: { result: ToPutAwayResult }) {
  const t = useTranslations('foodventory.toPutAway');
  return (
    <VStack gap={4}>
      <Heading level={1}>{t('title')}</Heading>
      {'error' in result ? (
        <ErrorMessage error={result.error} />
      ) : result.rows.length === 0 ? (
        <EmptyState
          title={t('empty.title')}
          description={t('empty.description')}
        />
      ) : (
        <VStack gap={3}>
          <Table aria-label={t('table')}>
            <TableHeader>
              <TableRow>
                <TableHeaderCell scope="col">{t('ingredient')}</TableHeaderCell>
                <TableHeaderCell scope="col">{t('remaining')}</TableHeaderCell>
                <TableHeaderCell scope="col">{t('expiry')}</TableHeaderCell>
                <TableHeaderCell scope="col">{t('suggested')}</TableHeaderCell>
              </TableRow>
            </TableHeader>
            <TableBody>
              {result.rows.map((row) => (
                <TableRow key={row.id}>
                  <TableCell>{row.name}</TableCell>
                  <TableCell>{row.remaining}</TableCell>
                  <TableCell>{row.expiry ?? t('expiryMissing')}</TableCell>
                  <TableCell>{row.suggestedPantry ?? '-'}</TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
          <ToPutAwayPagination
            page={result.page}
            totalPages={result.totalPages}
          />
        </VStack>
      )}
    </VStack>
  );
}
