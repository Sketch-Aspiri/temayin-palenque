import * as THREE from 'three';
import { GLTFLoader } from 'three/examples/jsm/loaders/GLTFLoader.js';

/* ============ utilidades ============ */
const rng = (s => () => { s |= 0; s = (s + 0x6D2B79F5) | 0; let t = Math.imul(s ^ (s >>> 15), 1 | s); t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t; return ((t ^ (t >>> 14)) >>> 0) / 4294967296; })(20261209);
const lerp = (a, b, t) => a + (b - a) * t;
const clamp = (x, a, b) => Math.min(b, Math.max(a, x));
const smooth = (a, b, x) => { const t = clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); };
const rr = (a, b) => lerp(a, b, rng());

/* ============ geometria del mundo (altura del suelo) ============ */
const PC = { x: 0, z: -8 };            // centro de la plaza (plana, y = 0)
const LIMITE = 76;                      // el jugador no sale de +-76
const riverX = z => 60 + Math.sin(z * 0.06) * 5;

function baseH(x, z) {
  let h = 1.6 * Math.sin(x * 0.05 + 1.3) * Math.cos(z * 0.045) + 0.9 * Math.sin(x * 0.11 + z * 0.09) + 0.45 * Math.sin(z * 0.19 - x * 0.15);
  h *= smooth(34, 50, Math.hypot(x - PC.x, z - PC.z));
  const e = Math.max(0, Math.max(Math.abs(x), Math.abs(z)) - 70);
  h += e * e * 0.12;
  const d = Math.abs(x - riverX(z));
  const zf = 1 - smooth(60, 72, Math.abs(z));
  h = lerp(h, -1.4, (1 - smooth(3.5, 9, d)) * zf);
  return h;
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
  if (m > s.half0) return -Infinity;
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
  return -Infinity;
}
function H(x, z) {
  let h = baseH(x, z);
  for (const s of PYRS) h = Math.max(h, pyrH(s, x, z));
  return Math.max(h, palH(x, z));
}

/* obstaculos circulares (arboles, pilares) */
const OBST = [];

/* ============ escena ============ */
const canvas = document.getElementById('c');
const renderer = new THREE.WebGLRenderer({ canvas, antialias: true });
renderer.setPixelRatio(Math.min(devicePixelRatio, 2));
renderer.shadowMap.enabled = true;
renderer.shadowMap.type = THREE.PCFShadowMap;
const scene = new THREE.Scene();
const FOG = 0xbfe6d4;
scene.fog = new THREE.Fog(FOG, 45, 200);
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

/* cielo degradado + nubes */
{
  const g = new THREE.SphereGeometry(450, 24, 16);
  const m = new THREE.ShaderMaterial({
    side: THREE.BackSide, depthWrite: false, fog: false,
    vertexShader: 'varying float vy; void main(){ vy = normalize(position).y; gl_Position = projectionMatrix*modelViewMatrix*vec4(position,1.0);} ',
    fragmentShader: 'varying float vy; void main(){ vec3 top=vec3(0.30,0.65,0.95); vec3 hor=vec3(0.75,0.93,0.86); gl_FragColor=vec4(mix(hor,top,smoothstep(0.0,0.6,vy)),1.0);} ',
  });
  scene.add(new THREE.Mesh(g, m));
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

/* ============ terreno ============ */
{
  const SZ = 170, SEG = 170;
  const g = new THREE.PlaneGeometry(SZ, SZ, SEG, SEG);
  g.rotateX(-Math.PI / 2);
  const p = g.attributes.position;
  const col = new Float32Array(p.count * 3);
  const c = new THREE.Color();
  const cA = new THREE.Color(0x58b34a), cB = new THREE.Color(0x3f9a45), cS = new THREE.Color(0xc2ae74), cR = new THREE.Color(0x7b6f58), cP = new THREE.Color(0x73c25a);
  for (let i = 0; i < p.count; i++) {
    const x = p.getX(i), z = p.getZ(i);
    const h = baseH(x, z);
    p.setY(i, h);
    const n = 0.5 + 0.5 * Math.sin(x * 0.31) * Math.cos(z * 0.27);
    c.copy(cA).lerp(cB, n);
    const dp = Math.hypot(x - PC.x, z - PC.z);
    c.lerp(cP, 1 - smooth(20, 38, dp));
    c.lerp(cS, 1 - smooth(-0.9, 0.0, h));
    if (h > 5) c.lerp(cR, smooth(5, 12, h));
    col.set([c.r, c.g, c.b], i * 3);
  }
  g.setAttribute('color', new THREE.BufferAttribute(col, 3));
  g.computeVertexNormals();
  const t = new THREE.Mesh(g, new THREE.MeshLambertMaterial({ vertexColors: true }));
  t.receiveShadow = true;
  scene.add(t);
}

/* rio */
{
  const pts = [];
  for (let z = -76; z <= 76; z += 3) pts.push(z);
  const pos = [], idx = [];
  pts.forEach((z, i) => {
    const cx = riverX(z);
    pos.push(cx - 6, -0.55, z, cx + 6, -0.55, z);
    if (i > 0) { const a = (i - 1) * 2; idx.push(a, a + 2, a + 1, a + 1, a + 2, a + 3); }
  });
  const g = new THREE.BufferGeometry();
  g.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3));
  g.setIndex(idx); g.computeVertexNormals();
  const w = new THREE.Mesh(g, new THREE.MeshStandardMaterial({ color: 0x35b6c9, transparent: true, opacity: 0.78, roughness: 0.15, metalness: 0.1 }));
  w.receiveShadow = true;
  scene.add(w);
}

