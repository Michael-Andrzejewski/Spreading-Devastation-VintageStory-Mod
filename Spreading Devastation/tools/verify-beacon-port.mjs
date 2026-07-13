// Cross-checks the Great Machine schematics against the approved Building
// Commands build script (examples/beacondungeon.txt). All derive from the
// same geometry and random seed, so cells must match exactly once the
// runtime directives are mapped:
//   creativelight-43       -> spreadingdevastation:beaconlight (y<=105) / beaconglow (y>105)
//   lootchest <facing>     -> lootvessel (north=tool south=ore east=food west=forage)
//   ingots                 -> game:metal-parts
//   scatter                -> settled column (same algorithm as the generator)
// greatmachine-tall.json uses the original spire profile and is diffed at
// EVERY height; greatmachine.json compresses the spire, so it is diffed at
// y <= 105 (the deck) only.
//
// Run: node tools/verify-beacon-port.mjs <path-to-beacondungeon.txt>

import { readFileSync } from 'fs';
import { dirname, join } from 'path';
import { fileURLToPath } from 'url';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const bcScript = process.argv[2];
if (!bcScript) { console.error('usage: node tools/verify-beacon-port.mjs <beacondungeon.txt>'); process.exit(1); }

const DECK = 105;
const YOFF = 105; // the BC script is authored deck-at-0, shift back to model coords

// ── build the reference map from the BC script ───────────────────────────
const ref = new Map(); // "x,y,z" -> code, 'air' explicit
const kk = (x, y, z) => x + ',' + y + ',' + z;
const NONSOLID = new Set(['game:devgrowth-shard', 'game:devgrowth-shrike', 'game:devgrowth-thorns', 'game:devgrowth-bush']);
const VESSEL_BY_FACING = {
    north: 'game:lootvessel-tool', south: 'game:lootvessel-ore',
    east: 'game:lootvessel-food', west: 'game:lootvessel-forage'
};
function isSupport(x, y, z) {
    const c = ref.get(kk(x, y, z));
    if (c !== undefined) return c !== 'air' && !NONSOLID.has(c);
    return y < DECK;
}
const num = (tok) => (tok[0] === '~' ? parseInt(tok.slice(1) || '0', 10) : parseInt(tok, 10)) || 0;
for (const raw of readFileSync(bcScript, 'utf8').split(/\r?\n/)) {
    const line = raw.trim();
    if (!line || line[0] === '#' || line.startsWith('//')) continue;
    const p = line.split(/\s+/);
    const cmd = p[0].toLowerCase();
    if (cmd === 'fill') {
        const x1 = num(p[1]), y1 = num(p[2]) + YOFF, z1 = num(p[3]);
        const x2 = num(p[4]), y2 = num(p[5]) + YOFF, z2 = num(p[6]);
        for (let x = Math.min(x1, x2); x <= Math.max(x1, x2); x++)
            for (let y = Math.min(y1, y2); y <= Math.max(y1, y2); y++)
                for (let z = Math.min(z1, z2); z <= Math.max(z1, z2); z++) ref.set(kk(x, y, z), p[7]);
    } else if (cmd === 'setblock') {
        ref.set(kk(num(p[1]), num(p[2]) + YOFF, num(p[3])), p[4]);
    } else if (cmd === 'lootchest') {
        ref.set(kk(num(p[1]), num(p[2]) + YOFF, num(p[3])), VESSEL_BY_FACING[p[5]]);
    } else if (cmd === 'ingots') {
        ref.set(kk(num(p[1]), num(p[2]) + YOFF, num(p[3])), 'game:metal-parts');
    } else if (cmd === 'scatter') {
        const x = num(p[1]), y = num(p[2]) + YOFF, z = num(p[3]);
        const block = p[4];
        const n = Math.max(1, Math.min(8, p[5] ? parseInt(p[5], 10) || 1 : 1));
        if (isSupport(x, y, z)) continue;
        let baseY = null;
        for (let yy = y - 1; yy >= Math.max(1, y - 20); yy--) {
            if (isSupport(x, yy, z)) { baseY = yy + 1; break; }
        }
        if (baseY === null) continue;
        for (let i = 0; i < n; i++) ref.set(kk(x, baseY + i, z), block);
    } else {
        console.error('unhandled directive: ' + line); process.exit(1);
    }
}

// ── diff a schematic against the reference map ───────────────────────────
const mapCode = (c, y) => (c === 'game:creativelight-43' ? (y > 105 ? 'spreadingdevastation:beaconglow' : 'spreadingdevastation:beaconlight') : c === 'air' ? 'game:air' : c);
function checkSchematic(fileName, maxRefY) {
    const sch = JSON.parse(readFileSync(join(root, 'assets', 'spreadingdevastation', 'worldgen', 'schematics', 'story', fileName), 'utf8'));
    const HALF = (sch.SizeX - 1) / 2;
    const schMap = new Map();
    for (let i = 0; i < sch.Indices.length; i++) {
        const idx = sch.Indices[i];
        const x = (idx & 0x3FF) - HALF, z = ((idx >> 10) & 0x3FF) - HALF, y = (idx >> 20) & 0x3FF;
        schMap.set(kk(x, y, z), sch.BlockCodes[String(sch.BlockIds[i])]);
    }
    let mismatches = 0, checked = 0;
    for (const [k, code] of ref) {
        const y = Number(k.split(',')[1]);
        if (y > maxRefY) continue;
        checked++;
        const want = mapCode(code, y);
        const got = schMap.get(k);
        if (got !== want) {
            if (++mismatches <= 10) console.log(`${fileName} MISMATCH at ${k}: script=${want} schematic=${got ?? '(absent)'}`);
        }
    }
    for (const [k, code] of schMap) {
        const y = Number(k.split(',')[1]);
        if (y > maxRefY) continue;
        if (!ref.has(k)) {
            if (++mismatches <= 10) console.log(`${fileName} EXTRA at ${k}: ${code}`);
        }
    }
    console.log(`${fileName}: ${checked} reference cells checked at y<=${maxRefY}; ${mismatches} mismatches`);
    return mismatches;
}

// the tall schematic shares the full spire profile, so every height must match;
// the short schematic diverges above the deck by design
let bad = 0;
bad += checkSchematic('greatmachine-tall.json', 1024);
bad += checkSchematic('greatmachine.json', DECK);
process.exit(bad === 0 ? 0 : 1);
