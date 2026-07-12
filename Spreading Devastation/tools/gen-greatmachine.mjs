// Generates the Great Machine story structure.
//
// Outputs:
//   1. assets/spreadingdevastation/worldgen/schematics/story/greatmachine.json
//      (Vintage Story BlockSchematic, placed once per world by the story
//      structure system; see worldgen/storystructures.json)
//   2. an optional preview script for the Building Commands three.js viewer
//      (pass a path as argv[2] to write setblock lines there)
//
// The schematic's bottom 3 layers are a foundation slab that gets embedded
// into the terrain via the -3 entry in storystructures.json schematicYOffsets.
//
// Run from the project folder:  node tools/gen-greatmachine.mjs [previewPath]

import { writeFileSync, mkdirSync } from 'fs';
import { dirname, join } from 'path';
import { fileURLToPath } from 'url';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');

// ── deterministic rng ────────────────────────────────────────────────────
function mulberry32(a) {
    return function () {
        a |= 0; a = (a + 0x6D2B79F5) | 0;
        let t = Math.imul(a ^ (a >>> 15), 1 | a);
        t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
        return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
    };
}
const rnd = mulberry32(0x5D1DE);
const pick = (arr) => arr[Math.floor(rnd() * arr.length)];
const chance = (p) => rnd() < p;

// ── palette ──────────────────────────────────────────────────────────────
const DROCK = 'game:drock';
const PLATE = 'game:devplate-flat';
const MET_R = 'game:metalblock-corroded-riveted-rusty-iron';
const MET_P = 'game:metalblock-corroded-plain-rusty-iron';
const BRICK_A = 'game:agedstonebricks-granite';
const BRICK_C = 'game:crackedstonebricks-granite';
const COBBLE = 'game:cobblestone-granite';
const SKULL = 'game:cobbleskull-granite';
const DSOIL2 = 'game:devastatedsoil-2';
const DSOIL3 = 'game:devastatedsoil-3';
const GROWTHS = ['game:devgrowth-shard', 'game:devgrowth-shrike', 'game:devgrowth-thorns', 'game:devgrowth-bush'];
const GEARS = ['game:loosegears-1', 'game:loosegears-2', 'game:loosegears-3', 'game:loosegears-4', 'game:loosegears-5'];
const PARTS = 'game:metal-parts';
const SCRAPS = 'game:metal-scraps';
const CORE = 'spreadingdevastation:machinecore';
const vessel = (t) => `game:lootvessel-${t}`;

// wall material mixes
const wallMix = () => (chance(0.68) ? MET_R : chance(0.7) ? MET_P : BRICK_C);
const pylonMix = () => (chance(0.6) ? BRICK_A : chance(0.6) ? BRICK_C : COBBLE);

// ── voxel model ──────────────────────────────────────────────────────────
const CX = 20, CZ = 20;          // center column
const blocks = new Map();        // "x,y,z" -> block code
let maxY = 0;

function set(x, y, z, code) {
    x = Math.round(x); y = Math.round(y); z = Math.round(z);
    if (x < 0 || z < 0 || y < 0 || x > 40 || z > 40) return;
    blocks.set(x + ',' + y + ',' + z, code);
    if (y > maxY) maxY = y;
}
function unset(x, y, z) { blocks.delete(x + ',' + y + ',' + z); }
function radius(x, z) { return Math.sqrt((x - CX) ** 2 + (z - CZ) ** 2); }
function angleDeg(x, z) { return ((Math.atan2(z - CZ, x - CX) * 180 / Math.PI) + 360) % 360; }

// The NE quadrant (toward +x, -z) is the "collapsed" side of the machine
const COLLAPSE_ANGLE = 315; // degrees, center of the collapse wedge
function inCollapseWedge(x, z, halfWidth) {
    const a = angleDeg(x, z);
    const d = Math.min(Math.abs(a - COLLAPSE_ANGLE), 360 - Math.abs(a - COLLAPSE_ANGLE));
    return d <= halfWidth;
}

// 1. Foundation slab, y0..2 (embedded below the surface by the -3 offset)
for (let x = 0; x <= 40; x++) for (let z = 0; z <= 40; z++) {
    const r = radius(x, z);
    if (r <= 20) for (let y = 0; y <= 2; y++) set(x, y, z, DROCK);
}