/* ============ templos ============ */
const mStone = [0xc9bf9c, 0xbcb08a, 0xd0c6a6].map(c => new THREE.MeshLambertMaterial({ color: c }));
const mStair = new THREE.MeshLambertMaterial({ color: 0xe0d7ba });
const mRoof = new THREE.MeshLambertMaterial({ color: 0xa89c78 });
const mDoor = new THREE.MeshLambertMaterial({ color: 0x1b1812 });
const mMoss = new THREE.MeshLambertMaterial({ color: 0x4e8a3a });
function box(w, h, d, x, y, z, m, parent) {
  const b = new THREE.Mesh(new THREE.BoxGeometry(w, h, d), m);
  b.position.set(x, y, z); b.castShadow = b.receiveShadow = true;
  parent.add(b); return b;
}
function buildPyramid(s) {
  const g = new THREE.Group(); g.position.set(s.x, 0, s.z);
  for (let k = 0; k < s.tiers; k++) {
    const half = s.half0 - k * s.shrink, hh = (k + 1) * s.tierH, m = mStone[k % 3];
    const top = Math.min(half, s.halfTop);
    const hgt = hh + 3, cy = (hh - 3) / 2;
    const sideW = half - s.w;
    box(sideW, hgt, half * 2, -(s.w + sideW / 2), cy, 0, m, g);
    box(sideW, hgt, half * 2, (s.w + sideW / 2), cy, 0, m, g);
    const zc0 = -half, zc1 = top; // caja central: del fondo hasta el borde de la plataforma superior
    box(s.w * 2, hgt, zc1 - zc0, 0, cy, (zc0 + zc1) / 2, m, g);
    if (k < s.tiers - 1) for (let j = 0; j < 7; j++) { // musgo sobre el borde de cada grada
      const side = Math.floor(rng() * 4), t = rr(-half + 1, half - 1), w = rr(1.2, 3.2), ring = rr(0.15, 0.85) * s.shrink;
      const horiz = side < 2, sg = side % 2 ? 1 : -1;
      if (!horiz && sg > 0 && Math.abs(t) < s.w + 0.3) continue; // no tapar la escalinata
      if (horiz && sg > 0 && Math.abs(t) < s.w + 0.3) continue;
      const px = horiz ? t : sg * (half - ring), pz = horiz ? sg * (half - ring) : t;
      box(horiz ? w : 0.5, 0.05, horiz ? 0.5 : w, px, hh + 0.025, pz, mMoss, g);
    }
  }
  for (let i = 0; i < s.n; i++) {
    const hh = (i + 1) * s.rise;
    box(s.w * 2, hh + 3, s.tread, 0, (hh - 3) / 2, s.half0 - (i + 0.5) * s.tread, mStair, g);
  }
  // templo superior
  const bw = s.bhx * 2, bd = s.bhz * 2, y0 = s.topH;
  box(bw, s.bh, bd, 0, y0 + s.bh / 2, s.bcz, mStone[2], g);
  box(bw + 0.9, 0.45, bd + 0.9, 0, y0 + s.bh + 0.22, s.bcz, mRoof, g);
  box(bw * 0.8, s.bh * 0.65, 0.55, 0, y0 + s.bh + 0.45 + s.bh * 0.32, s.bcz, mStone[0], g); // crestería
  const nd = s.big ? 3 : 1;
  for (let i = 0; i < nd; i++) box(1.2, 2.0, 0.12, (i - (nd - 1) / 2) * 2.3, y0 + 1.0, s.bcz + s.bhz + 0.03, mDoor, g);
  scene.add(g);
}
PYRS.forEach(buildPyramid);

