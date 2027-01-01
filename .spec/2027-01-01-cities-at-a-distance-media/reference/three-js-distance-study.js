// Zoomed-out city study: a dense conurbation drawn as the build draws it today, beside a look that generalizes with distance.
import * as THREE from './three.module.js';

export const CITY_NOTES = {
  after: '<b>Cities: flat pads (rejected).</b> Close up nothing changes. As the view pulls back, a built-up floor fades in over each whole urban cell, street lines fade out sooner, low blocks sink to flat pads, medium blocks to half height, side faces lighten, and only the high blocks of each city core keep standing.',
  before: '<b>Cities: current build.</b> Every block keeps its full height and half-dark sides at every distance, with a faint tint under the squares only.',
  merge: '<b>Cities: merged blocks (chosen).</b> As the view pulls back, each group of 2 by 2, then 3 by 3, then 4 by 4 street squares shows one larger block as tall as its tallest member, with low blocks lower and high blocks higher. Rubble and clearance lights merge the same way, and the share of rubble in a hex is kept.',
  mergeGround: '<b>Cities: merged blocks on dark ground.</b> As merged blocks, with a darker paved ground under the city so the pale blocks stand out from it.',
  none: '<b>Cities hidden.</b>',
};
const TURNS = [-24, -11, 9, 21];
const BANDS = { low: [0.20, 0.34], medium: [0.36, 0.63], high: [0.64, 0.96] }, WIDTH = { low: 0.24 * 0.85, medium: 0.28, high: 0.34 * 1.2 };
const ROOF = new THREE.Color('#cfc8ba'), PAVED = new THREE.Color('#d9d3c6'), FLOOR = new THREE.Color('#bcb5a7'), STREET = new THREE.Color('#3a3c40'), RUBBLE = new THREE.Color('#907466');
const HEIGHT = { low: 0.7, medium: 1.0, high: 1.35 };   // merged blocks stretch the skyline: low lower, high higher
const LIGHT = { teal: '#19b3a4', magenta: '#ee2f86' };
export const GENERAL = { fullPx: 22, gonePx: 12, low: 0.15, medium: 0.5, sideNear: 0.5, sideFar: 0.66, floorNear: 0, floorFar: 0.85, streetFull: 20, streetGone: 13 };   // px = one street square on screen

