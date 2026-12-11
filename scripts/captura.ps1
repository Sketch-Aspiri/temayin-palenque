param([string]$Nombre, [string]$Hash)
$c = "C:\Program Files\Google\Chrome\Application\chrome.exe"
$out = "C:\Users\XXXXXX\Desktop\temayin_3d\salida\$Nombre.png"
if (Test-Path $out) { Remove-Item $out }
$log = & $c --headless=new --no-sandbox --use-angle=swiftshader --enable-unsafe-swiftshader --ignore-gpu-blocklist --window-size=1280,720 --virtual-time-budget=20000 --enable-logging=stderr --v=0 "--screenshot=$out" "http://127.0.0.1:8765/temayin_mundo.html#$Hash" 2>&1
$log | Select-String -Pattern 'CONSOLE|Uncaught|rror' | Select-Object -First 8
if (Test-Path $out) { "OK $out" } else { "SIN CAPTURA" }
