// Generates the Great Machine story structure: "The Beacon", a colossal
// ruined science-lab spire with a 105-block-deep dungeon underneath.
//
// The geometry is ported 1:1 from the Building Commands design tool
// (vs-building-commands/tools/gen-beacondungeon.mjs, seed 0xBEAC0). Same
// random stream, same layout. Two deliberate differences:
//   1. TWO schematics are emitted from the same body: greatmachine.json
//      with a compressed spire (blades +117 above the plaza, beam +121)
//      that fits under the default 256 world height, and
//      greatmachine-tall.json with the original full-height profile
//      (blades +158, beam +163) for taller worlds. The mod picks one at
//      world load based on available headroom; see
//      ApplyGreatMachineHeightVariant in SpreadingDevastationModSystem.cs.
//      The plaza deck sits at terrain height via UseWorldgenHeight + the
//      -105 schematicYOffsets entries.
//   2. Building Commands runtime directives are baked into real blocks:
//      lootchest -> loot vessels, ingots -> metal-parts piles, scatter ->
//      settled debris columns, creative lights -> spreadingdevastation:beaconlight
//      below the deck (real light) and spreadingdevastation:beaconglow above it
//      (fullbright look only, no block light, so worldgen stays fast).
//
// Interior space is stored as explicit game:air entries. The story structure
// placer runs with EnumReplaceMode.ReplaceAll, so those entries carve the
// rooms out of native rock during worldgen (same trick as the vanilla
// devastation tower, which pairs placement "surface" with
// disableSurfaceTerrainBlending).
//
// Layout, bottom to top (model y, deck = 105 = terrain height):
//   y2..4     vault floor slab
//   y4..61    the Machine Vault: cylindrical hall (r~30) holding the
//             gigantic machine (spine, gear rings, heart cage, bridges)
//   y8..15    ring level A: corridor ring r36..40 + 8 lab rooms r~49,
//             plus the engineering district: ring D r62..66, 8 radial
//             hallways, 10 engineering sections at r~76
//   y64..73   ring level B: corridor ring r28..32 + 10 rooms r~43
//   y84..93   ring level C: corridor ring r20..24 + 8 rooms + 4 grand halls
//   y61..104  central shaft (r~13) with spiral ramp around the machine spine
//   y103..105 surface plaza disc r48, colonnade ring, central atrium
//   y106..    twin curved energy-sword blades with glowing inner edges,
//             beacon beam between them (short: blades to 223, beam to 226;
//             tall: blades to 264, beam to 268)
//
// Outputs:
//   1. assets/spreadingdevastation/worldgen/schematics/story/greatmachine.json
//      and greatmachine-tall.json
//   2. optional viewer previews: pass a base path as argv[2] to write
//      <base>.txt / <base>-cut.txt (short) and <base>-tall.txt /
//      <base>-tall-cut.txt as setblock scripts for the Building Commands
//      three.js viewer (cut = z<0 removed).
//
// Run from the project folder:  node tools/gen-greatmachine.mjs [previewBase]

import { writeFileSync, mkdirSync } from 'fs';
import { dirname, join } from 'path';
import { fileURLToPath } from 'url';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');

function mulberry32(a) {
    return function () {
        a |= 0; a = (a + 0x6D2B79F5) | 0;
        let t = Math.imul(a ^ (a >>> 15), 1 | a);
        t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
        return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
    };
}
const rnd = mulberry32(0xBEAC0);
const pick = (arr) => arr[Math.floor(rnd() * arr.length)];
const chance = (p) => rnd() < p;

// ── palette ──────────────────────────────────────────────────────────────
const MET_R = 'game:metalblock-corroded-riveted-rusty-iron';
const MET_P = 'game:metalblock-corroded-plain-rusty-iron';
const BRICK_A = 'game:agedstonebricks-granite';
const BRICK_C = 'game:crackedstonebricks-granite';
const STONE = 'game:stonebricks-granite';
const COBBLE = 'game:cobblestone-granite';
const SKULL = 'game:cobbleskull-granite';
const DROCK = 'game:drock';
const PLATE = 'game:devplate-flat';
const DSOIL = 'game:devastatedsoil-3';
const PLANKS = 'game:planks-aged-ud';
const GLOW = 'spreadingdevastation:beaconlight';
// Above the deck the glow is purely aesthetic (fullbright texture); emitting
// real block light there made worldgen flood-fill thousands of light sources
// through open air, stalling chunk generation for minutes per column.
const GLOW_NOLIGHT = 'spreadingdevastation:beaconglow';
const CORE = 'spreadingdevastation:machinecore';
const GROWTHS = ['game:devgrowth-shard', 'game:devgrowth-shrike', 'game:devgrowth-thorns', 'game:devgrowth-bush'];
const GEARS = ['game:loosegears-1', 'game:loosegears-2', 'game:loosegears-3', 'game:loosegears-4', 'game:loosegears-5'];
const wallMat = () => (chance(0.6) ? MET_R : chance(0.6) ? MET_P : BRICK_C);
const brickMat = () => (chance(0.65) ? BRICK_A : chance(0.7) ? BRICK_C : STONE);

// blocks that debris cannot rest on (mirrors Building Commands' collision test)
const NONSOLID = new Set(GROWTHS);

// ── voxel model ──────────────────────────────────────────────────────────
// Model coords: x,z in [-85, 85], y in [0, 268]; deck (terrain level) = y105.
const HALF = 85;
const DECK = 105;
const MAXY = 268;
const blocks = new Map(); // "x,y,z" -> code ('air' = carved interior)
const kk = (x, y, z) => x + ',' + y + ',' + z;

