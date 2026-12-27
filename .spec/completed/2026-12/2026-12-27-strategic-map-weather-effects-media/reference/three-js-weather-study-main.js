// Token study: three ways to draw units and build buttons on a tilted relief hex map.
import * as THREE from './three.module.js';
import { createWeather, HEX_WIDTH } from './weather.js';

const WORLD = 100;            // world units across the whole heightmap
const KM_PER_UNIT = 21.3;     // at about 47 degrees north
const EXAGGERATION = 12;      // relief exaggeration for a regional map
const PITCH = THREE.MathUtils.degToRad(52);
const TEAL = '#115E59', MAGENTA = '#9D174D', CREAM = '#efe6cf', SLATE = '#263238';
const OWNER_HEX = { teal: TEAL, magenta: MAGENTA };
// Lit pieces use a slightly lighter base so they land near the flat colours once shaded.
const OWNER_LIT = { teal: '#106a63', magenta: '#a81d55' };

const state = { look: 'hover', mode: 'hex', rule: 'steady', clouds: 'under', animate: true, time: 0, flags: true, flat: false, target: new THREE.Vector3(8, 0, 2), dist: 62, az: 0 };
const VIEWS = { whole: { x: 4, z: 3, dist: 104 }, medium: { x: 10, z: 8, dist: 60 }, seven: { x: 11, z: 9.5, dist: 35.4 } };
const NOTES = {
  current: '<b>Current pins.</b> Flat coins on stalks that always face the camera, with bright chips for the build buttons.',
  pieces: '<b>Level pieces + flags.</b> Lit game pieces that sit on the ground, one layer per unit up to 20. Flags face the camera and stop shrinking when you zoom out. Build buttons are low slate signs, or plates lying flat if you switch them.',
  hover: '<b>Hovering pieces (chosen).</b> Level pieces raised on a stalk over a soft ground shadow, one layer per unit up to 20, with the count on a tab at the upper right. Build panels are filled with the side colour where a click opens the build popup, and black elsewhere.',
  blocks: '<b>Standing blocks.</b> Thick lit blocks that stand on the ground, leaning back toward the camera. Build buttons are low slate signs.',
};

// ---------- small helpers ----------
function seeded(seed) {
  let a = seed >>> 0;
  return () => { a = (a + 0x6D2B79F5) >>> 0; let t = a; t = Math.imul(t ^ (t >>> 15), t | 1); t ^= t + Math.imul(t ^ (t >>> 7), t | 61); return ((t ^ (t >>> 14)) >>> 0) / 4294967296; };
}
function hash2(x, y) { let h = (x * 374761393 + y * 668265263) | 0; h = (h ^ (h >>> 13)) * 1274126177 | 0; return ((h ^ (h >>> 16)) >>> 0) / 4294967296; }
function valueNoise(x, y) {
  const xi = Math.floor(x), yi = Math.floor(y), fx = x - xi, fy = y - yi;
  const sx = fx * fx * (3 - 2 * fx), sy = fy * fy * (3 - 2 * fy);
  const a = hash2(xi, yi), b = hash2(xi + 1, yi), c = hash2(xi, yi + 1), d = hash2(xi + 1, yi + 1);
  return a + (b - a) * sx + (c - a) * sy + (a - b - c + d) * sx * sy;
}
const fbm = (x, y) => 0.55 * valueNoise(x, y) + 0.3 * valueNoise(x * 2.1, y * 2.1) + 0.15 * valueNoise(x * 4.3, y * 4.3);
const mix = (a, b, t) => a + (b - a) * Math.max(0, Math.min(1, t));
function loadImage(src) { return new Promise((ok, bad) => { const i = new Image(); i.onload = () => ok(i); i.onerror = bad; i.src = src; }); }
function canvasOf(w, h) { const c = document.createElement('canvas'); c.width = w; c.height = h; return c; }
function textureOf(canvas) { const t = new THREE.CanvasTexture(canvas); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 8; return t; }

// ---------- heights ----------
let heights, HS;
async function loadHeights() {
  const img = await loadImage('./height.png');
  HS = img.width;
  const c = canvasOf(HS, HS), g = c.getContext('2d', { willReadFrequently: true });
  g.drawImage(img, 0, 0);
  const d = g.getImageData(0, 0, HS, HS).data;
  heights = new Float32Array(HS * HS);
  for (let i = 0; i < HS * HS; i++) heights[i] = d[i * 4] * 256 + d[i * 4 + 1] + d[i * 4 + 2] / 256 - 32768;
}
function metresAtUV(u, v) {
  const x = Math.max(0, Math.min(HS - 1.001, u * (HS - 1))), y = Math.max(0, Math.min(HS - 1.001, v * (HS - 1)));
  const xi = Math.floor(x), yi = Math.floor(y), fx = x - xi, fy = y - yi, i = yi * HS + xi;
  return (heights[i] * (1 - fx) + heights[i + 1] * fx) * (1 - fy) + (heights[i + HS] * (1 - fx) + heights[i + HS + 1] * fx) * fy;
}
const toY = m => Math.max(0, m) / (KM_PER_UNIT * 1000) * EXAGGERATION;
const groundAt = (x, z) => toY(metresAtUV(x / WORLD + 0.5, z / WORLD + 0.5));
function groundUnder(x, z, r) { // highest ground under a footprint, so pieces never sink into a slope
  let y = groundAt(x, z);
  for (let k = 0; k < 6; k++) y = Math.max(y, groundAt(x + Math.cos(k * 1.047) * r, z + Math.sin(k * 1.047) * r));
  return y;
}

