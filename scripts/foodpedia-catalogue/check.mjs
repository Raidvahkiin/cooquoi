// T02.4 check: node check.mjs [seed.json]. Exits 1 on any violation.
import { readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const path =
  process.argv[2] ??
  join(
    dirname(fileURLToPath(import.meta.url)),
    '../../dotnet/src/Cooquoi.Context.Foodpedia/Persistence/Seed/foodpedia-seed.json',
  );
const seed = JSON.parse(readFileSync(path, 'utf8'));
const tags = new Set(seed.tags.map((t) => t.code));
const fold = (x) =>
  x
    .normalize('NFD')
    .replace(/[̀-ͯ]/g, '')
    .replace(/đ/gi, 'd')
    .toLowerCase()
    .trim();
const errors = [];
const original = [
  'salmon',
  'smoked-salmon',
  'egg',
  'milk',
  'white-rice',
  'brown-rice',
  'garlic',
  'tofu',
  'zucchini',
  'pork',
  'fish-sauce',
  'coriander',
];
const seenCode = new Set();
const seenName = new Map(); // unique primary name per locale (stricter than the DB's lower())
for (const i of seed.ingredients) {
  if (seenCode.has(i.code)) errors.push(`dup code ${i.code}`);
  seenCode.add(i.code);
  if (!i.names.fr?.primary?.trim() || !i.names.en?.primary?.trim())
    errors.push(`${i.code}: missing fr/en`);
  if (!i.tags.some((t) => t.startsWith('category:') && tags.has(t)))
    errors.push(`${i.code}: no known category tag`);
  if (!i.expiryKind) errors.push(`${i.code}: no expiryKind`);
  if (i.expiryKind === 'estimated' && !i.shelfLife)
    errors.push(`${i.code}: estimated without shelfLife`);
  for (const [loc, n] of Object.entries(i.names)) {
    const key = `${loc}|${fold(n.primary)}`;
    if (seenName.has(key))
      errors.push(
        `dup ${loc} primary "${n.primary}": ${seenName.get(key)} / ${i.code}`,
      );
    seenName.set(key, i.code);
  }
}
for (const code of original)
  if (!seenCode.has(code)) errors.push(`original code ${code} missing`);
console.log(
  errors.length
    ? errors.join('\n')
    : `ok: ${seed.ingredients.length} ingredients`,
);
process.exit(errors.length ? 1 : 0);