function setCell(x, y, z, code) {
    x = Math.round(x); y = Math.round(y); z = Math.round(z);
    if (x < -HALF || x > HALF || z < -HALF || z > HALF || y < 0 || y > MAXY) {
        throw new Error(`out of bounds: ${x},${y},${z} ${code}`);
    }
    blocks.set(kk(x, y, z), code);
}
function fill(x1, y1, z1, x2, y2, z2, block) {
    for (let x = Math.min(x1, x2); x <= Math.max(x1, x2); x++)
        for (let y = Math.min(y1, y2); y <= Math.max(y1, y2); y++)
            for (let z = Math.min(z1, z2); z <= Math.max(z1, z2); z++) setCell(x, y, z, block);
}
function sb(x, y, z, block) { setCell(x, y, z, block); }

// lootchest -> loot vessel; the facing pick keeps the random stream identical
// to the Building Commands script and doubles as the vessel-type selector
const VESSEL_BY_FACING = {
    north: 'game:lootvessel-tool', south: 'game:lootvessel-ore',
    east: 'game:lootvessel-food', west: 'game:lootvessel-forage'
};
function chest(x, y, z, count) {
    const facing = pick(['north', 'south', 'east', 'west']);
    setCell(x, y, z, VESSEL_BY_FACING[facing]);
}
function ingots(x, y, z, metal, count) { setCell(x, y, z, 'game:metal-parts'); }

// scatter: settle to the first support below, then stack count blocks,
// mirroring the Building Commands runtime (untouched cells below the deck
// line are native rock and count as support)
function isSupport(x, y, z) {
    const c = blocks.get(kk(x, y, z));
    if (c !== undefined) return c !== 'air' && !NONSOLID.has(c);
    return y < DECK;
}
function scatter(x, y, z, block, n = 1) {
    n = Math.max(1, Math.min(8, n));
    if (isSupport(x, y, z)) return;
    let baseY = null;
    for (let yy = y - 1; yy >= Math.max(1, y - 20); yy--) {
        if (isSupport(x, yy, z)) { baseY = yy + 1; break; }
    }
    if (baseY === null) return;
    for (let i = 0; i < n; i++) setCell(x, baseY + i, z, block);
}
const R = (x, z) => Math.sqrt(x * x + z * z);

// vertical wall columns for a circular band rIn..rOut (per lattice cell)
function ringWall(rIn, rOut, y1, y2, matFn, skipFn) {
    const m = Math.ceil(rOut);
    for (let x = -m; x <= m; x++) for (let z = -m; z <= m; z++) {
        const r = R(x, z);
        if (r < rIn || r >= rOut) continue;
        if (skipFn && skipFn(x, z)) continue;
        fill(x, y1, z, x, y2, z, matFn());
    }
}
// horizontal disc/annulus as per-row fills at a single y (layers via loop)
function annulus(y, rIn, rOut, block) {
    const m = Math.ceil(rOut);
    for (let z = -m; z <= m; z++) {
        const half = rOut * rOut - z * z;
        if (half < 0) continue;
        const xo = Math.floor(Math.sqrt(half));
        const innerHalf = rIn * rIn - z * z;
        if (innerHalf <= 0) { fill(-xo, y, z, xo, y, z, block); continue; }
        const xi = Math.ceil(Math.sqrt(innerHalf));
        if (xi > xo) continue;
        fill(-xo, y, z, -xi, y, z, block);
        fill(xi, y, z, xo, y, z, block);
    }
}
const disc = (y, r, block) => annulus(y, 0, r, block);

// ══ PHASE A: interior air carves ═════════════════════════════════════════
// machine vault interior (rounded square approximating r28), y5..59
fill(-28, 5, -18, 28, 59, 18, 'air');
fill(-18, 5, -28, 18, 59, 28, 'air');
fill(-24, 5, -24, 24, 59, 24, 'air');
// central shaft r<=12, y60..104 (opens the vault ceiling into the shaft)
fill(-12, 60, -8, 12, 104, 8, 'air');
fill(-8, 60, -12, 8, 104, 12, 'air');
fill(-10, 60, -10, 10, 104, 10, 'air');

// ══ PHASE B: structure ═══════════════════════════════════════════════════

// ── machine vault ────────────────────────────────────────────────────────
for (let y = 2; y <= 4; y++) disc(y, 31, y === 4 ? PLATE : DROCK);
ringWall(29, 31.5, 5, 60, wallMat);
for (let y = 60; y <= 61; y++) annulus(y, 12.5, 31.5, MET_P);
// glow accent band on the vault wall
for (let a = 0; a < 24; a++) {
    const x = Math.round(28.2 * Math.cos(a * Math.PI / 12)), z = Math.round(28.2 * Math.sin(a * Math.PI / 12));
    sb(x, 32, z, GLOW);
}

