// Checks the launcher translation packs in translations/pt-BR against the English they translate.
//   node tools/check-packs.mjs <launcher en.json> <Workshop folder (...\workshop\content\1531540)> [more mod folders, as <game>\mods]
// Each folder of the pack is matched to the installed mod with that displayName.
// launcher.json: same keys as the launcher's en.json (a missing key shows as its raw name in the launcher).
// status.json: keys that exist in the mod's status.en.json. settings.schema.json: groups and fields that exist in the schema.
// Every text keeps the English placeholders ({Count}, {Share:0.0%}) and line breaks.
import fs from 'node:fs';
import path from 'node:path';

const [launcherEn, ...folders] = process.argv.slice(2);
if (!folders.length) { console.error('usage: node tools/check-packs.mjs <launcher en.json> <Workshop folder> [more mod folders]'); process.exit(2); }

const root = path.join(path.dirname(new URL(import.meta.url).pathname.replace(/^\/(\w:)/, '$1')), '..', 'translations', 'pt-BR');
const read = f => JSON.parse(fs.readFileSync(f, 'utf8').replace(/^\uFEFF/, ''));
const holes = s => [...String(s).matchAll(/\{[^{}]*\}/g)].map(m => m[0]).sort().join(' ');
const breaks = s => (String(s).match(/\n/g) || []).length;
let problems = 0;
const bad = (file, msg) => { problems++; console.log(`${file}: ${msg}`); };

function compareText(file, key, en, pt) {
  if (typeof pt !== 'string' || pt.trim() === '') return bad(file, `${key}: empty`);
  if (holes(en) !== holes(pt)) bad(file, `${key}: placeholders ${holes(en) || '(none)'} -> ${holes(pt) || '(none)'}`);
  if (breaks(en) !== breaks(pt)) bad(file, `${key}: ${breaks(en)} line breaks -> ${breaks(pt)}`);
}

function checkFlat(file, en, { all }) {
  const pt = read(path.join(root, file));
  for (const key of Object.keys(pt)) if (key !== '_displayName' && !(key in en)) bad(file, `${key}: not in the English`);
  for (const [key, text] of Object.entries(en)) {
    if (key.startsWith('_')) continue;
    if (!(key in pt)) { if (all) bad(file, `${key}: missing`); continue; }
    compareText(file, key, text, pt[key]);
  }
  return Object.keys(pt).length;
}

function schemaParts(schema) {
  const groups = Object.keys(schema).filter(k => !k.startsWith('_'));
  const fields = {};
  const walk = o => { if (Array.isArray(o)) o.forEach(walk); else if (o && typeof o === 'object') { if (o.key) fields[o.key.toLowerCase()] = o; Object.values(o).forEach(walk); } };
  walk(schema);
  return { groups, groupText: schema._groups || {}, fields };
}

function checkSchema(file, schema) {
  const p = path.join(root, file);
  if (!fs.existsSync(p)) return bad(file, 'missing');
  const pt = read(p), en = schemaParts(schema);
  for (const [g, v] of Object.entries(pt.groups || {})) {
    if (!en.groups.some(x => x.toLowerCase() === g.toLowerCase())) { bad(file, `group "${g}": not in the schema`); continue; }
    if (typeof v === 'object' && v.description) compareText(file, `group "${g}"`, en.groupText[g] ?? '', v.description);
  }
  for (const [k, v] of Object.entries(pt.fields || {})) {
    const f = en.fields[k.toLowerCase()];
    if (!f) { bad(file, `field ${k}: not in the schema`); continue; }
    const t = typeof v === 'string' ? { label: v } : v;
    if (t.label) compareText(file, `${k}.label`, f.label ?? '', t.label);
    if (t.description) compareText(file, `${k}.description`, f.description ?? '', t.description);
    for (const o of Object.keys(t.options || {})) if (!(f.options || []).some(x => String(typeof x === 'object' ? x.value : x).toLowerCase() === o.toLowerCase())) bad(file, `${k}: option "${o}" not in the schema`);
  }
  // Hidden fields, and groups with nothing else, never show in the launcher.
  const shows = g => ![].concat(schema[g]).every(f => f?.hidden);
  for (const g of en.groups) if (shows(g) && !Object.keys(pt.groups || {}).some(x => x.toLowerCase() === g.toLowerCase())) bad(file, `group "${g}": untranslated`);
  for (const [k, f] of Object.entries(en.fields)) if (f.label && !f.hidden && !Object.keys(pt.fields || {}).some(x => x.toLowerCase() === k)) bad(file, `field ${f.key}: untranslated`);
}

const n = checkFlat('launcher.json', read(launcherEn), { all: true });
const mods = {};
for (const folder of folders) for (const id of fs.readdirSync(folder)) {
  const file = path.join(folder, id, 'mod.json');
  if (fs.existsSync(file)) mods[read(file).displayName] = path.join(folder, id);
}
const packs = fs.readdirSync(root, { withFileTypes: true }).filter(e => e.isDirectory()).map(e => e.name);
for (const name of packs) {
  const dir = mods[name];
  if (!dir) { bad(name, 'no installed mod has this displayName'); continue; }
  if (fs.existsSync(path.join(root, name, 'status.json'))) checkFlat(`${name}/status.json`, read(path.join(dir, 'status.en.json')), { all: true });
  checkSchema(`${name}/settings.schema.json`, read(path.join(dir, 'settings.schema.json')));
}
console.log(problems ? `${problems} problem(s)` : `ok (launcher: ${n - 1} keys, ${packs.length} mods)`);
process.exit(problems ? 1 : 0);
