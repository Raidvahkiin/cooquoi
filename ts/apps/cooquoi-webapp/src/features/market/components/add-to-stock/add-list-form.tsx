'use client';

import { Button } from '@astryxdesign/core/Button';
import { VStack } from '@astryxdesign/core/Stack';
import { TextArea } from '@astryxdesign/core/TextArea';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import type { InputExamplesViewModel } from '../../models/input-examples.view-model';
import { HowItWorks } from './how-it-works';

type AddListFormProps = {
  text: string;
  examples: InputExamplesViewModel;
};

/** GET form: the typed text lives in the URL, so resolving works without JavaScript. */
export function AddListForm({ text, examples }: AddListFormProps) {
  const t = useTranslations('market.add');
  const [value, setValue] = useState(text);
  const placeholder = examples.isGeneric
    ? t('input.genericExample')
    : examples.lines.join('\n');
  return (
    <form action="/stock/add">
      <VStack gap={2} align="start">
        <TextArea
          htmlName="q"
          label={t('input.label')}
          description={t('input.description')}
          placeholder={placeholder}
          rows={5}
          value={value}
          onChange={setValue}
          width="100%"
        />
        <Button type="submit" label={t('input.submit')} variant="primary" />
        <HowItWorks />
      </VStack>
    </form>
  );
}
