import { listToPutAwayPage, ToPutAway } from '@/features/foodventory';

type ToPutAwayPageProps = {
  searchParams: Promise<Record<string, string | string[] | undefined>>;
};

export default async function ToPutAwayPage({
  searchParams,
}: ToPutAwayPageProps) {
  const { page } = await searchParams;
  const n = Number(Array.isArray(page) ? page[0] : page);
  return (
    <ToPutAway
      result={await listToPutAwayPage(Number.isInteger(n) && n >= 1 ? n : 1)}
    />
  );
}
