'use client';

import { Button } from '@astryxdesign/core/Button';
import { VStack } from '@astryxdesign/core/Stack';
import { useTranslations } from 'next-intl';
import type { FormEvent, ReactNode } from 'react';

/** Shell of an answer: submit with Enter or Next. */
export function AnswerForm({
  children,
  isReady,
  onSubmit,
}: {
  children: ReactNode;
  isReady: boolean;
  onSubmit: () => void;
}) {
  const t = useTranslations('market.add.survey');
  const submit = (event: FormEvent) => {
    event.preventDefault();
    onSubmit();
  };
  return (
    <form onSubmit={submit}>
      <VStack gap={3} align="start">
        {children}
        <Button
          type="submit"
          label={t('next')}
          variant="primary"
          isDisabled={!isReady}
        />
      </VStack>
    </form>
  );
}