// 2. Plaza deck at y3 (this is ground level in the world)
for (let x = 0; x <= 40; x++) for (let z = 0; z <= 40; z++) {
    const r = radius(x, z);
    if (r > 20) continue;
    if (r > 19) { // ragged devastated-soil rim melting into the terrain
        if (chance(0.62)) set(x, 3, z, chance(0.5) ? DSOIL2 : DSOIL3);
        continue;
    }
    if (r < 7.5) { set(x, 3, z, PLATE); continue; }        // chamber floor
    // concentric deck: mostly plating, weathered patches
    const roll = rnd();
    if (roll < 0.52) set(x, 3, z, PLATE);
    else if (roll < 0.72) set(x, 3, z, DROCK);
    else if (roll < 0.82) set(x, 3, z, COBBLE);
    else if (roll < 0.9) set(x, 3, z, DSOIL3);
    else set(x, 3, z, DROCK); // keep the deck walkable, no holes
}

// 3. Central housing: cylindrical wall, r 7.5..9.5, y4..15,
//    with a stone base band so the metal drum reads as sitting on masonry
for (let x = 0; x <= 40; x++) for (let z = 0; z <= 40; z++) {
    const r = radius(x, z);
    if (r < 7.5 || r > 9.5) continue;
    for (let y = 4; y <= 15; y++) {
        set(x, y, z, y <= 5 ? (chance(0.75) ? BRICK_A : BRICK_C) : wallMix());
    }
}
// arched doorways through the wall at N/E/S/W: 5 wide below, 3 wide on top
for (let d = 7; d <= 11; d++) {
    for (let off = -2; off <= 2; off++) for (let y = 4; y <= 7; y++) {
        unset(CX + off, y, CZ - d); unset(CX + off, y, CZ + d);
        unset(CX - d, y, CZ + off); unset(CX + d, y, CZ + off);
    }
    for (let off = -1; off <= 1; off++) for (let y = 8; y <= 9; y++) {
        unset(CX + off, y, CZ - d); unset(CX + off, y, CZ + d);
        unset(CX - d, y, CZ + off); unset(CX + d, y, CZ + off);
    }
}
// entrance framing: flanking pillars outside each doorway + plated walkways
for (const [dx, dz] of [[0, -1], [0, 1], [-1, 0], [1, 0]]) {
    for (const side of [-3, 3]) {
        const px = CX + dx * 10 + (dz !== 0 ? side : 0);
        const pz = CZ + dz * 10 + (dx !== 0 ? side : 0);
        for (let y = 4; y <= 7; y++) set(px, y, pz, MET_R);
        set(px, 8, pz, PLATE);
    }
    for (let d = 10; d <= 19; d++) {
        const wx = CX + dx * d, wz = CZ + dz * d;
        if (radius(wx, wz) <= 19) { set(wx, 3, wz, PLATE); if (chance(0.5)) set(CX + dx * d + (dz !== 0 ? 1 : 0), 3, wz + (dx !== 0 ? 1 : 0), PLATE); }
    }
}
// window band around the housing at y11..12, gaps every few blocks
for (let x = 0; x <= 40; x++) for (let z = 0; z <= 40; z++) {
    const r = radius(x, z);
    if (r < 7.5 || r > 9.5) continue;
    const a = angleDeg(x, z);
    if (Math.floor(a / 22.5) % 2 === 0) { unset(x, 11, z); unset(x, 12, z); }
}

// 4. Chamber interior: stepped altar + the machine core
for (let dx = -2; dx <= 2; dx++) for (let dz = -2; dz <= 2; dz++) set(CX + dx, 4, CZ + dz, MET_P);
for (let dx = -1; dx <= 1; dx++) for (let dz = -1; dz <= 1; dz++) set(CX + dx, 5, CZ + dz, MET_R);
set(CX, 6, CZ, MET_R);
set(CX, 7, CZ, CORE);
// four inner support columns on the diagonals
for (const [sx, sz] of [[-1, -1], [-1, 1], [1, -1], [1, 1]]) {
    const px = CX + sx * 5, pz = CZ + sz * 5;
    for (let y = 4; y <= 14; y++) set(px, y, pz, chance(0.7) ? BRICK_A : BRICK_C);
}
// conduit strips on the chamber floor, doorways to pedestal
for (let d = 2; d <= 7; d++) {
    set(CX, 3, CZ - d, MET_P); set(CX, 3, CZ + d, MET_P);
    set(CX - d, 3, CZ, MET_P); set(CX + d, 3, CZ, MET_P);
}

