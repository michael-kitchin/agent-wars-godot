// Fortification study: three ways to show fortification levels 1 to 4 as low walls around a hex.
import * as THREE from './three.module.js';

const R = 1.25;                      // piece radius, the unit every size is given in
const INSET = 0.9;                   // walls run just inside the hex border, so the border stays visible
export const FORT_NOTES = {
  fill: '<b>Fill-in segments.</b> One wall height. Level 1 is bent corner posts, level 2 adds a post mid-edge, level 3 adds posts between, level 4 closes the wall.',
  courses: '<b>Stacked courses.</b> Always a closed wall. One course per level, with a groove between courses, like the layers of a unit stack.',
  bastion: '<b>Bastions, then walls (chosen).</b> Level 1 is corner bastions, level 2 joins them with a low wall, level 3 raises and widens the bastions, level 4 raises the wall.',
  none: '<b>No fortifications shown.</b>',
};

export function createForts({ scene, cells, WORLD, groundAt, colors, isLand, center }) {
  const world = ([u, v]) => ({ x: (u - 0.5) * WORLD, z: (v - 0.5) * WORLD });
  // ---- choose which hexes are fortified, and a row of four that shows levels 1 to 4 side by side ----
  let seed = 4242; const rnd = () => { seed = (seed * 1664525 + 1013904223) >>> 0; return seed / 4294967296; };
  const owned = cells.filter(c => c.owner && isLand(c));
  for (const c of owned) c.fort = rnd() < 0.14 ? 1 + Math.floor(rnd() * 4) : 0;
  const pos = c => world(c.c), near = (x, z, list) => list.reduce((best, c) => { const p = pos(c), d = Math.hypot(p.x - x, p.z - z); return d < best.d ? { c, d } : best; }, { c: null, d: 1e9 }).c;
  const teal = owned.filter(c => c.owner === 'teal'), first = near(center.x, center.z, teal), p0 = pos(first);
  const next = near(p0.x + 5.4, p0.z, teal.filter(c => c !== first)), p1 = pos(next), step = { x: p1.x - p0.x, z: p1.z - p0.z };
  const row = [0, 1, 2, 3].map(i => near(p0.x + step.x * (i - 1), p0.z + step.z * (i - 1), teal));
  for (const c of owned) { const p = pos(c); if (row.some(r => Math.hypot(pos(r).x - p.x, pos(r).z - p.z) < 6.5)) c.fort = 0; }   // keep the row's neighbours clear
  row.forEach((c, i) => { c.fort = i + 1; });
  const showcase = row.map(pos);

  // ---- wall geometry: a strip that follows the terrain along a path ----
  const buckets = new Map();   // "option|owner|shade" -> positions
  const bucket = key => { if (!buckets.has(key)) buckets.set(key, []); return buckets.get(key); };
  function wallRun(out, path, bottom, top, thick, closed, cap = out) {
    const n = path.length, pts = [];
    for (let i = 0; i < n; i++) {
      const a = path[closed ? (i - 1 + n) % n : Math.max(0, i - 1)], b = path[closed ? (i + 1) % n : Math.min(n - 1, i + 1)], p = path[i];
      let tx = b.x - a.x, tz = b.z - a.z; const len = Math.hypot(tx, tz) || 1; tx /= len; tz /= len;
      const nx = -tz, nz = tx, g = Math.max(groundAt(p.x, p.z), groundAt(a.x, a.z), groundAt(b.x, b.z));
      pts.push({ lx: p.x + nx * thick / 2, lz: p.z + nz * thick / 2, rx: p.x - nx * thick / 2, rz: p.z - nz * thick / 2, yb: g + bottom, yt: g + top });
    }
    const quad = (a, b, c, d) => out.push(...a, ...b, ...c, ...a, ...c, ...d);
    const count = closed ? n : n - 1;
    for (let i = 0; i < count; i++) {
      const p = pts[i], q = pts[(i + 1) % n];
      cap.push(...[p.lx, p.yt, p.lz], ...[q.lx, q.yt, q.lz], ...[q.rx, q.yt, q.rz], ...[p.lx, p.yt, p.lz], ...[q.rx, q.yt, q.rz], ...[p.rx, p.yt, p.rz]);   // top
      quad([p.lx, p.yb, p.lz], [q.lx, q.yb, q.lz], [q.lx, q.yt, q.lz], [p.lx, p.yt, p.lz]);          // one side
      quad([q.rx, q.yb, q.rz], [p.rx, p.yb, p.rz], [p.rx, p.yt, p.rz], [q.rx, q.yt, q.rz]);          // other side
    }
    if (!closed) for (const p of [pts[0], pts[n - 1]]) quad([p.lx, p.yb, p.lz], [p.rx, p.yb, p.rz], [p.rx, p.yt, p.rz], [p.lx, p.yt, p.lz]);   // end caps
  }
  // points along the inset hex outline; t runs 0..6, whole numbers are corners
  function outline(cell, t0, t1) {
    const c = world(cell.c), corners = cell.b.map(world).map(p => ({ x: c.x + (p.x - c.x) * INSET, z: c.z + (p.z - c.z) * INSET }));
    const at = t => { const k = Math.floor(((t % 6) + 6) % 6), f = (((t % 6) + 6) % 6) - k, a = corners[k], b = corners[(k + 1) % 6]; return { x: a.x + (b.x - a.x) * f, z: a.z + (b.z - a.z) * f }; };
    const stops = new Set([t0, t1]); for (let t = Math.ceil(t0 * 8) / 8; t < t1; t += 0.125) stops.add(t);   // eight steps an edge, corners included
    return [...stops].sort((a, b) => a - b).filter((t, i, all) => t1 - t0 < 6 || t < t1).map(at);
  }
  const ring = (out, cell, bottom, top, thick, cap) => wallRun(out, outline(cell, 0, 6), bottom, top, thick, true, cap);
  const span = (out, cell, t0, t1, bottom, top, thick, cap) => wallRun(out, outline(cell, t0, t1), bottom, top, thick, false, cap);
  const SINK = -0.5;   // walls start below the ground so no gap shows on a slope

  for (const cell of owned) {
    const level = cell.fort; if (!level) continue;
    // Fill-in segments: one height, more of the outline at each level.
    { const out = bucket(`fill|${cell.owner}|body`), cap = bucket(`fill|${cell.owner}|cap`), h = 0.28 * R, t = 0.13 * R;
      if (level === 4) ring(out, cell, SINK, h, t, cap);
      else for (let k = 0; k < 6; k++) {
        span(out, cell, k - 0.14, k + 0.14, SINK, h, t, cap);
        if (level >= 2) span(out, cell, k + 0.44, k + 0.56, SINK, h, t, cap);
        if (level >= 3) { span(out, cell, k + 0.24, k + 0.34, SINK, h, t, cap); span(out, cell, k + 0.66, k + 0.76, SINK, h, t, cap); }
      } }
    // Stacked courses: a closed wall, one course per level, a dark groove between courses.
    { const course = 0.13 * R, t = 0.13 * R;
      ring(bucket(`courses|${cell.owner}|dark`), cell, SINK, level * course - 0.03, t * 0.62);
      for (let i = 0; i < level; i++) ring(bucket(`courses|${cell.owner}|body`), cell, i ? i * course : SINK, (i + 1) * course - 0.035, t, i === level - 1 ? bucket(`courses|${cell.owner}|cap`) : undefined); }
    // Bastions, then walls: corners first, then a low wall, then taller corners, then a taller wall.
    { const out = bucket(`bastion|${cell.owner}|body`), cap = bucket(`bastion|${cell.owner}|cap`), bastion = (level >= 3 ? 0.46 : 0.24) * R, curtain = (level >= 4 ? 0.34 : 0.15) * R;
      const arm = level >= 3 ? 0.19 : 0.15, width = (level >= 3 ? 0.32 : 0.2) * R;   // raised bastions are also wider and longer
      for (let k = 0; k < 6; k++) span(out, cell, k - arm, k + arm, SINK, bastion, width, cap);
      if (level >= 2) ring(out, cell, SINK, curtain, 0.1 * R, cap); }
  }

  const groups = { fill: new THREE.Group(), courses: new THREE.Group(), bastion: new THREE.Group() };
  const materials = new Map();
  for (const [key, positions] of buckets) {
    const [option, owner, shade] = key.split('|'), mkey = owner + shade;
    if (!materials.has(mkey)) materials.set(mkey, new THREE.MeshStandardMaterial({ color: shade === 'cap' ? new THREE.Color('#efe6cf') : new THREE.Color(colors[owner]).multiplyScalar(shade === 'dark' ? 0.35 : 0.8), roughness: 0.62, metalness: 0.04, side: THREE.DoubleSide }));
    const geo = new THREE.BufferGeometry(); geo.setAttribute('position', new THREE.Float32BufferAttribute(positions, 3)); geo.computeVertexNormals();
    const mesh = new THREE.Mesh(geo, materials.get(mkey)); mesh.castShadow = mesh.receiveShadow = true; mesh.frustumCulled = false; groups[option].add(mesh);
  }
  Object.values(groups).forEach(g => scene.add(g));
  return { show(option) { for (const [name, g] of Object.entries(groups)) g.visible = name === option; }, showcase };
}
