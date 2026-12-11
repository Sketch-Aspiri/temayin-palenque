import * as THREE from 'three';
import { GLTFLoader } from 'three/examples/jsm/loaders/GLTFLoader.js';
import { mergeGeometries } from 'three/examples/jsm/utils/BufferGeometryUtils.js';

/* ============ utilidades ============ */
const rng = (s => () => { s |= 0; s = (s + 0x6D2B79F5) | 0; let t = Math.imul(s ^ (s >>> 15), 1 | s); t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t; return ((t ^ (t >>> 14)) >>> 0) / 4294967296; })(20261209);
const lerp = (a, b, t) => a + (b - a) * t;
const clamp = (x, a, b) => Math.min(b, Math.max(a, x));
const smooth = (a, b, x) => { const t = clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); };
const rr = (a, b) => lerp(a, b, rng());
const pick = a => a[Math.floor(rng() * a.length)];
const NEG = -Infinity;

/* ============ geometria del mundo (altura del suelo) ============ */
const PC = { x: 0, z: -8 };            // centro de la plaza (plana, y = 0)
const LIMITE = 76;                      // a pie no se sale de +-76
const riverX = z => 60 + Math.sin(z * 0.06) * 5;
const TRK_X = -58;                      // eje de las vias del tren (norte-sur)
const CLIFF_Z = -56, PLAT_X = 40, PLAT_H = 9.5;   // meseta de donde cae la cascada
const WL = -0.35, WU = 8.2;             // nivel del agua: rio/poza y arroyo de la meseta
const POOL = { x: riverX(-47), z: -47, r: 9 };
const FALL_X = riverX(CLIFF_Z), FALL_Z = CLIFF_Z - 0.8;
const SWIM_D = 0.7;                     // hundimiento del cuerpo al nadar (y profundidad minima)

function baseH(x, z) {
  let h = 1.6 * Math.sin(x * 0.05 + 1.3) * Math.cos(z * 0.045) + 0.9 * Math.sin(x * 0.11 + z * 0.09) + 0.45 * Math.sin(z * 0.19 - x * 0.15);
  h *= smooth(34, 50, Math.hypot(x - PC.x, z - PC.z));
  const e = Math.max(0, Math.max(Math.abs(x), Math.abs(z)) - 70);
  const edge = e * e * 0.12;
  // explanada de la estacion: plana, con lomas a los lados de la via cerca de los tuneles
  const st = 1 - smooth(10, 15, Math.abs(x + 52));
  const gap = smooth(2.4, 5, Math.abs(x - TRK_X));
  h = lerp(h, 0, st) + edge * lerp(1, gap, st) + st * gap * 10 * smooth(58, 68, Math.abs(z));
  // meseta con acantilado (escalon real: la fisica no deja treparlo)
  const onPlat = z < CLIFF_Z && x > PLAT_X;
  if (onPlat) h = PLAT_H + 0.35 * Math.sin(x * 0.3) * Math.cos(z * 0.25) + edge;
  const d = Math.abs(x - riverX(z));
  if (onPlat) return lerp(h, 7.5, 1 - smooth(3, 4.5, d));
  // rio y poza al pie de la cascada
  let carve = (1 - smooth(3.5, 9, d)) * (1 - smooth(64, 74, z));
  const dp = Math.hypot(x - POOL.x, z - POOL.z);
  carve = Math.max(carve, 1 - smooth(POOL.r - 3, POOL.r + 2, dp));
  return lerp(h, lerp(-3.2, -2.6, smooth(POOL.r - 4, POOL.r, dp)), carve);
}
function waterY(x, z) {
  if (z < CLIFF_Z) return x > PLAT_X && Math.abs(x - riverX(z)) < 4 ? WU : NEG;
  return x > 34 && x < 86 ? WL : NEG;
}

// Piramides escalonadas con escalinata central al frente (+z)
const PYRS = [
  { x: 0, z: -22, tiers: 9, half0: 14, shrink: 1.0, tierH: 1.0, w: 2.0, big: true },
  { x: -40, z: -6, tiers: 5, half0: 8, shrink: 1.0, tierH: 1.0, w: 1.5, big: false },
  { x: 40, z: -12, tiers: 4, half0: 7, shrink: 1.2, tierH: 1.0, w: 1.5, big: false },
];
for (const s of PYRS) {
  s.halfTop = s.half0 - (s.tiers - 1) * s.shrink;
  s.topH = s.tiers * s.tierH;
  s.D = s.half0 - s.halfTop;
  s.n = Math.max(1, Math.round(s.D / 0.5));
  s.tread = s.D / s.n;
  s.rise = s.topH / s.n;
  s.bhx = s.halfTop * 0.62; s.bhz = s.halfTop * 0.42; s.bcz = -s.halfTop * 0.25;
  s.bh = s.big ? 3.2 : 2.4;
}
function pyrH(s, x, z) {
  const lx = x - s.x, lz = z - s.z;
  const m = Math.max(Math.abs(lx), Math.abs(lz));
  if (m > s.half0) return NEG;
  if (Math.abs(lx) < s.bhx && lz > s.bcz - s.bhz && lz < s.bcz + s.bhz) return s.topH + s.bh;
  if (lz > 0 && Math.abs(lx) < s.w) {
    const d = s.half0 - lz;
    if (d < s.D) return (Math.floor(d / s.tread) + 1) * s.rise;
  }
  const k = Math.min(s.tiers - 1, Math.floor((s.half0 - m) / s.shrink));
  return (k + 1) * s.tierH;
}
const PAL = { x: 28, z: 20, hx: 10, hz: 6, h: 1.2 };
function palH(x, z) {
  const lx = x - PAL.x, lz = z - PAL.z;
  if (Math.abs(lx) <= PAL.hx && Math.abs(lz) <= PAL.hz) {
    if (lx > -PAL.hx + 0.5 && lx < -PAL.hx + 4.5 && lz > -PAL.hz + 0.5 && lz < -PAL.hz + 4.5) return PAL.h + 7;
    if (lz < -PAL.hz + 0.9) return PAL.h + 3;
    return PAL.h;
  }
  if (Math.abs(lx) < 2.5 && lz > PAL.hz && lz <= PAL.hz + 1.65) return Math.max(0, (2 - Math.floor((lz - PAL.hz) / 0.55)) * 0.4);
  return NEG;
}
// escalinata de piedra para subir a la meseta de la cascada
const STAIRS = { x0: 41, x1: 44.5, z1: CLIFF_Z + 12, tread: 0.75, rise: 0.6 };
function stairsH(x, z) {
  if (x < STAIRS.x0 || x > STAIRS.x1 || z < CLIFF_Z || z > STAIRS.z1) return NEG;
  return Math.min(PLAT_H, (Math.floor((STAIRS.z1 - z) / STAIRS.tread) + 1) * STAIRS.rise);
}
// piedras para cruzar el rio saltando
const STONES = [];
for (let i = 0; i < 6; i++) STONES.push({ x: riverX(2) - 5 + i * 2, z: 2 + (i % 2 ? 0.35 : -0.35), r: 0.85, top: 0.15 + (i % 3) * 0.08 });
function stoneH(x, z) { for (const s of STONES) if (Math.hypot(x - s.x, z - s.z) < s.r) return s.top; return NEG; }
// puente de madera en arco
const BR = { z: 34, w: 1.25 };
BR.x0 = riverX(BR.z) - 9.5; BR.x1 = riverX(BR.z) + 9.5;
BR.gA = baseH(BR.x0 - 0.3, BR.z); BR.gB = baseH(BR.x1 + 0.3, BR.z);
function bridgeDeck(x) { const t = (x - BR.x0) / (BR.x1 - BR.x0); return lerp(BR.gA, BR.gB, t) + 0.12 + 1.3 * Math.sin(Math.PI * t); }
function bridgeH(x, z, y = Infinity) { if (Math.abs(z - BR.z) > BR.w || x < BR.x0 || x > BR.x1) return NEG; const d = bridgeDeck(x); return y < d - 1.2 ? NEG : d; }

// estacion: anden, escalon perimetral, edificio y bancas
const ST = { px0: TRK_X + 1.75, px1: -46, z0: 0, z1: 50, ph: 1.0, bx0: -46, bx1: -39, bz0: 14, bz1: 36, bh: 5.2 };
const BENCHES = [6, 12, 40, 46].map(z => ({ x: -49.2, z, hx: 0.32, hz: 1.2 }));
function stationH(x, z) {
  if (Math.abs(x - TRK_X) < 2.1 && Math.abs(z) < 125) return 0.25;            // balasto
  if (x >= ST.bx0 && x <= ST.bx1 && z >= ST.bz0 && z <= ST.bz1) return ST.bh; // edificio (solido)
  if (x >= ST.px0 && x <= ST.px1 && z >= ST.z0 && z <= ST.z1) {
    for (const b of BENCHES) if (Math.abs(x - b.x) < b.hx && Math.abs(z - b.z) < b.hz) return ST.ph + 0.45;
    return ST.ph;
  }
  if (x >= ST.px0 && x <= ST.px1 + 1 && z >= ST.z0 - 1 && z <= ST.z1 + 1) return 0.5;  // escalon
  return NEG;
}

/* ============ tren (estado y forma para la fisica) ============ */
const TR = { cars: 3, L: 14, gap: 0.8, w: 1.75, inner: 1.55, floor: 1.0, roof: 3.65, stopZ: 4, z: 4, v: 0, state: 'stop', t: 0, doors: 1 };
TR.len = TR.cars * TR.L + (TR.cars - 1) * TR.gap;
const DOORS = [3, 11], DOOR_HW = 0.8;
const SEAT_ROWS = [{ z: 1.1, f: 1 }, { z: 4.9, f: 1 }, { z: 6.3, f: -1 }, { z: 7.7, f: 1 }, { z: 9.1, f: -1 }, { z: 12.9, f: -1 }];
const TR_WAIT = 16;
function trainH(x, z) {
  const lx = x - TRK_X; if (Math.abs(lx) > TR.w) return NEG;
  const lz = z - TR.z; if (lz < 0 || lz > TR.len) return NEG;
  const c = Math.floor(lz / (TR.L + TR.gap)), cz = lz - c * (TR.L + TR.gap);
  if (cz > TR.L) return Math.abs(lx) < 0.8 ? TR.floor : NEG;              // pasillo entre coches
  const ax = Math.abs(lx);
  if (ax > 0.55 && ax < 1.45) for (const r of SEAT_ROWS) if (Math.abs(cz - r.z) < 0.28) return TR.floor + 0.45;
  return TR.floor;
}
const insideTrain = (x, z, y) => Math.abs(x - TRK_X) < TR.inner + 0.05 && z > TR.z && z < TR.z + TR.len && y > TR.floor - 0.3 && y < TR.roof;
function trainRects(out) {
  const X = TRK_X, W = TR.w, I = TR.inner, Y0 = 0, Y1 = 4.3;
  const R = (x0, x1, z0, z1, y0 = Y0, y1 = Y1, door = false) => out.push({ x0, x1, z0, z1, y0, y1, door });
  R(X - W, X + W, TR.z - 3.6, TR.z);                                  // nariz delantera
  R(X - W, X + W, TR.z + TR.len, TR.z + TR.len + 3.6);                // nariz trasera
  for (let c = 0; c < TR.cars; c++) {
    const z0 = TR.z + c * (TR.L + TR.gap), z1 = z0 + TR.L;
    R(X - W, X - I, z0, z1);                                          // pared oeste
    let zs = z0;                                                       // pared este con puertas
    for (const d of DOORS) {
      R(X + I, X + W, zs, z0 + d - DOOR_HW);
      if (TR.doors < 0.9) R(X + I, X + W, z0 + d - DOOR_HW, z0 + d + DOOR_HW, Y0, Y1, true);
      zs = z0 + d + DOOR_HW;
    }
    R(X + I, X + W, zs, z1);
    if (c === 0) R(X - W, X + W, z0, z0 + 0.12); else { R(X - W, X - 0.65, z0, z0 + 0.12); R(X + 0.65, X + W, z0, z0 + 0.12); }
    if (c === TR.cars - 1) R(X - W, X + W, z1 - 0.12, z1);
    else { R(X - W, X - 0.65, z1 - 0.12, z1); R(X + 0.65, X + W, z1 - 0.12, z1); R(X - 0.8, X - 0.65, z1, z1 + TR.gap); R(X + 0.65, X + 0.8, z1, z1 + TR.gap); }
    for (const r of SEAT_ROWS) {                                       // respaldos
      const bz = z0 + r.z - r.f * 0.3;
      R(X + 0.55, X + 1.45, bz - 0.06, bz + 0.06, TR.floor, TR.floor + 1.15);
      R(X - 1.45, X - 0.55, bz - 0.06, bz + 0.06, TR.floor, TR.floor + 1.15);
    }
  }
}

function H(x, z, y) {   // y: altura de quien pregunta (para pasar nadando bajo el puente)
  let h = baseH(x, z);
  for (const s of PYRS) h = Math.max(h, pyrH(s, x, z));
  return Math.max(h, palH(x, z), stairsH(x, z), stoneH(x, z), bridgeH(x, z, y), stationH(x, z), trainH(x, z));
}

/* obstaculos: circulos (arboles, pilares) y rectangulos (barandales, tren, portales) */
const OBST = [];
const RECTS = [];

/* ============ escena ============ */
const canvas = document.getElementById('c');
const renderer = new THREE.WebGLRenderer({ canvas, antialias: true });
renderer.setPixelRatio(Math.min(devicePixelRatio, 2));
renderer.shadowMap.enabled = true;
renderer.shadowMap.type = THREE.PCFShadowMap;
const scene = new THREE.Scene();
const FOG = 0xbfe6d4;
scene.fog = new THREE.Fog(FOG, 45, 210);
scene.background = new THREE.Color(FOG);
const camera = new THREE.PerspectiveCamera(55, 1, 0.1, 700);

scene.add(new THREE.HemisphereLight(0xe8fbff, 0x4a6b34, 1.15));
const sun = new THREE.DirectionalLight(0xfff1d0, 2.4);
sun.castShadow = true;
sun.shadow.mapSize.set(2048, 2048);
Object.assign(sun.shadow.camera, { left: -45, right: 45, top: 45, bottom: -45, near: 1, far: 220 });
sun.shadow.bias = -0.0006;
scene.add(sun, sun.target);
const SUN_OFF = new THREE.Vector3(40, 70, 28);

/* cielo degradado + nubes; el cielo tambien da los reflejos (agua, metal, vidrio) */
{
  const g = new THREE.SphereGeometry(450, 24, 16);
  const m = new THREE.ShaderMaterial({
    side: THREE.BackSide, depthWrite: false, fog: false,
    vertexShader: 'varying float vy; void main(){ vy = normalize(position).y; gl_Position = projectionMatrix*modelViewMatrix*vec4(position,1.0);} ',
    fragmentShader: 'varying float vy; void main(){ vec3 top=vec3(0.30,0.65,0.95); vec3 hor=vec3(0.75,0.93,0.86); vec3 low=vec3(0.32,0.45,0.30); vec3 c = vy < 0.0 ? mix(hor, low, smoothstep(0.0,-0.3,vy)) : mix(hor,top,smoothstep(0.0,0.6,vy)); gl_FragColor=vec4(c,1.0);} ',
  });
  const sky = new THREE.Mesh(g, m);
  scene.add(sky);
  const envScene = new THREE.Scene(); envScene.add(sky.clone());
  const pm = new THREE.PMREMGenerator(renderer);
  scene.environment = pm.fromScene(envScene, 0.02).texture;
  scene.environmentIntensity = 0.55;
}
const clouds = new THREE.Group();
{
  const cm = new THREE.MeshBasicMaterial({ color: 0xffffff, fog: false });
  const cg = new THREE.IcosahedronGeometry(1, 1);
  for (let i = 0; i < 16; i++) {
    const c = new THREE.Group();
    const n = 3 + Math.floor(rng() * 3);
    for (let j = 0; j < n; j++) {
      const b = new THREE.Mesh(cg, cm);
      b.position.set(j * 7 - n * 3, rr(-1, 1), rr(-2, 2));
      b.scale.set(rr(6, 10), rr(3, 5), rr(4, 6));
      c.add(b);
    }
    const a = rng() * Math.PI * 2, r = rr(90, 190);
    c.position.set(Math.cos(a) * r, rr(65, 95), Math.sin(a) * r);
    c.rotation.y = rng() * 3;
    clouds.add(c);
  }
  scene.add(clouds);
}