// palacio con galeria
{
  const g = new THREE.Group(); g.position.set(PAL.x, 0, PAL.z);
  box(PAL.hx * 2, PAL.h + 3, PAL.hz * 2, 0, (PAL.h - 3) / 2, 0, mStone[1], g);
  for (let i = 0; i < 3; i++) { const hh = (2 - i) * 0.4; box(5, hh + 3, 0.55, 0, (hh - 3) / 2, PAL.hz + 0.275 + i * 0.55, mStair, g); }
  box(PAL.hx * 2, 3, 0.8, 0, PAL.h + 1.5, -PAL.hz + 0.45, mStone[0], g);
  box(4, 7, 4, -PAL.hx + 2.5, PAL.h + 3.5, -PAL.hz + 2.5, mStone[2], g);
  box(5, 0.5, 5, -PAL.hx + 2.5, PAL.h + 7.25, -PAL.hz + 2.5, mRoof, g);
  box(PAL.hx * 2, 0.35, 10.8, 0, PAL.h + 3.2 + 0.17, 0.3, mRoof, g);
  const pg = new THREE.CylinderGeometry(0.45, 0.5, 3, 10);
  for (const lx of [-8, -5.5, -3, 3, 5.5, 8]) {
    const p = new THREE.Mesh(pg, mStone[0]); p.position.set(lx, PAL.h + 1.5, PAL.hz - 1.0);
    p.castShadow = p.receiveShadow = true; g.add(p);
    OBST.push({ x: PAL.x + lx, z: PAL.z + PAL.hz - 1.0, r: 0.55, y0: PAL.h, y1: PAL.h + 3 });
  }
  scene.add(g);
}

/* camino de piedra hacia la escalinata */
{
  const g = new THREE.BoxGeometry(1.7, 0.08, 1.15), m = new THREE.MeshLambertMaterial({ color: 0xb9af94 });
  for (let z = 14; z > -7.5; z -= 1.35) {
    const b = new THREE.Mesh(g, m); b.position.set(rr(-0.12, 0.12), 0.04, z); b.rotation.y = rr(-0.08, 0.08);
    b.receiveShadow = true; scene.add(b);
  }
}

