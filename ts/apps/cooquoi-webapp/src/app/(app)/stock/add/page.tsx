import {
  AddToStock,
  addToStock,
  listProductHistoryPage,
  parseAddList,
  parseAddSearchParams,
  resolveLineForIngredient,
  resolveLines,
  saveProducts,
  searchProductOptions,
  similarProductsAction,
  toInputExamples,
} from '@/features/market';

type AddPageProps = {
  searchParams: Promise<Record<string, string | string[] | undefined>>;
};

export default async function AddPage({ searchParams }: AddPageProps) {
  const { text } = parseAddSearchParams(await searchParams);
  const [history, result] = await Promise.all([
    listProductHistoryPage(),
    resolveLines(parseAddList(text)),
  ]);
  // The examples are a hint: a failed history just shows the generic one.
  const examples = toInputExamples('entries' in history ? history.entries : []);
  return (
    <AddToStock
      text={text}
      result={result}
      examples={examples}
      resolveLine={resolveLineForIngredient}
      reviewActions={{
        save: saveProducts,
        addToStock,
        search: searchProductOptions,
        similar: similarProductsAction,
      }}
    />
  );
}