// ── the gigantic machine ────────────────────────────────────────────────
// spine: solid column r<=6 from vault floor up through the shaft to the atrium
for (let x = -6; x <= 6; x++) for (let z = -6; z <= 6; z++) {
    if (R(x, z) > 6.3) continue;
    fill(x, 5, z, x, 21, z, MET_R);          // below the heart
    fill(x, 31, z, x, 116, z, MET_R);        // above the heart, up into the atrium
}
// heart cage y22..30: pillars, glowing core, four machine cores on its faces
for (let a = 0; a < 8; a++) {
    const x = Math.round(6 * Math.cos(a * Math.PI / 4)), z = Math.round(6 * Math.sin(a * Math.PI / 4));
    fill(x, 22, z, x, 30, z, MET_R);
}
fill(-2, 23, -2, 2, 29, 2, GLOW);
sb(3, 26, 0, CORE); sb(-3, 26, 0, CORE); sb(0, 26, 3, CORE); sb(0, 26, -3, CORE);
// gear rings around the spine
for (const ry of [16, 34, 52]) {
    annulus(ry, 8, 13.5, MET_R);
    annulus(ry + 1, 9, 12.5, MET_P);
    for (let a = 0; a < 10; a++) {
        const x = Math.round(11 * Math.cos(a * Math.PI / 5)), z = Math.round(11 * Math.sin(a * Math.PI / 5));
        sb(x, ry + 2, z, pick(GEARS));
    }
}
// four sloping buttress conduits, vault floor edge up to the spine
for (const [sx, sz] of [[1, 1], [1, -1], [-1, 1], [-1, -1]]) {
    for (let i = 0; i <= 18; i++) {
        const r = 26 - i, y = 5 + Math.round(i * 1.6);
        const x = Math.round(sx * r * 0.707), z = Math.round(sz * r * 0.707);
        fill(x, y, z, x + (sx > 0 ? 1 : -1), y + 1, z + (sz > 0 ? 1 : -1), MET_P);
    }
}
// bridges to the heart at y22, with railing posts
for (const [dx, dz] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) {
    for (let d = 7; d <= 28; d++) {
        const x = dx * d, z = dz * d;
        fill(x - Math.abs(dz), 22, z - Math.abs(dx), x + Math.abs(dz), 22, z + Math.abs(dx), PLATE);
        if (d % 4 === 0) { sb(x - Math.abs(dz), 23, z - Math.abs(dx), MET_R); sb(x + Math.abs(dz), 23, z + Math.abs(dx), MET_R); }
    }
}
// broken ring wall on the vault floor + clutter
ringWall(19.5, 21, 5, 7, brickMat, (x, z) => {
    const a = ((Math.atan2(z, x) * 180 / Math.PI) + 360) % 360;
    return Math.floor(a / 45) % 2 === 1;
});
for (let i = 0; i < 26; i++) {
    const a = rnd() * Math.PI * 2, r = 14 + rnd() * 12;
    const x = Math.round(r * Math.cos(a)), z = Math.round(r * Math.sin(a));
    scatter(x, 6, z, chance(0.5) ? pick(GEARS) : chance(0.5) ? 'game:metal-parts' : 'game:metal-scraps');
}
chest(24, 5, 3, 3); chest(-22, 5, -8, 3); chest(5, 5, -24, 4);
ingots(23, 5, -4, 'copper', 30); ingots(-20, 5, 11, 'copper', 24);
sb(16, 5, 18, SKULL);
// wall-hugging helix from the vault floor up to a y58 gallery (two turns)
for (let i = 0; i <= 64; i++) {
    const a = i * Math.PI / 16;
    const y = 5 + Math.round(i * 53 / 64);
    for (const rr of [26.5, 27.5]) {
        sb(Math.round(rr * Math.cos(a)), y, Math.round(rr * Math.sin(a)), i % 16 === 0 ? MET_R : PLATE);
    }
}
// high bridge at y58 from the gallery across the vault into the shaft bore
fill(11, 58, -1, 27, 58, 1, PLATE);
for (let d = 12; d <= 26; d += 4) { sb(d, 59, -2, MET_R); sb(d, 59, 2, MET_R); }

// ── central shaft with spiral ramp ──────────────────────────────────────
ringWall(12.5, 14.5, 61, 104, wallMat, (x, z) => {
    // doorways to ring levels B (y64..68) and C (y84..88) handled below via air
    return false;
});
for (let i = 0; i <= 224; i++) {
    const a = i * Math.PI / 16, y = 59 + Math.floor(i * 45 / 224);
    for (const rr of [9.5, 10.5, 11.5]) {
        sb(Math.round(rr * Math.cos(a)), y, Math.round(rr * Math.sin(a)), i % 32 === 0 ? MET_R : PLATE);
    }
    if (i % 64 === 0) sb(Math.round(12 * Math.cos(a)), y + 3, Math.round(12 * Math.sin(a)), GLOW);
}
// landing ring where the ramp meets the plaza deck
annulus(104, 9, 12.5, PLATE);
// shaft doorways to levels B and C at the four cardinals
for (const [dx, dz] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) {
    for (const dy of [64, 84]) {
        fill(dx * 12 - Math.abs(dz), dy, dz * 12 - Math.abs(dx), dx * 15 + Math.abs(dz), dy + 3, dz * 15 + Math.abs(dx), 'air');
    }
}

// ── ring levels: corridors, rooms, passages ─────────────────────────────
const roomTypes = ['lab', 'archive', 'storage', 'reactor', 'quarters', 'breached'];
let roomIndex = 0;