/* ============ selva (instancias) ============ */
const nearStruct = (x, z, pad) => PYRS.some(s => Math.hypot(x - s.x, z - s.z) < s.half0 * 1.42 + pad) || Math.hypot(x - PAL.x, z - PAL.z) < 16 + pad;
const nearRiver = (x, z, w) => Math.abs(z) < 74 && Math.abs(x - riverX(z)) < w;
{
  const TREES = [];
  for (let tries = 0; TREES.length < 260 && tries < 6000; tries++) {
    const x = rr(-72, 72), z = rr(-72, 72);
    if (Math.hypot(x - PC.x, z - PC.z) < 38 || nearStruct(x, z, 4) || nearRiver(x, z, 9)) continue;
    if (TREES.some(t => Math.hypot(t.x - x, t.z - z) < 3.4)) continue;
    TREES.push({ x, z, h: rr(11, 19), r: rr(0.7, 1.1) });
  }
  const trunkG = new THREE.CylinderGeometry(0.55, 1.0, 1, 7);
  const trunks = new THREE.InstancedMesh(trunkG, new THREE.MeshLambertMaterial({ color: 0xffffff }), TREES.length);
  const canG = new THREE.IcosahedronGeometry(1, 1);
  const cans = new THREE.InstancedMesh(canG, new THREE.MeshLambertMaterial({ color: 0xffffff, flatShading: true }), TREES.length * 4);
  const m4 = new THREE.Matrix4(), q = new THREE.Quaternion(), sc = new THREE.Vector3(), ps = new THREE.Vector3(), c = new THREE.Color();
  const greens = [0x2f8a3c, 0x287a38, 0x3a9a45, 0x1f6b34, 0x4aa84c];
  let ci = 0;
  TREES.forEach((t, i) => {
    const gy = baseH(t.x, t.z);
    m4.compose(ps.set(t.x, gy + t.h / 2, t.z), q.identity(), sc.set(t.r, t.h, t.r));
    trunks.setMatrixAt(i, m4); trunks.setColorAt(i, c.setHex(0x6d4c32).offsetHSL(0, 0, rr(-0.04, 0.05)));
    OBST.push({ x: t.x, z: t.z, r: t.r * 0.9 + 0.1, y0: -99, y1: 999 });
    for (let k = 0; k < 4; k++) {
      const a = rng() * 6.28, rd = k === 0 ? 0 : rr(2, 4.2), rs = rr(3.4, 5.4);
      m4.compose(ps.set(t.x + Math.cos(a) * rd, gy + t.h + rr(-1.2, 1.6), t.z + Math.sin(a) * rd), q.identity(), sc.set(rs, rs * rr(0.6, 0.8), rs));
      cans.setMatrixAt(ci, m4); cans.setColorAt(ci, c.setHex(greens[Math.floor(rng() * greens.length)])); ci++;
    }
  });
  trunks.castShadow = cans.castShadow = true;
  scene.add(trunks, cans);

  // arbustos y helechos
  const bG = new THREE.IcosahedronGeometry(1, 0);
  const nB = 320, bushes = new THREE.InstancedMesh(bG, new THREE.MeshLambertMaterial({ color: 0xffffff, flatShading: true }), nB);
  for (let i = 0, n = 0; n < nB && i < 4000; i++) {
    const x = rr(-74, 74), z = rr(-74, 74);
    if (nearStruct(x, z, 1) || nearRiver(x, z, 4)) continue;
    const s = rr(0.45, 1.1);
    m4.compose(ps.set(x, H(x, z) + s * 0.3, z), q.setFromEuler(new THREE.Euler(0, rng() * 6, 0)), sc.set(s * 1.3, s * 0.75, s * 1.3));
    bushes.setMatrixAt(n, m4); bushes.setColorAt(n, c.setHex(greens[Math.floor(rng() * greens.length)]).offsetHSL(0, 0, rr(-0.03, 0.04))); n++;
  }
  bushes.castShadow = true; scene.add(bushes);

  // pasto y flores
  const tG = new THREE.ConeGeometry(0.11, 0.65, 4); tG.translate(0, 0.32, 0);
  const nT = 1100, tufts = new THREE.InstancedMesh(tG, new THREE.MeshLambertMaterial({ color: 0xffffff }), nT);
  for (let i = 0, n = 0; n < nT && i < 9000; i++) {
    const x = rr(-60, 60), z = rr(-60, 60);
    if (nearStruct(x, z, -3) || nearRiver(x, z, 4) || Math.abs(x) < 1.4 && z > -8) continue;
    m4.compose(ps.set(x, H(x, z), z), q.setFromEuler(new THREE.Euler(rr(-0.2, 0.2), rng() * 6, rr(-0.2, 0.2))), sc.set(1, rr(0.6, 1.5), 1));
    tufts.setMatrixAt(n, m4); tufts.setColorAt(n, c.setHex(0x4fae45).offsetHSL(rr(-0.03, 0.03), 0, rr(-0.06, 0.08))); n++;
  }
  scene.add(tufts);
  const fG = new THREE.SphereGeometry(0.13, 6, 5), nF = 180;
  const flowers = new THREE.InstancedMesh(fG, new THREE.MeshLambertMaterial({ color: 0xffffff }), nF);
  const fc = [0xff5e7a, 0xffd23f, 0xffffff, 0xff9a3c, 0xb07cff];
  for (let i = 0, n = 0; n < nF && i < 4000; i++) {
    const x = rr(-60, 60), z = rr(-60, 60);
    if (nearStruct(x, z, -3) || nearRiver(x, z, 4)) continue;
    m4.compose(ps.set(x, H(x, z) + 0.45, z), q.identity(), sc.set(1, 1, 1));
    flowers.setMatrixAt(n, m4); flowers.setColorAt(n, c.setHex(fc[Math.floor(rng() * fc.length)])); n++;
  }
  scene.add(flowers);
}