/* ============ lotes: une muchas piezas estaticas en pocas mallas (menos llamadas de dibujo) ============ */
const BOXG = new THREE.BoxGeometry(1, 1, 1);
const _m4 = new THREE.Matrix4(), _q = new THREE.Quaternion(), _e = new THREE.Euler(), _s = new THREE.Vector3(), _p = new THREE.Vector3();
class Lote {
  constructor() { this.map = new Map(); }
  add(geo, mat, x, y, z, rx = 0, ry = 0, rz = 0, sx = 1, sy = 1, sz = 1) {
    let g = geo.index ? geo.toNonIndexed() : geo.clone();
    for (const k of Object.keys(g.attributes)) if (!['position', 'normal', 'uv'].includes(k)) g.deleteAttribute(k);
    g.applyMatrix4(_m4.compose(_p.set(x, y, z), _q.setFromEuler(_e.set(rx, ry, rz)), _s.set(sx, sy, sz)));
    if (!this.map.has(mat)) this.map.set(mat, []);
    this.map.get(mat).push(g);
  }
  box(w, h, d, x, y, z, mat, ry = 0, rx = 0, rz = 0) { this.add(BOXG, mat, x, y, z, rx, ry, rz, w, h, d); }
  build(parent, { cast = true, receive = true } = {}) {
    const out = [];
    for (const [mat, arr] of this.map) {
      const m = new THREE.Mesh(mergeGeometries(arr), mat);
      m.castShadow = cast && !mat.transparent; m.receiveShadow = receive;
      parent.add(m); out.push(m);
    }
    this.map.clear();
    return out;
  }
}
const lam = (c, o = {}) => new THREE.MeshLambertMaterial({ color: c, ...o });
const std = (c, o = {}) => new THREE.MeshStandardMaterial({ color: c, roughness: 0.6, ...o });

/* texturas dibujadas en canvas */
function canvasTex(w, h, draw) {
  const cv = document.createElement('canvas'); cv.width = w; cv.height = h;
  draw(cv.getContext('2d'), w, h);
  const t = new THREE.CanvasTexture(cv); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 4;
  t.userData.canvas = cv;
  return t;
}
function glyphTex(bg, fg, seed) {
  const r = (s => () => (s = (s * 16807) % 2147483647) / 2147483647)(seed);
  return canvasTex(256, 512, (c, w, h) => {
    c.fillStyle = bg; c.fillRect(0, 0, w, h);
    c.strokeStyle = fg; c.fillStyle = fg; c.lineCap = 'round'; c.lineJoin = 'round';
    for (let gy = 0; gy < 6; gy++) for (let gx = 0; gx < 2; gx++) {
      const x = 22 + gx * 112, y = 18 + gy * 80, cw = 100, ch = 70;
      c.lineWidth = 5; c.beginPath(); c.roundRect(x, y, cw, ch, 18); c.stroke();
      c.lineWidth = 4;
      for (let k = 0; k < 3; k++) {                                     // volutas y puntos de cada glifo
        const cx = x + 20 + r() * 60, cy = y + 16 + r() * 38, rad = 6 + r() * 10;
        c.beginPath(); c.arc(cx, cy, rad, r() * 3, r() * 3 + 4); c.stroke();
      }
      for (let k = 0; k < 4; k++) { c.beginPath(); c.arc(x + 14 + r() * 72, y + 12 + r() * 46, 3.2, 0, 7); c.fill(); }
      if (r() < 0.6) { c.beginPath(); c.moveTo(x + 12, y + ch - 14); c.lineTo(x + cw - 12, y + ch - 14); c.stroke(); }
    }
  });
}
function textTex(w, h, draw) { return canvasTex(w, h, draw); }

/* ============ terreno ============ */
{
  const SZ = 170, SEG = 170;
  const g = new THREE.PlaneGeometry(SZ, SZ, SEG, SEG);
  g.rotateX(-Math.PI / 2);
  const p = g.attributes.position;
  const col = new Float32Array(p.count * 3);
  const c = new THREE.Color();
  const cA = new THREE.Color(0x58b34a), cB = new THREE.Color(0x3f9a45), cS = new THREE.Color(0xc2ae74), cR = new THREE.Color(0x7b6f58), cP = new THREE.Color(0x73c25a), cD = new THREE.Color(0x9a8a62), cW = new THREE.Color(0x6a9a78);
  for (let i = 0; i < p.count; i++) {
    const x = p.getX(i), z = p.getZ(i);
    const h = baseH(x, z);
    p.setY(i, h);
    const n = 0.5 + 0.5 * Math.sin(x * 0.31) * Math.cos(z * 0.27);
    c.copy(cA).lerp(cB, n);
    const dp = Math.hypot(x - PC.x, z - PC.z);
    c.lerp(cP, 1 - smooth(20, 38, dp));
    c.lerp(cD, 0.55 * (1 - smooth(6, 13, Math.abs(x + 52))) * (1 - smooth(55, 62, Math.abs(z))));   // grava de la estacion
    const slope = Math.abs(baseH(x + 0.7, z) - baseH(x - 0.7, z)) + Math.abs(baseH(x, z + 0.7) - baseH(x, z - 0.7));
    c.lerp(cR, smooth(1.6, 3.0, slope));                                // roca en pendientes fuertes
    c.lerp(cS, 1 - smooth(-0.9, 0.0, h));
    if (h < -1.2) c.lerp(cW, smooth(-1.2, -3, h));                      // fondo verdoso bajo el agua
    col.set([c.r, c.g, c.b], i * 3);
  }
  g.setAttribute('color', new THREE.BufferAttribute(col, 3));
  g.computeVertexNormals();
  const t = new THREE.Mesh(g, new THREE.MeshLambertMaterial({ vertexColors: true }));
  t.receiveShadow = true;
  scene.add(t);
}

/* ============ agua: rio, poza, arroyo de la meseta y cascada ============ */
const waterNormals = (() => {
  const N = 256, cv = document.createElement('canvas'); cv.width = cv.height = N;
  const ctx = cv.getContext('2d'), img = ctx.createImageData(N, N);
  const W = [[3, 1, 0.5, 0.3], [1, 4, 0.4, 1.7], [5, -2, 0.25, 2.2], [-2, 7, 0.18, 0.4], [9, 3, 0.1, 1.1], [-7, 11, 0.07, 2.9]];
  const hgt = (x, y) => { let v = 0; for (const [a, b, amp, ph] of W) v += amp * Math.sin(2 * Math.PI * (a * x + b * y) / N + ph); return v; };
  for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) {
    const dx = (hgt(x + 1, y) - hgt(x - 1, y)) * 3, dy = (hgt(x, y + 1) - hgt(x, y - 1)) * 3;
    const l = Math.hypot(dx, dy, 1), i = (y * N + x) * 4;
    img.data[i] = (-dx / l * 0.5 + 0.5) * 255; img.data[i + 1] = (-dy / l * 0.5 + 0.5) * 255; img.data[i + 2] = (1 / l * 0.5 + 0.5) * 255; img.data[i + 3] = 255;
  }
  ctx.putImageData(img, 0, 0);
  const t = new THREE.CanvasTexture(cv); t.wrapS = t.wrapT = THREE.RepeatWrapping;
  return t;
})();
const mWater = new THREE.MeshStandardMaterial({ color: 0x24b5c2, transparent: true, opacity: 0.8, roughness: 0.07, metalness: 0.05, normalMap: waterNormals, normalScale: new THREE.Vector2(0.45, 0.45), depthWrite: false });
function worldUV(g, s) { const p = g.attributes.position, uv = new Float32Array(p.count * 2); for (let i = 0; i < p.count; i++) { uv[i * 2] = p.getX(i) / s; uv[i * 2 + 1] = p.getZ(i) / s; } g.setAttribute('uv', new THREE.BufferAttribute(uv, 2)); }
{
  // agua baja: un plano; el terreno lo tapa donde esta mas alto
  const g = new THREE.PlaneGeometry(52, 142, 1, 1); g.rotateX(-Math.PI / 2); g.translate(60, WL, CLIFF_Z + 71 + 0.2);
  worldUV(g, 9);
  const w = new THREE.Mesh(g, mWater); w.receiveShadow = true; w.renderOrder = 1; scene.add(w);
  // arroyo de la meseta: franja que sigue el cauce
  const pos = [], idx = [];
  let i = 0;
  for (let z = -92; z <= FALL_Z + 0.01; z += 2, i++) {
    const zz = Math.min(z, FALL_Z), cx = riverX(zz);
    pos.push(cx - 4.2, WU, zz, cx + 4.2, WU, zz);
    if (i > 0) { const a = (i - 1) * 2; idx.push(a, a + 2, a + 1, a + 1, a + 2, a + 3); }
  }
  const g2 = new THREE.BufferGeometry(); g2.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3)); g2.setIndex(idx); g2.computeVertexNormals();
  worldUV(g2, 9);
  const w2 = new THREE.Mesh(g2, mWater); w2.renderOrder = 1; scene.add(w2);
}
// cascada: dos capas de chorros que bajan a distinta velocidad, espuma, brisa y rocas del acantilado
const fallLayers = [];
const mist = { pts: null, data: [] };
const foam = [];
{
  const streaks = (seed, n) => canvasTex(128, 256, (c, w, h) => {
    const r = (s => () => (s = (s * 16807) % 2147483647) / 2147483647)(seed);
    c.clearRect(0, 0, w, h);
    for (let i = 0; i < n; i++) {
      const x = r() * w, y = r() * h, len = 30 + r() * 120, lw = 1 + r() * 4;
      const gr = c.createLinearGradient(0, y, 0, y + len);
      gr.addColorStop(0, 'rgba(255,255,255,0)'); gr.addColorStop(0.5, `rgba(255,255,255,${0.35 + r() * 0.6})`); gr.addColorStop(1, 'rgba(255,255,255,0)');
      c.fillStyle = gr; c.fillRect(x, y, lw, len); c.fillRect(x, y - h, lw, len);
    }
  });
  const shape = (wid, push, dz) => {
    const g = new THREE.PlaneGeometry(1, 1, 8, 18), p = g.attributes.position, uv = g.attributes.uv;
    for (let i = 0; i < p.count; i++) {
      const u = p.getX(i), v = p.getY(i) + 0.5;                       // v = 1 arriba
      const fall = 1 - v;
      p.setXYZ(i, FALL_X + u * wid * (1 + 0.22 * fall), lerp(WL - 0.05, WU + 0.05, v), FALL_Z + dz + push * Math.sqrt(fall));
      uv.setXY(i, u + 0.5, v * 3);
    }
    g.computeVertexNormals();
    return g;
  };
  const base = new THREE.Mesh(shape(7.2, 1.6, 0), new THREE.MeshStandardMaterial({ color: 0x8fe3ea, transparent: true, opacity: 0.72, roughness: 0.15, side: THREE.DoubleSide, depthWrite: false }));
  base.renderOrder = 2; scene.add(base);
  for (const [seed, n, push, dz, sp, op] of [[7, 70, 1.7, 0.12, 1.1, 0.95], [13, 45, 1.9, 0.3, 1.7, 0.7]]) {
    const t = streaks(seed, n); t.wrapS = t.wrapT = THREE.RepeatWrapping;
    const m = new THREE.MeshBasicMaterial({ map: t, transparent: true, opacity: op, color: 0xf4ffff, side: THREE.DoubleSide, depthWrite: false });
    const mesh = new THREE.Mesh(shape(7.4, push, dz), m); mesh.renderOrder = 3; scene.add(mesh);
    fallLayers.push({ t, sp });
  }
  // espuma en el borde superior y en la base
  const lip = new THREE.Mesh(new THREE.CapsuleGeometry(0.22, 7.2, 4, 8), new THREE.MeshStandardMaterial({ color: 0xffffff, roughness: 0.4, transparent: true, opacity: 0.85 }));
  lip.rotation.z = Math.PI / 2; lip.position.set(FALL_X, WU + 0.05, FALL_Z + 0.1); scene.add(lip);
  const fm = new THREE.MeshBasicMaterial({ color: 0xffffff, transparent: true, opacity: 0.55, depthWrite: false });
  for (let i = 0; i < 7; i++) {
    const f = new THREE.Mesh(new THREE.CircleGeometry(1, 20), fm.clone());
    f.rotation.x = -Math.PI / 2; f.position.set(FALL_X + rr(-3.2, 3.2), WL + 0.03 + i * 0.002, FALL_Z + 2.3 + rr(-0.6, 1.2));
    f.userData = { ph: rng() * 6, s: rr(0.9, 1.8) }; f.renderOrder = 4; scene.add(f); foam.push(f);
  }
  // brisa
  const N = 170, pos = new Float32Array(N * 3);
  const dot = canvasTex(64, 64, (c) => { const g = c.createRadialGradient(32, 32, 2, 32, 32, 30); g.addColorStop(0, 'rgba(255,255,255,0.9)'); g.addColorStop(1, 'rgba(255,255,255,0)'); c.fillStyle = g; c.fillRect(0, 0, 64, 64); });
  for (let i = 0; i < N; i++) mist.data.push({ life: 0, vx: 0, vy: 0, vz: 0 });
  pos.fill(-999);
  const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.BufferAttribute(pos, 3));
  mist.pts = new THREE.Points(g, new THREE.PointsMaterial({ size: 2.6, map: dot, transparent: true, opacity: 0.32, depthWrite: false, color: 0xeefcff }));
  mist.pts.frustumCulled = false; mist.pts.renderOrder = 5; scene.add(mist.pts);
}
function updateWater(dt) {
  waterNormals.offset.x += dt * 0.018; waterNormals.offset.y += dt * 0.03;
  for (const l of fallLayers) l.t.offset.y += dt * l.sp;
  for (const f of foam) { const u = f.userData; u.ph += dt * 2; const k = u.s * (1 + 0.18 * Math.sin(u.ph)); f.scale.set(k, k, 1); f.material.opacity = 0.35 + 0.2 * Math.sin(u.ph * 0.7); }
  const p = mist.pts.geometry.attributes.position;
  mist.data.forEach((d, i) => {
    d.life -= dt;
    if (d.life <= 0) {
      d.life = rr(1.5, 3.2);
      p.setXYZ(i, FALL_X + rr(-3.6, 3.6), WL + rr(0, 0.6), FALL_Z + 2 + rr(-0.5, 1));
      d.vx = rr(-0.5, 0.5); d.vy = rr(0.8, 2.2); d.vz = rr(0.3, 1.6);
    }
    p.setXYZ(i, p.getX(i) + d.vx * dt, p.getY(i) + d.vy * dt, p.getZ(i) + d.vz * dt);
  });
  p.needsUpdate = true;
}