function buildRoom(cx, cz, w, hh, d, floorY) {
    const type = roomTypes[roomIndex++ % roomTypes.length];
    const x1 = cx - Math.floor(w / 2), x2 = cx + Math.floor(w / 2);
    const z1 = cz - Math.floor(d / 2), z2 = cz + Math.floor(d / 2);
    const yTop = floorY + hh + 1;
    fill(x1, floorY, z1, x2, floorY, z2, type === 'breached' ? DROCK : PLATE);   // floor
    fill(x1, yTop, z1, x2, yTop, z2, MET_P);                                     // ceiling
    fill(x1, floorY + 1, z1, x1, yTop - 1, z2, brickMat());                      // walls
    fill(x2, floorY + 1, z1, x2, yTop - 1, z2, brickMat());
    fill(x1, floorY + 1, z1, x2, yTop - 1, z1, brickMat());
    fill(x1, floorY + 1, z2, x2, yTop - 1, z2, brickMat());
    fill(x1 + 1, floorY + 1, z1 + 1, x2 - 1, yTop - 1, z2 - 1, 'air');           // interior
    // door opening on the wall facing the world center, along the dominant axis
    const axisX = Math.abs(cx) >= Math.abs(cz);
    const doorY2 = floorY + 4;
    if (axisX) {
        const wx = cx > 0 ? x1 : x2;
        fill(wx, floorY + 1, cz - 1, wx, doorY2, cz + 1, 'air');
    } else {
        const wz = cz > 0 ? z1 : z2;
        fill(cx - 1, floorY + 1, wz, cx + 1, doorY2, wz, 'air');
    }
    sb(cx, yTop - 1, cz, GLOW);
    const fy = floorY + 1;
    if (type === 'lab') {
        fill(x1 + 2, fy, z1 + 2, x2 - 2, fy, z1 + 2, MET_P);
        fill(x1 + 2, fy, z2 - 2, x2 - 2, fy, z2 - 2, MET_P);
        sb(x1 + 3, fy + 1, z1 + 2, 'game:lootvessel-seed'); sb(x2 - 3, fy + 1, z2 - 2, 'game:lootvessel-food');
        chest(cx + 1, fy, cz, 2);
    } else if (type === 'archive') {
        for (let zz = z1 + 2; zz <= z2 - 2; zz += 3) fill(x1 + 2, fy, zz, x2 - 2, fy + 2, zz, PLANKS);
        chest(cx, fy, cz, 3);
    } else if (type === 'storage') {
        ingots(x1 + 2, fy, z1 + 2, 'copper', 20 + Math.floor(rnd() * 20));
        ingots(x2 - 2, fy, z2 - 2, 'copper', 20 + Math.floor(rnd() * 20));
        sb(x1 + 2, fy, z2 - 2, 'game:lootvessel-ore'); sb(x2 - 2, fy, z1 + 2, 'game:lootvessel-tool');
        chest(cx, fy, cz, 4); chest(cx + 2, fy, cz + 1, 3);
    } else if (type === 'reactor') {
        fill(cx - 1, fy, cz - 1, cx + 1, fy + 2, cz + 1, MET_R);
        sb(cx, fy + 3, cz, GLOW);
        scatter(x1 + 2, fy, z1 + 2, pick(GEARS)); scatter(x2 - 2, fy, z2 - 2, pick(GEARS));
        chest(x1 + 2, fy, z2 - 2, 3);
    } else if (type === 'quarters') {
        fill(x1 + 3, fy, z1 + 1, x1 + 3, fy + 2, z1 + 3, PLANKS);
        fill(x2 - 3, fy, z2 - 1, x2 - 3, fy + 2, z2 - 3, PLANKS);
        sb(x1 + 1, fy, z1 + 1, 'game:lootvessel-farming'); chest(x2 - 1, fy, z2 - 1, 2);
    } else { // breached
        scatter(cx - 1, fy, cz + 1, COBBLE, 3); scatter(cx + 2, fy, cz - 2, DROCK, 2);
        sb(x1 + 2, fy, z1 + 2, pick(GROWTHS)); sb(x2 - 2, fy, z2 - 2, pick(GROWTHS));
        sb(cx + 1, fy, cz + 2, DSOIL); sb(x1 + 1, fy, z2 - 2, SKULL);
        chest(cx - 2, fy, cz - 1, 2);
    }
    return { x1, x2, z1, z2, axisX };
}

// straight enclosed passage from a room to its corridor ring (dominant axis)
function passage(cx, cz, floorY, room, corrOuterR) {
    const axisX = room.axisX;
    const dir = axisX ? (cx > 0 ? -1 : 1) : (cz > 0 ? -1 : 1);
    let px = axisX ? (cx > 0 ? room.x1 : room.x2) : cx;
    let pz = axisX ? cz : (cz > 0 ? room.z1 : room.z2);
    let guard = 0;
    while (R(px, pz) > corrOuterR - 1 && guard++ < 40) {
        if (axisX) {
            fill(px, floorY, pz - 2, px, floorY, pz + 2, PLATE);
            fill(px, floorY + 5, pz - 2, px, floorY + 5, pz + 2, MET_P);
            fill(px, floorY + 1, pz - 2, px, floorY + 4, pz - 2, brickMat());
            fill(px, floorY + 1, pz + 2, px, floorY + 4, pz + 2, brickMat());
            fill(px, floorY + 1, pz - 1, px, floorY + 4, pz + 1, 'air');
            px += dir;
        } else {
            fill(px - 2, floorY, pz, px + 2, floorY, pz, PLATE);
            fill(px - 2, floorY + 5, pz, px + 2, floorY + 5, pz, MET_P);
            fill(px - 2, floorY + 1, pz, px - 2, floorY + 4, pz, brickMat());
            fill(px + 2, floorY + 1, pz, px + 2, floorY + 4, pz, brickMat());
            fill(px - 1, floorY + 1, pz, px + 1, floorY + 4, pz, 'air');
            pz += dir;
        }
    }
}

function ringLevel(name, floorY, rIn, rOut, roomR, roomCount, roomW, roomH, roomD, angleOffset = 0) {
    const ceilY = floorY + 7;
    annulus(floorY, rIn - 0.5, rOut + 0.5, PLATE);
    annulus(ceilY, rIn - 0.5, rOut + 0.5, MET_P);
    ringWall(rOut, rOut + 1.5, floorY + 1, ceilY - 1, brickMat);
    ringWall(rIn - 1.5, rIn, floorY + 1, ceilY - 1, brickMat);
    fillRingAir(floorY + 1, ceilY - 1, rIn, rOut);
    // corridor lights
    for (let a = 0; a < 12; a++) {
        const rr = (rIn + rOut) / 2;
        sb(Math.round(rr * Math.cos(a * Math.PI / 6)), ceilY - 1, Math.round(rr * Math.sin(a * Math.PI / 6)), GLOW);
    }
    // rooms around the ring
    for (let i = 0; i < roomCount; i++) {
        const a = angleOffset + i * 2 * Math.PI / roomCount + (rnd() * 0.1 - 0.05);
        const cx = Math.round(roomR * Math.cos(a)), cz = Math.round(roomR * Math.sin(a));
        const room = buildRoom(cx, cz, roomW, roomH, roomD, floorY);
        passage(cx, cz, floorY, room, rOut);
    }
}
// carve the corridor ring interior (annulus of air per row)
function fillRingAir(y1, y2, rIn, rOut) {
    const m = Math.ceil(rOut);
    for (let z = -m; z <= m; z++) {
        const half = rOut * rOut - z * z;
        if (half < 0) continue;
        const xo = Math.floor(Math.sqrt(half));
        const innerHalf = rIn * rIn - z * z;
        if (innerHalf <= 0) { fill(-xo, y1, z, xo, y2, z, 'air'); continue; }
        const xi = Math.ceil(Math.sqrt(innerHalf));
        if (xi > xo) continue;
        fill(-xo, y1, z, -xi, y2, z, 'air');
        fill(xi, y1, z, xo, y2, z, 'air');
    }
}