/* ============ monedas ============ */
const coins = [];
{
  const g = new THREE.CylinderGeometry(0.3, 0.3, 0.08, 20); g.rotateX(Math.PI / 2);
  const m = new THREE.MeshStandardMaterial({ color: 0xffc928, metalness: 0.7, roughness: 0.25, emissive: 0x6a4a00, emissiveIntensity: 0.6 });
  const add = (x, z, dy = 1.0) => {
    const c = new THREE.Mesh(g, m); c.position.set(x, H(x, z) + dy, z); c.castShadow = true;
    c.userData = { t: 0, taken: false, ph: rng() * 6 }; scene.add(c); coins.push(c);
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
    if (nearStruct(x, z, 2) || nearRiver(x, z, 8) || Math.hypot(x - PC.x, z - PC.z) < 36) continue;
    if (OBST.some(o => Math.hypot(o.x - x, o.z - z) < 3)) continue;
    add(x, z, 1.0); n++;
  }
}

/* ============ personaje ============ */
const P = { x: 0, y: 0, z: 12, vy: 0, vx: 0, vz: 0, yaw: Math.PI, grounded: true, air: 0, speed: 0 };
let model = null, mixer = null, acts = {}, cur = '', curAct = null, forced = null, nextBlink = 1.5;
const hud = { anim: document.getElementById('anim'), coins: document.getElementById('coins'), load: document.getElementById('carga') };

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
  a.fadeIn(0.15).play();
  if (curAct) curAct.fadeOut(0.15);
  cur = name; curAct = a;
  hud.anim.textContent = name + (forced ? ' (manual)' : '');
  document.querySelectorAll('[data-anim]').forEach(b => b.classList.toggle('on', b.dataset.anim === (forced || null)));
}
function setForced(n) {
  forced = n; cur = ''; // forzar recarga
  document.querySelectorAll('[data-anim]').forEach(b => b.classList.toggle('on', b.dataset.anim === (n || '')));
}

/* ============ entrada ============ */
const keys = new Set();
let audio = null;
addEventListener('keydown', e => {
  if (e.repeat) return;
  const k = e.key.toLowerCase();
  keys.add(k);
  if (!audio) { try { audio = new AudioContext(); } catch (_) {} }
  if (k === '1') setForced('Idle'); else if (k === '2') setForced('Walk'); else if (k === '3') setForced('Run'); else if (k === '4') setForced('Jump'); else if (k === '0') setForced(null);
  if (k === ' ') e.preventDefault();
  if (k === 'r') { P.x = 0; P.z = 12; P.y = H(0, 12); P.vy = 0; }
});
addEventListener('keyup', e => keys.delete(e.key.toLowerCase()));
document.querySelectorAll('[data-anim]').forEach(b => b.addEventListener('click', () => setForced(b.dataset.anim || null)));

const cam = { yaw: 0, pitch: 0.38, dist: 7.5 };
let drag = false;
canvas.addEventListener('pointerdown', e => { drag = true; canvas.setPointerCapture(e.pointerId); });
canvas.addEventListener('pointerup', () => { drag = false; });
canvas.addEventListener('pointermove', e => { if (!drag) return; cam.yaw -= e.movementX * 0.006; cam.pitch = clamp(cam.pitch + e.movementY * 0.005, -0.1, 1.3); });
canvas.addEventListener('wheel', e => { cam.dist = clamp(cam.dist + e.deltaY * 0.01, 3, 18); e.preventDefault(); }, { passive: false });
function resize() { renderer.setSize(innerWidth, innerHeight, false); camera.aspect = innerWidth / innerHeight; camera.updateProjectionMatrix(); }
addEventListener('resize', resize); resize();