/* ============ materiales de piedra ============ */
const mStone = [0xc9bf9c, 0xbcb08a, 0xd0c6a6].map(c => lam(c));
const mStair = lam(0xe0d7ba);
const mRoof = lam(0xa89c78);
const mDoor = lam(0x1b1812);
const mMoss = lam(0x4e8a3a);
const mRock = lam(0x8a7f6c, { flatShading: true });
function box(w, h, d, x, y, z, m, parent) {
  const b = new THREE.Mesh(new THREE.BoxGeometry(w, h, d), m);
  b.position.set(x, y, z); b.castShadow = b.receiveShadow = true;
  parent.add(b); return b;
}

/* ============ templos ============ */
const mGlyph = lam(0xffffff, { map: glyphTex('#c9bf9c', '#7a6a48', 7) });
const mStucco = lam(0xb6553f);
function buildPyramid(s) {
  const g = new THREE.Group(); g.position.set(s.x, 0, s.z);
  const L = new Lote();
  for (let k = 0; k < s.tiers; k++) {
    const half = s.half0 - k * s.shrink, hh = (k + 1) * s.tierH, m = mStone[k % 3];
    const top = Math.min(half, s.halfTop);
    const hgt = hh + 3, cy = (hh - 3) / 2;
    const sideW = half - s.w;
    L.box(sideW, hgt, half * 2, -(s.w + sideW / 2), cy, 0, m);
    L.box(sideW, hgt, half * 2, (s.w + sideW / 2), cy, 0, m);
    const zc0 = -half, zc1 = top;
    L.box(s.w * 2, hgt, zc1 - zc0, 0, cy, (zc0 + zc1) / 2, m);
    L.box(half * 2 + 0.12, 0.14, half * 2 + 0.12, 0, hh - 0.07, 0, mStone[(k + 1) % 3]);   // ceja de cada grada
    if (k < s.tiers - 1) for (let j = 0; j < 9; j++) {
      const side = Math.floor(rng() * 4), t = rr(-half + 1, half - 1), w = rr(1.2, 3.2), ring = rr(0.15, 0.85) * s.shrink;
      const horiz = side < 2, sg = side % 2 ? 1 : -1;
      if (sg > 0 && Math.abs(t) < s.w + 0.3) continue;
      const px = horiz ? t : sg * (half - ring), pz = horiz ? sg * (half - ring) : t;
      L.box(horiz ? w : 0.5, 0.06, horiz ? 0.5 : w, px, hh + 0.03, pz, mMoss);
    }
  }
  for (let i = 0; i < s.n; i++) {
    const hh = (i + 1) * s.rise;
    L.box(s.w * 2, hh + 3, s.tread, 0, (hh - 3) / 2, s.half0 - (i + 0.5) * s.tread, mStair);
  }
  // alfardas (bordes de la escalinata)
  for (const sx of [-1, 1]) for (let i = 0; i < s.n; i += 2) {
    const hh = (i + 1) * s.rise;
    L.box(0.3, 0.3, s.tread * 2, sx * (s.w + 0.15), hh + 0.15, s.half0 - (i + 1) * s.tread, mStone[2]);
  }
  // templo superior con tablero de glifos, friso rojo y cresteria calada
  const bw = s.bhx * 2, bd = s.bhz * 2, y0 = s.topH;
  L.box(bw, s.bh, bd, 0, y0 + s.bh / 2, s.bcz, mStone[2]);
  L.box(bw + 0.2, 0.35, bd + 0.2, 0, y0 + s.bh - 0.5, s.bcz, mStucco);
  L.box(bw + 0.9, 0.45, bd + 0.9, 0, y0 + s.bh + 0.22, s.bcz, mRoof);
  const cw = bw * 0.8, ch = s.bh * 0.65, cy = y0 + s.bh + 0.45 + ch / 2;
  for (let i = 0; i < 5; i++) L.box(cw / 9, ch, 0.5, -cw / 2 + cw / 9 * (i * 2 + 0.5), cy, s.bcz, mStone[0]);
  L.box(cw, 0.3, 0.5, 0, cy - ch / 2 + 0.15, s.bcz, mStone[0]); L.box(cw, 0.3, 0.5, 0, cy + ch / 2 - 0.15, s.bcz, mStone[0]);
  L.box(cw, 0.25, 0.5, 0, cy, s.bcz, mStone[0]);
  const nd = s.big ? 3 : 1;
  for (let i = 0; i < nd; i++) L.box(1.2, 2.0, 0.12, (i - (nd - 1) / 2) * 2.3, y0 + 1.0, s.bcz + s.bhz + 0.03, mDoor);
  for (let i = 0; i < nd + 1; i++) {
    const x = (i - nd / 2) * 2.3;
    if (Math.abs(x) < bw / 2 - 0.3) L.box(0.55, 1.35, 0.06, x, y0 + 1.25, s.bcz + s.bhz + 0.04, mGlyph);
  }
  L.build(g);
  scene.add(g);
}
PYRS.forEach(buildPyramid);

// palacio con galeria
{
  const g = new THREE.Group(); g.position.set(PAL.x, 0, PAL.z);
  const L = new Lote();
  L.box(PAL.hx * 2, PAL.h + 3, PAL.hz * 2, 0, (PAL.h - 3) / 2, 0, mStone[1]);
  for (let i = 0; i < 3; i++) { const hh = (2 - i) * 0.4; L.box(5, hh + 3, 0.55, 0, (hh - 3) / 2, PAL.hz + 0.275 + i * 0.55, mStair); }
  L.box(PAL.hx * 2, 3, 0.8, 0, PAL.h + 1.5, -PAL.hz + 0.45, mStone[0]);
  L.box(4, 7, 4, -PAL.hx + 2.5, PAL.h + 3.5, -PAL.hz + 2.5, mStone[2]);
  L.box(5, 0.5, 5, -PAL.hx + 2.5, PAL.h + 7.25, -PAL.hz + 2.5, mRoof);
  for (const yy of [2.6, 5]) for (const sx of [-1, 1]) L.box(0.9, 1.2, 0.1, -PAL.hx + 2.5 + sx * 1.0, PAL.h + yy, -PAL.hz + 4.52, mDoor);   // ventanas de la torre
  L.box(PAL.hx * 2, 0.35, 10.8, 0, PAL.h + 3.2 + 0.17, 0.3, mRoof);
  L.box(PAL.hx * 2 + 0.1, 0.4, 0.3, 0, PAL.h + 2.95, PAL.hz - 0.2, mStucco);
  for (let i = 0; i < 6; i++) L.box(1.1, 1.4, 0.06, -7.5 + i * 3, PAL.h + 1.6, -PAL.hz + 0.87, mGlyph);
  const pg = new THREE.CylinderGeometry(0.45, 0.5, 3, 10);
  for (const lx of [-8, -5.5, -3, 3, 5.5, 8]) {
    L.add(pg, mStone[0], lx, PAL.h + 1.5, PAL.hz - 1.0);
    OBST.push({ x: PAL.x + lx, z: PAL.z + PAL.hz - 1.0, r: 0.55, y0: PAL.h, y1: PAL.h + 3 });
  }
  L.build(g);
  scene.add(g);
}

