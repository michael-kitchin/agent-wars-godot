// Weather study: per-hex rain, snow and heat on the tilted relief map, scaled by zoom.
import * as THREE from './three.module.js';

const NOISE = `
float wHash(vec2 p){ p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float wNoise(vec2 p){ vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
  return mix(mix(wHash(i), wHash(i + vec2(1, 0)), f.x), mix(wHash(i + vec2(0, 1)), wHash(i + vec2(1, 1)), f.x), f.y); }
float wFbm(vec2 p){ float a = 0.5, s = 0.0; for (int i = 0; i < 4; i++) { s += a * wNoise(p); p = p * 2.03 + 17.1; a *= 0.5; } return s; }
`;
const KIND_COLOR = { rain: '#ff0000', snow: '#00ff00', heat: '#0000ff', mild: '#000000' };
export const HEX_WIDTH = 5.44;     // mean hex width across flats, world units
const HEX_FULL = 7, HEX_MIN = 20;  // full strength at seven hexes across or fewer; weakest at whole-scenario zoom

export function createWeather({ scene, renderer, camera, cells, WORLD, groundAt, terrain, inkTexture }) {
  // ---- which hex has which weather ----
  function strategicKind(cell) {
    const x = (cell.c[0] - 0.5) * WORLD, z = (cell.c[1] - 0.5) * WORLD, dx = x - 11, dz = z - 7.5;
    if (Math.hypot(dx, dz) > 46) return 'mild';
    if (dz > 4.5 + 2.5 * Math.sin(x * 0.21)) return 'heat';
    if (dx < -3 + 2 * Math.sin(z * 0.3)) return 'rain';
    if (dx > 3.5 + 2 * Math.cos(z * 0.27)) return 'snow';
    return 'mild';
  }
  const S = 2048, maskCanvas = document.createElement('canvas'), softCanvas = document.createElement('canvas');
  maskCanvas.width = maskCanvas.height = S; softCanvas.width = softCanvas.height = S / 2;
  const mask = new THREE.CanvasTexture(maskCanvas), soft = new THREE.CanvasTexture(softCanvas);
  for (const t of [mask, soft]) { t.flipY = false; t.generateMipmaps = false; t.minFilter = t.magFilter = THREE.LinearFilter; }
  function paintMask(mode) {
    const g = maskCanvas.getContext('2d'); g.fillStyle = '#000'; g.fillRect(0, 0, S, S);
    for (const cell of cells) {
      cell.weather = mode === 'hex' ? strategicKind(cell) : mode;
      if (cell.weather === 'mild' || cell.weather === 'none') continue;
      g.beginPath(); cell.b.forEach(([u, v], i) => i ? g.lineTo(u * S, v * S) : g.moveTo(u * S, v * S)); g.closePath();
      g.fillStyle = g.strokeStyle = KIND_COLOR[cell.weather]; g.lineWidth = 1.5; g.fill(); g.stroke();
    }
    const s = softCanvas.getContext('2d'); s.fillStyle = '#000'; s.fillRect(0, 0, S / 2, S / 2);
    s.filter = 'blur(5px)'; s.drawImage(maskCanvas, 0, 0, S / 2, S / 2); s.filter = 'none';
    mask.needsUpdate = soft.needsUpdate = true;
  }

  // ---- shared uniforms ----
  const U = {
    uMask: { value: mask }, uMaskSoft: { value: soft }, uInk: { value: inkTexture }, uWorld: { value: WORLD },
    uSurf: { value: new THREE.Vector3(1, 1, 1) },   // strength of wet ground, snow cover, heat cast
    uTime: { value: 0 }, uCloud: { value: 1 }, uAnim: { value: 1 }, uPx: { value: 600 },
  };

  // ---- wet, snow and heat on lit surfaces: the terrain and every model ----
  function patch(material, kind) {
    const terrainKind = kind === 'terrain';
    material.customProgramCacheKey = () => 'weather-' + kind;
    material.onBeforeCompile = shader => {
      Object.assign(shader.uniforms, U);
      shader.vertexShader = 'varying vec3 vWPos;\nvarying vec3 vWN;\n' + shader.vertexShader.replace('#include <project_vertex>',
        '#include <project_vertex>\n vWPos = (modelMatrix * vec4(transformed, 1.0)).xyz;\n vWN = mat3(modelMatrix) * objectNormal;');
      shader.fragmentShader = 'varying vec3 vWPos;\nvarying vec3 vWN;\nuniform sampler2D uMask;\nuniform sampler2D uInk;\nuniform float uWorld;\nuniform vec3 uSurf;\n' + NOISE + shader.fragmentShader
        .replace('#include <map_fragment>', `#include <map_fragment>
          vec2 wUv = vWPos.xz / uWorld + 0.5;
          vec3 wM = texture2D(uMask, wUv).rgb;
          float wRain = wM.r * uSurf.x, wSnow = wM.g * uSurf.y, wHeat = wM.b * uSurf.z;
          diffuseColor.rgb *= mix(1.0, ${terrainKind ? '0.66' : '0.80'}, wRain);
          float wUp = normalize(vWN).y;
          ${terrainKind
            ? `float wN = wFbm(vWPos.xz * 1.7);
               float wCover = smoothstep(0.80, 0.94, wUp + (wN - 0.5) * 0.16) * smoothstep(0.0, 0.012, vWPos.y) * 0.84;`
            : `float wN = wFbm(vWPos.xz * 4.5 + vWPos.y);
               float wCover = smoothstep(0.82, 0.96, wUp) * smoothstep(0.30, 0.52, wN) * 0.85;
               #ifdef USE_MAP
               wCover *= mix(0.10, 1.0, smoothstep(0.385, 0.455, length(vMapUv - 0.5)));   // on a face that carries a symbol or number, snow gathers at the rim only
               #endif`}
          wCover *= wSnow;
          diffuseColor.rgb = mix(diffuseColor.rgb, vec3(0.88, 0.92, 0.97), wCover);
          ${terrainKind ? `diffuseColor.rgb = mix(diffuseColor.rgb, diffuseColor.rgb * vec3(1.10, 1.00, 0.80) + vec3(0.07, 0.035, 0.0), wHeat);
          vec4 wInk = texture2D(uInk, wUv); diffuseColor.rgb = mix(diffuseColor.rgb, wInk.rgb, wInk.a);` : ''}`)
        .replace('#include <roughnessmap_fragment>', '#include <roughnessmap_fragment>\n roughnessFactor = mix(roughnessFactor, 0.16, wRain);')
        .replace('#include <emissivemap_fragment>', `#include <emissivemap_fragment>
          float wFres = pow(1.0 - clamp(dot(normal, normalize(vViewPosition)), 0.0, 1.0), 2.0);
          totalEmissiveRadiance += wRain * vec3(0.50, 0.58, 0.68) * (0.035 + 0.55 * wFres);`);
    };
    material.needsUpdate = true;
  }
  scene.traverse(o => { if (o.userData.site) o.traverse(m => { if (m.isMesh) { m.material.transparent = true; m.renderOrder = 25; } }); });
  patch(terrain.material, 'terrain');
  const seen = new Set([terrain.material]);
  scene.traverse(o => { if (o.isMesh && o.material.isMeshStandardMaterial && !seen.has(o.material)) { seen.add(o.material); patch(o.material, 'model'); } });

  // ---- cloud decks: two soft sheets that follow the terrain ----
  const N = 150, cloudGeo = new THREE.PlaneGeometry(WORLD, WORLD, N, N); cloudGeo.rotateX(-Math.PI / 2);
  { const p = cloudGeo.attributes.position;
    for (let i = 0; i < p.count; i++) { const x = p.getX(i), z = p.getZ(i); let y = groundAt(x, z); for (let k = 0; k < 6; k++) y = Math.max(y, groundAt(x + Math.cos(k * 1.047) * 1.2, z + Math.sin(k * 1.047) * 1.2)); p.setY(i, y); } }
  const clouds = [0, 1].map(i => {
    const m = new THREE.ShaderMaterial({
      transparent: true, depthWrite: false,
      uniforms: { ...U, uLift: { value: 1.45 }, uShift: { value: i * 31.7 }, uMaxA: { value: i ? 0.38 : 0.52 } },
      vertexShader: 'uniform float uLift; varying vec3 vW; void main(){ vW = position; gl_Position = projectionMatrix * viewMatrix * vec4(position + vec3(0.0, uLift, 0.0), 1.0); }',
      fragmentShader: `uniform sampler2D uMaskSoft; uniform float uWorld, uTime, uCloud, uShift, uMaxA; varying vec3 vW; ${NOISE}
        void main(){
          vec3 m = texture2D(uMaskSoft, vW.xz / uWorld + 0.5).rgb;
          float cover = smoothstep(0.30, 0.85, max(m.r, m.g)); if (cover < 0.01) discard;
          float n = wFbm(vW.xz * 0.42 + uShift + vec2(uTime * 0.05, uTime * 0.018));
          float a = smoothstep(0.30, 0.70, n) * cover * uCloud * uMaxA * mix(1.0, 0.7, m.g / (m.r + m.g + 0.0001));
          vec3 col = mix(vec3(0.20, 0.22, 0.27), vec3(0.93, 0.95, 0.98), m.g / (m.r + m.g + 0.0001)) * mix(0.86, 1.06, n);
          gl_FragColor = vec4(col, a);
          #include <colorspace_fragment>
        }`,
    });
    const mesh = new THREE.Mesh(cloudGeo, m); mesh.renderOrder = 20 + i; mesh.frustumCulled = false; scene.add(mesh); return mesh;
  });

  // ---- falling rain and snow, spawned inside every hex and shown only where the mask says so ----
  let seedState = 987654321; const rnd = () => { seedState = (seedState * 1664525 + 1013904223) >>> 0; return seedState / 4294967296; };
  function scatter(perCell) {
    const out = [];
    for (const cell of cells) {
      const cx = (cell.c[0] - 0.5) * WORLD, cz = (cell.c[1] - 0.5) * WORLD;
      for (let i = 0; i < perCell; i++) {
        const k = Math.floor(rnd() * 6), a = cell.b[k], b = cell.b[(k + 1) % 6]; let s = rnd(), t = rnd(); if (s + t > 1) { s = 1 - s; t = 1 - t; }
        const x = cx + s * ((a[0] - 0.5) * WORLD - cx) + t * ((b[0] - 0.5) * WORLD - cx), z = cz + s * ((a[1] - 0.5) * WORLD - cz) + t * ((b[1] - 0.5) * WORLD - cz);
        out.push([x, groundAt(x, z), z, rnd()]);
      }
    }
    return out;
  }
  const PRECIP_HEAD = 'uniform sampler2D uMask; uniform float uWorld, uTime, uAnim; attribute float aSeed; varying float vA;';
  const drops = scatter(46), rainPos = new Float32Array(drops.length * 6), rainSeed = new Float32Array(drops.length * 2), rainEnd = new Float32Array(drops.length * 2);
  drops.forEach(([x, y, z, s], i) => { rainPos.set([x, y, z, x, y, z], i * 6); rainSeed.set([s, s], i * 2); rainEnd.set([0, 1], i * 2); });
  const rainGeo = new THREE.BufferGeometry(); rainGeo.setAttribute('position', new THREE.BufferAttribute(rainPos, 3)); rainGeo.setAttribute('aSeed', new THREE.BufferAttribute(rainSeed, 1)); rainGeo.setAttribute('aEnd', new THREE.BufferAttribute(rainEnd, 1));
  const rain = new THREE.LineSegments(rainGeo, new THREE.ShaderMaterial({
    transparent: true, depthWrite: false, uniforms: U,
    vertexShader: `${PRECIP_HEAD} attribute float aEnd;
      void main(){ float ph = fract(aSeed * 7.13 - uTime * 2.2); float h = ph * 4.6 + aEnd * 0.62;
        vec3 p = position + vec3(h * 0.16, h, 0.0);
        vA = texture2D(uMask, position.xz / uWorld + 0.5).r * uAnim * smoothstep(0.0, 0.08, ph) * (0.35 + 0.65 * aEnd);
        gl_Position = projectionMatrix * viewMatrix * vec4(p, 1.0); }`,
    fragmentShader: 'varying float vA; void main(){ if (vA < 0.01) discard; gl_FragColor = vec4(0.80, 0.87, 0.96, vA * 0.62); \n#include <colorspace_fragment>\n }',
  }));
  const flakes = scatter(70), snowPos = new Float32Array(flakes.length * 3), snowSeed = new Float32Array(flakes.length);
  flakes.forEach(([x, y, z, s], i) => { snowPos.set([x, y, z], i * 3); snowSeed[i] = s; });
  const snowGeo = new THREE.BufferGeometry(); snowGeo.setAttribute('position', new THREE.BufferAttribute(snowPos, 3)); snowGeo.setAttribute('aSeed', new THREE.BufferAttribute(snowSeed, 1));
  const snow = new THREE.Points(snowGeo, new THREE.ShaderMaterial({
    transparent: true, depthWrite: false, uniforms: U,
    vertexShader: `${PRECIP_HEAD} uniform float uPx;
      void main(){ float ph = fract(aSeed * 5.31 - uTime * 0.16); float h = ph * 4.2;
        vec3 p = position + vec3(sin(uTime * 0.9 + aSeed * 40.0) * 0.16 + h * 0.05, h, cos(uTime * 0.7 + aSeed * 23.0) * 0.12);
        vA = texture2D(uMask, position.xz / uWorld + 0.5).g * uAnim * smoothstep(0.0, 0.06, ph);
        vec4 mv = viewMatrix * vec4(p, 1.0); gl_Position = projectionMatrix * mv; gl_PointSize = max(1.5, uPx * (0.075 + 0.05 * fract(aSeed * 91.0)) / -mv.z); }`,
    fragmentShader: 'varying float vA; void main(){ float d = length(gl_PointCoord - 0.5); float a = smoothstep(0.5, 0.2, d) * vA; if (a < 0.01) discard; gl_FragColor = vec4(1.0, 1.0, 1.0, a * 0.92); \n#include <colorspace_fragment>\n }',
  }));
  for (const o of [rain, snow]) { o.frustumCulled = false; o.renderOrder = 30; scene.add(o); }

  // ---- heat shimmer: draw the scene to a buffer, then wobble it where hot ground shows ----
  const heatMesh = new THREE.Mesh(terrain.geometry, new THREE.ShaderMaterial({
    uniforms: U, vertexShader: 'varying vec3 vW; void main(){ vW = position; gl_Position = projectionMatrix * viewMatrix * vec4(position, 1.0); }',
    fragmentShader: 'uniform sampler2D uMaskSoft; uniform float uWorld; varying vec3 vW; void main(){ gl_FragColor = vec4(vec3(smoothstep(0.25, 0.8, texture2D(uMaskSoft, vW.xz / uWorld + 0.5).b)), 1.0); }',
  }));
  heatMesh.layers.set(1); heatMesh.frustumCulled = false; scene.add(heatMesh);
  const sceneRT = new THREE.WebGLRenderTarget(4, 4, { samples: 4, type: THREE.HalfFloatType }), heatRT = new THREE.WebGLRenderTarget(4, 4);
  const postU = { tScene: { value: sceneRT.texture }, tHeat: { value: heatRT.texture }, uRes: { value: new THREE.Vector2(1, 1) }, uTime: U.uTime, uAmp: { value: 0 } };
  const post = new THREE.Mesh(new THREE.PlaneGeometry(2, 2), new THREE.ShaderMaterial({
    uniforms: postU, depthTest: false, depthWrite: false,
    vertexShader: 'varying vec2 vUv; void main(){ vUv = uv; gl_Position = vec4(position.xy, 0.0, 1.0); }',
    fragmentShader: `uniform sampler2D tScene, tHeat; uniform vec2 uRes; uniform float uTime, uAmp; varying vec2 vUv;
      void main(){
        float h = texture2D(tHeat, vUv).r;
        float ph = vUv.y * uRes.y * 0.085 - uTime * 3.4 + sin(vUv.x * uRes.x * 0.021 + uTime * 1.1) * 2.2;
        vec2 off = vec2(sin(ph), 0.4 * cos(ph * 0.83 + 1.7)) * h * uAmp / uRes;
        gl_FragColor = texture2D(tScene, vUv + off);
        #include <colorspace_fragment>
      }`,
  }));
  post.frustumCulled = false;
  const postScene = new THREE.Scene(); postScene.add(post); const postCam = new THREE.OrthographicCamera(-1, 1, 1, -1, 0, 1);

  // ---- zoom balance ----
  const levels = { hexes: 0, k: 0, ground: 0, cloud: 0, anim: 0 };
  function update(opts, hexesAcross, heightPx, time) {
    const k = Math.max(0, Math.min(1, Math.log(HEX_MIN / hexesAcross) / Math.log(HEX_MIN / HEX_FULL)));
    const fade = 0.15 + 0.85 * k;                                   // barely there at whole-map zoom, full at seven hexes
    const ground = opts.rule === 'steady' ? 0.75 + 0.25 * k : fade; // the variant keeps the ground treatment readable at every zoom
    const anim = opts.animate === false ? 0 : Math.max(0, Math.min(1, (k - 0.86) / 0.14));
    const on = opts.mode !== 'none';
    U.uSurf.value.set(on ? ground : 0, on ? ground : 0, on && opts.rule === 'steady' ? ground : 0);
    U.uCloud.value = on && opts.clouds !== 'off' ? fade : 0; U.uAnim.value = on ? anim : 0; U.uTime.value = time;
    U.uPx.value = heightPx / (2 * Math.tan(THREE.MathUtils.degToRad(camera.fov / 2)));
    clouds.forEach((c, i) => { c.material.uniforms.uLift.value = (opts.clouds === 'over' ? 3.7 : 1.45) + i * 0.36; c.visible = U.uCloud.value > 0; });
    rain.visible = snow.visible = U.uAnim.value > 0;
    postU.uAmp.value = on ? anim * 1.7 * renderer.getPixelRatio() : 0;
    Object.assign(levels, { hexes: hexesAcross, k, ground: on ? ground : 0, cloud: U.uCloud.value, anim: U.uAnim.value });
    return levels;
  }
  function render() {
    if (postU.uAmp.value <= 0) { renderer.setRenderTarget(null); renderer.render(scene, camera); return; }
    const size = renderer.getDrawingBufferSize(new THREE.Vector2());
    if (sceneRT.width !== size.x || sceneRT.height !== size.y) { sceneRT.setSize(size.x, size.y); heatRT.setSize(Math.ceil(size.x / 2), Math.ceil(size.y / 2)); postU.uRes.value.copy(size); }
    renderer.setRenderTarget(sceneRT); renderer.render(scene, camera);
    const bg = scene.background; scene.background = null; camera.layers.set(1);
    renderer.setRenderTarget(heatRT); renderer.setClearColor(0x000000, 1); renderer.clear(); renderer.render(scene, camera);
    camera.layers.set(0); scene.background = bg;
    renderer.setRenderTarget(null); renderer.render(postScene, postCam);
  }
  return { paintMask, update, render, levels };
}
