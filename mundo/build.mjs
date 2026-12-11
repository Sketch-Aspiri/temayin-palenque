import { build } from 'esbuild';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const dir = path.dirname(fileURLToPath(import.meta.url));
const glb = fs.readFileSync(path.join(dir, '..', 'salida', 'temayin.glb')).toString('base64');
const r = await build({ entryPoints: [path.join(dir, 'main.js')], bundle: true, minify: false, format: 'iife', write: false });
const js = r.outputFiles[0].text.replace(/<\/script/g, '<\\/script');

const html = `<!DOCTYPE html>
<html lang="es"><head><meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<title>Temayin en la selva de Palenque</title>
<style>
html,body{margin:0;height:100%;overflow:hidden;background:#bfe6d4;font-family:system-ui,Segoe UI,Arial,sans-serif;color:#fff}
canvas{position:fixed;inset:0;width:100%;height:100%;display:block;touch-action:none;cursor:grab}
.panel{position:fixed;background:rgba(15,40,30,.72);border-radius:12px;padding:10px 14px;backdrop-filter:blur(4px);box-shadow:0 2px 10px rgba(0,0,0,.25)}
#info{top:12px;left:12px}
#info h1{font-size:16px;margin:0 0 6px;color:#ffd75e}
#info div{font-size:14px;margin:2px 0}
#anim{font-weight:700;color:#9dffcf}
#coins{font-weight:700;color:#ffd75e}
#tren{font-weight:700;color:#bfe9ff}
#anims{top:12px;right:12px;display:flex;flex-direction:column;gap:6px}
#anims b{font-size:12px;opacity:.8}
#anims button{font:inherit;font-size:13px;padding:6px 12px;border:0;border-radius:8px;background:#2d6a50;color:#fff;cursor:pointer;text-align:left}
#anims button:hover{background:#3a8666}
#anims button.on{background:#ffbf2e;color:#2a1b00;font-weight:700}
#ayuda{bottom:12px;left:50%;transform:translateX(-50%);font-size:13px;text-align:center;line-height:1.5}
kbd{background:#fff;color:#123;border-radius:4px;padding:1px 6px;font-size:12px;font-weight:700}
#carga{position:fixed;inset:0;display:flex;align-items:center;justify-content:center;font-size:22px;background:#1d4a38;color:#ffd75e;z-index:5}
</style></head><body>
<canvas id="c"></canvas>
<div id="carga">Cargando a Temayin…</div>
<div id="info" class="panel"><h1>Temayin · Selva de Palenque</h1>
<div>Animación: <span id="anim">—</span></div><div>Monedas: <span id="coins">0</span></div><div>Tren: <span id="tren">—</span></div></div>
<div id="anims" class="panel"><b>Probar animación</b>
<button data-anim="">0 · Libre (auto)</button><button data-anim="Idle">1 · Idle</button><button data-anim="Walk">2 · Walk</button>
<button data-anim="Run">3 · Run</button><button data-anim="Jump">4 · Jump</button><button data-anim="Swim">5 · Swim</button>
<b style="margin-top:6px">Ir a</b><button data-spot="t">T · Estación</button><button data-spot="c">C · Cascada</button></div>
<div id="ayuda" class="panel"><kbd>W A S D</kbd> mover · <kbd>Shift</kbd> correr · <kbd>Espacio</kbd> saltar · arrastra el mouse o <kbd>Q</kbd>/<kbd>E</kbd> para girar la cámara · rueda para el zoom · <kbd>R</kbd> reiniciar<br>Métete al río o a la poza para nadar (<kbd>Espacio</kbd> para salir) · sube al tren cuando abra sus puertas</div>
<script>window.__GLB_B64="${glb}";</script>
<script>${js}</script>
</body></html>`;
fs.writeFileSync(path.join(dir, '..', 'salida', 'temayin_mundo.html'), html);
console.log('OK', (html.length / 1e6).toFixed(2), 'MB');
