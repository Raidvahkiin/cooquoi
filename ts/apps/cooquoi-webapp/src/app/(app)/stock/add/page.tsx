import {
  DirectAdd,
  restock,
  searchIngredientOptions,
} from '@/features/foodventory';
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
  toHistoryProducts,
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
  const entries = 'entries' in history ? history.entries : [];
  const examples = toInputExamples(entries);
  return (
    <>
      <AddToStock
        text={text}
        result={result}
        examples={examples}
        history={toHistoryProducts(entries)}
        resolveLine={resolveLineForIngredient}
        reviewActions={{
          save: saveProducts,
          addToStock,
          search: searchProductOptions,
          similar: similarProductsAction,
        }}
      />
      <DirectAdd
        restock={restock}
        searchIngredients={searchIngredientOptions}
      />
    </>
  );
}