// ---------- terrain ----------
function ownerOf(cell) {
  const [lat, lon] = cell.ll;
  if (lat < 41.2 || lat > 53.2 || lon < -5.5 || lon > 13.2) return null;
  const front = 46.3 + 0.32 * (lon - 2);       // a slanted front line from Biscay to Bavaria
  if (lat > front + 0.2 && lon < 9.5) return 'magenta';
  if (lat <= front + 0.2 && lat > 42.3) return 'teal';
  return null;
}
function paintTerrain(cells) {
  const S = 4096, c = canvasOf(S, S); let g = c.getContext('2d');
  const img = g.createImageData(S, S), d = img.data;
  for (let y = 0; y < S; y++) for (let x = 0; x < S; x++) {
    const u = x / (S - 1), v = y / (S - 1), m = metresAtUV(u, v), o = (y * S + x) * 4;
    let r, gg, b;
    if (m <= 0) {
      const t = Math.min(1, -m / 2500), n = valueNoise(x / 9, y / 5) * 8;
      r = mix(52, 27, t) + n * 0.4; gg = mix(110, 62, t) + n * 0.6; b = mix(158, 112, t) + n;
    } else {
      const f = fbm(u * 90, v * 90), grain = (hash2(x, y) - 0.5) * 10;
      const dry = Math.max(0, Math.min(1, (v - 0.72) * 6)) * (u < 0.45 ? 1 : 0.4);   // Iberia and the far south
      r = mix(196, 214, dry); gg = mix(214, 196, dry); b = mix(146, 140, dry);        // open country
      const forest = Math.max(0, Math.min(1, (f - 0.5) * 9)) * Math.max(0, Math.min(1, (m - 60) / 200)) * (1 - dry);
      const dapple = 0.82 + 0.18 * valueNoise(x / 3.1, y / 3.1);
      r = mix(r, 78 * dapple, forest); gg = mix(gg, 128 * dapple, forest); b = mix(b, 76 * dapple, forest);
      const rock = (m - 1500) / 700; r = mix(r, 168, rock); gg = mix(gg, 160, rock); b = mix(b, 150, rock);
      const snow = (m - 2500) / 500; r = mix(r, 238, snow); gg = mix(gg, 240, snow); b = mix(b, 242, snow);
      const shore = 1 - Math.min(1, m / 25); r = mix(r, 232, shore * 0.6); gg = mix(gg, 226, shore * 0.6); b = mix(b, 176, shore * 0.6);
      r += grain; gg += grain; b += grain;
    }
    d[o] = r; d[o + 1] = gg; d[o + 2] = b; d[o + 3] = 255;
  }
  g.putImageData(img, 0, 0);
  const base = c, ink = canvasOf(S, S); g = ink.getContext('2d');
  const trace = cell => { g.beginPath(); cell.b.forEach(([u, v], i) => i ? g.lineTo(u * S, v * S) : g.moveTo(u * S, v * S)); g.closePath(); };
  g.lineJoin = 'round';
  for (const cell of cells) if (!cell.owner) { trace(cell); g.strokeStyle = 'rgba(30,50,60,.28)'; g.lineWidth = 2.5; g.stroke(); }
  for (const cell of cells) if (cell.owner) {
    trace(cell); g.save(); g.clip();
    g.fillStyle = OWNER_HEX[cell.owner]; g.globalAlpha = 0.10; g.fill();
    g.globalAlpha = 0.85; g.strokeStyle = OWNER_HEX[cell.owner]; g.lineWidth = 9; g.stroke();   // clipped, so borders sit inside each hex
    g.restore();
  }
  const inkTexture = textureOf(ink); inkTexture.flipY = false;
  return { base: textureOf(base), ink: inkTexture };
}
function buildTerrain(texture) {
  const N = 640, geo = new THREE.PlaneGeometry(WORLD, WORLD, N, N);
  geo.rotateX(-Math.PI / 2);
  const p = geo.attributes.position;
  for (let i = 0; i < p.count; i++) p.setY(i, groundAt(p.getX(i), p.getZ(i)));
  geo.computeVertexNormals();
  const mesh = new THREE.Mesh(geo, new THREE.MeshStandardMaterial({ map: texture, roughness: 1, metalness: 0 }));
  mesh.receiveShadow = true;
  return mesh;
}