/* ============ selva: arboles, palmas, lianas, arbustos, helechos, rocas ============ */
const nearStruct = (x, z, pad) => PYRS.some(s => Math.hypot(x - s.x, z - s.z) < s.half0 * 1.42 + pad) || Math.hypot(x - PAL.x, z - PAL.z) < 16 + pad;
const nearRiver = (x, z, w) => (z > CLIFF_Z - 2 ? Math.abs(z) < 74 : x > PLAT_X - 2) && Math.abs(x - riverX(z)) < w;
const nearStation = (x, z, pad) => x > -67 - pad && x < -37 + pad && (Math.abs(z) < 64 || Math.abs(x - TRK_X) < 8 + pad);
const nearFalls = (x, z, pad) => Math.hypot(x - POOL.x, z - POOL.z) < POOL.r + 3 + pad || (Math.abs(z - CLIFF_Z) < 3 + pad && x > PLAT_X - 3) || (x > STAIRS.x0 - 2 - pad && x < STAIRS.x1 + 2 + pad && z > CLIFF_Z - 2 && z < STAIRS.z1 + 2);
const nearPaths = (x, z) => Math.abs(z - BR.z) < 3 && x > BR.x0 - 3 && x < BR.x1 + 3;
const wet = (x, z) => waterY(x, z) > baseH(x, z) - 0.05;
const blockedSpot = (x, z, pad) => nearStruct(x, z, pad) || nearStation(x, z, pad) || nearFalls(x, z, pad) || nearPaths(x, z) || wet(x, z);
const greens = [0x2f8a3c, 0x287a38, 0x3a9a45, 0x1f6b34, 0x4aa84c];
const TREES = [];
{
  for (let tries = 0; TREES.length < 270 && tries < 8000; tries++) {
    const x = rr(-72, 72), z = rr(-72, 72);
    if (Math.hypot(x - PC.x, z - PC.z) < 38 || blockedSpot(x, z, 4) || nearRiver(x, z, 9)) continue;
    if (TREES.some(t => Math.hypot(t.x - x, t.z - z) < 3.4)) continue;
    TREES.push({ x, z, h: rr(11, 19), r: rr(0.7, 1.1) });
  }
  const m4 = new THREE.Matrix4(), q = new THREE.Quaternion(), sc = new THREE.Vector3(), ps = new THREE.Vector3(), c = new THREE.Color(), eu = new THREE.Euler();
  const trunks = new THREE.InstancedMesh(new THREE.CylinderGeometry(0.55, 1.0, 1, 7), lam(0xffffff), TREES.length);
  const roots = new THREE.InstancedMesh(new THREE.ConeGeometry(0.5, 1, 4), lam(0xffffff), TREES.length * 4);
  const cans = new THREE.InstancedMesh(new THREE.IcosahedronGeometry(1, 1), lam(0xffffff, { flatShading: true }), TREES.length * 4);
  const vineG = new THREE.CylinderGeometry(0.05, 0.05, 1, 4); vineG.translate(0, -0.5, 0);
  const vines = new THREE.InstancedMesh(vineG, lam(0x2f5f2a), TREES.length * 2);
  let ci = 0, ri = 0, vi = 0;
  TREES.forEach((t, i) => {
    const gy = baseH(t.x, t.z);
    m4.compose(ps.set(t.x, gy + t.h / 2, t.z), q.identity(), sc.set(t.r, t.h, t.r));
    trunks.setMatrixAt(i, m4); trunks.setColorAt(i, c.setHex(0x6d4c32).offsetHSL(0, 0, rr(-0.04, 0.05)));
    OBST.push({ x: t.x, z: t.z, r: t.r * 0.9 + 0.1, y0: -99, y1: 999 });
    for (let k = 0; k < 4; k++) {                                       // raices tabulares
      const a = k * 1.57 + rr(-0.3, 0.3);
      m4.compose(ps.set(t.x + Math.cos(a) * t.r * 0.9, gy + 0.6, t.z + Math.sin(a) * t.r * 0.9), q.setFromEuler(eu.set(Math.sin(a) * 0.5, -a, -Math.cos(a) * 0.5)), sc.set(0.5, 1.6, 1.3));
      roots.setMatrixAt(ri, m4); roots.setColorAt(ri++, c.setHex(0x5e412b));
    }
    for (let k = 0; k < 4; k++) {
      const a = rng() * 6.28, rd = k === 0 ? 0 : rr(2, 4.2), rs = rr(3.4, 5.4);
      m4.compose(ps.set(t.x + Math.cos(a) * rd, gy + t.h + rr(-1.2, 1.6), t.z + Math.sin(a) * rd), q.identity(), sc.set(rs, rs * rr(0.6, 0.8), rs));
      cans.setMatrixAt(ci, m4); cans.setColorAt(ci, c.setHex(pick(greens))); ci++;
    }
    for (let k = 0; k < 2; k++) {                                       // lianas colgando de la copa
      if (rng() < 0.35) continue;
      const a = rng() * 6.28, rd = rr(1.5, 3.2), len = rr(4, 9);
      m4.compose(ps.set(t.x + Math.cos(a) * rd, gy + t.h - 1.2, t.z + Math.sin(a) * rd), q.setFromEuler(eu.set(rr(-0.08, 0.08), 0, rr(-0.08, 0.08))), sc.set(1, len, 1));
      vines.setMatrixAt(vi++, m4);
    }
  });
  roots.count = ri; vines.count = vi;
  trunks.castShadow = cans.castShadow = roots.castShadow = true;
  scene.add(trunks, cans, roots, vines);

  // palmas en las orillas
  const palms = [];
  for (let i = 0; palms.length < 30 && i < 4000; i++) {
    const z = rr(-50, 66), side = rng() < 0.5 ? -1 : 1, x = riverX(z) + side * rr(9.5, 13);
    if (x > 74 || blockedSpot(x, z, 1) || palms.some(p => Math.hypot(p.x - x, p.z - z) < 4)) continue;
    palms.push({ x, z, h: rr(6, 9), lean: rr(0.1, 0.3) * -side, rot: rng() * 6 });
  }
  const pT = new THREE.InstancedMesh(new THREE.CylinderGeometry(0.22, 0.32, 1, 6), lam(0x8a6a45), palms.length * 3);
  const frG = new THREE.ConeGeometry(0.55, 1, 4); frG.translate(0, 0.5, 0);
  const pF = new THREE.InstancedMesh(frG, lam(0xffffff, { flatShading: true }), palms.length * 9);
  let ti = 0, fi = 0;
  for (const p of palms) {
    const gy = baseH(p.x, p.z);
    let x = p.x, y = gy, z = p.z;
    for (let k = 0; k < 3; k++) {                                        // tronco curvo en 3 tramos
      const tilt = p.lean * (k + 1), seg = p.h / 3;
      const dx = Math.sin(tilt) * seg;
      m4.compose(ps.set(x + dx / 2, y + seg / 2, z), q.setFromEuler(eu.set(0, 0, -tilt)), sc.set(1, seg * 1.05, 1));
      pT.setMatrixAt(ti++, m4); x += dx; y += Math.cos(tilt) * seg;
    }
    OBST.push({ x: p.x, z: p.z, r: 0.45, y0: -99, y1: 999 });
    for (let k = 0; k < 9; k++) {
      const a = p.rot + k * 0.7;
      m4.compose(ps.set(x, y, z), q.setFromEuler(eu.set(Math.cos(a) * 1.15, 0, Math.sin(a) * -1.15, 'XZY')), sc.set(1, rr(3.2, 4.2), 0.18));
      pF.setMatrixAt(fi, m4); pF.setColorAt(fi++, c.setHex(pick([0x3c9a3e, 0x4caf47, 0x2f8a3c])));
    }
  }
  pT.castShadow = pF.castShadow = true; scene.add(pT, pF);

  // arbustos
  const nB = 340, bushes = new THREE.InstancedMesh(new THREE.IcosahedronGeometry(1, 0), lam(0xffffff, { flatShading: true }), nB);
  let nb = 0;
  for (let i = 0; nb < nB && i < 5000; i++) {
    const x = rr(-74, 74), z = rr(-74, 74);
    if (blockedSpot(x, z, 1) || nearRiver(x, z, 4)) continue;
    const s = rr(0.45, 1.1);
    m4.compose(ps.set(x, H(x, z) + s * 0.3, z), q.setFromEuler(eu.set(0, rng() * 6, 0)), sc.set(s * 1.3, s * 0.75, s * 1.3));
    bushes.setMatrixAt(nb, m4); bushes.setColorAt(nb, c.setHex(pick(greens)).offsetHSL(0, 0, rr(-0.03, 0.04))); nb++;
  }
  bushes.count = nb; bushes.castShadow = true; scene.add(bushes);

  // helechos (abanicos de hojas)
  const fernG = new THREE.ConeGeometry(0.16, 1, 3); fernG.translate(0, 0.5, 0);
  const nFern = 170, ferns = new THREE.InstancedMesh(fernG, lam(0xffffff, { flatShading: true }), nFern * 7);
  let nf = 0;
  for (let i = 0, k = 0; k < nFern && i < 5000; i++) {
    const x = rr(-72, 72), z = rr(-72, 72);
    if (Math.hypot(x - PC.x, z - PC.z) < 30 || blockedSpot(x, z, 0.5) || nearRiver(x, z, 4)) continue;
    const y = H(x, z), col = pick([0x3f9a45, 0x4aa84c, 0x5bb84f]); k++;
    for (let j = 0; j < 7; j++) {
      const a = j * 0.9 + rr(-0.2, 0.2);
      m4.compose(ps.set(x, y, z), q.setFromEuler(eu.set(Math.cos(a) * 1.0, 0, -Math.sin(a) * 1.0, 'XZY')), sc.set(1, rr(0.9, 1.5), 0.25));
      ferns.setMatrixAt(nf, m4); ferns.setColorAt(nf++, c.setHex(col));
    }
  }
  ferns.count = nf; scene.add(ferns);

  // pasto y flores
  const tG = new THREE.ConeGeometry(0.11, 0.65, 4); tG.translate(0, 0.32, 0);
  const nT = 1300, tufts = new THREE.InstancedMesh(tG, lam(0xffffff), nT);
  let nt = 0;
  for (let i = 0; nt < nT && i < 10000; i++) {
    const x = rr(-62, 62), z = rr(-62, 62);
    if (nearStruct(x, z, -3) || nearStation(x, z, -2) || nearRiver(x, z, 4) || wet(x, z) || Math.abs(x) < 1.4 && z > -8) continue;
    m4.compose(ps.set(x, H(x, z), z), q.setFromEuler(eu.set(rr(-0.2, 0.2), rng() * 6, rr(-0.2, 0.2))), sc.set(1, rr(0.6, 1.5), 1));
    tufts.setMatrixAt(nt, m4); tufts.setColorAt(nt, c.setHex(0x4fae45).offsetHSL(rr(-0.03, 0.03), 0, rr(-0.06, 0.08))); nt++;
  }
  tufts.count = nt; scene.add(tufts);
  const nF = 220, flowers = new THREE.InstancedMesh(new THREE.SphereGeometry(0.13, 6, 5), lam(0xffffff), nF);
  const fc = [0xff5e7a, 0xffd23f, 0xffffff, 0xff9a3c, 0xb07cff];
  let nfl = 0;
  for (let i = 0; nfl < nF && i < 5000; i++) {
    const x = rr(-62, 62), z = rr(-62, 62);
    if (nearStruct(x, z, -3) || nearStation(x, z, -2) || nearRiver(x, z, 4) || wet(x, z)) continue;
    m4.compose(ps.set(x, H(x, z) + 0.45, z), q.identity(), sc.set(1, 1, 1));
    flowers.setMatrixAt(nfl, m4); flowers.setColorAt(nfl, c.setHex(pick(fc))); nfl++;
  }
  flowers.count = nfl; scene.add(flowers);

  // rocas sueltas y del acantilado
  const rocks = [];
  for (let i = 0; rocks.length < 70 && i < 3000; i++) {
    const x = rr(-72, 72), z = rr(-72, 72);
    if (Math.hypot(x - PC.x, z - PC.z) < 30 || blockedSpot(x, z, 1)) continue;
    rocks.push([x, baseH(x, z) + 0.1, z, rr(0.4, 1.2)]);
  }
  for (let x = PLAT_X + 0.8; x < 77; x += 2.1) {                         // cara sur del acantilado
    if (Math.abs(x - FALL_X) < 4.6 || (x > STAIRS.x0 - 1 && x < STAIRS.x1 + 0.8)) continue;
    for (let k = 0; k < 4; k++) rocks.push([x + rr(-0.4, 0.4), k * 2.6 + rr(0, 0.6) + (k === 0 ? baseH(x, CLIFF_Z + 1.2) : 0), CLIFF_Z + rr(0.1, 0.8), rr(1.5, 2.2)]);
    OBST.push({ x, z: CLIFF_Z + 1.0, r: 1.2, y0: -99, y1: 3 });
  }
  for (let z = CLIFF_Z - 1; z > -80; z -= 2.2) for (let k = 0; k < 4; k++) rocks.push([PLAT_X + rr(0.2, 0.9), k * 2.6 + rr(0, 0.6), z + rr(-0.4, 0.4), rr(1.5, 2.2)]);
  for (const sx of [-1, 1]) for (let k = 0; k < 3; k++) rocks.push([FALL_X + sx * rr(4.2, 5.4), k * 2.9 + 0.5, CLIFF_Z + rr(0.3, 1.0), rr(1.6, 2.3)]);
  for (let i = 0; i < 10; i++) { const a = rng() * 6.28, rd = POOL.r + rr(0.5, 2.5); rocks.push([POOL.x + Math.cos(a) * rd, WL + rr(-0.3, 0.2), POOL.z + Math.sin(a) * rd, rr(0.7, 1.4)]); }
  for (let i = 0; i < 10; i++) { const z = rr(-40, 60); if (Math.abs(z - BR.z) < 4 || Math.abs(z - 2) < 4) continue; rocks.push([riverX(z) + rr(-4, 4), WL - rr(0.1, 0.5), z, rr(0.5, 1.1)]); }
  const rk = new THREE.InstancedMesh(new THREE.DodecahedronGeometry(1, 0), mRock, rocks.length);
  rocks.forEach(([x, y, z, s], i) => { m4.compose(ps.set(x, y, z), q.setFromEuler(eu.set(rng() * 3, rng() * 3, rng() * 3)), sc.set(s, s * rr(0.6, 0.9), s)); rk.setMatrixAt(i, m4); rk.setColorAt(i, c.setHex(0x8a7f6c).offsetHSL(0, rr(-0.05, 0.05), rr(-0.06, 0.06))); });
  rk.castShadow = rk.receiveShadow = true; scene.add(rk);

  // nenufares y carrizos
  const pads = [];
  for (let i = 0; pads.length < 60 && i < 4000; i++) {
    const z = rr(-50, 64), x = riverX(z) + (rng() < 0.5 ? -1 : 1) * rr(2.5, 5.5);
    const d = WL - baseH(x, z);
    if (d < 0.3 || Math.abs(z - BR.z) < 3 || Math.abs(z - 2) < 3 || Math.hypot(x - FALL_X, z - FALL_Z - 2) < 6) continue;
    pads.push([x, z]);
  }
  const pg = new THREE.CircleGeometry(1, 10, 0.4, Math.PI * 2 - 0.4); pg.rotateX(-Math.PI / 2);
  const lp = new THREE.InstancedMesh(pg, lam(0x3f9a45, { side: THREE.DoubleSide }), pads.length);
  const lf = new THREE.InstancedMesh(new THREE.SphereGeometry(0.12, 6, 4), lam(0xffffff), pads.length);
  let nlf = 0;
  pads.forEach(([x, z], i) => {
    const s = rr(0.35, 0.65);
    m4.compose(ps.set(x, WL + 0.02, z), q.setFromEuler(eu.set(0, rng() * 6, 0)), sc.set(s, 1, s)); lp.setMatrixAt(i, m4); lp.setColorAt(i, c.setHex(0x3f9a45).offsetHSL(0, 0, rr(-0.05, 0.05)));
    if (rng() < 0.4) { m4.compose(ps.set(x + 0.1, WL + 0.1, z), q.identity(), sc.set(1, 0.7, 1)); lf.setMatrixAt(nlf, m4); lf.setColorAt(nlf++, c.setHex(pick([0xff9ec4, 0xffffff, 0xffe066]))); }
  });
  lf.count = nlf; scene.add(lp, lf);
  const reedG = new THREE.ConeGeometry(0.05, 1.6, 3); reedG.translate(0, 0.8, 0);
  const nR = 420, reeds = new THREE.InstancedMesh(reedG, lam(0xffffff), nR);
  let nr = 0;
  for (let i = 0; nr < nR && i < 9000; i++) {
    const z = rr(-55, 66), x = riverX(z) + (rng() < 0.5 ? -1 : 1) * rr(4.5, 8.5);
    const h = baseH(x, z);
    if (h < WL - 0.4 || h > WL + 0.6 || Math.abs(z - BR.z) < 2.5 || Math.abs(z - 2) < 2 || nearFalls(x, z, -2)) continue;
    m4.compose(ps.set(x, h, z), q.setFromEuler(eu.set(rr(-0.25, 0.25), 0, rr(-0.25, 0.25))), sc.set(1, rr(0.6, 1.3), 1));
    reeds.setMatrixAt(nr, m4); reeds.setColorAt(nr++, c.setHex(pick([0x6f9a3a, 0x86a845, 0x5b8a34])));
  }
  reeds.count = nr; scene.add(reeds);
}

/* ============ caminos, estelas, ruinas, escalinata, piedras y puente ============ */
{
  const L = new Lote();
  const mPath = lam(0xb9af94);
  for (let z = 14; z > -7.5; z -= 1.35) L.box(1.7, 0.08, 1.15, rr(-0.12, 0.12), 0.04, z, mPath, rr(-0.08, 0.08));
  // sendero de la plaza a la estacion
  const pts = [[-1.5, 4], [-14, 7], [-28, 9.2], [-40, 10], [-45.2, 10.3]];
  for (let i = 0; i < pts.length - 1; i++) {
    const [ax, az] = pts[i], [bx, bz] = pts[i + 1], len = Math.hypot(bx - ax, bz - az), n = Math.ceil(len / 1.35);
    for (let k = 0; k < n; k++) {
      const t = k / n, x = lerp(ax, bx, t) + rr(-0.15, 0.15), z = lerp(az, bz, t) + rr(-0.15, 0.15);
      L.box(1.15, 0.1, 1.6, x, H(x, z) + 0.04, z, mPath, Math.atan2(bx - ax, bz - az) + Math.PI / 2 + rr(-0.1, 0.1));
    }
  }
  // sendero de la plaza a la cascada
  for (let k = 0; k < 40; k++) {
    const t = k / 39, x = lerp(14, STAIRS.x0 + 1.5, t) + Math.sin(t * 5) * 2, z = lerp(-36, STAIRS.z1 + 1.5, t);
    if (nearStruct(x, z, -4)) continue;
    L.box(1.1, 0.1, 1.5, x, baseH(x, z) + 0.04, z, mPath, Math.atan2(STAIRS.x0 - 14, STAIRS.z1 + 36) + rr(-0.15, 0.15));
  }
  // escalinata a la meseta (con alfardas)
  const sx = (STAIRS.x0 + STAIRS.x1) / 2, sw = STAIRS.x1 - STAIRS.x0;
  for (let i = 0; i < 16; i++) {
    const hh = Math.min(PLAT_H, (i + 1) * STAIRS.rise);
    L.box(sw, hh + 4, STAIRS.tread, sx, (hh - 4) / 2, STAIRS.z1 - (i + 0.5) * STAIRS.tread, mStair);
    for (const s of [-1, 1]) L.box(0.4, hh + 4.5, STAIRS.tread, sx + s * (sw / 2 + 0.2), (hh + 0.5 - 4) / 2, STAIRS.z1 - (i + 0.5) * STAIRS.tread, mStone[1]);
  }
  // piedras del vado
  const sg = new THREE.CylinderGeometry(1, 1.1, 1, 9);
  for (const s of STONES) L.add(sg, mRock, s.x, s.top - 2, s.z, 0, rng(), 0, s.r, 4, s.r);
  // puente de madera
  const mWood = lam(0x8a5a32), mWood2 = lam(0x6b4325);
  const N = 26;
  for (let i = 0; i < N; i++) {
    const xa = lerp(BR.x0, BR.x1, i / N), xb = lerp(BR.x0, BR.x1, (i + 1) / N), ya = bridgeDeck(xa), yb = bridgeDeck(xb);
    const ang = Math.atan2(yb - ya, xb - xa), len = Math.hypot(xb - xa, yb - ya);
    L.box(len + 0.04, 0.16, BR.w * 2 + 0.2, (xa + xb) / 2, (ya + yb) / 2 - 0.08, BR.z, i % 2 ? mWood : mWood2, 0, 0, ang);
    for (const s of [-1, 1]) {
      L.box(len + 0.02, 0.1, 0.1, (xa + xb) / 2, (ya + yb) / 2 + 0.95, BR.z + s * (BR.w + 0.05), mWood2, 0, 0, ang);
      if (i % 3 === 0) L.box(0.14, 1.0, 0.14, xa, ya + 0.45, BR.z + s * (BR.w + 0.05), mWood2);
    }
    if (i % 6 === 3) for (const s of [-1, 1]) L.box(0.3, 4, 0.3, xa, ya - 2.1, BR.z + s * (BR.w - 0.2), mWood2);
  }
  const tA = 0.12, tB = 0.88;
  for (const s of [-1, 1]) RECTS.push({ x0: lerp(BR.x0, BR.x1, tA), x1: lerp(BR.x0, BR.x1, tB), z0: BR.z + s * (BR.w + 0.05) - 0.06, z1: BR.z + s * (BR.w + 0.05) + 0.06, y0: 0.6, y1: 6 });
  // estelas con glifos alrededor de la plaza
  const stelaMats = [0, 1, 2].map(i => lam(0xffffff, { map: glyphTex(['#bdb08c', '#c4b894', '#b3a684'][i], '#6a5a3c', 11 + i * 7) }));
  for (const [x, z, ry] of [[-9, 0, 0.3], [9, 0, -0.3], [-20, -10, 0.9], [20, -10, -0.9], [14, 14, -0.5], [-24, 12, 0.6]]) {
    const y = H(x, z), m = pick(stelaMats);
    L.add(BOXG, m, x, y + 1.6, z, 0, ry, 0, 1.2, 3.2, 0.5);
    L.box(1.6, 0.4, 1.0, x, y + 0.2, z, mStone[1], ry);
    OBST.push({ x, z, r: 0.75, y0: -99, y1: y + 3.2 });
  }
  // ruinas: muros caidos y tambores de columna con musgo
  const cyl = new THREE.CylinderGeometry(0.5, 0.5, 1, 10);
  for (let i = 0, n = 0; n < 16 && i < 800; i++) {
    const x = rr(-60, 60), z = rr(-60, 60), dp = Math.hypot(x - PC.x, z - PC.z);
    if (dp < 26 || dp > 55 || blockedSpot(x, z, 2) || nearRiver(x, z, 9)) continue;
    const y = baseH(x, z); n++;
    if (rng() < 0.5) {
      const w = rr(2, 4), h = rr(0.8, 1.8), ry = rng() * 3;
      L.box(w, h, 0.8, x, y + h / 2 - 0.1, z, pick(mStone), ry);
      L.box(w * 0.7, 0.1, 0.8, x, y + h, z, mMoss, ry);
      for (let k = 0; k < 3; k++) L.box(rr(0.4, 0.8), rr(0.3, 0.5), rr(0.4, 0.7), x + rr(-1.8, 1.8), y + 0.15, z + rr(-1.2, 1.2), pick(mStone), rng() * 3);
      OBST.push({ x, z, r: w * 0.35, y0: -99, y1: y + h });
    } else {
      for (let k = 0; k < 3; k++) L.add(cyl, pick(mStone), x + k * 1.05 * Math.cos(i), y + 0.45, z + k * 1.05 * Math.sin(i), 0, -i, Math.PI / 2, 0.9, 1.0, 0.9);
    }
  }
  L.build(scene);
  // mirador en la meseta
  const g = new THREE.Group(); scene.add(g);
  const L2 = new Lote(), mx = 50, mz = -62, my = baseH(mx, mz);
  L2.box(5, 0.3, 4, mx, my + 0.15, mz, mStone[2]);
  for (const [dx, dz] of [[-2.3, -1.8], [2.3, -1.8], [-2.3, 1.8], [2.3, 1.8]]) { L2.box(0.25, 3, 0.25, mx + dx, my + 1.5, mz + dz, mWood2); OBST.push({ x: mx + dx, z: mz + dz, r: 0.25, y0: -99, y1: 999 }); }
  L2.box(5.8, 0.25, 4.8, mx, my + 3.1, mz, lam(0xc9a25a));
  L2.add(new THREE.ConeGeometry(4, 1.2, 4), lam(0xb08a46), mx, my + 3.8, mz, 0, Math.PI / 4, 0, 1, 1, 0.85);
  L2.build(g);
}