/* ============ fisica ============ */
const STEP = 0.72, RAD = 0.5, G = 24, JUMP = 8.4, WALK = 3.6, RUN = 7.6;
function blockedAt(nx, nz) {
  if (Math.abs(nx) > LIMITE || Math.abs(nz) > LIMITE) return true;
  if (H(nx, nz) - P.y > STEP) return true;
  for (const o of OBST) {
    if (P.y > o.y1 || P.y < o.y0 - 1.5) continue;
    if (Math.hypot(nx - o.x, nz - o.z) < o.r + RAD) return true;
  }
  return false;
}
function pickCoins(t) {
  let n = 0;
  for (const c of coins) {
    const u = c.userData;
    if (u.taken) { u.t += 0.016; c.scale.setScalar(1 + u.t * 6); c.position.y += 0.05; c.material = c.material; if (u.t > 0.25) c.visible = false; }
    else {
      c.rotation.y = t * 3 + u.ph; c.position.y += Math.sin(t * 3 + u.ph) * 0.0025;
      if (Math.hypot(c.position.x - P.x, c.position.z - P.z) < 1.2 && Math.abs(c.position.y - (P.y + 0.9)) < 1.8) {
        u.taken = true; blip();
      }
    }
    if (u.taken) n++;
  }
  hud.coins.textContent = n + ' / ' + coins.length + (n === coins.length ? '  ¡selva completa!' : '');
}
function blip() {
  if (!audio) return;
  const o = audio.createOscillator(), g = audio.createGain();
  o.type = 'square'; o.frequency.setValueAtTime(880, audio.currentTime); o.frequency.setValueAtTime(1320, audio.currentTime + 0.07);
  g.gain.setValueAtTime(0.08, audio.currentTime); g.gain.exponentialRampToValueAtTime(0.001, audio.currentTime + 0.25);
  o.connect(g).connect(audio.destination); o.start(); o.stop(audio.currentTime + 0.26);
}