// ---------- pictograms ----------
// The unit symbols are the SVG files in ./symbols, tinted to the colour asked for.
const SYMBOLS = ['infantry', 'armor', 'naval', 'air', 'missile', 'mixed'], symbolImages = {}, tinted = new Map();
async function loadSymbols() { await Promise.all(SYMBOLS.map(async n => { symbolImages[n] = await loadImage(`./symbols/${n}.svg`); })); }
function glyph(g, type, cx, cy, s, colour) {
  const key = `${type}|${colour}`;
  if (!tinted.has(key)) {
    const c = canvasOf(416, 416), t = c.getContext('2d');
    t.drawImage(symbolImages[type], 0, 0, 416, 416); t.globalCompositeOperation = 'source-in'; t.fillStyle = colour; t.fillRect(0, 0, 416, 416);
    tinted.set(key, c);
  }
  const size = s * 52 / 48;   // the files carry a 2-unit margin around a 48-unit drawing
  g.drawImage(tinted.get(key), cx - size / 2, cy - size / 2, size, size);
}
function hammers(g, cx, cy, s, colour) {
  g.save(); g.translate(cx, cy); g.strokeStyle = colour; g.lineCap = 'round';
  for (const sign of [-1, 1]) {
    g.save(); g.rotate(sign * Math.PI / 4);
    g.lineWidth = s * 0.14; g.beginPath(); g.moveTo(0, s * 0.45); g.lineTo(0, -s * 0.3); g.stroke();
    g.lineWidth = s * 0.26; g.lineCap = 'butt'; g.beginPath(); g.moveTo(-s * 0.3, -s * 0.36); g.lineTo(s * 0.3, -s * 0.36); g.stroke();
    g.restore();
  }
  g.restore();
}
const FONT = '700 %dpx system-ui, "Segoe UI", Arial, sans-serif';
const font = px => FONT.replace('%d', px);

// ---------- textures, cached by what they show ----------
const cache = new Map();
function cached(key, make) { if (!cache.has(key)) cache.set(key, make()); return cache.get(key); }

function coinTexture(owner, type) { // current look: flat coin with a white ring
  return cached(`coin|${owner}|${type}`, () => {
    const c = canvasOf(256, 256), g = c.getContext('2d');
    g.fillStyle = '#fff'; g.beginPath(); g.arc(128, 128, 126, 0, 7); g.fill();
    g.fillStyle = OWNER_HEX[owner]; g.beginPath(); g.arc(128, 128, 118, 0, 7); g.fill();
    g.strokeStyle = '#fff'; g.lineWidth = 7; g.beginPath(); g.arc(128, 128, 103, 0, 7); g.stroke();
    glyph(g, type, 128, 128, 170, '#fff');
    return textureOf(c);
  });
}
function numberTexture(n) {
  return cached(`num|${n}`, () => {
    const c = canvasOf(96, 96), g = c.getContext('2d');
    g.font = font(72); g.textAlign = 'center'; g.textBaseline = 'middle'; g.lineWidth = 9; g.strokeStyle = 'rgba(20,30,30,.85)'; g.strokeText(n, 48, 52);
    g.fillStyle = CREAM; g.fillText(n, 48, 52);
    return textureOf(c);
  });
}
function pieceTopTexture(owner, type) { // level piece: inlaid top face
  return cached(`top|${owner}|${type}`, () => {
    const c = canvasOf(256, 256), g = c.getContext('2d');
    g.fillStyle = OWNER_LIT[owner]; g.fillRect(0, 0, 256, 256);
    g.strokeStyle = CREAM; g.lineWidth = 8; g.beginPath(); g.arc(128, 128, 112, 0, 7); g.stroke();
    glyph(g, type, 128, 128, 178, CREAM);
    return textureOf(c);
  });
}
function flagTexture(owner, type, count) { // swallow-tailed banner: pictogram, then the count
  return cached(`flag|${owner}|${type}|${count}`, () => {
    const W = 384, H = 224, c = canvasOf(W, H), g = c.getContext('2d');
    const shape = inset => { g.beginPath(); g.moveTo(inset, inset); g.lineTo(W - inset, inset); g.lineTo(W - 46 - inset * 0.4, H / 2); g.lineTo(W - inset, H - inset); g.lineTo(inset, H - inset); g.closePath(); };
    shape(0); g.fillStyle = CREAM; g.fill();
    shape(12); g.fillStyle = OWNER_HEX[owner]; g.fill();
    glyph(g, type, 108, H / 2, 178, CREAM);
    if (count > 1) { g.font = font(132); g.textAlign = 'center'; g.textBaseline = 'middle'; g.fillStyle = CREAM; g.fillText(count, 248, H / 2 + 8); }
    return textureOf(c);
  });
}
function blockFaceTexture(owner, type, count) {
  return cached(`block|${owner}|${type}|${count}`, () => {
    const c = canvasOf(256, 256), g = c.getContext('2d');
    g.fillStyle = OWNER_LIT[owner]; g.fillRect(0, 0, 256, 256);
    g.strokeStyle = CREAM; g.lineWidth = 6; g.beginPath(); g.roundRect(16, 16, 224, 224, 22); g.stroke();
    glyph(g, type, count > 1 ? 104 : 128, 132, count > 1 ? 168 : 200, CREAM);
    if (count > 1) { g.font = font(104); g.textAlign = 'center'; g.textBaseline = 'middle'; g.fillStyle = CREAM; g.fillText(count, 204, 138); }
    return textureOf(c);
  });
}
function plateTexture(text, style) { // build button face: 'chip' and 'chipHot' are the current look, 'side' and 'black' the new panels, 'slate' the first study
  return cached(`plate|${text}|${style}`, () => {
    const W = 384, H = 112, c = canvasOf(W, H), g = c.getContext('2d');
    const chip = style.startsWith('chip');
    const bg = { chip: TEAL, chipHot: '#7fd9d3', side: TEAL, black: '#141414', slate: SLATE }[style];
    const fg = style === 'chipHot' ? '#0d3b38' : chip ? '#fff' : CREAM;
    g.fillStyle = chip ? (style === 'chip' ? '#9fd6d0' : '#0f766e') : '#0b0f12'; g.beginPath(); g.roundRect(0, 0, W, H, 16); g.fill();
    g.fillStyle = bg; g.beginPath(); g.roundRect(5, 5, W - 10, H - 10, 12); g.fill();
    if (style === 'slate') { g.fillStyle = OWNER_LIT.teal; g.fillRect(5, 5, 14, H - 10); }
    hammers(g, 66, H / 2 + 4, 62, style === 'chipHot' ? fg : '#f3c84b');   // the production icon keeps its gold
    g.font = font(64); g.textAlign = 'left'; g.textBaseline = 'middle'; g.fillStyle = fg; g.fillText(text, 112, H / 2 + 4);
    return textureOf(c);
  });
}