// 5. Shoulder ring y16..17 (roof over the wall ring) and upper drum y18..24
for (let x = 0; x <= 40; x++) for (let z = 0; z <= 40; z++) {
    const r = radius(x, z);
    if (r <= 9.5 && r >= 5.5) { set(x, 16, z, MET_P); if (r >= 7) set(x, 17, z, chance(0.8) ? MET_P : MET_R); }
}
for (let x = 0; x <= 40; x++) for (let z = 0; z <= 40; z++) {
    const r = radius(x, z);
    if (r < 4.5 || r > 6.5) continue;
    for (let y = 17; y <= 24; y++) set(x, y, z, wallMix());
}

// 6. Crown dome y25..27, with a collapsed wedge on the NE side
for (let x = 0; x <= 40; x++) for (let z = 0; z <= 40; z++) {
    const r = radius(x, z);
    if (r <= 5) set(x, 25, z, MET_P);
    if (r <= 3.5) set(x, 26, z, MET_P);
    if (r <= 1.8) set(x, 27, z, MET_R);
}
for (let x = 0; x <= 40; x++) for (let z = 0; z <= 40; z++) {
    const r = radius(x, z);
    if (r <= 2 || !inCollapseWedge(x, z, 40)) continue;
    for (let y = 19; y <= 27; y++) unset(x, y, z);          // torn-open drum + dome
    if (r >= 5.5 && r <= 9.5 && chance(0.45)) { unset(x, 17, z); if (chance(0.5)) unset(x, 16, z); } // ragged shoulder
}

// 7. Exhaust stacks on the shoulder at the four diagonals
for (const [sx, sz] of [[-1, -1], [-1, 1], [1, -1], [1, 1]]) {
    const bx = CX + sx * 7, bz = CZ + sz * 7;
    const broken = sx === 1 && sz === -1; // NE stack is snapped off
    const top = broken ? 21 : 28;
    for (let y = 17; y <= top; y++) for (let dx = 0; dx <= 1; dx++) for (let dz = 0; dz <= 1; dz++) {
        set(bx + dx, y, bz + dz, y === top && !broken ? BRICK_C : MET_R);
    }
}

// 8. Outer pylons at the plaza diagonals, linked by deck conduits
for (const [px, pz] of [[6, 6], [6, 34], [34, 34]]) {
    for (let y = 4; y <= 13; y++) for (let dx = -1; dx <= 1; dx++) for (let dz = -1; dz <= 1; dz++) {
        set(px + dx, y, pz + dz, pylonMix());
    }
    for (let dx = -1; dx <= 1; dx++) for (let dz = -1; dz <= 1; dz++) set(px + dx, 14, pz + dz, MET_R);
    set(px, 15, pz, MET_P); set(px, 16, pz, MET_P);
}
// the NE pylon collapsed long ago
{
    const px = 34, pz = 6;
    for (let y = 4; y <= 7; y++) for (let dx = -1; dx <= 1; dx++) for (let dz = -1; dz <= 1; dz++) {
        if (y <= 5 || chance(0.7)) set(px + dx, y, pz + dz, pylonMix());
    }
    // rubble trail from the fallen top, spilling toward the housing
    for (let i = 0; i < 14; i++) {
        const t = rnd();
        const rx = px - 2 - Math.floor(t * 8) + Math.floor(rnd() * 3) - 1;
        const rz = pz + 2 + Math.floor(t * 8) + Math.floor(rnd() * 3) - 1;
        set(rx, 4, rz, pick([BRICK_C, COBBLE, BRICK_A, DROCK]));
        if (chance(0.3)) set(rx, 5, rz, pick([BRICK_C, COBBLE]));
    }
}
// deck conduits pylon -> housing along each diagonal
for (const [sx, sz] of [[-1, -1], [-1, 1], [1, -1], [1, 1]]) {
    for (let d = 8; d <= 18; d++) {
        const x = CX + Math.round(sx * d * 0.707), z = CZ + Math.round(sz * d * 0.707);
        set(x, 4, z, MET_P);
        if (d % 4 === 0) set(x, 5, z, MET_R); // raised ribs along the pipe
    }
}