/* ============ bucle ============ */
let lastT = performance.now();
const SIM = new URLSearchParams(location.hash.slice(1)).has('sim');
let time = 0;
function update(dt) {
  time += dt;
  if (keys.has('q')) cam.yaw += 1.8 * dt; if (keys.has('e')) cam.yaw -= 1.8 * dt;

  // direccion deseada relativa a la camara
  const fx = -Math.sin(cam.yaw), fz = -Math.cos(cam.yaw), rx = -fz, rz = fx;
  let ix = 0, iy = 0;
  if (keys.has('w') || keys.has('arrowup')) iy += 1; if (keys.has('s') || keys.has('arrowdown')) iy -= 1;
  if (keys.has('d') || keys.has('arrowright')) ix += 1; if (keys.has('a') || keys.has('arrowleft')) ix -= 1;
  let dx = fx * iy + rx * ix, dz = fz * iy + rz * ix;
  const len = Math.hypot(dx, dz); if (len > 0) { dx /= len; dz /= len; }
  const run = keys.has('shift');
  const target = len > 0 ? (run ? RUN : WALK) : 0;
  const k = 1 - Math.exp(-(P.grounded ? 14 : 5) * dt);
  P.vx = lerp(P.vx, dx * target, k); P.vz = lerp(P.vz, dz * target, k);
  P.speed = Math.hypot(P.vx, P.vz);

  const nx = P.x + P.vx * dt, nz = P.z + P.vz * dt;
  if (!blockedAt(nx, P.z)) P.x = nx; else P.vx = 0;
  if (!blockedAt(P.x, nz)) P.z = nz; else P.vz = 0;

  if (keys.has(' ') && P.grounded) { P.vy = JUMP; P.grounded = false; P.air = 0; }
  const g = H(P.x, P.z);
  if (P.grounded) {
    if (P.y - g > 0.45) { P.grounded = false; P.air = 0; } else P.y = g;
  }
  if (!P.grounded) {
    P.vy -= G * dt; P.y += P.vy * dt; P.air += dt;
    if (P.y <= g && P.vy <= 0) { P.y = g; P.vy = 0; P.grounded = true; }
  }

  if (model) {
    if (P.speed > 0.3) { const ty = Math.atan2(P.vx, P.vz); let d = ty - P.yaw; d = Math.atan2(Math.sin(d), Math.cos(d)); P.yaw += d * (1 - Math.exp(-14 * dt)); }
    model.position.set(P.x, P.y, P.z); model.rotation.y = P.yaw;
    let st = P.grounded ? (P.speed > 0.4 ? (P.speed > WALK + 1.2 ? 'Run' : 'Walk') : 'Idle') : 'Jump';
    if (forced) st = forced;
    play(st);
    if (curAct) curAct.timeScale = st === 'Walk' ? clamp(P.speed / 3.2, 0.6, 1.5) : st === 'Run' ? clamp(P.speed / 7, 0.8, 1.25) : st === 'Jump' ? (forced ? 1 : 1.4) : 1;
    if (forced && forced !== 'Jump' && st === forced) hud.anim.textContent = forced + ' (manual)';
    if (!forced) hud.anim.textContent = st;
    nextBlink -= dt;
    if (nextBlink <= 0 && acts.Blink) {           // parpadea cada 2-5 s, a veces doble
      acts.Blink.reset().play();
      nextBlink = Math.random() < 0.2 ? 0.35 : 2 + Math.random() * 3;
    }
    mixer.update(dt);
  }
  pickCoins(time);
  clouds.rotation.y += dt * 0.004;

  // camara en tercera persona
  const tx = P.x, ty = P.y + 1.5, tz = P.z;
  const cx = tx + Math.sin(cam.yaw) * Math.cos(cam.pitch) * cam.dist;
  let cy = ty + Math.sin(cam.pitch) * cam.dist;
  const cz = tz + Math.cos(cam.yaw) * Math.cos(cam.pitch) * cam.dist;
  cy = Math.max(cy, H(cx, cz) + 0.7);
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
{ // parametros de depuracion: #x=0&z=5&f=Run&yaw=0.5&pitch=0.3&dist=8
  const q = new URLSearchParams(location.hash.slice(1));
  if (q.has('x')) { P.x = +q.get('x'); P.z = +q.get('z'); P.y = H(P.x, P.z); camera.position.set(P.x, P.y + 4, P.z + 8); }
  if (q.has('yaw')) cam.yaw = +q.get('yaw'); if (q.has('pitch')) cam.pitch = +q.get('pitch'); if (q.has('dist')) cam.dist = +q.get('dist');
  if (q.has('f')) setTimeout(() => setForced(q.get('f')), 300);
  if (q.has('fy')) P.yaw = +q.get('fy');
  if (q.has('sim')) { // simulacion automatica de teclas (pruebas): sim=w,shift@ms  -> estado final en data-p
    const keysSim = q.get('sim').split(',');
    setTimeout(() => keysSim.forEach(k => keys.add(k)), 300);
    if (q.has('jump')) { setTimeout(() => keys.add(' '), +q.get('jump')); setTimeout(() => keys.delete(' '), +q.get('jump') + 120); }
    setTimeout(() => { const n = +(q.get('steps') || 0); for (let i = 0; i < n; i++) { if (q.has('jump') && i === +q.get('jump')) keys.add(' '); if (q.has('jump') && i === +q.get('jump') + 6) keys.delete(' '); update(1 / 60); } document.body.dataset.p = JSON.stringify({ x: +P.x.toFixed(2), y: +P.y.toFixed(2), z: +P.z.toFixed(2), anim: cur, coins: coins.filter(c => c.userData.taken).length }); }, +(q.get('t') || 6000));
  }
}
window.__tm = { P, cam, H, camera, tp: (x, z) => { P.x = x; P.z = z; P.y = H(x, z); P.vy = 0; camera.position.set(x, P.y + 4, z + 8); }, setForced };