// ---------- shared geometry ----------
const PIECE_R = 1.25, PIECE_H = 0.24, MAX_LAYERS = 20, BLOCK = 2.4;
const pieceGeo = new THREE.LatheGeometry([[0, 0], [PIECE_R, 0], [PIECE_R, 0.02], [PIECE_R - 0.03, 0.04], [PIECE_R, 0.07], [PIECE_R, PIECE_H - 0.05], [PIECE_R - 0.05, PIECE_H], [0, PIECE_H]].map(([r, y]) => new THREE.Vector2(r, y)), 48);
const skirtGeo = new THREE.CylinderGeometry(PIECE_R, PIECE_R, 1, 48, 1, true).translate(0, -0.5, 0);
const topGeo = new THREE.CircleGeometry(PIECE_R - 0.05, 48).rotateX(-Math.PI / 2);
const unitQuad = new THREE.PlaneGeometry(1, 1);
const blockGeo = (() => {
  const s = new THREE.Shape(), h = BLOCK / 2, r = 0.22;
  s.moveTo(-h + r, 0); s.lineTo(h - r, 0); s.quadraticCurveTo(h, 0, h, r); s.lineTo(h, BLOCK - r); s.quadraticCurveTo(h, BLOCK, h - r, BLOCK);
  s.lineTo(-h + r, BLOCK); s.quadraticCurveTo(-h, BLOCK, -h, BLOCK - r); s.lineTo(-h, r); s.quadraticCurveTo(-h, 0, -h + r, 0);
  return new THREE.ExtrudeGeometry(s, { depth: 0.26, bevelEnabled: true, bevelSize: 0.035, bevelThickness: 0.035, bevelSegments: 2 }).translate(0, 0, -0.13);
})();
const litMaterial = cachedMaterial();
function cachedMaterial() {
  const m = new Map();
  return owner => { if (!m.has(owner)) m.set(owner, new THREE.MeshStandardMaterial({ color: OWNER_LIT[owner], roughness: 0.5, metalness: 0.08 })); return m.get(owner); };
}
const flatMap = (texture, extra = {}) => new THREE.MeshBasicMaterial({ map: texture, transparent: true, depthWrite: false, ...extra });
const litMap = texture => new THREE.MeshStandardMaterial({ map: texture, roughness: 0.55, metalness: 0.05 });
const poleMaterial = new THREE.MeshStandardMaterial({ color: '#2b2f33', roughness: 0.6 });
const shadowed = mesh => { mesh.castShadow = true; mesh.receiveShadow = true; return mesh; };

// ---------- the three looks ----------
// Each builder returns a group plus the parts that must turn with the camera.
const facers = [];   // { object, mode: 'billboard' | 'yaw' | 'lean', minPx? }