// 9. Debris field under the collapsed side (dome + stack wreckage on the deck)
for (let i = 0; i < 40; i++) {
    const a = (COLLAPSE_ANGLE + (rnd() * 80 - 40)) * Math.PI / 180;
    const r = 10.5 + rnd() * 7.5;
    const x = Math.round(CX + Math.cos(a) * r), z = Math.round(CZ + Math.sin(a) * r);
    if (radius(x, z) > 19) continue;
    set(x, 4, z, pick([MET_P, MET_R, BRICK_C, DROCK]));
    if (chance(0.35)) set(x, 5, z, pick([MET_P, BRICK_C]));
    if (chance(0.15)) set(x, 6, z, MET_P);
}

// 10. Scattered clutter, growths and bones on the deck
for (let i = 0; i < 30; i++) {
    const a = rnd() * Math.PI * 2;
    const r = 10 + rnd() * 8.5;
    const x = Math.round(CX + Math.cos(a) * r), z = Math.round(CZ + Math.sin(a) * r);
    if (blocks.has(x + ',4,' + z)) continue;
    const roll = rnd();
    if (roll < 0.4) set(x, 4, z, pick(GEARS));
    else if (roll < 0.6) set(x, 4, z, chance(0.5) ? PARTS : SCRAPS);
    else set(x, 4, z, pick(GROWTHS));
}
set(14, 4, 25, SKULL);
set(27, 4, 29, SKULL);
// growths creeping up the housing wall next to two doorways
for (const [gx, gz] of [[CX + 3, CZ - 10], [CX - 10, CZ + 3], [CX + 10, CZ - 3]]) {
    set(gx, 4, gz, pick(GROWTHS));
    if (chance(0.6)) set(gx, 5, gz, pick(GROWTHS));
}

// 11. Loot vessels
set(CX - 5, 4, CZ - 2, vessel('tool'));
set(CX + 4, 4, CZ + 4, vessel('ore'));
set(7, 4, 32, vessel('forage'));
set(30, 4, 12, vessel('ore'));

// Post-pass: remove fully isolated floating blocks left by the ragged
// collapse carving (no neighbor on any of the 6 faces). Deck-level blocks
// rest on the foundation/terrain and are always fine.
{
    const dirs = [[1, 0, 0], [-1, 0, 0], [0, 1, 0], [0, -1, 0], [0, 0, 1], [0, 0, -1]];
    let removed;
    do {
        removed = 0;
        for (const k of [...blocks.keys()]) {
            const [x, y, z] = k.split(',').map(Number);
            if (y <= 4) continue;
            let attached = false;
            for (const [dx, dy, dz] of dirs) {
                if (blocks.has((x + dx) + ',' + (y + dy) + ',' + (z + dz))) { attached = true; break; }
            }
            if (!attached) { blocks.delete(k); removed++; }
        }
    } while (removed > 0);
}

// ── emit BlockSchematic json ─────────────────────────────────────────────
const codeIds = new Map();
const blockCodes = {};
let nextId = 1;
function idFor(code) {
    if (!codeIds.has(code)) { codeIds.set(code, nextId); blockCodes[String(nextId)] = code; nextId++; }
    return codeIds.get(code);
}
const indices = [];
const blockIds = [];
for (const [k, code] of blocks) {
    const [x, y, z] = k.split(',').map(Number);
    indices.push(((y << 20) | (z << 10) | x) >>> 0);
    blockIds.push(idFor(code));
}
const schematic = {
    GameVersion: '1.22.0',
    SizeX: 41,
    SizeY: maxY + 1,
    SizeZ: 41,
    BlockCodes: blockCodes,
    ItemCodes: {},
    Indices: indices,
    BlockIds: blockIds,
    BlockEntities: {},
    Entities: [],
    ReplaceMode: 1,
    EntranceRotation: -1
};
const outPath = join(root, 'assets', 'spreadingdevastation', 'worldgen', 'schematics', 'story', 'greatmachine.json');
mkdirSync(dirname(outPath), { recursive: true });
writeFileSync(outPath, JSON.stringify(schematic));
console.log(`schematic: ${blocks.size} blocks, 41x${maxY + 1}x41, ${nextId - 1} block codes -> ${outPath}`);

// ── optional viewer preview (Building Commands three.js viewer) ──────────
const previewPath = process.argv[2];
if (previewPath) {
    const lines = ['# Great Machine preview (generated by gen-greatmachine.mjs, do not commit)'];
    for (const [k, code] of blocks) {
        const [x, y, z] = k.split(',').map(Number);
        lines.push(`setblock ~${x} ~${y} ~${z} ${code}`);
    }
    writeFileSync(previewPath, lines.join('\n'));
    console.log(`preview: ${previewPath}`);
}