/* ============ estacion del Tren Maya ============ */
const departBoard = { tex: null, ctx: null, last: -1 };
{
  const g = new THREE.Group(); scene.add(g);
  const L = new Lote();
  const mConc = lam(0xd9d4c7), mConc2 = lam(0xc9c3b4), mYellow = lam(0xf2c230), mMetal = std(0x2d5b4a, { metalness: 0.6, roughness: 0.4 });
  const mWoodS = lam(0xb07a45), mCream = lam(0xeee3c8), mStoneBase = lam(0x9e927a);
  const mGlassS = new THREE.MeshStandardMaterial({ color: 0x2c5866, transparent: true, opacity: 0.55, roughness: 0.05, metalness: 0.3 });
  const mLamp = new THREE.MeshBasicMaterial({ color: 0xfff4cf });
  // via: balasto, durmientes y rieles, hasta dentro de los tuneles
  L.box(4.2, 0.6, 250, TRK_X, -0.05, 0, lam(0x8c8579));
  const slG = new THREE.BoxGeometry(2.6, 0.14, 0.32);
  const mSleep = lam(0x9a968c);
  for (let z = -124; z <= 124; z += 0.75) L.add(slG, mSleep, TRK_X, 0.32, z);
  const mRail = std(0x8d8f93, { metalness: 0.8, roughness: 0.35 });
  for (const s of [-0.9, 0.9]) { L.box(0.1, 0.16, 250, TRK_X + s, 0.47, 0, mRail); L.box(0.22, 0.04, 250, TRK_X + s, 0.4, 0, mRail); }
  // anden
  const pw = ST.px1 - ST.px0, pcx = (ST.px0 + ST.px1) / 2, pcz = (ST.z0 + ST.z1) / 2, pl = ST.z1 - ST.z0;
  L.box(pw, 2, pl, pcx, ST.ph - 1, pcz, mConc);
  L.box(0.4, 0.012, pl, ST.px0 + 0.55, ST.ph + 0.006, pcz, mYellow);
  L.box(0.25, 0.25, pl, ST.px0 + 0.1, ST.ph - 0.12, pcz, mConc2);
  for (let z = ST.z0 + 1; z < ST.z1; z += 2) L.box(pw - 1.4, 0.01, 0.04, pcx + 0.4, ST.ph + 0.005, z, mConc2);
  // escalon perimetral
  L.box(pw + 1, 0.5, 1, pcx + 0.5, 0.25, ST.z0 - 0.5, mConc2);
  L.box(pw + 1, 0.5, 1, pcx + 0.5, 0.25, ST.z1 + 0.5, mConc2);
  L.box(1, 0.5, pl, ST.px1 + 0.5, 0.25, pcz, mConc2);
  // techumbre: columnas tipo arbol con vigas de madera
  const colG = new THREE.CylinderGeometry(0.22, 0.3, 6.6, 10);
  const branchG = new THREE.CylinderGeometry(0.1, 0.14, 2.6, 6);
  for (let z = 3; z <= 47; z += 6) {
    L.add(colG, mMetal, -51.2, ST.ph + 3.3, z);
    for (const a of [0.7, -0.7]) { L.add(branchG, mMetal, -51.2 + Math.sin(a) * 0.9, ST.ph + 5.5, z, 0, 0, -a); L.add(branchG, mMetal, -51.2, ST.ph + 5.5, z + Math.sin(a) * 0.9, a, 0, 0); }
    L.box(0.5, 0.12, 0.5, -51.2, ST.ph + 2.6, z, mLamp);
    OBST.push({ x: -51.2, z, r: 0.32, y0: -99, y1: 999 });
  }
  L.box(12.4, 0.28, 53, -51.4, ST.ph + 6.75, 25, lam(0xf4f1ea));
  L.box(12.6, 0.5, 0.2, -51.4, ST.ph + 6.6, -1.5, lam(0x8a5a32)); L.box(12.6, 0.5, 0.2, -51.4, ST.ph + 6.6, 51.5, lam(0x8a5a32));
  for (let x = -57.4; x <= -45.4; x += 0.6) L.box(0.12, 0.22, 53, x, ST.ph + 6.5, 25, mWoodS);
  // bancas
  for (const b of BENCHES) {
    L.box(0.64, 0.08, 2.4, b.x, ST.ph + 0.45, b.z, mWoodS);
    L.box(0.08, 0.5, 2.4, b.x + 0.3, ST.ph + 0.72, b.z, mWoodS);
    for (const dz of [-1, 1]) L.box(0.6, 0.45, 0.08, b.x, ST.ph + 0.22, b.z + dz, mMetal);
  }
  // macetas con plantas y botes de basura
  for (const z of [1.5, 18, 32, 48.5]) {
    L.add(new THREE.CylinderGeometry(0.5, 0.4, 0.7, 10), mStoneBase, -47, ST.ph + 0.35, z);
    L.add(new THREE.IcosahedronGeometry(0.75, 0), lam(0x3a9a45, { flatShading: true }), -47, ST.ph + 1.1, z);
    OBST.push({ x: -47, z, r: 0.5, y0: -99, y1: ST.ph + 1.5 });
  }
  for (const z of [9, 43]) L.add(new THREE.CylinderGeometry(0.25, 0.25, 0.8, 10), lam(0x1f6b4a), -49.4, ST.ph + 0.4, z);
  // edificio: zocalo de piedra, muros claros, ventanales, celosia de madera y alero
  const bw = ST.bx1 - ST.bx0, bcx = (ST.bx0 + ST.bx1) / 2, bd = ST.bz1 - ST.bz0, bcz = (ST.bz0 + ST.bz1) / 2;
  L.box(bw, 1.2, bd, bcx, 0.6, bcz, mStoneBase);
  L.box(bw, ST.bh - 1.2, bd, bcx, 1.2 + (ST.bh - 1.2) / 2, bcz, mCream);
  for (const side of [-1, 1]) {
    const fx = side < 0 ? ST.bx0 - 0.03 : ST.bx1 + 0.03;
    for (let z = ST.bz0 + 1.5; z <= ST.bz1 - 1.5; z += 2.5) L.box(0.06, 2.4, 1.9, fx, ST.ph + 1.6 + (side > 0 ? -0.6 : 0), z, mGlassS);
    for (let z = ST.bz0 + 0.3; z <= ST.bz1 - 0.3; z += 0.45) L.box(0.12, 1.1, 0.14, fx + side * 0.08, ST.bh - 0.9, z, mWoodS);
  }
  L.box(bw + 2.4, 0.35, bd + 2, bcx, ST.bh + 0.17, bcz, lam(0x8a5a32));
  // maquinas de boletos
  for (const z of [17, 19]) { L.box(0.6, 1.7, 0.8, ST.bx0 - 0.35, ST.ph + 0.85, z, lam(0x1f7a5a)); L.box(0.05, 0.5, 0.5, ST.bx0 - 0.66, ST.ph + 1.25, z, new THREE.MeshBasicMaterial({ color: 0x9ff0d0 })); }
  // tuneles con portal de piedra y luces
  const mTunnel = new THREE.MeshBasicMaterial({ color: 0x1d1a16 }), mTop = lam(0x48703a), mTL = new THREE.MeshBasicMaterial({ color: 0xffd9a0 });
  for (const s of [-1, 1]) {
    const zp = s * 66;
    L.box(4, 8.5, 1.6, TRK_X - 5, 4.25, zp, mStone[1]); L.box(4, 8.5, 1.6, TRK_X + 5, 4.25, zp, mStone[1]);
    L.box(6.2, 2.8, 1.6, TRK_X, 7.1, zp, mStone[1]);
    L.box(14.5, 0.5, 2, TRK_X, 8.7, zp, mStone[2]);
    for (let k = 0; k < 5; k++) L.box(0.9, 0.9, 0.1, TRK_X - 2 + k, 7.1, zp + s * -0.82, mGlyph);
    const zc = s * 94, len = 56;
    L.box(0.5, 6, len, TRK_X - 3.25, 3, zc, mTunnel); L.box(0.5, 6, len, TRK_X + 3.25, 3, zc, mTunnel);
    L.box(7, 0.6, len, TRK_X, 6.1, zc, mTop);
    L.box(7, 0.5, len - 0.2, TRK_X, 5.75, zc, mTunnel);
    L.box(7, 6.5, 0.5, TRK_X, 3, s * 122, mTunnel);
    for (let z = 70; z < 120; z += 7) for (const sx of [-1, 1]) L.box(0.08, 0.25, 0.6, TRK_X + sx * 2.98, 3.6, s * z, mTL);
    RECTS.push({ x0: TRK_X - 3.2, x1: TRK_X + 3.2, z0: zp - 0.3, z1: zp + 0.3, y0: -5, y1: 20, noRide: true });
  }
  L.build(g);
  // letreros
  const sign = (w, h, text, sub, bg, fg) => textTex(w, h, (c, W, Hh) => {
    c.fillStyle = bg; c.fillRect(0, 0, W, Hh);
    c.fillStyle = fg; c.textAlign = 'center'; c.textBaseline = 'middle';
    c.font = `800 ${Hh * (sub ? 0.42 : 0.6)}px Segoe UI, Arial, sans-serif`; c.fillText(text, W / 2, Hh * (sub ? 0.38 : 0.52));
    if (sub) { c.font = `600 ${Hh * 0.2}px Segoe UI, Arial, sans-serif`; c.fillText(sub, W / 2, Hh * 0.78); }
  });
  const plane = (tex, w, h, x, y, z, ry) => { const m = new THREE.Mesh(new THREE.PlaneGeometry(w, h), new THREE.MeshBasicMaterial({ map: tex })); m.position.set(x, y, z); m.rotation.y = ry; g.add(m); return m; };
  const tPal = sign(1024, 256, 'PALENQUE', 'Estación · Tren Maya', '#1f5e46', '#fff6df');
  plane(tPal, 8, 2, ST.bx1 + 0.06, ST.bh - 1.6, bcz, Math.PI / 2);
  plane(tPal, 6, 1.5, ST.bx0 - 0.06, ST.bh + 0.95, bcz, -Math.PI / 2);
  const tAnden = sign(512, 160, 'Andén 1', null, '#14382b', '#ffd75e');
  for (const z of [9, 27, 45]) { plane(tAnden, 1.5, 0.47, -51.2 - 0.33, ST.ph + 3.4, z, -Math.PI / 2); plane(tAnden, 1.5, 0.47, -51.2 + 0.33, ST.ph + 3.4, z, Math.PI / 2); }
  // tablero de salidas (se actualiza)
  departBoard.tex = textTex(512, 192, () => {}); departBoard.ctx = departBoard.tex.userData.canvas.getContext('2d');
  const bm = new THREE.MeshBasicMaterial({ map: departBoard.tex });
  for (const [x, ry] of [[-53.2 - 0.07, -Math.PI / 2], [-53.2 + 0.07, Math.PI / 2]]) { const m = new THREE.Mesh(new THREE.PlaneGeometry(2.8, 1.05), bm); m.position.set(x, ST.ph + 4.4, 24); m.rotation.y = ry; g.add(m); }
  box(0.1, 1.15, 2.9, -53.2, ST.ph + 4.4, 24, lam(0x222222), g);
  box(0.06, 1.9, 0.06, -53.2, ST.ph + 5.85, 23, mMetal, g); box(0.06, 1.9, 0.06, -53.2, ST.ph + 5.85, 25, mMetal, g);
  // letrero en la plaza que apunta a la estacion
  const ts = sign(512, 160, '← Estación', 'Tren Maya', '#7a4f2a', '#fff3d6');
  const px = -9, pz = 7.5, py = H(px, pz);
  box(0.16, 2.6, 0.16, px, py + 1.3, pz, lam(0x6b4325), g);
  const sp = plane(ts, 1.8, 0.56, px, py + 2.3, pz + 0.1, 0); sp.rotation.y = 0.2;
  const sp2 = plane(ts, 1.8, 0.56, px, py + 2.3, pz - 0.1, Math.PI); sp2.rotation.y = Math.PI + 0.2;
  OBST.push({ x: px, z: pz, r: 0.25, y0: -99, y1: 999 });
  const tc = sign(512, 160, 'Cascada →', 'Agua azul', '#7a4f2a', '#fff3d6');
  const qx = 16, qz = -32, qy = H(qx, qz);
  box(0.16, 2.6, 0.16, qx, qy + 1.3, qz, lam(0x6b4325), g);
  plane(tc, 1.8, 0.56, qx, qy + 2.3, qz + 0.1, 0.5); plane(tc, 1.8, 0.56, qx, qy + 2.3, qz - 0.1, Math.PI + 0.5);
  OBST.push({ x: qx, z: qz, r: 0.25, y0: -99, y1: 999 });
}