function buildPin(unit) {
  const group = new THREE.Group(), y0 = groundAt(unit.x, unit.z), lift = 3.6, size = 2.9;
  const stalk = new THREE.Mesh(new THREE.CylinderGeometry(0.07, 0.07, lift, 6).translate(0, lift / 2, 0), new THREE.MeshBasicMaterial({ color: OWNER_HEX[unit.owner] }));
  const foot = new THREE.Mesh(new THREE.SphereGeometry(0.17, 12, 8), stalk.material);
  const head = new THREE.Group(); head.position.y = lift + size * 0.4;
  const copies = Math.min(unit.count, 3);
  for (let i = copies - 1; i >= 0; i--) {
    const coin = new THREE.Mesh(unitQuad, flatMap(coinTexture(unit.owner, unit.type)));
    coin.scale.setScalar(size); coin.position.set(-i * 0.22, -i * 0.22, -i * 0.01); coin.renderOrder = 10 - i; head.add(coin);
  }
  if (unit.count > 1) { const n = new THREE.Mesh(unitQuad, flatMap(numberTexture(unit.count))); n.scale.setScalar(1.1); n.position.set(size * 0.36, size * 0.5, 0.02); n.renderOrder = 11; head.add(n); }
  group.add(stalk, foot, head); group.position.set(unit.x, y0, unit.z);
  facers.push({ object: head, mode: 'billboard' });
  return group;
}
const blobTexture = (() => {
  const c = canvasOf(128, 128), g = c.getContext('2d'), grad = g.createRadialGradient(64, 64, 8, 64, 64, 62);
  grad.addColorStop(0, 'rgba(10,20,20,.55)'); grad.addColorStop(0.6, 'rgba(10,20,20,.3)'); grad.addColorStop(1, 'rgba(10,20,20,0)');
  g.fillStyle = grad; g.fillRect(0, 0, 128, 128); return textureOf(c);
})();
const tabGeo = new THREE.CylinderGeometry(0.56, 0.56, PIECE_H, 32).translate(0, PIECE_H / 2, 0);
const tabTopGeo = new THREE.CircleGeometry(0.53, 32).rotateX(-Math.PI / 2);
function countTopTexture(owner, n) { // the face of a count tab or a marker tab: a ring and one short label
  return cached(`tab|${owner}|${n}`, () => {
    const c = canvasOf(128, 128), g = c.getContext('2d');
    g.fillStyle = OWNER_LIT[owner]; g.fillRect(0, 0, 128, 128);
    g.strokeStyle = CREAM; g.lineWidth = 6; g.beginPath(); g.arc(64, 64, 55, 0, 7); g.stroke();
    g.font = font(String(n).length > 1 ? 64 : 84); g.textAlign = 'center'; g.textBaseline = 'middle'; g.fillStyle = CREAM; g.fillText(n, 64, 69);
    return textureOf(c);
  });
}
function addCount(turn, unit, topY) { // stack count on a small tab at the upper right, straddling the stack's edge and top, lit like the piece
  if (unit.count < 2) return null;
  const tab = new THREE.Group(); tab.position.set(PIECE_R * Math.SQRT1_2, topY - PIECE_H / 2, -PIECE_R * Math.SQRT1_2);   // centred on the stack's edge, half above its top
  const body = shadowed(new THREE.Mesh(tabGeo, litMaterial(unit.owner)));
  const face = new THREE.Mesh(tabTopGeo, litMap(countTopTexture(unit.owner, unit.count))); face.position.y = PIECE_H + 0.006;
  tab.add(body, face); turn.add(tab); return tab;
}
function addMarker(turn, unit, topY) { // a marker such as the mercenary sign: a tab like the count tab, at the bottom center of the stack as the viewer sees it
  if (!unit.marker) return null;
  const tab = new THREE.Group(); tab.position.set(0, topY - PIECE_H / 2, PIECE_R);   // centered on the near rim, half above the stack's top
  const body = new THREE.Mesh(tabGeo, litMaterial(unit.owner));
  const face = new THREE.Mesh(tabTopGeo, litMap(countTopTexture(unit.owner, unit.marker))); face.position.y = PIECE_H + 0.006;
  tab.add(body, face); turn.add(tab); return tab;
}
function buildHover(unit) { // the level piece, lifted on a stalk above a soft ground shadow
  const group = new THREE.Group(), y0 = groundAt(unit.x, unit.z), lift = 2.0;
  const layers = Math.min(unit.count, MAX_LAYERS), turn = new THREE.Group(); turn.position.y = lift;
  for (let i = 0; i < layers; i++) { const p = new THREE.Mesh(pieceGeo, litMaterial(unit.owner)); p.position.y = i * PIECE_H; turn.add(p); }
  const top = new THREE.Mesh(topGeo, litMap(pieceTopTexture(unit.owner, unit.type))); top.position.y = layers * PIECE_H + 0.004; turn.add(top);
  const tab = addCount(turn, unit, layers * PIECE_H); if (tab) tab.children[0].castShadow = false;   // hovering pieces use the soft ground shadow only
  addMarker(turn, unit, layers * PIECE_H);
  const stalk = new THREE.Mesh(new THREE.CylinderGeometry(0.06, 0.06, lift, 6).translate(0, lift / 2, 0), litMaterial(unit.owner));
  const foot = new THREE.Mesh(new THREE.SphereGeometry(0.16, 12, 8), litMaterial(unit.owner));
  const blob = new THREE.Mesh(unitQuad, new THREE.MeshBasicMaterial({ map: blobTexture, transparent: true, depthWrite: false, polygonOffset: true, polygonOffsetFactor: -4, polygonOffsetUnits: -4 }));
  blob.rotation.x = -Math.PI / 2; blob.scale.setScalar(PIECE_R * 2.7); blob.position.y = 0.08;
  group.add(blob, stalk, foot, turn); group.position.set(unit.x, y0, unit.z);
  facers.push({ object: turn, mode: 'yaw' });
  return group;
}
function buildPiece(unit) {
  const group = new THREE.Group(), y0 = groundUnder(unit.x, unit.z, PIECE_R);
  const layers = Math.min(unit.count, MAX_LAYERS), turn = new THREE.Group();
  turn.add(new THREE.Mesh(skirtGeo, litMaterial(unit.owner)));
  for (let i = 0; i < layers; i++) { const p = shadowed(new THREE.Mesh(pieceGeo, litMaterial(unit.owner))); p.position.y = i * PIECE_H; turn.add(p); }
  const top = new THREE.Mesh(topGeo, litMap(pieceTopTexture(unit.owner, unit.type))); top.position.y = layers * PIECE_H + 0.004; top.receiveShadow = true; turn.add(top);
  // The flag stands behind the piece and flies above it, so it never covers the top face.
  const mast = 1.15, clothH = 0.9, topY = layers * PIECE_H;
  const flag = new THREE.Group(); flag.userData.flag = true; flag.position.set(-0.7, topY, -PIECE_R * 0.86);
  const pole = shadowed(new THREE.Mesh(new THREE.CylinderGeometry(0.035, 0.035, 1, 6).translate(0, 0.5, 0), poleMaterial));
  pole.scale.y = mast + clothH;
  const cloth = new THREE.Group(); cloth.position.y = mast;
  const banner = new THREE.Mesh(unitQuad, flatMap(flagTexture(unit.owner, unit.type, unit.count), { depthWrite: true, alphaTest: 0.5 }));
  banner.scale.set(clothH * 1.72, clothH, 1); banner.position.set(clothH * 0.86, clothH / 2, 0); cloth.add(banner);
  flag.add(pole, cloth); turn.add(flag);
  const tab = addCount(turn, unit, topY); if (tab) tab.userData.count = true;
  group.add(turn); group.position.set(unit.x, y0, unit.z);
  facers.push({ object: turn, mode: 'yaw' }, { object: cloth, mode: 'billboard', minPx: 26, basePx: clothH, grow: s => { pole.scale.y = mast + clothH * s; } });
  return group;
}
function buildBlock(unit) {
  const group = new THREE.Group(), y0 = groundUnder(unit.x, unit.z, 1.0), turn = new THREE.Group();
  const copies = Math.min(unit.count, 3);
  for (let i = copies - 1; i >= 0; i--) {
    const stand = new THREE.Group(); stand.position.set(i * 0.28, 0, -i * 0.5);
    const base = shadowed(new THREE.Mesh(new THREE.BoxGeometry(BLOCK * 0.7, 0.14, 0.7), poleMaterial)); base.position.y = 0.07;
    const lean = new THREE.Group(); lean.position.y = 0.12; lean.rotation.x = -THREE.MathUtils.degToRad(22);
    lean.add(shadowed(new THREE.Mesh(blockGeo, litMaterial(unit.owner))));
    if (i === 0) { const face = new THREE.Mesh(unitQuad, litMap(blockFaceTexture(unit.owner, unit.type, unit.count))); face.scale.setScalar(BLOCK * 0.9); face.position.set(0, BLOCK / 2, 0.17); lean.add(face); }
    stand.add(base, lean); turn.add(stand);
  }
  group.add(turn); group.position.set(unit.x, y0, unit.z);
  facers.push({ object: turn, mode: 'yaw' });
  return group;
}
function buildButton(button, look, kind = look) {
  const group = new THREE.Group(), w = 2.7, h = 0.8;
  const anchor = new THREE.Group(); group.add(anchor);
  group.userData.site = button;
  group.userData.kind = kind;
  if (kind === 'current') {
    const chip = new THREE.Mesh(unitQuad, flatMap(plateTexture(button.text, button.hot ? 'chipHot' : 'chip'))); chip.scale.set(w, h, 1); chip.renderOrder = 5;
    anchor.add(chip); anchor.position.y = 0.55; facers.push({ object: anchor, mode: 'billboard' });
  } else if (kind === 'flat') { // a plate lying level on the ground
    const slab = shadowed(new THREE.Mesh(new THREE.BoxGeometry(w, 0.08, h), new THREE.MeshStandardMaterial({ color: '#11181c', roughness: 0.7 })));
    const face = new THREE.Mesh(unitQuad, litMap(plateTexture(button.text, 'slate'))); face.rotation.x = -Math.PI / 2; face.scale.set(w * 0.97, h * 0.94, 1); face.position.y = 0.045; face.receiveShadow = true;
    anchor.add(slab, face); anchor.position.y = 0.05; facers.push({ object: anchor, mode: 'yaw' });
  } else { // a low sign leaning back on two short posts
    const lean = new THREE.Group(); lean.position.y = 0.6; lean.rotation.x = -THREE.MathUtils.degToRad(28);
    const slab = shadowed(new THREE.Mesh(new THREE.BoxGeometry(w, h, 0.07), new THREE.MeshStandardMaterial({ color: '#11181c', roughness: 0.7 }))); slab.position.y = h / 2;
    const face = new THREE.Mesh(unitQuad, litMap(plateTexture(button.text, look === 'hover' ? (button.open ? 'side' : 'black') : 'slate'))); face.scale.set(w * 0.97, h * 0.94, 1); face.position.set(0, h / 2, 0.04);
    lean.add(slab, face); anchor.add(lean);
    for (const sx of [-1, 1]) { const post = shadowed(new THREE.Mesh(new THREE.CylinderGeometry(0.05, 0.05, 0.8, 6), poleMaterial)); post.position.set(sx * w * 0.36, 0.35, -0.12); anchor.add(post); }
    facers.push({ object: anchor, mode: 'yaw' });
  }
  return group;
}

