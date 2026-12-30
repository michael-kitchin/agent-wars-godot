// Cracks on damaged unit disks. Each damaged layer of a stack gets a crack pattern on its rim, and the top layer also gets it across its face.
// The pattern is turned by a hash of the unit's id, so no two neighbours in a stack crack in the same place.
import * as THREE from './three.module.js';

const VARIANTS = 4, TOP_PX = 512, SIDE_W = 2048, SIDE_H = 64;
const DARK = 'rgba(8,12,14,0.92)', LIGHT = 'rgba(244,236,214,0.55)';

export function hashOf(text) { let h = 2166136261; for (let i = 0; i < text.length; i++) { h ^= text.charCodeAt(i); h = Math.imul(h, 16777619); } return h >>> 0; }
function seeded(seed) { let s = seed >>> 0; return () => { s = (s + 0x6D2B79F5) | 0; let t = Math.imul(s ^ (s >>> 15), 1 | s); t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t; return ((t ^ (t >>> 14)) >>> 0) / 4294967296; }; }

// One pattern: cracks that start on the rim, run inward across the face and down the side wall.
function pattern(level, variant) {
  const rand = seeded(level * 1000 + variant * 77 + 5), cracks = [], n = level === 1 ? 2 + (variant % 2) : 5 + (variant % 2);
  const start = rand() * Math.PI * 2;
  for (let k = 0; k < n; k++) {
    const phi = start + (k + (rand() - 0.5) * 0.7) * Math.PI * 2 / n;
    cracks.push({
      phi,
      reach: level === 1 ? 0.3 + rand() * 0.3 : 0.55 + rand() * 0.45,      // how far across the face, as a share of the radius
      depth: level === 1 ? 0.45 + rand() * 0.4 : (rand() < 0.7 ? 1 : 0.7),  // how far down the side wall
      width: level === 1 ? 1 : 1.7,
      branch: level === 2 && rand() < 0.75,
      chip: level === 2 && k % 2 === 0,
      seed: Math.floor(rand() * 1e9),
    });
  }
  return cracks;
}
function jagged(g, points, width, colour) { g.strokeStyle = colour; g.lineWidth = width; g.lineJoin = 'miter'; g.lineCap = 'butt'; g.beginPath(); points.forEach(([x, y], i) => i ? g.lineTo(x, y) : g.moveTo(x, y)); g.stroke(); }