/* ============ tren ============ */
const train = { g: new THREE.Group(), roofs: [], doors: [], coins: [] };
{
  const mWhite = std(0xf3f4f1, { roughness: 0.3, metalness: 0.15 });
  const mDark = std(0x3b4045, { roughness: 0.5, metalness: 0.3 });
  const mGreen = std(0x0f7a5a, { roughness: 0.35 });
  const mGold = std(0xc8a24a, { roughness: 0.3, metalness: 0.7 });
  const mGlass = new THREE.MeshStandardMaterial({ color: 0x1d3a44, transparent: true, opacity: 0.3, roughness: 0.05, metalness: 0.3, depthWrite: false });
  const mFloor = lam(0x6a737c), mAisle = lam(0x2b8c73), mSeat = lam(0x1f6f8f), mHead = lam(0xe9e2cf), mPole = std(0xd8b23a, { metalness: 0.6, roughness: 0.3 });
  const mCeil = lam(0xeeeeea), mLight = new THREE.MeshBasicMaterial({ color: 0xfffbe8 }), mHead2 = new THREE.MeshBasicMaterial({ color: 0xfff6c8 });
  const mScreen = new THREE.MeshBasicMaterial({ map: textTex(512, 128, (c, w, h) => { c.fillStyle = '#071a14'; c.fillRect(0, 0, w, h); c.fillStyle = '#ffcf4a'; c.font = '700 44px Segoe UI, Arial'; c.textAlign = 'center'; c.fillText('Próxima: Palenque', w / 2, 58); c.fillStyle = '#8ff0c8'; c.font = '600 28px Segoe UI, Arial'; c.fillText('Tren Maya · bienvenido', w / 2, 102); }) });
  const tLogo = textTex(1024, 160, (c, w, h) => { c.clearRect(0, 0, w, h); c.fillStyle = '#0f7a5a'; c.font = 'italic 800 104px Segoe UI, Arial'; c.textAlign = 'center'; c.textBaseline = 'middle'; c.fillText('TREN MAYA', w / 2, h / 2 - 6); c.fillStyle = '#c8a24a'; c.fillRect(w * 0.2, h - 22, w * 0.6, 8); });
  const mLogo = new THREE.MeshBasicMaterial({ map: tLogo, transparent: true });
  const W = TR.w, I = TR.inner, F = TR.floor, RF = TR.roof, CL = TR.L;
  const wheelG = new THREE.CylinderGeometry(0.28, 0.28, 0.14, 14); wheelG.rotateZ(Math.PI / 2);

  function nose(L, Lr, back) {
    const s = new THREE.Shape();
    s.moveTo(0, 0.75); s.lineTo(2.7, 0.75); s.lineTo(3.4, 1.05); s.lineTo(3.4, 1.45); s.lineTo(1.5, 3.4); s.quadraticCurveTo(0.9, RF + 0.35, 0, RF + 0.35); s.lineTo(0, 0.75);
    const geo = new THREE.ExtrudeGeometry(s, { depth: 2 * W - 0.2, bevelEnabled: true, bevelThickness: 0.1, bevelSize: 0.1, bevelSegments: 3, curveSegments: 10 });
    geo.rotateY(Math.PI / 2); geo.translate(-(W - 0.1), 0, 0);
    const k = back ? -1 : 1, z0 = back ? TR.len : 0;
    L.add(geo, mWhite, 0, 0, z0, 0, back ? Math.PI : 0, 0);
    // parabrisas, faros, franja verde y rombo dorado
    const ang = Math.atan2(1.9, 1.95);
    L.box(2 * W - 0.6, 2.5, 0.05, 0, 2.535, z0 - k * 2.565, mGlass, 0, k * ang);
    L.box(2 * W - 0.5, 2.6, 0.04, 0, 2.515, z0 - k * 2.544, mDark, 0, k * ang);
    for (const sx of [-1, 1]) {
      L.box(0.55, 0.16, 0.06, sx * 1.05, 1.2, z0 - k * 3.52, mHead2);
      L.box(0.06, 0.25, 3.2, sx * (W + 0.02), 1.45, z0 - k * 1.65, mGreen);
      L.box(0.05, 0.05, 3.2, sx * (W + 0.03), 1.66, z0 - k * 1.65, mGold);
    }
    L.box(2 * W - 0.3, 0.14, 0.06, 0, 1.45, z0 - k * 3.52, mGreen);
    L.box(0.36, 0.36, 0.05, 0, 1.75, z0 - k * 3.53, mGold, 0, 0, Math.PI / 4);
    L.box(2 * W - 0.2, 0.35, 0.2, 0, 0.62, z0 - k * 3.1, mDark);
  }

  const body = new Lote(), roof = new Lote();
  for (let c = 0; c < TR.cars; c++) {
    const z0 = c * (CL + TR.gap), zc = z0 + CL / 2;
    // bastidor, piso, pasillo
    body.box(2 * W - 0.1, 0.25, CL - 0.1, 0, F - 0.125, zc, mWhite);
    body.box(2 * W - 0.3, 0.22, CL - 0.3, 0, F - 0.35, zc, mDark);
    body.box(2 * I, 0.02, CL - 0.2, 0, F + 0.01, zc, mFloor);
    body.box(0.8, 0.012, CL - 0.4, 0, F + 0.025, zc, mAisle);
    // bogies
    for (const bz of [2.2, CL - 2.2]) {
      body.box(2.2, 0.3, 2.4, 0, 0.75, z0 + bz, mDark);
      for (const sx of [-0.9, 0.9]) for (const dz of [-0.8, 0.8]) body.add(wheelG, mDark, sx, 0.81, z0 + bz + dz);
    }
    // paredes: oeste completa, este con huecos de puerta
    const wallSeg = (sx, za, zb) => {
      const len = zb - za, zm = (za + zb) / 2, x = sx * (W - 0.07);
      if (len <= 0.01) return;
      body.box(0.14, 0.85, len, x, F + 0.425, zm, mWhite);                 // panel bajo
      body.box(0.06, 1.15, len, x, F + 1.425, zm, mGlass);                 // ventanas
      body.box(0.14, RF - F - 2.0, len, x, (F + 2.0 + RF) / 2, zm, mWhite);// panel alto
      body.box(0.04, 0.25, len, sx * (W + 0.01), F + 0.45, zm, mGreen);    // franja verde
      body.box(0.03, 0.05, len, sx * (W + 0.02), F + 0.65, zm, mGold);     // filete dorado
      for (let z = za + 0.9; z < zb - 0.3; z += 1.8) body.box(0.16, 1.15, 0.14, x, F + 1.425, z, mWhite);   // parteluces
    };
    wallSeg(-1, z0, z0 + CL);
    let zs = z0;
    for (const d of DOORS) {
      wallSeg(1, zs, z0 + d - DOOR_HW);
      body.box(0.16, RF - F - 2.3, DOOR_HW * 2, W - 0.07, (F + 2.3 + RF) / 2, z0 + d, mWhite);   // dintel
      body.box(0.16, 0.06, DOOR_HW * 2, W - 0.07, F + 0.03, z0 + d, mDark);                       // umbral
      zs = z0 + d + DOOR_HW;
      for (const sd of [-1, 1]) {                                                                  // puertas corredizas
        const dg = new THREE.Group(); dg.position.set(W - 0.1, 0, z0 + d + sd * DOOR_HW / 2);
        const pB = new Lote();
        pB.box(0.08, 2.3, DOOR_HW, 0, F + 1.15, 0, mWhite);
        pB.box(0.1, 1.0, DOOR_HW * 0.6, 0, F + 1.6, 0, mGlass);
        pB.box(0.1, 0.25, DOOR_HW, 0, F + 0.45, 0, mGreen);
        pB.build(dg, { cast: false });
        train.g.add(dg); train.doors.push({ g: dg, base: dg.position.z, dir: sd });
      }
      body.add(new THREE.CylinderGeometry(0.03, 0.03, RF - F, 8), mPole, I - 0.2, (F + RF) / 2, z0 + d - DOOR_HW - 0.25);
      body.add(new THREE.CylinderGeometry(0.03, 0.03, RF - F, 8), mPole, I - 0.2, (F + RF) / 2, z0 + d + DOOR_HW + 0.25);
    }
    wallSeg(1, zs, z0 + CL);
    // logotipo a los lados
    for (const sx of [-1, 1]) { const zz = z0 + 7; const pm = new THREE.Mesh(new THREE.PlaneGeometry(3.4, 0.53), mLogo); pm.position.set(sx * (W + 0.03), F + 2.35, zz); pm.rotation.y = sx * Math.PI / 2; train.g.add(pm); }
    // muros de los extremos (con paso entre coches)
    for (const [ze, full] of [[z0 + 0.06, c === 0], [z0 + CL - 0.06, c === TR.cars - 1]]) {
      if (full) body.box(2 * W - 0.1, RF - F, 0.12, 0, (F + RF) / 2, ze, mWhite);
      else {
        for (const sx of [-1, 1]) body.box(W - 0.7, RF - F, 0.12, sx * (0.7 + (W - 0.7) / 2), (F + RF) / 2, ze, mWhite);
        body.box(1.4, RF - F - 2.2, 0.12, 0, (F + 2.2 + RF) / 2, ze, mWhite);
      }
      body.box(1.1, 0.3, 0.05, 0, F + 2.35, ze + (ze < zc ? 0.08 : -0.08), mScreen);
    }
    if (c < TR.cars - 1) {                                                // fuelle entre coches
      for (const sx of [-1, 1]) body.box(0.1, 2.25, TR.gap + 0.1, sx * 0.75, F + 1.12, z0 + CL + TR.gap / 2, mDark);
      body.box(1.6, 0.4, TR.gap + 0.1, 0, F - 0.2, z0 + CL + TR.gap / 2, mDark);
      roof.box(1.6, 0.1, TR.gap + 0.1, 0, F + 2.3, z0 + CL + TR.gap / 2, mDark);
    }
    // asientos (pares frente a frente) con cabecera clara
    for (const r of SEAT_ROWS) for (const sx of [-1, 1]) {
      const x = sx * 1.0, z = z0 + r.z, bz = z - r.f * 0.3;
      body.box(0.85, 0.4, 0.5, x, F + 0.2, z, mDark);
      body.box(0.9, 0.12, 0.56, x, F + 0.45, z, mSeat);
      body.box(0.9, 0.75, 0.12, x, F + 0.9, bz, mSeat);
      body.box(0.9, 0.18, 0.13, x, F + 1.2, bz, mHead);
      body.box(0.07, 0.08, 0.4, x - sx * 0.47, F + 0.7, z, mDark);        // descansabrazos
    }
    // portaequipajes y techo interior
    for (const sx of [-1, 1]) { body.box(0.45, 0.04, CL - 1, sx * (I - 0.25), RF - 0.55, zc, mPole); }
    roof.box(2 * I, 0.06, CL - 0.2, 0, RF - 0.03, zc, mCeil);
    roof.box(0.35, 0.03, CL - 1.2, 0, RF - 0.075, zc, mLight);
    roof.box(2 * W + 0.06, 0.22, CL, 0, RF + 0.11, zc, mWhite);
    roof.box(2 * W - 0.5, 0.16, CL - 0.4, 0, RF + 0.3, zc, std(0xdadcdc, { roughness: 0.4 }));
    roof.box(1.4, 0.35, 2.6, 0, RF + 0.55, z0 + 3.4, mDark); roof.box(1.4, 0.35, 2.6, 0, RF + 0.55, z0 + CL - 3.4, mDark);
  }
  nose(body, roof, false); nose(body, roof, true);
  body.build(train.g, { receive: true });
  train.roofs = roof.build(train.g);
  // monedas dentro del tren
  scene.add(train.g);
}

/* ============ fauna: guacamayas y mariposas ============ */
const birds = [], butterflies = [];
{
  const cols = [[0xd8262f, 0x1d5fd6, 0xffcf2a], [0x1d5fd6, 0xffcf2a, 0x2a9a4a], [0xd8262f, 0xffcf2a, 0x1d5fd6]];
  for (let i = 0; i < 8; i++) {
    const [cb, cw, ct] = pick(cols), g = new THREE.Group();
    const L = new Lote();
    L.box(0.26, 0.26, 0.85, 0, 0, 0, lam(cb)); L.box(0.22, 0.22, 0.25, 0, 0.08, -0.5, lam(cb)); L.box(0.08, 0.1, 0.14, 0, 0.02, -0.66, lam(0xf2eadf));
    L.box(0.16, 0.04, 0.7, 0, 0, 0.72, lam(ct), 0, -0.15);
    L.build(g, { receive: false });
    const wings = [];
    for (const sx of [-1, 1]) { const w = new THREE.Group(); w.position.set(sx * 0.12, 0.05, -0.05); const m = new THREE.Mesh(new THREE.BoxGeometry(0.8, 0.03, 0.42), lam(cw)); m.position.x = sx * 0.4; m.castShadow = true; w.add(m); g.add(w); wings.push({ w, sx }); }
    g.scale.setScalar(1.3);
    scene.add(g);
    birds.push({ g, wings, cx: rr(-40, 40), cz: rr(-40, 40), r: rr(18, 40), y: rr(22, 32), sp: rr(0.12, 0.22) * (rng() < 0.5 ? -1 : 1), a: rng() * 6, ph: rng() * 6 });
  }
  const bcol = [0x2f7dff, 0xffc83a, 0xff7a2a, 0x7af0ff, 0xffffff];
  for (let i = 0; butterflies.length < 26 && i < 2000; i++) {
    const x = rr(-55, 55), z = rr(-55, 55);
    if (blockedSpot(x, z, 1) || nearRiver(x, z, 4)) continue;
    const g = new THREE.Group(), m = new THREE.MeshLambertMaterial({ color: pick(bcol), side: THREE.DoubleSide });
    const wings = [];
    for (const sx of [-1, 1]) { const w = new THREE.Group(); const p = new THREE.Mesh(new THREE.PlaneGeometry(0.26, 0.2), m); p.rotation.x = -Math.PI / 2; p.position.x = sx * 0.13; w.add(p); g.add(w); wings.push({ w, sx }); }
    scene.add(g);
    butterflies.push({ g, wings, hx: x, hz: z, hy: H(x, z) + rr(0.6, 1.6), a: rr(0.3, 0.8), b: rr(0.4, 0.9), ph: rng() * 6 });
  }
}
function updateFauna(dt, t) {
  for (const b of birds) {
    b.a += b.sp * dt;
    const x = b.cx + Math.cos(b.a) * b.r, z = b.cz + Math.sin(b.a) * b.r;
    b.g.position.set(x, b.y + Math.sin(t * 0.7 + b.ph) * 1.5, z);
    const vx = -Math.sin(b.a) * b.sp, vz = Math.cos(b.a) * b.sp;
    b.g.rotation.y = Math.atan2(-vx, -vz);
    b.g.rotation.z = -Math.sign(b.sp) * 0.35;
    const f = Math.sin(t * 9 + b.ph) * 0.65;
    for (const w of b.wings) w.w.rotation.z = w.sx * f;
  }
  for (const b of butterflies) {
    const tt = t + b.ph;
    b.g.position.set(b.hx + Math.sin(tt * b.a) * 2 + Math.sin(tt * 1.7) * 0.4, b.hy + Math.sin(tt * 2.3) * 0.35, b.hz + Math.cos(tt * b.b) * 2);
    b.g.rotation.y = tt * b.a + Math.PI / 2;
    const f = Math.sin(tt * 22) * 1.1;
    for (const w of b.wings) w.w.rotation.z = w.sx * f;
  }
}