// ---------- scene ----------
const canvas = document.getElementById('view');
const renderer = new THREE.WebGLRenderer({ canvas, antialias: true, preserveDrawingBuffer: true });
renderer.shadowMap.enabled = true; renderer.shadowMap.type = THREE.PCFSoftShadowMap;
renderer.toneMapping = THREE.NoToneMapping;
const scene = new THREE.Scene(); scene.background = new THREE.Color('#1b2a3a');
const camera = new THREE.PerspectiveCamera(32, 1, 1, 600);
scene.add(new THREE.HemisphereLight('#ffffff', '#8a8f7a', 1.35));
const sun = new THREE.DirectionalLight('#fff6e0', 2.1); sun.castShadow = true; sun.shadow.mapSize.set(2048, 2048); sun.shadow.bias = -0.0015; sun.shadow.normalBias = 0.05;
scene.add(sun, sun.target);
const looks = { current: new THREE.Group(), pieces: new THREE.Group(), hover: new THREE.Group(), blocks: new THREE.Group() };
Object.values(looks).forEach(g => scene.add(g));

const placed = [];
function placeEverything(cells) {
  const rand = seeded(20261226), land = c => metresAtUV(c.c[0], c.c[1]) > 0;
  const units = placed, buttons = [];
  for (const cell of cells) {
    if (!cell.owner) continue;
    const x = (cell.c[0] - 0.5) * WORLD, z = (cell.c[1] - 0.5) * WORLD, isLand = land(cell), roll = rand();
    const nearFront = Math.abs(cell.ll[0] - (46.3 + 0.32 * (cell.ll[1] - 2))) < 2.6;
    if (roll < (nearFront ? 0.5 : 0.2)) {
      const pick = rand(), type = !isLand ? 'naval' : pick < 0.4 ? 'infantry' : pick < 0.62 ? 'armor' : pick < 0.76 ? 'mixed' : pick < 0.88 ? 'air' : 'missile';
      const count = rand() < 0.45 ? 1 : 2 + Math.floor(rand() * (type === 'infantry' ? 7 : 3));
      units.push({ x, z, owner: cell.owner, type, count });
    }
    if (cell.owner === 'teal' && isLand && rand() < 0.75) {
      const n = Math.floor(rand() * 170), limit = rand() < 0.7 ? '∞t' : `${1 + Math.floor(rand() * 4)}t`;
      buttons.push({ cx: x, cz: z, text: rand() < 0.3 ? `${n}` : `${n} / ${limit}`, hot: rand() < 0.12, open: rand() < 0.7 });
    }
  }
  const teal = units.filter(u => u.owner === 'teal' && u.type === 'infantry'), rose = units.filter(u => u.owner === 'magenta' && u.type === 'infantry'); [22, 13, 10].forEach((n, i) => { if (teal[i * 2 + 1]) teal[i * 2 + 1].count = n; }); if (teal[4]) { teal[4].type = 'missile'; teal[4].count = 2; } [2, 5, 6].forEach(i => { if (teal[i]) teal[i].marker = '¤'; }); if (rose[0]) rose[0].marker = '¤'; if (rose[1]) rose[1].type = 'missile';   // a few very large stacks to show the extremes
  for (const unit of units) { looks.current.add(buildPin(unit)); looks.pieces.add(buildPiece(unit)); looks.hover.add(buildHover(unit)); looks.blocks.add(buildBlock(unit)); }
  for (const b of buttons) looks.current.add(buildButton(b, 'current')), looks.blocks.add(buildButton(b, 'blocks')), looks.hover.add(buildButton(b, 'hover', 'sign')), looks.pieces.add(buildButton(b, 'pieces', 'flat'), buildButton(b, 'pieces', 'sign'));
}