// ring A rooms sit between the eight engineering hallways added further down
ringLevel('ring level A', 8, 36, 40, 49, 8, 13, 5, 11, Math.PI / 8);
ringLevel('ring level B', 64, 28, 32, 43, 10, 13, 5, 11);
ringLevel('ring level C', 84, 20, 24, 33, 8, 11, 5, 9, Math.PI / 8);

// grand halls on the C-level diagonals, linked by diagonal tunnels
for (const [sx, sz] of [[1, 1], [1, -1], [-1, 1], [-1, -1]]) {
    const cx = sx * 34, cz = sz * 34;
    buildRoom(cx, cz, 21, 11, 21, 84);
    // interior column rows
    for (const ox of [-6, 6]) for (const oz of [-6, 6]) fill(cx + ox, 85, cz + oz, cx + ox, 94, cz + oz, BRICK_A);
    chest(cx + 4, 85, cz - 4, 4); ingots(cx - 4, 85, cz + 4, 'copper', 40);
    // opening at the hall's inner corner, then a stepped diagonal tunnel to corridor C
    fill(sx * 24, 86, sz * 24, sx * 24, 89, sz * 26, 'air');
    fill(sx * 24, 86, sz * 24, sx * 26, 89, sz * 24, 'air');
    for (let d = 23; d >= 15; d--) {
        const x = sx * d, z = sz * d;
        fill(x - 1, 84, z - 1, x + 1, 84, z + 1, PLATE);
        fill(x - 1, 90, z - 1, x + 1, 90, z + 1, MET_P);
        fill(x - 1, 85, z - 1, x + 1, 89, z + 1, 'air');
    }
}

// ── deep engineering district: outer ring D around level A ──────────────
{
    const floorY = 8, ceilY = 15, rIn = 62, rOut = 66;
    annulus(floorY, rIn - 0.5, rOut + 0.5, PLATE);
    annulus(ceilY, rIn - 0.5, rOut + 0.5, MET_P);
    ringWall(rOut, rOut + 1.5, floorY + 1, ceilY - 1, brickMat);
    ringWall(rIn - 1.5, rIn, floorY + 1, ceilY - 1, brickMat);
    fillRingAir(floorY + 1, ceilY - 1, rIn, rOut);
    for (let a = 0; a < 16; a++) {
        const rr = (rIn + rOut) / 2;
        sb(Math.round(rr * Math.cos(a * Math.PI / 8)), ceilY - 1, Math.round(rr * Math.sin(a * Math.PI / 8)), GLOW);
    }
}
// four cardinal hallways with overhead drive shafts, corridor A out to ring D
for (const [dx, dz] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) {
    const px = Math.abs(dz), pz = Math.abs(dx); // perpendicular unit
    for (let d = 39; d <= 63; d++) {
        const x = dx * d, z = dz * d;
        fill(x - px * 3, 8, z - pz * 3, x + px * 3, 8, z + pz * 3, PLATE);
        fill(x - px * 3, 15, z - pz * 3, x + px * 3, 15, z + pz * 3, MET_P);
        fill(x - px * 3, 9, z - pz * 3, x - px * 3, 14, z - pz * 3, brickMat());
        fill(x + px * 3, 9, z + pz * 3, x + px * 3, 14, z + pz * 3, brickMat());
        fill(x - px * 2, 9, z - pz * 2, x + px * 2, 13, z + pz * 2, 'air');
        sb(x, 13, z, MET_R); // drive shaft running down the hallway ceiling
        if (d % 6 === 0) { sb(x - px, 13, z - pz, pick(GEARS)); sb(x + px, 13, z + pz, pick(GEARS)); }
        if (d % 8 === 4) { sb(x - px * 2, 14, z - pz * 2, GLOW); }
    }
}
// four stepped diagonal hallways between them
for (const [sx, sz] of [[1, 1], [1, -1], [-1, 1], [-1, -1]]) {
    for (let d = 28; d <= 45; d++) {
        const x = sx * d, z = sz * d;
        fill(x - 1, 8, z - 1, x + 1, 8, z + 1, PLATE);
        fill(x - 1, 14, z - 1, x + 1, 14, z + 1, MET_P);
        fill(x - 1, 9, z - 1, x + 1, 13, z + 1, 'air');
        if (d % 6 === 0) sb(x, 13, z, GLOW);
    }
}
// rubble part-blocking the east hallway and one diagonal
scatter(52, 9, -1, COBBLE, 3); scatter(54, 9, 1, DROCK, 2); sb(53, 9, 2, pick(GROWTHS));
scatter(-33, 9, -32, BRICK_C, 3); sb(-31, 9, -33, pick(GROWTHS));

