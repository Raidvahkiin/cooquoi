// One-shot: CIQUAL 2025 XML (alim + alim_grp) -> staging.json in the Foodpedia seed shape.
// Usage: node import.mjs <alim.xml>   (groups are mapped by code)
import { readFileSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const [alimPath] = process.argv.slice(2);
if (!alimPath) throw new Error('usage: node import.mjs <alim_2025_11_03.xml>');

// CIQUAL sub-group -> category tag. Sub-groups not listed (dishes, drinks, sweets, ...) are dropped.
const CATEGORY = {
  '0201': 'vegetables',
  '0202': 'vegetables',
  '0203': 'legumes',
  '0204': 'fruits',
  '0205': 'nuts-seeds',
  '0301': 'grains',
  '0304': 'grains',
  '0401': 'meat',
  '0402': 'meat',
  '0403': 'meat',
  '0405': 'fish-seafood',
  '0406': 'fish-seafood',
  '0407': 'fish-seafood',
  '0408': 'fish-seafood',
  '0410': 'dairy-eggs',
  '0501': 'dairy-eggs',
  '0502': 'dairy-eggs',
  '0503': 'dairy-eggs',
  '0504': 'dairy-eggs',
  '0701': 'sweeteners',
  '0901': 'oils-fats',
  '0902': 'oils-fats',
  '0903': 'oils-fats',
  1001: 'condiments',
  1002: 'condiments',
  1003: 'condiments',
  1004: 'herbs-spices',
  1005: 'herbs-spices',
  1006: 'herbs-spices',
  1007: 'vegetables',
};
const LIQUID_GROUPS = new Set(['0501', '0902']);
// Prepared or branded variants of a raw ingredient.
const DROP =
  /pur[ée]e|chips|mélange|spécialité|édulcorant|vermicelles|omelette|brouill|au plat|poché|à la coque|\bdur\b|% mg|friture|alternative|coulis|sur lit|à boire|aromatis|bifidus|stérol|chantilly|nappage|barre|pané|farci|dauphine|wedges|au sirop|conserve|pâté|terrine|rillettes|mousse|quenelle|andouille|boudin|galantine|confit|roulade|gelée|fromage de tête|en croûte|persillé|museau|sirop|appertis|pizza|végétale|tofu|fines tranches|viande (blanche|rouge|cuite)|vin cuisiné|alcool|^dés$|cuisinée/i;

// Ready-made sauces are dishes; keep only pantry condiments.
const SAUCE_KEEP =
  /^(ketchup|moutarde|mayonnaise|vinaigre|miso|harissa|sauce (soja|nuoc|d'huître|teriyaki|tomate|pesto|barbecue)\b)/i;
const text = (s) =>
  s
    .replace(/&apos;/g, "'")
    .replace(/&amp;/g, '&')
    .replace(/&quot;/g, '"')
    .replace(/\s+/g, ' ')
    .trim();
const kebab = (s) =>
  s
    .normalize('NFD')
    .replace(/[̀-ͯ]/g, '')
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/^-|-$/g, '');
const base = (s) =>
  text(s)
    .split(',')[0]
    .replace(/\(.*?\)/g, '')
    .trim()
    .toLowerCase();

const xml = readFileSync(alimPath, 'utf8');
const foods = [...xml.matchAll(/<ALIM>([\s\S]*?)<\/ALIM>/g)].map(([, b]) =>
  Object.fromEntries(
    [...b.matchAll(/<(\w+)>([^<]*)</g)].map(([, k, v]) => [k, text(v)]),
  ),
);

// Keep in step with `original` in check.mjs.
const existing = new Set([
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
]);
const seen = new Map(); // base fr name -> staged ingredient (first raw entry wins)
const codes = new Set(existing);

for (const f of foods) {
  const category = CATEGORY[f.alim_ssgrp_code];
  const fr = base(f.alim_nom_fr);
  if (
    !category ||
    DROP.test(f.alim_nom_fr) ||
    (f.alim_ssgrp_code === '1001' && !SAUCE_KEEP.test(base(f.alim_nom_fr))) ||
    seen.has(fr)
  )
    continue;
  const [frPrimary, ...frSyn] = fr.split(/ ou /).map((s) => s.trim());
  const enBase = base(f.alim_nom_eng);
  const [enPrimary, ...enSyn] = enBase.split(/ or /).map((s) => s.trim());
  let code = kebab(enPrimary) || kebab(frPrimary);
  for (let n = 2; codes.has(code); n++) code = `${kebab(enPrimary)}-${n}`;
  codes.add(code);
  seen.set(fr, {
    code,
    baseUnit: LIQUID_GROUPS.has(f.alim_ssgrp_code) ? 'ml' : 'g',
    names: {
      fr: { primary: frPrimary, ...(frSyn.length && { synonyms: frSyn }) },
      en: { primary: enPrimary, ...(enSyn.length && { synonyms: enSyn }) },
    },
    tags: [`category:${category}`],
    expiryKind: '', // T02 fills expiryKind, shelfLife, conversions and vi names (and Wikidata labels)
  });
}

const ingredients = [...seen.values()].filter((i) => !existing.has(i.code));
const out = join(dirname(fileURLToPath(import.meta.url)), 'staging.json');
writeFileSync(out, `${JSON.stringify({ ingredients }, null, 2)}\n`);
console.log(`${ingredients.length} candidates -> ${out}`);
