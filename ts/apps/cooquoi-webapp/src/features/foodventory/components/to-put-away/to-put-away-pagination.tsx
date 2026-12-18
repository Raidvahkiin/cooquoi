'use client';

import { Pagination } from '@astryxdesign/core/Pagination';
import { useTranslations } from 'next-intl';

/** Page links; navigation is the links', so `onChange` has nothing to do. */
export function ToPutAwayPagination({
  page,
  totalPages,
}: {
  page: number;
  totalPages: number;
}) {
  const t = useTranslations('foodventory.toPutAway');
  return (
    <Pagination
      label={t('pagination')}
      page={page}
      totalPages={totalPages}
      onChange={() => {}}
      getPageHref={(target) => `/stock/to-put-away?page=${target}`}
    />
  );
}