// engineering sections hanging off ring D
function engRoom(cx, cz, w, hh, d, kind) {
    const x1 = cx - Math.floor(w / 2), x2 = cx + Math.floor(w / 2);
    const z1 = cz - Math.floor(d / 2), z2 = cz + Math.floor(d / 2);
    const yTop = 9 + hh;
    fill(x1, 8, z1, x2, 8, z2, kind === 'collapsed' ? DROCK : PLATE);
    fill(x1, yTop, z1, x2, yTop, z2, MET_P);
    fill(x1, 9, z1, x1, yTop - 1, z2, brickMat());
    fill(x2, 9, z1, x2, yTop - 1, z2, brickMat());
    fill(x1, 9, z1, x2, yTop - 1, z1, brickMat());
    fill(x1, 9, z2, x2, yTop - 1, z2, brickMat());
    fill(x1 + 1, 9, z1 + 1, x2 - 1, yTop - 1, z2 - 1, 'air');
    const axisX = Math.abs(cx) >= Math.abs(cz);
    if (axisX) { const wx = cx > 0 ? x1 : x2; fill(wx, 9, cz - 1, wx, 12, cz + 1, 'air'); }
    else { const wz = cz > 0 ? z1 : z2; fill(cx - 1, 9, wz, cx + 1, 12, wz, 'air'); }
    sb(cx, yTop - 1, cz, GLOW);
    const fy = 9;
    if (kind === 'turbine') {
        // rows of turbine units along the long axis
        for (let ox = x1 + 3; ox <= x2 - 3; ox += 6) {
            fill(ox - 1, fy, cz - 1, ox + 1, fy + 3, cz + 1, MET_R);
            sb(ox, fy + 4, cz, pick(GEARS));
        }
        fill(x1 + 1, fy + 3, z1 + 1, x2 - 1, fy + 3, z1 + 1, MET_P); // wall pipes
        fill(x1 + 1, fy + 3, z2 - 1, x2 - 1, fy + 3, z2 - 1, MET_P);
        chest(x1 + 2, fy, z2 - 2, 3); scatter(x2 - 3, fy, z1 + 2, 'game:metal-parts', 2);
    } else if (kind === 'warehouse') {
        for (const [ox, oz] of [[-5, -5], [5, -5], [-5, 5], [5, 5]]) {
            fill(cx + ox, fy, cz + oz, cx + ox + 1, fy + 1, cz + oz + 1, PLANKS); // crates
        }
        ingots(cx - 5, fy, cz, 'copper', 30 + Math.floor(rnd() * 20));
        ingots(cx + 5, fy, cz, 'copper', 30 + Math.floor(rnd() * 20));
        ingots(cx, fy, cz + 5, 'copper', 25);
        sb(cx - 2, fy, cz - 5, 'game:lootvessel-ore'); sb(cx + 2, fy, cz - 5, 'game:lootvessel-tool');
        chest(cx, fy, cz, 4); chest(cx - 3, fy, cz + 3, 3); chest(cx + 4, fy, cz - 2, 3);
    } else if (kind === 'boiler') {
        for (let ox = x1 + 3; ox <= x2 - 3; ox += 5) {
            for (const oz of [z1 + 2, z2 - 2]) {
                fill(ox, fy, oz - 1, ox + 1, fy + 2, oz, MET_R);
                fill(ox, fy + 3, oz - 1, ox, yTop - 1, oz - 1, COBBLE); // chimney
            }
        }
        scatter(cx, fy, cz, 'game:metal-scraps', 2); chest(cx + 1, fy, cz + 1, 2);
    } else if (kind === 'coolant') {
        fill(cx - 5, 8, cz - 5, cx + 5, 8, cz + 5, GLOW); // glowing coolant pool sunk in the floor
        for (const [ox, oz] of [[-6, -6], [6, -6], [-6, 6], [6, 6]]) sb(cx + ox, fy, cz + oz, MET_R);
        fill(cx - 6, fy, cz - 6, cx - 6, fy, cz + 6, MET_P); fill(cx + 6, fy, cz - 6, cx + 6, fy, cz + 6, MET_P);
        chest(x1 + 2, fy, z1 + 2, 3);
    } else if (kind === 'workshop') {
        fill(x1 + 2, fy, z1 + 2, x2 - 2, fy, z1 + 2, MET_P);
        fill(x1 + 2, fy, z2 - 2, x2 - 2, fy, z2 - 2, MET_P);
        sb(x1 + 3, fy + 1, z1 + 2, 'game:lootvessel-tool'); sb(x2 - 3, fy + 1, z2 - 2, 'game:lootvessel-forage');
        scatter(cx, fy, cz - 2, pick(GEARS)); scatter(cx + 2, fy, cz + 2, 'game:metal-parts');
        fill(x1 + 2, fy, z2 - 2, x1 + 2, fy + 2, z2 - 2, PLANKS);
        chest(cx - 2, fy, cz, 3); chest(cx + 3, fy, cz - 3, 2);
    } else if (kind === 'reactorannex') {
        for (const [ox, oz] of [[-3, -3], [3, -3], [-3, 3], [3, 3]]) fill(cx + ox, fy, cz + oz, cx + ox, fy + 4, cz + oz, MET_R);
        fill(cx - 1, fy + 1, cz - 1, cx + 1, fy + 3, cz + 1, GLOW);
        scatter(x1 + 2, fy, z1 + 2, pick(GEARS)); scatter(x2 - 2, fy, z2 - 2, pick(GEARS));
        chest(x1 + 2, fy, z2 - 2, 4);
    } else { // collapsed
        scatter(cx - 2, fy, cz + 1, COBBLE, 3); scatter(cx + 3, fy, cz - 2, DROCK, 3);
        scatter(cx + 1, fy, cz + 4, BRICK_C, 2);
        sb(x1 + 2, fy, z1 + 2, pick(GROWTHS)); sb(x2 - 2, fy, z2 - 2, pick(GROWTHS)); sb(cx - 3, fy, cz - 3, pick(GROWTHS));
        sb(cx + 2, fy, cz + 2, DSOIL); sb(x1 + 3, fy, z2 - 3, SKULL);
        chest(cx, fy, cz - 2, 2);
    }
    return { x1, x2, z1, z2, axisX };
}
// ten sections at 30-degree slots (skipping the two beside the broken east hallway)
const ENG_KINDS = ['turbine', 'warehouse', 'boiler', 'coolant', 'workshop', 'reactorannex', 'collapsed', 'turbine', 'warehouse', 'workshop'];
let engIdx = 0;
for (let slot = 0; slot < 12; slot++) {
    if (slot === 1 || slot === 11) continue; // asymmetry beside the collapsed hallway
    const a = slot * Math.PI / 6;
    const kind = ENG_KINDS[engIdx++ % ENG_KINDS.length];
    const big = kind === 'turbine' || kind === 'boiler';
    const cx = Math.round(76 * Math.cos(a)), cz = Math.round(76 * Math.sin(a));
    const axisX = Math.abs(cx) >= Math.abs(cz);
    // long axis tangent to the ring: wide across the dominant walk axis
    const w = big ? (axisX ? 17 : 23) : 17;
    const d = big ? (axisX ? 23 : 17) : 17;
    const room = engRoom(cx, cz, w, 6, d, kind);
    passage(cx, cz, 8, room, 66);
}

