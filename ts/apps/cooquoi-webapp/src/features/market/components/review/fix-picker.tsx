'use client';

import { Typeahead } from '@astryxdesign/core/Typeahead';
import { useTranslations } from 'next-intl';
import { useMemo } from 'react';
import type { ProductOption } from '../../models/product-option.view-model';
import type { ReviewActions } from './use-review-rows';

type FixPickerProps = {
  search: ReviewActions['search'];
  onPick: (option: ProductOption) => void;
};

/** Finds a product, or an ingredient when no product matches, for a line that has none. */
export function FixPicker({ search, onPick }: FixPickerProps) {
  const t = useTranslations('market.add.review');
  const searchSource = useMemo(
    () => ({
      // A failed search shows as no result: the user can type again.
      search: async (q: string) => {
        const result = await search({ q });
        return result.ok ? result.data : [];
      },
      bootstrap: () => [],
    }),
    [search],
  );
  return (
    <Typeahead
      label={t('fix')}
      searchSource={searchSource}
      value={null}
      onChange={(option) => option && onPick(option)}
      emptySearchText={t('noResult')}
    />
  );
}
