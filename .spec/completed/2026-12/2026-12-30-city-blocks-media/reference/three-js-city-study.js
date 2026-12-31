// City study: the build's current urban blocks beside a proposed look, on the same cells.
import * as THREE from './three.module.js';

export const CITY_NOTES = {
  after: '<b>Cities: proposed.</b> Every block in a hex shares one turn, footprints are rectangles, the color is a warm concrete, a fine near-black street grid and a faint paved tint cover every urban cell and stay under rubble, tall blocks step in near the top, and up to three of the tallest carry a slow light in the side color.',
  before: '<b>Cities: current.</b> Square gray blocks, each with its own turn.',
  none: '<b>Cities hidden.</b>',
};
const TURNS = [-24, -11, 9, 21];            // degrees off north; one per hex, chosen by the hex's hash
const BANDS = { low: [0.20, 0.34], medium: [0.40, 0.70], high: [0.80, 1.20] }, WIDTH = { low: 0.24 * 0.85, medium: 0.28, high: 0.34 * 1.2 };
const OLD = new THREE.Color('#9a9a97'), NEW = new THREE.Color('#cfc8ba'), PAVED = new THREE.Color('#d9d3c6'), STREET = new THREE.Color('#3a3c40'), RUBBLE = new THREE.Color('#907466');
const LIGHT = { teal: '#19b3a4', magenta: '#ee2f86' };   // the side color, lightened until it reads as a light