// spokes: vault wall to corridor A at the four cardinals (y8..13)
for (const [dx, dz] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) {
    for (let d = 29; d <= 37; d++) {
        const x = dx * d, z = dz * d;
        fill(x - Math.abs(dz) * 2, 8, z - Math.abs(dx) * 2, x + Math.abs(dz) * 2, 8, z + Math.abs(dx) * 2, PLATE);
        fill(x - Math.abs(dz) * 2, 14, z - Math.abs(dx) * 2, x + Math.abs(dz) * 2, 14, z + Math.abs(dx) * 2, MET_P);
        fill(x - Math.abs(dz) * 2, 9, z - Math.abs(dx) * 2, x - Math.abs(dz) * 2, 13, z + Math.abs(dx) * 2, brickMat());
        fill(x + Math.abs(dz) * 2, 9, z - Math.abs(dx) * 2, x + Math.abs(dz) * 2, 13, z + Math.abs(dx) * 2, brickMat());
        fill(x - Math.abs(dz), 9, z - Math.abs(dx), x + Math.abs(dz), 12, z + Math.abs(dx), 'air');
    }
}
// spokes: shaft to corridor B (y64) and C (y84), enclosed tubes
for (const [dx, dz] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) {
    for (const [fy, rEnd] of [[64, 29], [84, 21]]) {
        for (let d = 13; d <= rEnd; d++) {
            const x = dx * d, z = dz * d;
            fill(x - Math.abs(dz) * 2, fy - 1, z - Math.abs(dx) * 2, x + Math.abs(dz) * 2, fy - 1, z + Math.abs(dx) * 2, PLATE);
            fill(x - Math.abs(dz) * 2, fy + 5, z - Math.abs(dx) * 2, x + Math.abs(dz) * 2, fy + 5, z + Math.abs(dx) * 2, MET_P);
            fill(x - Math.abs(dz) * 2, fy, z - Math.abs(dx) * 2, x - Math.abs(dz) * 2, fy + 4, z + Math.abs(dx) * 2, brickMat());
            fill(x + Math.abs(dz) * 2, fy, z - Math.abs(dx) * 2, x + Math.abs(dz) * 2, fy + 4, z + Math.abs(dx) * 2, brickMat());
            fill(x - Math.abs(dz), fy, z - Math.abs(dx), x + Math.abs(dz), fy + 3, z + Math.abs(dx), 'air');
        }
    }
}

// ── surface: plaza, colonnade, atrium ────────────────────────────────────
for (let y = 103; y <= 105; y++) annulus(y, 12.5, 48, y === 105 ? PLATE : DROCK);
annulus(105, 46, 48.5, DSOIL);
// colonnade ring: 16 columns, some collapsed, with partial architrave arcs
for (let a = 0; a < 16; a++) {
    const ang = a * Math.PI / 8;
    const cx = Math.round(42 * Math.cos(ang)), cz = Math.round(42 * Math.sin(ang));
    const collapsed = a === 3 || a === 4 || a === 11;
    const top = collapsed ? 106 + Math.floor(rnd() * 4) : 118;
    for (let ox = -1; ox <= 1; ox++) for (let oz = -1; oz <= 1; oz++) {
        if (Math.abs(ox) + Math.abs(oz) === 2) continue;
        fill(cx + ox, 106, cz + oz, cx + ox, top, cz + oz, brickMat());
    }
    if (!collapsed) { fill(cx - 1, 119, cz - 1, cx + 1, 119, cz + 1, MET_P); }
    else {
        scatter(cx + 2, 106, cz + 2, BRICK_C, 2); scatter(cx - 2, 106, cz - 1, COBBLE, 2);
        sb(cx + 3, 106, cz - 2, pick(GROWTHS));
    }
}
// atrium drum over the shaft mouth
ringWall(11.5, 13.5, 106, 123, wallMat);
annulus(124, 0, 13.5, MET_P);
for (const [dx, dz] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) {
    fill(dx * 11 - Math.abs(dz) * 2, 106, dz * 11 - Math.abs(dx) * 2, dx * 14 + Math.abs(dz) * 2, 112, dz * 14 + Math.abs(dx) * 2, 'air');
}
// spine cap and beacon focus inside the atrium (the beam itself is emitted
// per height variant below; it consumes no randomness so the stream matches)
fill(-2, 117, -2, 2, 118, 2, MET_R);
fill(-1, 119, -1, 1, 121, 1, GLOW);
// plaza weathering
for (let i = 0; i < 40; i++) {
    const a = rnd() * Math.PI * 2, r = 16 + rnd() * 28;
    const x = Math.round(r * Math.cos(a)), z = Math.round(r * Math.sin(a));
    const roll = rnd();
    if (roll < 0.3) sb(x, 105, z, DSOIL);
    else if (roll < 0.5) sb(x, 105, z, BRICK_C);
    else if (roll < 0.75) scatter(x, 106, z, roll < 0.6 ? pick(GEARS) : 'game:metal-scraps');
    else sb(x, 106, z, pick(GROWTHS));
}
sb(20, 106, -30, SKULL);

