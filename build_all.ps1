$ErrorActionPreference = "Continue"
$b = "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe"
$d = $PSScriptRoot
$patron = 'TRIANGULOS|HUESOS|ACCIONES|EXPORT OK|Error|Traceback|line \d+'
foreach ($s in "01_modelo", "02_rig", "03_animaciones", "04_exportar", "06_princesa", "07_capitulo1", "08_capitulo2") {
    Write-Host "== $s"
    & $b -b -P "$d\scripts\$s.py" 2>&1 | Select-String -Pattern $patron
}
& $b -b "$d\salida\temayin.blend" -P "$d\scripts\render_prueba.py" -- temayin 2>&1 | Select-String -Pattern 'RENDERS OK|Error'
