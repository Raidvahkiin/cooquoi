import { Heading } from '@astryxdesign/core/Heading';
import { Link } from '@astryxdesign/core/Link';
import { VStack } from '@astryxdesign/core/Stack';
import { Text } from '@astryxdesign/core/Text';
import { useTranslations } from 'next-intl';
import type { StockResultViewModel } from '../../models/stock-result.view-model';

type Amount = { amount: number; unit: string };
const format = (amounts: Amount[]) =>
  amounts.map(({ amount, unit }) => `${amount} ${unit}`).join(', ');

/** What the add to stock did per line, and the stock it returned (no second fetch). */
export function StockResult({ result }: { result: StockResultViewModel }) {
  const t = useTranslations('market.add.stock');
  return (
    <VStack gap={3} align="stretch" role="status">
      <Heading level={2}>{t('title')}</Heading>
      <VStack gap={1} align="stretch" as="ul" aria-label={t('lines')}>
        {result.lines.map(({ key, name, amount, notStocked }) => (
          <VStack as="li" key={key}>
            <Text>
              {notStocked
                ? t('notStocked', { name, reason: t(`reason.${notStocked}`) })
                : t('stocked', {
                    name,
                    amounts: format(amount ? [amount] : []),
                  })}
            </Text>
          </VStack>
        ))}
      </VStack>
      <VStack gap={1} align="stretch" as="ul" aria-label={t('now')}>
        {result.ingredients.map(({ name, amounts }) => (
          <VStack as="li" key={name}>
            <Text>{t('inStock', { name, amounts: format(amounts) })}</Text>
          </VStack>
        ))}
      </VStack>
      <Text>{t('toPutAway', { count: result.toPutAway })}</Text>
      {result.toPutAway > 0 && (
        <Link href="/stock/to-put-away">{t('toPutAwayLink')}</Link>
      )}
    </VStack>
  );
}