export function createCities({ scene, cells, WORLD, groundAt, metresAt, center }) {
  let seed = 77123; const rnd = () => { seed = (seed * 1664525 + 1013904223) >>> 0; return seed / 4294967296; };
  const world = ([u, v]) => ({ x: (u - 0.5) * WORLD, z: (v - 0.5) * WORLD });
  const inside = (cell, x, z) => { const b = cell.b.map(world); let ok = false; for (let i = 0, j = b.length - 1; i < b.length; j = i++) if ((b[i].z > z) !== (b[j].z > z) && x < (b[j].x - b[i].x) * (z - b[i].z) / (b[j].z - b[i].z) + b[i].x) ok = !ok; return ok; };
  const land = cells.filter(c => c.owner && metresAt(c.c[0], c.c[1]) > 2 && metresAt(c.c[0], c.c[1]) < 1100);
  const near = [...land].sort((a, b) => Math.hypot(world(a.c).x - center.x, world(a.c).z - center.z) - Math.hypot(world(b.c).x - center.x, world(b.c).z - center.z));
  // the conurbation: a winding band through the six hexes nearest the middle, like a river valley of cities
  const spine = near.slice(0, 6).map(c => world(c.c)).sort((a, b) => a.z - b.z);
  const toSpine = (x, z) => { let best = 1e9; for (let i = 0; i + 1 < spine.length; i++) { const a = spine[i], b = spine[i + 1], ex = b.x - a.x, ez = b.z - a.z, t = Math.max(0, Math.min(1, ((x - a.x) * ex + (z - a.z) * ez) / (ex * ex + ez * ez))); best = Math.min(best, Math.hypot(x - a.x - ex * t, z - a.z - ez * t)); } return best; };
  const metro = new Set(near.slice(0, 9));
  const small = new Map(); for (const c of land) if (!metro.has(c) && rnd() < 0.3) small.set(c, 3 + Math.floor(rnd() * rnd() * 22));

  const STEP = 0.62, SQUARE = 0.54 * STEP, LINE = 0.09 * SQUARE, CELL = STEP / Math.sqrt(3), FREE = 1.3;
  const towns = [];
  for (const cell of land) {
    if (!metro.has(cell) && !small.has(cell)) continue;
    const c = world(cell.c), spots = [];
    for (let i = -7; i <= 7; i++) for (let j = -7; j <= 7; j++) {
      const x = c.x + (i + j / 2) * STEP, z = c.z + j * STEP * 0.866;
      if (inside(cell, x, z) && metresAt(x / WORLD + 0.5, z / WORLD + 0.5) > 1) spots.push({ i, j, x, z });
    }
    let picked;
    if (metro.has(cell)) picked = spots.filter(s => toSpine(s.x, s.z) < 2.2 + 0.75 * Math.sin(s.x * 0.8 + s.z * 0.5) + 0.5 * Math.sin(s.z * 1.7));
    else { const ring = spots.filter(s => Math.hypot(s.x - c.x, s.z - c.z) > 1.5); if (!ring.length) continue; const start = ring[Math.floor(rnd() * ring.length)]; picked = ring.sort((a, b) => Math.hypot(a.x - start.x, a.z - start.z) - Math.hypot(b.x - start.x, b.z - start.z)).slice(0, small.get(cell)); }
    if (!picked.length) continue;
    const key = (i, j) => i + ',' + j, set = new Map(picked.map(s => [key(s.i, s.j), s])), count = (s, ok) => [[1, 0], [-1, 0], [0, 1], [0, -1], [1, -1], [-1, 1]].filter(([a, b]) => ok(key(s.i + a, s.j + b))).length;
    const medium = new Set(picked.filter(s => count(s, k => set.has(k)) >= 4).map(s => key(s.i, s.j)));
    for (const s of picked) { s.level = medium.has(key(s.i, s.j)) ? (count(s, k => medium.has(k)) >= 4 ? 'high' : 'medium') : 'low'; s.flip = rnd() < 0.5 ? 0 : 1; s.n = 0; }
    const lostShare = cell === near[3] ? 0.55 : cell === near[1] ? 0.25 : 0; picked.forEach(s => { s.rubble = rnd() < lostShare; });
    // street squares: one square grid for the hex, turned to the city turn; a square belongs to the cell that holds its middle
    const turn = TURNS[Math.floor(rnd() * TURNS.length)], a = THREE.MathUtils.degToRad(turn), ux = Math.cos(a), uz = -Math.sin(a), vx = Math.sin(a), vz = Math.cos(a), squares = [];
    for (let m = -12; m <= 12; m++) for (let n = -12; n <= 12; n++) {
      const x = c.x + (m + 0.5) * SQUARE * ux + (n + 0.5) * SQUARE * vx, z = c.z + (m + 0.5) * SQUARE * uz + (n + 0.5) * SQUARE * vz;
      if (Math.hypot(x - c.x, z - c.z) < FREE) continue;
      const jf = (z - c.z) / (STEP * 0.866), j0 = Math.round(jf), i0 = Math.round((x - c.x) / STEP - j0 / 2); let best = null, bd = 1e9;
      for (let dj = -1; dj <= 1; dj++) for (let di = -1; di <= 1; di++) { const s = set.get(key(i0 + di, j0 + dj)), px = c.x + (i0 + di + (j0 + dj) / 2) * STEP, pz = c.z + (j0 + dj) * STEP * 0.866, d = Math.hypot(x - px, z - pz); if (d < bd) { bd = d; best = s || null; } }
      if (!best) continue;
      const h = SQUARE / 2; if (![[-h, -h], [h, -h], [h, h], [-h, h]].every(([p, q]) => inside(cell, x + p * ux + q * vx, z + p * uz + q * vz))) continue;
      const sq = { x, z, m, n, y: groundAt(x, z), cell: best, block: rnd() < 0.9, shade: 0.92 + rnd() * 0.16, aspect: 0.6 + rnd() * 0.4, across: rnd() < 0.5, phase: rnd(), period: 4 + rnd() * 2, spin: rnd() * 180 };
      const dense = best.level !== 'low', own = !dense || (best.n++ + best.flip) % 2 === 0;
      sq.level = own ? best.level : 'low'; sq.h = BANDS[sq.level][0] + (BANDS[sq.level][1] - BANDS[sq.level][0]) * rnd(); sq.w = Math.min(WIDTH[sq.level], 0.9 * SQUARE); sq.stepped = own && best.level === 'high';
      squares.push(sq);
    }
    towns.push({ cell, c, turn, a, ux, uz, vx, vz, picked, squares });
  }

  const groups = { before: new THREE.Group(), after: new THREE.Group() }, shared = new THREE.Group();
  const flat = (out, pts, col) => { for (const p of pts) { out.pos.push(p[0], p[1], p[2]); out.col.push(col.r, col.g, col.b); } };
  const meshOf = (out, opacity, order, offset) => { const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(out.pos, 3)); g.setAttribute('color', new THREE.Float32BufferAttribute(out.col, 3));
    const m = new THREE.Mesh(g, new THREE.MeshBasicMaterial({ vertexColors: true, transparent: true, opacity, depthWrite: false, side: THREE.DoubleSide, polygonOffset: true, polygonOffsetFactor: offset, polygonOffsetUnits: offset })); m.renderOrder = order; m.frustumCulled = false; return m; };

  // ---- ground: the build's tint under the squares, the proposed floor over whole urban cells, and the street lines ----
  const tint = { pos: [], col: [] }, floor = { pos: [], col: [] }, streets = { pos: [], col: [] };
  for (const t of towns) {
    const at = (x, z, lift) => [x, groundAt(x, z) + lift, z], P = (s, p, q, lift) => at(s.x + p * t.ux + q * t.vx, s.z + p * t.uz + q * t.vz, lift), h = SQUARE / 2, edges = new Set();
    for (const s of t.squares) {
      const q = [P(s, -h, -h, 0.03), P(s, h, -h, 0.03), P(s, h, h, 0.03), P(s, -h, h, 0.03)]; flat(tint, [q[0], q[1], q[2], q[0], q[2], q[3]], PAVED);
      for (const [dm, dn, horizontal] of [[0, 0, true], [0, 1, true], [0, 0, false], [1, 0, false]]) {
        const id = `${s.m + dm},${s.n + dn},${horizontal}`; if (edges.has(id)) continue; edges.add(id);
        const w = LINE / 2, e = w, a0 = horizontal ? [-h - e, (dn - 0.5) * SQUARE] : [(dm - 0.5) * SQUARE, -h - e], a1 = horizontal ? [h + e, (dn - 0.5) * SQUARE] : [(dm - 0.5) * SQUARE, h + e], nrm = horizontal ? [0, w] : [w, 0];
        const v = [P(s, a0[0] - nrm[0], a0[1] - nrm[1], 0.05), P(s, a1[0] - nrm[0], a1[1] - nrm[1], 0.05), P(s, a1[0] + nrm[0], a1[1] + nrm[1], 0.05), P(s, a0[0] + nrm[0], a0[1] + nrm[1], 0.05)];
        flat(streets, [v[0], v[1], v[2], v[0], v[2], v[3]], STREET);
      }
    }
    for (const s of t.picked) {   // the floor covers the whole urban cell, so the gaps between blocks are paved too
      if (Math.hypot(s.x - t.c.x, s.z - t.c.z) < FREE - CELL * 0.6) continue;
      const mid = at(s.x, s.z, 0.02), corner = k => { const r = Math.PI / 6 + k * Math.PI / 3; return at(s.x + Math.cos(r) * CELL, s.z + Math.sin(r) * CELL, 0.02); };
      for (let k = 0; k < 6; k++) { const p = corner(k), q = corner(k + 1), pm = [(p[0] + mid[0]) / 2, 0, (p[2] + mid[2]) / 2], qm = [(q[0] + mid[0]) / 2, 0, (q[2] + mid[2]) / 2]; pm[1] = groundAt(pm[0], pm[2]) + 0.02; qm[1] = groundAt(qm[0], qm[2]) + 0.02; flat(floor, [mid, qm, pm, pm, qm, q, pm, q, p], FLOOR); }
    }
  }
  const tintMesh = meshOf(tint, GENERAL.floorNear, 1, -3), floorMesh = meshOf(floor, GENERAL.floorNear, 1, -3), streetMesh = meshOf(streets, 0.85, 2, -5);
  shared.add(tintMesh, streetMesh); groups.after.add(floorMesh);

  // ---- blocks: instanced boxes with a full-color top and darker sides, as the build draws them ----
  const boxGeo = new THREE.BoxGeometry(1, 1, 1).translate(0, 0.5, 0), sideMat = new THREE.MeshBasicMaterial({ color: new THREE.Color().setScalar(0.5) }), topMat = new THREE.MeshBasicMaterial();
  const mats = [sideMat, sideMat, topMat, sideMat, sideMat, sideMat];
  const standing = towns.flatMap(t => t.squares.filter(s => s.block && !s.cell.rubble).map(s => ({ ...s, turn: t.a, owner: t.cell.owner, cellKey: t.cell })));
  const tiers = standing.filter(s => s.stepped), blocks = new THREE.InstancedMesh(boxGeo, mats, standing.length), tops = new THREE.InstancedMesh(boxGeo, mats, tiers.length);
  blocks.frustumCulled = tops.frustumCulled = false;
  const M = new THREE.Matrix4(), Q = new THREE.Quaternion(), UP = new THREE.Vector3(0, 1, 0), V = new THREE.Vector3(), S = new THREE.Vector3();
  const size = s => { const long = s.w, short = long * s.aspect; return s.across ? [long, short] : [short, long]; };
  standing.forEach((s, i) => blocks.setColorAt(i, ROOF.clone().multiplyScalar(s.shade))); tiers.forEach((s, i) => tops.setColorAt(i, ROOF.clone().multiplyScalar(s.shade)));
  function layout(g) {   // g: 0 close up, 1 fully generalized
    const scale = { low: 1 - (1 - GENERAL.low) * g, medium: 1 - (1 - GENERAL.medium) * g, high: 1 };
    standing.forEach((s, i) => { const [w, d] = size(s), h = s.h * scale[s.level] * (s.stepped ? 0.72 : 1); Q.setFromAxisAngle(UP, s.turn); M.compose(V.set(s.x, s.y - 0.25, s.z), Q, S.set(w, h + 0.25, d)); blocks.setMatrixAt(i, M); });
    tiers.forEach((s, i) => { const [w, d] = size(s); Q.setFromAxisAngle(UP, s.turn); M.compose(V.set(s.x, s.y + s.h * 0.72, s.z), Q, S.set(w * 0.62, s.h * 0.28, d * 0.62)); tops.setMatrixAt(i, M); });
    blocks.instanceMatrix.needsUpdate = tops.instanceMatrix.needsUpdate = true;
  }
  layout(0); shared.add(blocks, tops);

  const haloCanvas = document.createElement('canvas'); haloCanvas.width = haloCanvas.height = 64;
  { const g = haloCanvas.getContext('2d'), grad = g.createRadialGradient(32, 32, 0, 32, 32, 32); grad.addColorStop(0, 'rgba(255,255,255,1)'); grad.addColorStop(0.25, 'rgba(255,255,255,.55)'); grad.addColorStop(1, 'rgba(255,255,255,0)'); g.fillStyle = grad; g.fillRect(0, 0, 64, 64); }
  const haloTexture = new THREE.CanvasTexture(haloCanvas), beadGeo = new THREE.SphereGeometry(0.04, 10, 8), allBeads = [], allPosts = [];
  function lightsFor(list, grow = 1) {   // a bead and a halo on each lit roof
    const g = new THREE.Group();
    for (const l of list) {
      const sprite = new THREE.Sprite(new THREE.SpriteMaterial({ map: haloTexture, color: LIGHT[l.owner], transparent: true, depthWrite: false }));
      const bead = new THREE.Mesh(beadGeo, new THREE.MeshBasicMaterial({ color: LIGHT[l.owner] })); bead.scale.setScalar(grow); bead.position.set(l.x, l.y + l.h + 0.045 * grow, l.z); g.add(bead); allPosts.push(bead);
      sprite.position.set(l.x, l.y + l.h + 0.07 * grow, l.z); sprite.userData = { ...l, grow }; sprite.renderOrder = 40; g.add(sprite); allBeads.push(sprite);
    }
    return g;
  }
  const capMat = new THREE.MeshBasicMaterial(), bodyMat = new THREE.MeshBasicMaterial(), CINDER = new THREE.Color('#ff6a14'), ASH = new THREE.Color('#5d5a57'), CAP = new THREE.Matrix4().makeTranslation(0, 1, 0).multiply(new THREE.Matrix4().makeScale(1.01, 0.06, 1.01));
  const heapMeshes = n => { const body = new THREE.InstancedMesh(boxGeo, bodyMat, n), cap = new THREE.InstancedMesh(boxGeo, capMat, n); body.frustumCulled = cap.frustumCulled = false; return [body, cap]; };
  const slab = ([body, cap], i, s, k, size) => {   // a tilted broken slab: brown on top, and its sides ash gray or glowing cinder orange
    Q.setFromEuler(new THREE.Euler((k - 1) * 0.3, THREE.MathUtils.degToRad(s.spin + k * 50), 0.22 * (k % 2 ? 1 : -1))); M.compose(V.set(s.x + (k - 1) * 0.08 * size, s.y - 0.04, s.z + ((k * 7) % 3 - 1) * 0.07 * size), Q, S.set(0.19 * size, (0.1 + 0.035 * k) * Math.sqrt(size), 0.13 * size));
    body.setMatrixAt(i, M); body.setColorAt(i, ((s.spin * 7 + k * 37) % 10) < 4 ? CINDER : ASH); cap.setMatrixAt(i, M.clone().multiply(CAP)); cap.setColorAt(i, RUBBLE.clone().multiplyScalar(s.shade)); };

  // ---- merged blocks: as the view pulls back, each group of N x N street squares shows one larger block, as tall as its tallest member ----
  function merged(N) {
    const out = [], rubble = [];
    for (const t of towns) {
      const groupsOf = new Map();
      for (const s of t.squares) { if (!s.block) continue; const k = Math.floor(s.m / N) + ',' + Math.floor(s.n / N); if (!groupsOf.has(k)) groupsOf.set(k, []); groupsOf.get(k).push(s); }
      for (const every of groupsOf.values()) {
        if (every.length < Math.ceil(N * N * 0.35)) continue;
        const list = every.filter(s => !s.cell.rubble), gone = every.length - list.length;
        const dither = ((Math.abs(Math.floor(every[0].m / N)) * 7 + Math.abs(Math.floor(every[0].n / N)) * 13 + N * 5) % 10 + 0.5) / 10;   // spread the heaps so their share of the hex matches the share of lost blocks
        if (gone / every.length > dither || !list.length) { const ms = every.map(s => s.m), ns = every.map(s => s.n), cm = (Math.min(...ms) + Math.max(...ms) + 1) / 2, cn = (Math.min(...ns) + Math.max(...ns) + 1) / 2, x = t.c.x + cm * SQUARE * t.ux + cn * SQUARE * t.vx, z = t.c.z + cm * SQUARE * t.uz + cn * SQUARE * t.vz; rubble.push({ x, z, y: groundAt(x, z), spin: every[0].spin, shade: every[0].shade }); continue; }   // a nearly empty group shows nothing, so the outline thins instead of thickening
        const ms = list.map(s => s.m), ns = list.map(s => s.n), m0 = Math.min(...ms), m1 = Math.max(...ms), n0 = Math.min(...ns), n1 = Math.max(...ns);
        const cm = (m0 + m1 + 1) / 2, cn = (n0 + n1 + 1) / 2, x = t.c.x + cm * SQUARE * t.ux + cn * SQUARE * t.vx, z = t.c.z + cm * SQUARE * t.uz + cn * SQUARE * t.vz;
        const tall = list.reduce((a, b) => (b.h > a.h ? b : a)), rank = { low: 0, medium: 1, high: 2 }, level = list.reduce((a, b) => (rank[b.level] > rank[a] ? b.level : a), 'low');
        const fill = 0.78, w = (m1 - m0 + 1) * SQUARE * fill * (0.8 + 0.2 * tall.aspect), d = (n1 - n0 + 1) * SQUARE * fill * (0.8 + 0.2 * list[0].aspect);
        out.push({ x, z, y: Math.min(...list.map(s => s.y)), w, d, h: tall.h * HEIGHT[level], level, stepped: level === 'high', shade: tall.shade, turn: t.a, owner: t.cell.owner, town: t, period: tall.period, phase: tall.phase });
      }
    }
    const body = new THREE.InstancedMesh(boxGeo, mats, out.length), cap = new THREE.InstancedMesh(boxGeo, mats, out.filter(s => s.stepped).length); body.frustumCulled = cap.frustumCulled = false; let c = 0;
    out.forEach((s, i) => { Q.setFromAxisAngle(UP, s.turn); M.compose(V.set(s.x, s.y - 0.25, s.z), Q, S.set(s.w, s.h * (s.stepped ? 0.72 : 1) + 0.25, s.d)); body.setMatrixAt(i, M); body.setColorAt(i, ROOF.clone().multiplyScalar(s.shade));
      if (s.stepped) { M.compose(V.set(s.x, s.y + s.h * 0.72, s.z), Q, S.set(s.w * 0.62, s.h * 0.28, s.d * 0.62)); cap.setMatrixAt(c, M); cap.setColorAt(c++, ROOF.clone().multiplyScalar(s.shade)); } });
    const lit = []; for (const t of towns) lit.push(...out.filter(s => s.town === t && s.stepped).sort((a, b) => b.h - a.h).slice(0, 6));
    const heap = heapMeshes(rubble.length * 3); rubble.forEach((s, i) => { for (let k = 0; k < 3; k++) slab(heap, i * 3 + k, s, k, N * 1.25); });
    const g = new THREE.Group(); g.add(body, cap, ...heap, lightsFor(lit, 1 + (N - 1) * 0.45)); g.userData.count = out.length; return g;
  }
  const fine = new THREE.Group(); shared.remove(blocks, tops); fine.add(blocks, tops);
  const coarse2 = merged(2), coarse3 = merged(3), coarse4 = merged(4), ground = meshOf(floor, 0.5, 1, -3); ground.material.vertexColors = false; ground.material.color = new THREE.Color('#6f6a62'); ground.material.needsUpdate = true;
  scene.add(fine, coarse2, coarse3, coarse4, ground);

  // ---- rubble: low tilted brown slabs where a cell was lost ----
  const lost = towns.flatMap(t => t.squares.filter(s => s.block && s.cell.rubble)), heaps = heapMeshes(lost.length * 3);
  lost.forEach((s, i) => { for (let k = 0; k < 3; k++) slab(heaps, i * 3 + k, s, k, 1.5); });

  // ---- clearance lights: one on the tallest block of each high cell, at most six in a hex ----
  const lights = []; for (const t of towns) { const byCell = new Map(); for (const s of standing) if (s.cellKey === t.cell && s.stepped) { const b = byCell.get(s.cell); if (!b || s.h > b.h) byCell.set(s.cell, s); } lights.push(...[...byCell.values()].sort((a, b) => b.h - a.h).slice(0, 6)); }
  fine.add(...heaps, lightsFor(lights));
  scene.add(groups.before, groups.after, shared);

  let option = 'after', lastG = -1; const MERGE = [[15, fine], [8, coarse2], [5, coarse3], [0, coarse4]];   // the layer shown while a street square is at least this many px
  return {
    show(next) { option = next; groups.before.visible = next === 'before'; groups.after.visible = next === 'after'; shared.visible = next !== 'none'; lastG = -1; },
    forcePx: 0,
    update(time, strength, still, pxPerUnit) {
      const px = this.forcePx || SQUARE * pxPerUnit, raw = Math.max(0, Math.min(1, (GENERAL.fullPx - px) / (GENERAL.fullPx - GENERAL.gonePx))), g = option === 'after' ? Math.round(raw * raw * (3 - 2 * raw) * 50) / 50 : 0;
      if (g !== lastG) { lastG = g; layout(g); sideMat.color.setScalar(GENERAL.sideNear + (GENERAL.sideFar - GENERAL.sideNear) * g); floorMesh.material.opacity = GENERAL.floorNear + (GENERAL.floorFar - GENERAL.floorNear) * g; }
      streetMesh.material.opacity = 0.85 * (option === 'after' ? Math.max(0, Math.min(1, (px - GENERAL.streetGone) / (GENERAL.streetFull - GENERAL.streetGone))) : Math.max(0, Math.min(1, (px - 3) / 3)));
      const merging = option === 'merge' || option === 'mergeGround', layer = merging ? MERGE.find(([min]) => px >= min)[1] : fine;
      for (const l of [fine, coarse2, coarse3, coarse4]) l.visible = option !== 'none' && l === layer;
      ground.visible = option === 'mergeGround'; ground.material.opacity = 0.6 * Math.max(0, Math.min(1, (21 - px) / 6));
      if (merging) streetMesh.material.opacity = 0.85 * Math.max(0, Math.min(1, (px - 15) / 4));
      this.layer = layer === fine ? 1 : layer === coarse2 ? 2 : layer === coarse3 ? 3 : 4;
      for (const o of allPosts) o.visible = strength > 0;
      for (const o of allBeads) { const l = o.userData, wave = still ? 0.7 : 0.5 - 0.5 * Math.cos(2 * Math.PI * (time / l.period + l.phase)), glow = (0.12 + 0.88 * wave * wave) * strength; o.visible = strength > 0; o.material.opacity = glow; o.scale.setScalar((0.2 + 0.26 * glow) * l.grow); }
      this.general = g; this.squarePx = px;
    },
    general: 0, squarePx: 0, rubbleFocus: world(near[3].c), focus: { x: spine.reduce((a, p) => a + p.x, 0) / spine.length, z: spine.reduce((a, p) => a + p.z, 0) / spine.length }, count: { towns: towns.length, blocks: standing.length, lights: lights.length },
  };
}