// ---------- camera, facing and drawing ----------
const forward = new THREE.Vector3();
function draw() {
  const w = canvas.clientWidth, h = canvas.clientHeight;
  if (canvas.width !== Math.round(w * renderer.getPixelRatio()) || canvas.height !== Math.round(h * renderer.getPixelRatio())) renderer.setSize(w, h, false);
  camera.aspect = w / h; camera.updateProjectionMatrix();
  const t = state.target; t.y = 0;
  camera.position.set(t.x + state.dist * Math.sin(state.az) * Math.cos(PITCH), state.dist * Math.sin(PITCH), t.z + state.dist * Math.cos(state.az) * Math.cos(PITCH));
  camera.lookAt(t); camera.updateMatrixWorld();
  sun.target.position.copy(t); sun.position.set(t.x - 34, 44, t.z + 8);   // from the west and a little toward the camera, so upright faces catch light
  const reach = Math.max(26, state.dist * 0.6), sc = sun.shadow.camera; sc.left = -reach; sc.right = reach; sc.top = reach; sc.bottom = -reach; sc.near = 1; sc.far = 160; sc.updateProjectionMatrix();
  const pxPerUnitAt = d => h / (2 * Math.tan(THREE.MathUtils.degToRad(camera.fov / 2)) * d);
  // Build buttons sit on the side of the hex nearest the camera, in front of any unit there.
  forward.set(Math.sin(state.az), 0, Math.cos(state.az));
  for (const group of Object.values(looks)) for (const child of group.children) {
    const site = child.userData.site; if (!site) continue;
    const x = site.cx + forward.x * 1.85, z = site.cz + forward.z * 1.85;
    child.position.set(x, child.userData.kind === 'flat' ? groundUnder(x, z, 1.2) : groundAt(x, z), z);
    if (group === looks.pieces) child.visible = (child.userData.kind === 'flat') === state.flat;
  }
  for (const f of facers) {
    if (f.mode === 'billboard') {
      f.object.parent.updateWorldMatrix(true, false);
      const parentQ = f.object.parent.getWorldQuaternion(new THREE.Quaternion()).invert();
      f.object.quaternion.copy(parentQ.multiply(camera.quaternion));
      if (f.minPx) { const d = f.object.getWorldPosition(new THREE.Vector3()).distanceTo(camera.position); const s = Math.max(1, f.minPx / (f.basePx * pxPerUnitAt(d))); f.object.scale.setScalar(s); f.grow(s); }
    } else f.object.rotation.y = state.az;
  }
  for (const [name, group] of Object.entries(looks)) group.visible = name === state.look;
  looks.pieces.traverse(o => { if (o.userData.flag) o.visible = state.flags; if (o.userData.count) o.visible = !state.flags; });   // the flag already carries the count
  const hexes = 2 * state.dist * Math.tan(THREE.MathUtils.degToRad(camera.fov / 2)) * camera.aspect / HEX_WIDTH;
  const lv = weather.update(state, hexes, h * renderer.getPixelRatio(), state.time);
  weather.render();
  readout(lv);
}
let queued = false;
let weather, last = 0;
function redraw() { if (!queued) { queued = true; requestAnimationFrame(now => { queued = false; if (weather.levels.anim > 0 && state.animate) { state.time += Math.min(0.05, (now - last) / 1000 || 0); } last = now; draw(); if (weather.levels.anim > 0 && state.animate && !window.labStill) redraw(); }); } }
function readout(lv) {
  const pct = v => Math.round(v * 100) + '%';
  document.getElementById('note').innerHTML = `<b>${lv.hexes.toFixed(1)} hexes across.</b> Ground effects ${pct(lv.ground)}, clouds ${pct(lv.cloud)}, falling rain and snow and heat shimmer ${pct(lv.anim)}. Full strength at 7 hexes or fewer. Drag to pan, scroll to zoom, Q and E to rotate.`;
}

