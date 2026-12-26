# Compila Chispa RGB con el compilador que ya trae Windows.
param([string]$Salida = "$PSScriptRoot\ChispaRGB.exe")
$ErrorActionPreference = 'Stop'
$p = $PSScriptRoot
$fuentes = 'Hid', 'Equipos', 'Gpu', 'Acento', 'Musica', 'Controles', 'Ventana', 'Chispa' | ForEach-Object { "$p\$_.cs" }
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize /nowarn:1690 /codepage:65001 /target:winexe /platform:x64 `
    /win32icon:"$p\chispa.ico" /out:"$Salida" /r:System.Windows.Forms.dll /r:System.Drawing.dll $fuentes
if ($LASTEXITCODE -ne 0) { throw 'No compilo' }
"$(Split-Path $Salida -Leaf) $((Get-Item $Salida).Length) bytes"