export function createCities({ scene, cells, WORLD, groundAt, metresAt, center }) {
  let seed = 77123; const rnd = () => { seed = (seed * 1664525 + 1013904223) >>> 0; return seed / 4294967296; };
  const world = ([u, v]) => ({ x: (u - 0.5) * WORLD, z: (v - 0.5) * WORLD });
  const inside = (cell, x, z) => { const b = cell.b.map(world); let ok = false; for (let i = 0, j = 5; i < 6; j = i++) if ((b[i].z > z) !== (b[j].z > z) && x < (b[j].x - b[i].x) * (z - b[i].z) / (b[j].z - b[i].z) + b[i].x) ok = !ok; return ok; };
  const land = cells.filter(c => c.owner && metresAt(c.c[0], c.c[1]) > 2 && metresAt(c.c[0], c.c[1]) < 1100);
  const near = [...land].sort((a, b) => Math.hypot(world(a.c).x - center.x, world(a.c).z - center.z) - Math.hypot(world(b.c).x - center.x, world(b.c).z - center.z));
  const sizes = new Map([[near[0], 24], [near[1], 14], [near[2], 7], [near[4], 20]]);
  for (const c of land) if (!sizes.has(c) && rnd() < 0.3) sizes.set(c, 3 + Math.floor(rnd() * rnd() * 22));

  // ---- urban cells: a blob on a fine lattice inside the hex, clear of the piece in the middle ----
  const STEP = 0.62, towns = [];
  for (const [cell, want] of sizes) {
    const c = world(cell.c), spots = [];
    for (let i = -6; i <= 6; i++) for (let j = -6; j <= 6; j++) {
      const x = c.x + (i + j / 2) * STEP, z = c.z + j * STEP * 0.866, d = Math.hypot(x - c.x, z - c.z);
      if (d > 1.45 && inside(cell, x + (x - c.x) * 0.16, z + (z - c.z) * 0.16) && metresAt(x / WORLD + 0.5, z / WORLD + 0.5) > 1) spots.push({ i, j, x, z });
    }
    if (!spots.length) continue;
    const start = spots[Math.floor(rnd() * spots.length)];
    const picked = spots.sort((a, b) => Math.hypot(a.x - start.x, a.z - start.z) - Math.hypot(b.x - start.x, b.z - start.z)).slice(0, want);
    const key = s => s.i + ',' + s.j, set = new Set(picked.map(key)), count = (s, ok) => [[1, 0], [-1, 0], [0, 1], [0, -1], [1, -1], [-1, 1]].filter(([a, b]) => ok(`${s.i + a},${s.j + b}`)).length;
    const medium = new Set(picked.filter(s => count(s, k => set.has(k)) >= 3).map(key));
    for (const s of picked) {
      s.level = medium.has(key(s)) ? (count(s, k => medium.has(k)) >= 3 ? 'high' : 'medium') : 'low';
      s.h = BANDS[s.level][0] + (BANDS[s.level][1] - BANDS[s.level][0]) * rnd(); s.w = WIDTH[s.level];
      s.cx = s.x; s.cz = s.z; s.x += (rnd() - 0.5) * 0.2; s.z += (rnd() - 0.5) * 0.2; s.y = groundAt(s.x, s.z);
      s.oldTurn = Math.floor(rnd() * 6) * 15; s.shade = 0.92 + rnd() * 0.16; s.aspect = 0.6 + rnd() * 0.4; s.across = rnd() < 0.5; s.phase = rnd(); s.period = 4 + rnd() * 2;
    }
    const lost = sizes.get(cell) === 14 ? 6 : rnd() < 0.25 ? 2 : 0; picked.slice(-lost || picked.length).forEach(s => { s.rubble = true; });
    towns.push({ cell, turn: TURNS[Math.floor(rnd() * TURNS.length)], blocks: picked });
  }

  // ---- geometry: boxes with full-color tops and half-color sides, as the build draws its blocks ----
  function box(out, x, z, y0, y1, hw, hd, deg, color) {
    const a = THREE.MathUtils.degToRad(deg), ca = Math.cos(a), sa = Math.sin(a), p = (dx, dz, y) => [x + dx * ca + dz * sa, y, z - dx * sa + dz * ca];
    const c = [[-hw, -hd], [hw, -hd], [hw, hd], [-hw, hd]], side = color.clone().multiplyScalar(0.5);
    const quad = (v, col) => { for (const i of [0, 1, 2, 0, 2, 3]) { out.pos.push(...v[i]); out.col.push(col.r, col.g, col.b); } };
    quad([p(...c[0], y1), p(...c[3], y1), p(...c[2], y1), p(...c[1], y1)], color);
    for (let i = 0; i < 4; i++) { const m = c[i], n = c[(i + 1) % 4]; quad([p(...m, y0), p(...m, y1), p(...n, y1), p(...n, y0)], side); }
  }
  const mesh = out => { const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(out.pos, 3)); g.setAttribute('color', new THREE.Float32BufferAttribute(out.col, 3)); g.computeVertexNormals();
    const m = new THREE.Mesh(g, new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.9, side: THREE.DoubleSide })); m.frustumCulled = false; return m; };
  const before = { pos: [], col: [] }, after = { pos: [], col: [] }, paved = { pos: [], col: [] }, streets = { pos: [], col: [] }, lights = [];
  for (const town of towns) {
    const c0 = world(town.cell.c), a = THREE.MathUtils.degToRad(town.turn), ux = Math.cos(a), uz = -Math.sin(a), vx = Math.sin(a), vz = Math.cos(a);
    const GRID = 0.31, LINE = 0.028, CELL = STEP / Math.sqrt(3);
    for (const s of town.blocks) {
      // a heap of rubble where the cell was lost: three low tilted slabs in the build's brown
      const heap = out => { for (let k = 0; k < 3; k++) box(out, s.x + (k - 1) * 0.09, s.z + ((k * 7) % 3 - 1) * 0.07, s.y - 0.2, s.y + 0.07 + 0.03 * k, 0.09, 0.06, s.oldTurn + k * 40, RUBBLE.clone().multiplyScalar(s.shade)); };
      if (s.rubble) { heap(before); heap(after); }
      else {
        box(before, s.x, s.z, s.y - 0.3, s.y + s.h, s.w / 2, s.w / 2, s.oldTurn, OLD.clone().multiplyScalar(s.shade));
        const long = s.w / 2, short = long * s.aspect, hw = s.across ? long : short, hd = s.across ? short : long, col = NEW.clone().multiplyScalar(s.shade);
        if (s.level === 'high') { box(after, s.x, s.z, s.y - 0.3, s.y + s.h * 0.72, hw, hd, town.turn, col); box(after, s.x, s.z, s.y + s.h * 0.72, s.y + s.h, hw * 0.62, hd * 0.62, town.turn, col); }
        else box(after, s.x, s.z, s.y - 0.3, s.y + s.h, hw, hd, town.turn, col);
      }
      // the paved tint: the whole urban cell, standing or lost
      const corner = k => { const t = Math.PI / 6 + k * Math.PI / 3, px = s.cx + Math.cos(t) * CELL, pz = s.cz + Math.sin(t) * CELL; return { x: px, z: pz }; }, hexagon = [0, 1, 2, 3, 4, 5].map(corner);
      for (let k = 0; k < 6; k++) { const p = hexagon[(k + 1) % 6], q = hexagon[k]; paved.pos.push(s.cx, groundAt(s.cx, s.cz) + 0.03, s.cz, p.x, groundAt(p.x, p.z) + 0.03, p.z, q.x, groundAt(q.x, q.z) + 0.03, q.z); for (let n = 0; n < 3; n++) paved.col.push(PAVED.r, PAVED.g, PAVED.b); }
      // the street grid: lines of one square grid for the whole hex, turned with the hex, cut to this cell
      for (const [dx, dz, nx, nz] of [[ux, uz, vx, vz], [vx, vz, ux, uz]]) {
        const along = (s.cx - c0.x) * nx + (s.cz - c0.z) * nz;
        for (let m = Math.ceil((along - CELL) / GRID); m * GRID <= along + CELL; m++) {
          const ox = c0.x + nx * m * GRID, oz = c0.z + nz * m * GRID; let t0 = -1e9, t1 = 1e9;   // clip the line to the cell's hexagon
          for (let k = 0; k < 6; k++) { const p = hexagon[k], q = hexagon[(k + 1) % 6], ex = q.x - p.x, ez = q.z - p.z, inx = -ez, inz = ex, den = dx * inx + dz * inz, num = (p.x - ox) * inx + (p.z - oz) * inz;
            if (Math.abs(den) < 1e-9) { if (num > 0) t0 = 1e9; } else if (den > 0) t0 = Math.max(t0, num / den); else t1 = Math.min(t1, num / den); }
          if (t1 - t0 < 0.02) continue;
          const steps = Math.max(1, Math.ceil((t1 - t0) / 0.15)), at = t => { const x = ox + dx * t, z = oz + dz * t; return [x, groundAt(x, z) + 0.045, z]; };
          for (let n = 0; n < steps; n++) { const a0 = at(t0 + (t1 - t0) * n / steps), a1 = at(t0 + (t1 - t0) * (n + 1) / steps), w = LINE / 2;
            const quad = [[a0[0] - nx * w, a0[1], a0[2] - nz * w], [a1[0] - nx * w, a1[1], a1[2] - nz * w], [a1[0] + nx * w, a1[1], a1[2] + nz * w], [a0[0] + nx * w, a0[1], a0[2] + nz * w]];
            for (const idx of [0, 1, 2, 0, 2, 3]) { streets.pos.push(...quad[idx]); streets.col.push(STREET.r, STREET.g, STREET.b); } }
        }
      }
    }
    for (const s of town.blocks.filter(s => s.level === 'high' && !s.rubble).sort((a, b) => b.h - a.h).slice(0, 3)) lights.push({ ...s, owner: town.cell.owner });
  }
  const groups = { before: new THREE.Group(), after: new THREE.Group() };
  groups.before.add(mesh(before));
  const pad = mesh(paved); pad.material = new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 1, transparent: true, opacity: 0.32, depthWrite: false, side: THREE.DoubleSide, polygonOffset: true, polygonOffsetFactor: -3, polygonOffsetUnits: -3 }); pad.renderOrder = 1;
  const grid = mesh(streets); grid.material = new THREE.MeshBasicMaterial({ vertexColors: true, transparent: true, opacity: 0.85, depthWrite: false, side: THREE.DoubleSide, polygonOffset: true, polygonOffsetFactor: -5, polygonOffsetUnits: -5 }); grid.renderOrder = 2;
  groups.after.add(pad, grid, mesh(after));

  // ---- clearance lights: a small bright bead and a soft halo, each with its own slow rhythm ----
  const haloCanvas = document.createElement('canvas'); haloCanvas.width = haloCanvas.height = 64;
  { const g = haloCanvas.getContext('2d'), grad = g.createRadialGradient(32, 32, 0, 32, 32, 32); grad.addColorStop(0, 'rgba(255,255,255,1)'); grad.addColorStop(0.25, 'rgba(255,255,255,.55)'); grad.addColorStop(1, 'rgba(255,255,255,0)'); g.fillStyle = grad; g.fillRect(0, 0, 64, 64); }
  const haloTexture = new THREE.CanvasTexture(haloCanvas), beads = new THREE.Group(), posts = new THREE.Group(), beadGeo = new THREE.SphereGeometry(0.04, 10, 8);
  for (const l of lights) {
    const sprite = new THREE.Sprite(new THREE.SpriteMaterial({ map: haloTexture, color: LIGHT[l.owner], transparent: true, depthWrite: false }));
    const bead = new THREE.Mesh(beadGeo, new THREE.MeshBasicMaterial({ color: LIGHT[l.owner] })); bead.position.set(l.x, l.y + l.h + 0.045, l.z); posts.add(bead);
    sprite.position.set(l.x, l.y + l.h + 0.07, l.z); sprite.userData = l; sprite.renderOrder = 40; beads.add(sprite);
  }
  groups.after.add(posts, beads);
  Object.values(groups).forEach(g => scene.add(g));
  return {
    show(option) { for (const [name, g] of Object.entries(groups)) g.visible = name === option; },
    update(time, strength, still) {   // strength 0 hides the lights; "still" holds them steady, as under Reduce motion
      beads.visible = posts.visible = strength > 0;
      for (const s of beads.children) { const l = s.userData, wave = still ? 0.7 : 0.5 - 0.5 * Math.cos(2 * Math.PI * (time / l.period + l.phase)), glow = (0.12 + 0.88 * wave * wave) * strength; s.material.opacity = glow; s.scale.setScalar(0.2 + 0.26 * glow); }
    },
    focus: world(near[0].c), count: { towns: towns.length, lights: lights.length },
  };
}