/* ============ monedas ============ */
const coins = [];
{
  const g = new THREE.CylinderGeometry(0.3, 0.3, 0.08, 20); g.rotateX(Math.PI / 2);
  const m = new THREE.MeshStandardMaterial({ color: 0xffc928, metalness: 0.7, roughness: 0.25, emissive: 0x6a4a00, emissiveIntensity: 0.6 });
  const add = (x, z, dy = 1.0, y = null, parent = scene) => {
    const c = new THREE.Mesh(g, m); c.position.set(x, (y ?? H(x, z)) + dy, z); c.castShadow = true;
    c.userData = { t: 0, taken: false, ph: rng() * 6 }; parent.add(c); coins.push(c);
  };
  [8, 5, 2, -1, -4, -6.5].forEach(z => add(0, z));
  const T = PYRS[0];
  [3, 6, 9, 12, 15].forEach(i => add(T.x, T.z + T.half0 - (i + 0.5) * T.tread, 1.0));
  add(T.x - 4, T.z + 3, 1.0); add(T.x + 4, T.z + 3, 1.0); add(T.x, T.z + 4.8, 1.0);
  for (const s of [PYRS[1], PYRS[2]]) {
    for (const i of [2, s.n - 2]) add(s.x, s.z + s.half0 - (i + 0.5) * s.tread, 1.0);
    add(s.x - s.halfTop * 0.7, s.z + s.halfTop * 0.7, 1.0);
  }
  add(PAL.x, PAL.z + PAL.hz + 1, 1.0); add(PAL.x - 5, PAL.z + 3, 1.0); add(PAL.x + 5, PAL.z + 3, 1.0);
  for (let i = 0, n = 0; n < 6 && i < 3000; i++) {
    const x = rr(-70, 70), z = rr(-70, 70);
    if (blockedSpot(x, z, 2) || nearRiver(x, z, 8) || Math.hypot(x - PC.x, z - PC.z) < 36) continue;
    if (OBST.some(o => Math.hypot(o.x - x, o.z - z) < 3)) continue;
    add(x, z, 1.0); n++;
  }
  // nuevas: cascada, meseta, vado, puente, estacion y dentro del tren
  add(POOL.x - 3, POOL.z + 2, 0.55, WL); add(POOL.x + 3, POOL.z - 1, 0.55, WL); add(FALL_X, FALL_Z + 3.2, 0.55, WL);
  add((STAIRS.x0 + STAIRS.x1) / 2, CLIFF_Z + 0.4, 1.0); add(48, -66, 1.0); add(56, -72, 1.0); add(70, -63, 1.0);
  add(STONES[2].x, STONES[2].z, 1.0); add(STONES[4].x, STONES[4].z, 1.0);
  add(riverX(BR.z), BR.z, 1.0);
  add(-53, 25, 1.0); add(-50, 3, 1.0);
  for (let c = 0; c < TR.cars; c++) add(TRK_X, c * (TR.L + TR.gap) + 7, TR.floor + 1.0, 0, train.g);
  train.g.children.filter(o => coins.includes(o)).forEach(o => { o.position.x = 0; });
}

/* ============ personaje ============ */
const P = { x: 0, y: 0, z: 12, vy: 0, vx: 0, vz: 0, yaw: Math.PI, grounded: true, air: 0, speed: 0, swim: false, riding: false };
let model = null, mixer = null, acts = {}, cur = '', curAct = null, forced = null, nextBlink = 1.5;
const hud = { anim: document.getElementById('anim'), coins: document.getElementById('coins'), load: document.getElementById('carga'), tren: document.getElementById('tren') };

function b64ToBuf(b64) { const s = atob(b64), u = new Uint8Array(s.length); for (let i = 0; i < s.length; i++) u[i] = s.charCodeAt(i); return u.buffer; }
new GLTFLoader().parse(b64ToBuf(window.__GLB_B64), '', gltf => {
  model = gltf.scene; model.scale.setScalar(1.55);
  model.traverse(o => { if (o.isMesh || o.isSkinnedMesh) { o.castShadow = true; o.frustumCulled = false; if (o.material) o.material.roughness = 0.6; } });
  scene.add(model);
  mixer = new THREE.AnimationMixer(model);
  // los parpados solo los mueve Blink; asi parpadea encima de cualquier otra animacion
  gltf.animations.forEach(a => {
    const lid = t => /^lid/i.test(t.name);
    a.tracks = a.tracks.filter(t => a.name === 'Blink' ? lid(t) : !lid(t));
    acts[a.name] = mixer.clipAction(a);
  });
  if (acts.Blink) { acts.Blink.setLoop(THREE.LoopOnce, 1); acts.Blink.clampWhenFinished = false; }
  P.y = H(P.x, P.z);
  play('Idle');
  hud.load.style.display = 'none';
}, err => { hud.load.textContent = 'Error al cargar el modelo: ' + err; });

function play(name) {
  if (name === cur || !acts[name] || name === 'Blink') return;
  const a = acts[name];
  const once = name === 'Jump' && !forced;
  a.reset(); a.enabled = true; a.setEffectiveWeight(1);
  a.setLoop(once ? THREE.LoopOnce : THREE.LoopRepeat, Infinity);
  a.clampWhenFinished = once;
  a.fadeIn(0.2).play();
  if (curAct) curAct.fadeOut(0.2);
  cur = name; curAct = a;
  hud.anim.textContent = name + (forced ? ' (manual)' : '');
  document.querySelectorAll('[data-anim]').forEach(b => b.classList.toggle('on', b.dataset.anim === (forced || null)));
}
function setForced(n) {
  forced = n; cur = '';
  document.querySelectorAll('[data-anim]').forEach(b => b.classList.toggle('on', b.dataset.anim === (n || '')));
}

/* ============ sonido (se activa con la primera tecla) ============ */
let audio = null;
const snd = {};
function initAudio() {
  if (audio) return;
  try { audio = new AudioContext(); } catch (_) { return; }
  const len = audio.sampleRate * 2, buf = audio.createBuffer(1, len, audio.sampleRate), d = buf.getChannelData(0);
  let last = 0;
  for (let i = 0; i < len; i++) { const w = Math.random() * 2 - 1; last = (last + 0.02 * w) / 1.02; d[i] = last * 3.5; }
  const mk = (freq, type) => {
    const src = audio.createBufferSource(); src.buffer = buf; src.loop = true;
    const f = audio.createBiquadFilter(); f.type = type; f.frequency.value = freq;
    const gn = audio.createGain(); gn.gain.value = 0;
    src.connect(f).connect(gn).connect(audio.destination); src.start();
    return gn;
  };
  snd.fall = mk(1200, 'lowpass'); snd.river = mk(900, 'bandpass'); snd.noise = buf;
}
function tone(freqs, dur, type = 'sine', vol = 0.06, delay = 0) {
  if (!audio) return;
  freqs.forEach((f, i) => {
    const o = audio.createOscillator(), g = audio.createGain(), t0 = audio.currentTime + delay + i * dur * 0.9;
    o.type = type; o.frequency.setValueAtTime(f, t0);
    g.gain.setValueAtTime(0.0001, t0); g.gain.exponentialRampToValueAtTime(vol, t0 + 0.02); g.gain.exponentialRampToValueAtTime(0.0001, t0 + dur);
    o.connect(g).connect(audio.destination); o.start(t0); o.stop(t0 + dur + 0.05);
  });
}
function blip() { tone([880, 1320], 0.14, 'square', 0.06); }
function splashSound(power) {
  if (!audio) return;
  const s = audio.createBufferSource(); s.buffer = snd.noise;
  const f = audio.createBiquadFilter(); f.type = 'highpass'; f.frequency.value = 600;
  const g = audio.createGain(), t0 = audio.currentTime;
  g.gain.setValueAtTime(0.25 * power, t0); g.gain.exponentialRampToValueAtTime(0.001, t0 + 0.5);
  s.connect(f).connect(g).connect(audio.destination); s.start(t0); s.stop(t0 + 0.55);
}
function horn(vol) { if (!audio || vol < 0.02) return; for (const f of [311, 392]) { const o = audio.createOscillator(), g = audio.createGain(), t0 = audio.currentTime; o.type = 'sawtooth'; o.frequency.value = f; g.gain.setValueAtTime(0.0001, t0); g.gain.exponentialRampToValueAtTime(0.05 * vol, t0 + 0.05); g.gain.setValueAtTime(0.05 * vol, t0 + 0.8); g.gain.exponentialRampToValueAtTime(0.0001, t0 + 1.1); const lp = audio.createBiquadFilter(); lp.type = 'lowpass'; lp.frequency.value = 1400; o.connect(lp).connect(g).connect(audio.destination); o.start(t0); o.stop(t0 + 1.2); } }
let nextBird = 4;
function updateAudio(dt) {
  if (!audio) return;
  const dF = Math.hypot(P.x - FALL_X, (P.y - 4) * 0.5, P.z - FALL_Z - 2);
  snd.fall.gain.setTargetAtTime(0.55 * Math.pow(clamp(1 - dF / 50, 0, 1), 2), audio.currentTime, 0.3);
  const dR = Math.abs(P.x - riverX(P.z));
  snd.river.gain.setTargetAtTime(0.18 * Math.pow(clamp(1 - dR / 22, 0, 1), 2), audio.currentTime, 0.3);
  nextBird -= dt;
  if (nextBird < 0) { nextBird = rr(3, 8); const b = rr(1800, 2600); tone([b, b * 1.25, b * 1.1], 0.09, 'sine', 0.025); }
}

/* ============ entrada ============ */
const keys = new Set();
const SPOTS = { t: [-53.5, 21, Math.PI / 2], c: [POOL.x - POOL.r - 3.5, POOL.z + 3, -Math.PI / 2] };
addEventListener('keydown', e => {
  if (e.repeat) return;
  const k = e.key.toLowerCase();
  keys.add(k);
  initAudio();
  if (k === '1') setForced('Idle'); else if (k === '2') setForced('Walk'); else if (k === '3') setForced('Run'); else if (k === '4') setForced('Jump'); else if (k === '5') setForced('Swim'); else if (k === '0') setForced(null);
  if (k === ' ') e.preventDefault();
  if (k === 'r') tp(0, 12);
  if (SPOTS[k]) { const [x, z, yaw] = SPOTS[k]; tp(x, z); cam.yaw = yaw; P.yaw = yaw + Math.PI; }
});
addEventListener('keyup', e => keys.delete(e.key.toLowerCase()));
document.querySelectorAll('[data-anim]').forEach(b => b.addEventListener('click', () => setForced(b.dataset.anim || null)));
document.querySelectorAll('[data-spot]').forEach(b => b.addEventListener('click', () => { const [x, z, yaw] = SPOTS[b.dataset.spot]; tp(x, z); cam.yaw = yaw; P.yaw = yaw + Math.PI; b.blur(); }));

const cam = { yaw: 0, pitch: 0.38, dist: 7.5 };
let drag = false;
canvas.addEventListener('pointerdown', e => { drag = true; canvas.setPointerCapture(e.pointerId); initAudio(); });
canvas.addEventListener('pointerup', () => { drag = false; });
canvas.addEventListener('pointermove', e => { if (!drag) return; cam.yaw -= e.movementX * 0.006; cam.pitch = clamp(cam.pitch + e.movementY * 0.005, -0.1, 1.3); });
canvas.addEventListener('wheel', e => { cam.dist = clamp(cam.dist + e.deltaY * 0.01, 3, 18); e.preventDefault(); }, { passive: false });
function resize() { renderer.setSize(innerWidth, innerHeight, false); camera.aspect = innerWidth / innerHeight; camera.updateProjectionMatrix(); }
addEventListener('resize', resize); resize();
function tp(x, z) { P.x = x; P.z = z; P.y = H(x, z); P.vy = 0; P.vx = P.vz = 0; P.swim = false; P.grounded = true; camera.position.set(x, P.y + 4, z + 8); }

/* ============ efectos: salpicaduras y ondas ============ */
const splash = { pts: null, d: [] };
const ripples = [];
{
  const N = 90, g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.BufferAttribute(new Float32Array(N * 3).fill(-999), 3));
  splash.pts = new THREE.Points(g, new THREE.PointsMaterial({ size: 0.22, color: 0xe9fdff, transparent: true, opacity: 0.9, depthWrite: false }));
  splash.pts.frustumCulled = false; scene.add(splash.pts);
  for (let i = 0; i < N; i++) splash.d.push({ life: 0, vx: 0, vy: 0, vz: 0 });
  const rg = new THREE.RingGeometry(0.85, 1, 32); rg.rotateX(-Math.PI / 2);
  for (let i = 0; i < 4; i++) { const m = new THREE.Mesh(rg, new THREE.MeshBasicMaterial({ color: 0xffffff, transparent: true, opacity: 0, depthWrite: false })); m.renderOrder = 6; scene.add(m); ripples.push({ m, t: 9 }); }
}
let rippleI = 0, rippleTimer = 0;
function doSplash(x, y, z, power) {
  let n = Math.floor(25 + 50 * power);
  const p = splash.pts.geometry.attributes.position;
  splash.d.forEach((d, i) => { if (n <= 0 || d.life > 0) return; n--; d.life = rr(0.5, 1); const a = rng() * 6.28, s = rr(1, 3.5) * (0.6 + power); d.vx = Math.cos(a) * s; d.vz = Math.sin(a) * s; d.vy = rr(2.5, 6) * (0.5 + power); p.setXYZ(i, x, y, z); });
  addRipple(x, y, z, 1.6); splashSound(0.4 + power);
}
function addRipple(x, y, z, s) { const r = ripples[rippleI++ % ripples.length]; r.t = 0; r.s = s; r.m.position.set(x, y + 0.02, z); }
function updateFx(dt) {
  const p = splash.pts.geometry.attributes.position;
  splash.d.forEach((d, i) => { if (d.life <= 0) return; d.life -= dt; d.vy -= 14 * dt; p.setXYZ(i, p.getX(i) + d.vx * dt, p.getY(i) + d.vy * dt, p.getZ(i) + d.vz * dt); if (d.life <= 0) p.setXYZ(i, 0, -999, 0); });
  p.needsUpdate = true;
  for (const r of ripples) { r.t += dt; const k = (r.s || 1) * (0.4 + r.t * 1.6); r.m.scale.set(k, 1, k); r.m.material.opacity = Math.max(0, 0.6 - r.t * 0.45); }
}

/* ============ tren: movimiento, puertas y tablero ============ */
function doorBlocked() {
  for (const d of DOORS) for (let c = 0; c < TR.cars; c++) {
    const zc = TR.z + c * (TR.L + TR.gap) + d;
    if (Math.abs(P.z - zc) < DOOR_HW + 0.45 && P.x > TRK_X + TR.inner - 0.5 && P.x < TRK_X + TR.w + 0.5 && P.y < 4) return true;
  }
  return false;
}
function updateTrain(dt) {
  const z0 = TR.z;
  TR.t += dt;
  const near = clamp(1 - Math.hypot(P.x - TRK_X, P.z - TR.z - TR.len / 2) / 90, 0, 1);
  if (TR.state === 'stop') {
    TR.doors = Math.min(1, TR.doors + dt * 1.3);
    if (TR.t > TR_WAIT && !doorBlocked()) { TR.state = 'closing'; TR.t = 0; tone([784, 659, 523], 0.35, 'sine', 0.05 * near + 0.002); }
  } else if (TR.state === 'closing') {
    if (doorBlocked() && TR.doors > 0) { TR.state = 'stop'; TR.t = TR_WAIT - 3; }
    TR.doors = Math.max(0, TR.doors - dt * 0.9);
    if (TR.doors === 0 && TR.t > 1.8) { TR.state = 'go'; TR.t = 0; horn(near); }
  } else if (TR.state === 'go') {
    TR.v = Math.min(14, TR.v + 1.8 * dt); TR.z -= TR.v * dt;
    if (TR.z < -116) { TR.z += 188; TR.state = 'arrive'; }
  } else if (TR.state === 'arrive') {
    const d = TR.z - TR.stopZ;
    TR.v = Math.min(14, Math.sqrt(2 * 1.44 * Math.max(d, 0)));
    TR.z -= Math.max(TR.v, 0.5) * dt;
    if (TR.z <= TR.stopZ) { TR.z = TR.stopZ; TR.v = 0; TR.state = 'stop'; TR.t = 0; horn(near * 0.6); }
  }
  train.g.position.set(TRK_X, 0, TR.z);
  for (const d of train.doors) d.g.position.z = d.base + d.dir * DOOR_HW * 0.95 * TR.doors;
  return TR.z - z0;
}
function trainStatus() {
  if (TR.state === 'stop') return { s: 'En andén', d: `Sale en ${Math.max(0, Math.ceil(TR_WAIT - TR.t))} s` };
  if (TR.state === 'closing') return { s: 'Cerrando puertas', d: 'Aléjate de las puertas' };
  if (TR.state === 'go') return { s: 'Rumbo a la selva', d: 'Regresa en breve' };
  return { s: 'Llegando', d: `Faltan ${Math.max(0, Math.round(TR.z - TR.stopZ))} m` };
}
function drawBoard(t) {
  const sec = Math.floor(t * 2);
  if (sec === departBoard.last) return;
  departBoard.last = sec;
  const c = departBoard.ctx, st = trainStatus();
  c.fillStyle = '#0b0f0d'; c.fillRect(0, 0, 512, 192);
  c.fillStyle = '#ffcf4a'; c.font = '700 34px Segoe UI, Arial'; c.textAlign = 'left'; c.fillText('Tren Maya · Andén 1', 18, 44);
  c.fillStyle = '#8ff0c8'; c.font = '600 30px Segoe UI, Arial'; c.fillText(st.s, 18, 100);
  c.fillStyle = '#ffffff'; c.font = '600 28px Segoe UI, Arial'; c.fillText(st.d, 18, 150);
  departBoard.tex.needsUpdate = true;
  if (hud.tren) hud.tren.textContent = st.s + ' · ' + st.d;
}