function syncControls() {
  for (const key of ['mode', 'rule', 'clouds']) document.querySelectorAll(`#${key} button`).forEach(b => b.setAttribute('aria-pressed', b.dataset.v === state[key]));
  document.getElementById('animate').setAttribute('aria-pressed', state.animate);
}
function setView(name) { const v = VIEWS[name]; state.target.set(v.x, 0, v.z); state.dist = v.dist; state.az = 0; }
function wireControls() {
  for (const key of ['mode', 'rule', 'clouds']) document.querySelectorAll(`#${key} button`).forEach(b => b.addEventListener('click', () => { state[key] = b.dataset.v; if (key === 'mode') weather.paintMask(state.mode); syncControls(); redraw(); }));
  document.getElementById('animate').addEventListener('click', () => { state.animate = !state.animate; syncControls(); redraw(); });
  document.querySelectorAll('#views button').forEach(b => b.addEventListener('click', () => { setView(b.dataset.view); redraw(); }));
  let drag = null;
  canvas.addEventListener('pointerdown', e => { drag = { x: e.clientX, y: e.clientY }; canvas.setPointerCapture(e.pointerId); });
  canvas.addEventListener('pointerup', () => { drag = null; });
  canvas.addEventListener('pointermove', e => {
    if (!drag) return;
    const k = state.dist / canvas.clientHeight * 0.75, dx = (e.clientX - drag.x) * k, dz = (e.clientY - drag.y) * k / Math.sin(PITCH);
    state.target.x -= dx * Math.cos(state.az) + dz * Math.sin(state.az); state.target.z -= -dx * Math.sin(state.az) + dz * Math.cos(state.az);
    drag = { x: e.clientX, y: e.clientY }; redraw();
  });
  canvas.addEventListener('wheel', e => { e.preventDefault(); state.dist = Math.max(14, Math.min(110, state.dist * Math.exp(e.deltaY * 0.0012))); redraw(); }, { passive: false });
  addEventListener('keydown', e => { const k = e.key.toLowerCase(); if (k === 'q' || k === 'e') { state.az += (k === 'q' ? 1 : -1) * Math.PI / 12; redraw(); } });
  addEventListener('resize', redraw);
}

async function start() {
  const [cells] = await Promise.all([fetch('./cells.json').then(r => r.json()), loadHeights(), loadSymbols()]);
  for (const cell of cells) cell.owner = ownerOf(cell);
  const painted = paintTerrain(cells), terrain = buildTerrain(painted.base); scene.add(terrain);
  placeEverything(cells);
  for (const name of ['current', 'pieces', 'blocks']) scene.remove(looks[name]);
  weather = createWeather({ scene, renderer, camera, cells, WORLD, groundAt, terrain, inkTexture: painted.ink }); weather.paintMask(state.mode);
  setView('seven'); wireControls(); syncControls(); draw();
  document.getElementById('load').remove();
  // A small handle for scripted screenshots.
  window.lab = { units: placed, set(next) { if (next.view) setView(next.view); if (next.target) state.target.set(next.target[0], 0, next.target[1]); if (next.focus) { const u = placed.filter(u => Object.entries(next.focus.match).every(([k, v]) => u[k] === v))[next.focus.nth || 0]; if (u) state.target.set(u.x + (next.focus.dx || 0), 0, u.z - 1.2 + (next.focus.dz || 0)); } for (const key of ['mode', 'rule', 'clouds', 'animate', 'time']) if (key in next) state[key] = next[key]; if (next.mode) weather.paintMask(state.mode); if ('flags' in next) state.flags = next.flags; if ('flat' in next) state.flat = next.flat; if ('az' in next) state.az = next.az; if (next.dist) state.dist = next.dist; syncControls(); draw(); } };
}
start();