// ── the blades ───────────────────────────────────────────────────────────
// root pylons anchoring each blade into the plaza (height-independent)
for (const s of [1, -1]) {
    for (let y = 96; y <= 105; y++) {
        const g = Math.floor((y - 96) / 3);
        fill(s * 16 - (5 - g), y, -(8 - g), s * 16 + (5 - g), y, 8 - g, MET_R);
    }
}

// ── the spire, stamped per height variant ────────────────────────────────
// Same normalized blade profile at either height; consumes no randomness,
// so both variants share the identical body built above.
const BLADE_BASE = 106;
function withSpire(bladeTop, beamTop) {
    const m = new Map(blocks);
    const set = (x, y, z, code) => {
        if (x < -HALF || x > HALF || z < -HALF || z > HALF || y < 0 || y > MAXY) {
            throw new Error(`spire out of bounds: ${x},${y},${z} ${code}`);
        }
        m.set(kk(x, y, z), code);
    };
    // the beacon beam, rising from the spine cap between the blades
    for (let y = 122; y <= beamTop; y++) set(0, y, 0, GLOW);
    for (let yy = BLADE_BASE; yy <= bladeTop; yy++) {
        const tt = (yy - BLADE_BASE) / (bladeTop - BLADE_BASE);
        const xc = (16 - 11 * tt) + 19 * Math.pow(Math.sin(Math.PI * tt), 1.2);
        const th = Math.max(1, Math.round((6 - 4 * tt) / 2));       // half thickness in x
        const hw = Math.max(1, Math.round((13 - 9 * tt) / 2));      // half width in z
        const body = (yy % 10 < 2) ? MET_R : MET_P;
        for (const s of [1, -1]) {
            const cx = Math.round(s * xc);
            for (let x = cx - th; x <= cx + th; x++) {
                for (let z = -hw; z <= hw; z++) set(x, yy, z, body);
            }
            // glowing energy edge on the inner face
            const inner = cx - s * (th + 1);
            const ghw = Math.max(1, hw - 1);
            for (let z = -ghw; z <= ghw; z++) set(inner, yy, z, GLOW);
        }
    }
    return m;
}
const shortMap = withSpire(223, 226); // fits under the default 256 world height
const tallMap = withSpire(264, 268);  // original full-height profile

// ── emit BlockSchematic json ─────────────────────────────────────────────
function emitSchematic(map, fileName) {
    const codeIds = new Map();
    const blockCodes = {};
    let nextId = 1;
    const idFor = (code) => {
        if (!codeIds.has(code)) { codeIds.set(code, nextId); blockCodes[String(nextId)] = code; nextId++; }
        return codeIds.get(code);
    };
    const indices = [];
    const blockIds = [];
    let maxY = 0, nAir = 0, nSolid = 0;
    for (const [k, code] of map) {
        const [x, y, z] = k.split(',').map(Number);
        indices.push(((y << 20) | ((z + HALF) << 10) | (x + HALF)) >>> 0);
        const outCode = code === 'air' ? 'game:air' : (code === GLOW && y > DECK ? GLOW_NOLIGHT : code);
        blockIds.push(idFor(outCode));
        if (y > maxY) maxY = y;
        if (code === 'air') nAir++; else nSolid++;
    }
    const schematic = {
        GameVersion: '1.22.0',
        SizeX: 2 * HALF + 1,
        SizeY: maxY + 1,
        SizeZ: 2 * HALF + 1,
        BlockCodes: blockCodes,
        ItemCodes: {},
        Indices: indices,
        BlockIds: blockIds,
        BlockEntities: {},
        Entities: [],
        ReplaceMode: 1,
        EntranceRotation: -1
    };
    const outPath = join(root, 'assets', 'spreadingdevastation', 'worldgen', 'schematics', 'story', fileName);
    mkdirSync(dirname(outPath), { recursive: true });
    writeFileSync(outPath, JSON.stringify(schematic));
    console.log(`${fileName}: ${nSolid} blocks + ${nAir} carved air, ${2 * HALF + 1}x${maxY + 1}x${2 * HALF + 1}, ${nextId - 1} block codes`);
    return map;
}
emitSchematic(shortMap, 'greatmachine.json');
emitSchematic(tallMap, 'greatmachine-tall.json');

// per-code counts for sanity checking (short variant)
const counts = new Map();
for (const code of shortMap.values()) counts.set(code, (counts.get(code) || 0) + 1);
for (const [code, n] of [...counts.entries()].sort((a, b) => b[1] - a[1])) {
    console.log(`  ${String(n).padStart(8)}  ${code}`);
}

// ── optional viewer previews (Building Commands three.js viewer) ─────────
const previewBase = process.argv[2];
if (previewBase) {
    const writePreviews = (map, base, label) => {
        const full = [`# Great Machine (${label}) schematic preview, generated by gen-greatmachine.mjs, do not commit`];
        const cut = [`# Great Machine (${label}) schematic cutaway (z<0 removed), do not commit`];
        for (const [k, code] of map) {
            if (code === 'air') continue;
            const [x, y, z] = k.split(',').map(Number);
            const line = `setblock ~${x} ~${y} ~${z} ${code}`;
            full.push(line);
            if (z >= 0) cut.push(line);
        }
        writeFileSync(base + '.txt', full.join('\n'));
        writeFileSync(base + '-cut.txt', cut.join('\n'));
        console.log(`previews: ${base}.txt (${full.length} lines), ${base}-cut.txt (${cut.length} lines)`);
    };
    writePreviews(shortMap, previewBase, 'short spire');
    writePreviews(tallMap, previewBase + '-tall', 'tall spire');
}