/* ============ fisica ============ */
const STEP = 0.72, RAD = 0.5, RR = 0.25, G = 24, JUMP = 8.4, WALK = 3.6, RUN = 7.6, SWIM = 2.6, SWIM_RUN = 3.9;
let trRects = [];
function blockedAt(nx, nz) {
  if (!P.riding && (Math.abs(nx) > LIMITE || Math.abs(nz) > LIMITE)) return true;
  if (H(nx, nz, P.y) - P.y > STEP) return true;
  for (const o of OBST) {
    if (P.y > o.y1 || P.y < o.y0 - 1.5) continue;
    if (Math.hypot(nx - o.x, nz - o.z) < o.r + RAD) return true;
  }
  for (const list of [RECTS, trRects]) for (const r of list) {
    if ((r.noRide && P.riding) || P.y > r.y1 || P.y < r.y0 - 1.5) continue;
    const dx = Math.max(r.x0 - nx, 0, nx - r.x1), dz = Math.max(r.z0 - nz, 0, nz - r.z1);
    if (dx * dx + dz * dz < RR * RR) return true;
  }
  return false;
}
function pushFromTrain() {
  const lx = P.x - TRK_X;
  if (Math.abs(lx) < TR.w + 0.4 && P.z > TR.z - 3.8 && P.z < TR.z + TR.len + 3.8 && P.y < 4.6) {
    P.x = TRK_X + (lx >= 0 ? TR.w + 0.45 : -TR.w - 0.45);
    P.y = Math.max(P.y, H(P.x, P.z));
  }
}
const _cw = new THREE.Vector3();
function pickCoins(t, dt) {
  let n = 0;
  for (const c of coins) {
    const u = c.userData;
    if (u.taken) { u.t += dt; c.scale.setScalar(1 + u.t * 6); c.position.y += 3 * dt; if (u.t > 0.25) c.visible = false; }
    else {
      c.rotation.y = t * 3 + u.ph; c.position.y += Math.sin(t * 3 + u.ph) * 0.0025;
      c.getWorldPosition(_cw);
      if (Math.hypot(_cw.x - P.x, _cw.z - P.z) < 1.2 && Math.abs(_cw.y - (P.y + 0.9)) < 1.8) { u.taken = true; blip(); }
    }
    if (u.taken) n++;
  }
  hud.coins.textContent = n + ' / ' + coins.length + (n === coins.length ? '  ¡selva completa!' : '');
}

/* ============ bucle ============ */
let lastT = performance.now();
const SIM = new URLSearchParams(location.hash.slice(1)).has('sim') || new URLSearchParams(location.hash.slice(1)).has('prueba');
let time = 0;
function update(dt) {
  time += dt;
  if (keys.has('q')) cam.yaw += 1.8 * dt; if (keys.has('e')) cam.yaw -= 1.8 * dt;

  // tren primero: si vas dentro, te lleva
  const riding = insideTrain(P.x, P.z, P.y);
  const dzT = updateTrain(dt);
  if (riding) { P.z += dzT; camera.position.z += dzT; } else if (dzT !== 0) pushFromTrain();
  P.riding = riding;
  trRects = []; trainRects(trRects);
  for (const r of train.roofs) r.visible = !riding;

  // direccion deseada relativa a la camara
  const fx = -Math.sin(cam.yaw), fz = -Math.cos(cam.yaw), rx = -fz, rz = fx;
  let ix = 0, iy = 0;
  if (keys.has('w') || keys.has('arrowup')) iy += 1; if (keys.has('s') || keys.has('arrowdown')) iy -= 1;
  if (keys.has('d') || keys.has('arrowright')) ix += 1; if (keys.has('a') || keys.has('arrowleft')) ix -= 1;
  let dx = fx * iy + rx * ix, dz = fz * iy + rz * ix;
  const len = Math.hypot(dx, dz); if (len > 0) { dx /= len; dz /= len; }
  const run = keys.has('shift');
  const target = len > 0 ? (P.swim ? (run ? SWIM_RUN : SWIM) : (run ? RUN : WALK)) : 0;
  const k = 1 - Math.exp(-(P.swim ? 4 : P.grounded ? 14 : 5) * dt);
  P.vx = lerp(P.vx, dx * target, k); P.vz = lerp(P.vz, dz * target, k);
  P.speed = Math.hypot(P.vx, P.vz);

  const nx = P.x + P.vx * dt, nz = P.z + P.vz * dt;
  if (!blockedAt(nx, P.z)) P.x = nx; else P.vx = 0;
  if (!blockedAt(P.x, nz)) P.z = nz; else P.vz = 0;

  const g = H(P.x, P.z, P.y), wy = waterY(P.x, P.z), deep = wy - g > SWIM_D + 0.02;
  if (P.swim) {
    if (!deep) { P.swim = false; if (g >= P.y - 0.15) { P.y = g; P.grounded = true; } else { P.grounded = false; P.air = 0; } }
    else {
      P.y = lerp(P.y, wy - SWIM_D + Math.sin(time * 2.4) * 0.035, 1 - Math.exp(-6 * dt)); P.vy = 0;
      if (keys.has(' ')) { P.swim = false; P.grounded = false; P.vy = JUMP * 0.85; P.air = 0; doSplash(P.x, wy, P.z, 0.3); }
      rippleTimer -= dt;
      if (rippleTimer < 0) { rippleTimer = P.speed > 0.5 ? 0.35 : 0.9; addRipple(P.x, wy, P.z, P.speed > 0.5 ? 1.1 : 0.8); }
    }
  } else {
    if (keys.has(' ') && P.grounded) { P.vy = JUMP; P.grounded = false; P.air = 0; }
    if (P.grounded) {
      if (P.y - g > 0.45) { P.grounded = false; P.air = 0; } else P.y = g;
    }
    if (!P.grounded) {
      P.vy -= G * dt; P.y += P.vy * dt; P.air += dt;
      if (P.y <= g && P.vy <= 0) { P.y = g; P.vy = 0; P.grounded = true; }
    }
    if (deep && P.y < wy - SWIM_D + 0.05 && P.vy <= 0) {               // entrar al agua (cayendo o caminando)
      if (!P.grounded || P.air > 0.05) doSplash(P.x, wy, P.z, clamp(-P.vy / 14, 0.15, 1));
      P.swim = true; P.grounded = false; P.vy = 0;
    }
  }

  if (model) {
    if (P.speed > 0.3) { const ty = Math.atan2(P.vx, P.vz); let d = ty - P.yaw; d = Math.atan2(Math.sin(d), Math.cos(d)); P.yaw += d * (1 - Math.exp(-(P.swim ? 6 : 14) * dt)); }
    model.position.set(P.x, P.y, P.z); model.rotation.y = P.yaw;
    let st = P.swim ? 'Swim' : P.grounded ? (P.speed > 0.4 ? (P.speed > WALK + 1.2 ? 'Run' : 'Walk') : 'Idle') : 'Jump';
    if (forced) st = forced;
    play(st);
    if (curAct) curAct.timeScale = st === 'Walk' ? clamp(P.speed / 3.2, 0.6, 1.5) : st === 'Run' ? clamp(P.speed / 7, 0.8, 1.25) : st === 'Jump' ? (forced ? 1 : 1.4) : st === 'Swim' ? (forced ? 1 : P.speed > 0.4 ? clamp(P.speed / 2.6, 0.8, 1.4) : 0.55) : 1;
    hud.anim.textContent = forced ? forced + ' (manual)' : st;
    nextBlink -= dt;
    if (nextBlink <= 0 && acts.Blink) { acts.Blink.reset().play(); nextBlink = Math.random() < 0.2 ? 0.35 : 2 + Math.random() * 3; }
    mixer.update(dt);
  }
  pickCoins(time, dt);
  updateWater(dt); updateFx(dt); updateFauna(dt, time); updateAudio(dt); drawBoard(time);
  clouds.rotation.y += dt * 0.004;

  // camara en tercera persona (dentro del tren se vuelve vista desde arriba, sin techo)
  const pitch = riding ? Math.max(cam.pitch, 0.85) : cam.pitch, dist = riding ? Math.min(cam.dist, 7) : cam.dist;
  const tx = P.x, ty = P.y + (P.swim ? 1.0 : 1.5), tz = P.z;
  const cx = tx + Math.sin(cam.yaw) * Math.cos(pitch) * dist;
  let cy = ty + Math.sin(pitch) * dist;
  const cz = tz + Math.cos(cam.yaw) * Math.cos(pitch) * dist;
  cy = Math.max(cy, H(cx, cz) + 0.7, waterY(cx, cz) + 0.45);
  const kc = 1 - Math.exp(-10 * dt);
  camera.position.x = lerp(camera.position.x, cx, kc); camera.position.y = lerp(camera.position.y, cy, kc); camera.position.z = lerp(camera.position.z, cz, kc);
  camera.lookAt(tx, ty, tz);
  sun.position.set(P.x + SUN_OFF.x, SUN_OFF.y, P.z + SUN_OFF.z); sun.target.position.set(P.x, 0, P.z);
}
function frame() {
  update(SIM ? 1 / 60 : (() => { const n = performance.now(), d = Math.min((n - lastT) / 1000, 0.05); lastT = n; return d; })());
  renderer.render(scene, camera);
  requestAnimationFrame(frame);
}
window.__update = update;
frame();

/* ============ depuracion y pruebas automaticas (parametros en el #) ============ */
{
  const q = new URLSearchParams(location.hash.slice(1));
  if (q.has('x')) { tp(+q.get('x'), +q.get('z')); }
  if (q.has('yaw')) cam.yaw = +q.get('yaw'); if (q.has('pitch')) cam.pitch = +q.get('pitch'); if (q.has('dist')) cam.dist = +q.get('dist');
  if (q.has('f')) setTimeout(() => setForced(q.get('f')), 300);
  if (q.has('fy')) P.yaw = +q.get('fy');
  if (q.has('trz')) { TR.z = +q.get('trz'); TR.state = q.get('trs') || 'stop'; TR.v = TR.state === 'go' ? 14 : 0; }
  const out = o => { document.body.dataset.p = JSON.stringify(o); };
  const whenModel = fn => { const w = () => (model ? fn() : setTimeout(w, 100)); w(); };
  const run = (n, fn) => { for (let i = 0; i < n; i++) { if (fn) fn(i); update(1 / 60); } };
  if (q.has('pre')) whenModel(() => run(+q.get('pre')));
  if (q.has('sim')) {
    const keysSim = q.get('sim').split(',');
    setTimeout(() => keysSim.forEach(k => keys.add(k)), 300);
    setTimeout(() => { const n = +(q.get('steps') || 0); for (let i = 0; i < n; i++) { if (q.has('jump') && i === +q.get('jump')) keys.add(' '); if (q.has('jump') && i === +q.get('jump') + 6) keys.delete(' '); update(1 / 60); } out({ x: +P.x.toFixed(2), y: +P.y.toFixed(2), z: +P.z.toFixed(2), anim: cur, coins: coins.filter(c => c.userData.taken).length }); }, +(q.get('t') || 6000));
  }
  const prueba = q.get('prueba');
  if (prueba) whenModel(() => { try { pruebaRun(); } catch (err) { out({ error: String(err), stack: String(err.stack).slice(0, 600) }); } });
  function pruebaRun() {
    const log = [];
    const snap = tag => log.push({ tag, x: +P.x.toFixed(2), y: +P.y.toFixed(2), z: +P.z.toFixed(2), swim: P.swim, riding: P.riding, anim: cur, tr: TR.state, trz: +TR.z.toFixed(1), puertas: +TR.doors.toFixed(2), monedas: coins.filter(c => c.userData.taken).length });
    if (prueba === 'nado') {
      const [x, z, yaw] = SPOTS.c; tp(x, z); cam.yaw = yaw; run(30); snap('orilla');
      keys.add('w'); run(180); snap('3s'); run(150); snap('5.5s'); run(420); snap('12s');
      keys.delete('w'); run(60); snap('quieto');
      keys.add(' '); run(4); keys.delete(' '); run(10); snap('salto');
      run(80); snap('cae');
    } else if (prueba === 'tren') {
      TR.z = TR.stopZ; TR.state = 'stop'; TR.t = 0; TR.doors = 1;
      tp(-53.5, TR.z + 3); cam.yaw = Math.PI / 2; run(20); snap('anden');
      keys.add('w'); run(72); keys.delete('w'); run(10); snap('dentro');
      cam.yaw = Math.PI; keys.add('w'); run(90); keys.delete('w'); snap('pasillo');
      let sawGo = false, sawArrive = false, lost = false;
      for (let i = 0; i < 60 * 70; i++) {
        update(1 / 60);
        if (TR.state === 'go') sawGo = true; if (TR.state === 'arrive') sawArrive = true;
        if (!P.riding && (TR.state === 'go' || TR.state === 'arrive')) lost = true;
        if (i % 600 === 0) snap('viaje' + i / 60);
        if (sawArrive && TR.state === 'stop') break;
      }
      snap('llegada'); log.push({ sawGo, sawArrive, perdido: lost });
      cam.yaw = 0; keys.add('w'); run(40); keys.delete('w'); run(120);
      cam.yaw = -Math.PI / 2; keys.add('w'); run(120); keys.delete('w'); snap('bajada');
    } else if (prueba === 'info') {
      run(5);
      log.push({ pos: train.g.position.toArray(), hijos: train.g.children.length, mallas: train.g.children.map(o => (o.geometry ? o.geometry.attributes.position.count : -1) + (o.visible ? '' : 'X')).join(','), enEscena: train.g.parent === scene });
      const b = new THREE.Box3().setFromObject(train.g); log.push({ min: b.min.toArray().map(v => +v.toFixed(1)), max: b.max.toArray().map(v => +v.toFixed(1)) });
    } else if (prueba === 'cascada') {
      tp((STAIRS.x0 + STAIRS.x1) / 2, STAIRS.z1 + 2); cam.yaw = 0; run(20); snap('pie');
      keys.add('w'); run(300); keys.delete('w'); snap('arriba');
      cam.yaw = -Math.PI / 2; keys.add('w'); run(400); keys.delete('w'); run(30); snap('arroyo');
      tp(FALL_X - 6, CLIFF_Z - 3); cam.yaw = Math.PI; keys.add('w'); run(200); keys.delete('w'); run(60); snap('salto_cascada');
    }
    out(log);
  }
}
window.__tm = { P, cam, H, waterY, TR, camera, tp, setForced };