function topTexture(cracks) {
  const c = document.createElement('canvas'); c.width = c.height = TOP_PX; const g = c.getContext('2d'), R = TOP_PX / 2, unit = TOP_PX / 256;
  for (const crack of cracks) {
    const rand = seeded(crack.seed), steps = 4 + Math.round(crack.reach * 5), pts = []; let a = crack.phi;
    for (let i = 0; i <= steps; i++) { const r = R * (1 - crack.reach * i / steps); pts.push([R + r * Math.cos(a), R + r * Math.sin(a)]); a += (rand() - 0.5) * 0.34; }
    const w = crack.width * 3.2 * unit;
    jagged(g, pts.map(([x, y]) => [x + 1.6 * unit, y + 1.6 * unit]), w * 0.7, LIGHT);
    jagged(g, pts, w, DARK); jagged(g, pts.slice(0, Math.ceil(pts.length / 2)), w * 1.7, DARK);   // wider at the rim, a hairline at the tip
    if (crack.branch) { const from = pts[Math.floor(pts.length / 2)], b = crack.phi + (rand() < 0.5 ? 1 : -1) * (0.9 + rand() * 0.5), len = R * (0.16 + rand() * 0.14); jagged(g, [from, [from[0] - len * 0.5 * Math.cos(b) + 4 * unit, from[1] - len * 0.5 * Math.sin(b)], [from[0] - len * Math.cos(b), from[1] - len * Math.sin(b)]], w * 0.8, DARK); }
    if (crack.chip) { const s = 0.075, r0 = R * 1.02, r1 = R * 0.86; g.fillStyle = DARK; g.beginPath(); g.moveTo(R + r0 * Math.cos(crack.phi - s), R + r0 * Math.sin(crack.phi - s)); g.lineTo(R + r0 * Math.cos(crack.phi + s), R + r0 * Math.sin(crack.phi + s)); g.lineTo(R + r1 * Math.cos(crack.phi + s * 0.2), R + r1 * Math.sin(crack.phi + s * 0.2)); g.closePath(); g.fill(); }
  }
  const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 8; return t;
}
function sideTexture(cracks) {
  const c = document.createElement('canvas'); c.width = SIDE_W; c.height = SIDE_H; const g = c.getContext('2d');
  for (const crack of cracks) {
    const rand = seeded(crack.seed + 9), theta = ((Math.PI / 2 - crack.phi) % (Math.PI * 2) + Math.PI * 2) % (Math.PI * 2), x0 = theta / (Math.PI * 2) * SIDE_W;
    for (const shift of [-SIDE_W, 0, SIDE_W]) {   // repeat across the seam
      // a wedge that is open at the top edge and closes to a point, with a pale lip on one side so it reads on a dark rim
      const half = crack.width * 11, tipY = SIDE_H * crack.depth, left = [], right = []; let x = x0 + shift; const steps = 4;
      for (let i = 0; i <= steps; i++) { const y = tipY * i / steps, w = half * (1 - i / steps) + 2.5; left.push([x - w, y]); right.push([x + w, y]); x += (rand() - 0.5) * 26; }
      g.fillStyle = 'rgba(244,236,214,0.8)'; g.beginPath(); right.map(([px, py]) => [px + 7, py]).concat(left.slice().reverse()).forEach(([px, py], i) => i ? g.lineTo(px, py) : g.moveTo(px, py)); g.closePath(); g.fill();
      g.fillStyle = DARK; g.beginPath(); right.concat(left.slice().reverse()).forEach(([px, py], i) => i ? g.lineTo(px, py) : g.moveTo(px, py)); g.closePath(); g.fill();
      if (crack.chip) { g.fillStyle = 'rgba(244,236,214,0.8)'; g.beginPath(); g.moveTo(x0 + shift - 40, 0); g.lineTo(x0 + shift + 48, 0); g.lineTo(x0 + shift + 12, SIDE_H * 0.62); g.closePath(); g.fill(); g.fillStyle = DARK; g.beginPath(); g.moveTo(x0 + shift - 40, 0); g.lineTo(x0 + shift + 40, 0); g.lineTo(x0 + shift + 6, SIDE_H * 0.6); g.closePath(); g.fill(); }
    }
  }
  const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 8; t.wrapS = THREE.RepeatWrapping; return t;
}

export function angleOf(id) { return ((hashOf(String(id)) >>> 8) % 3600) / 3600 * Math.PI * 2; }
export function createDamage({ radius, height }) {
  const sideGeo = new THREE.CylinderGeometry(radius + 0.006, radius + 0.006, height - 0.05, 64, 1, true).translate(0, (height - 0.05) / 2 + 0.02, 0);
  const faceGeo = new THREE.CircleGeometry(radius - 0.03, 64).rotateX(-Math.PI / 2);
  const material = map => new THREE.MeshStandardMaterial({ map, transparent: true, depthWrite: false, roughness: 0.8, metalness: 0, polygonOffset: true, polygonOffsetFactor: -2, polygonOffsetUnits: -2 });
  const sets = {};
  for (const level of [1, 2]) sets[level] = Array.from({ length: VARIANTS }, (_, v) => { const cracks = pattern(level, v); return { side: material(sideTexture(cracks)), face: material(topTexture(cracks)) }; });
  // One layer's cracks. `id` is the unit's id; `isTop` adds the cracks across the visible face.
  function cracksFor(level, id, isTop) {
    const h = hashOf(String(id)), set = sets[level][h % VARIANTS], group = new THREE.Group();
    group.rotation.y = angleOf(id);
    const side = new THREE.Mesh(sideGeo, set.side); side.renderOrder = 2; group.add(side);
    if (isTop) { const face = new THREE.Mesh(faceGeo, set.face); face.position.y = height + 0.009; face.renderOrder = 2; group.add(face); }
    return group;
  }
  return { cracksFor };
}
