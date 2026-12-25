$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = 'C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\Roslyn\csc.exe'
$fx = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$outDir = Join-Path $root 'bin'
$outExe = Join-Path $outDir 'LocalAccountLab.exe'

if (-not (Test-Path $csc)) {
    throw "找不到 Roslyn csc：$csc"
}

New-Item -ItemType Directory -Force -Path $outDir | Out-Null

$sources = @(
    (Join-Path $root 'Program.cs'),
    (Join-Path $root 'MainForm.cs'),
    (Join-Path $root 'AccountService.cs'),
    (Join-Path $root 'AccountModels.cs'),
    (Join-Path $root 'NativeMethods.cs')
)

$manifest = Join-Path $root 'app.manifest'
$refs = @(
    "/r:$(Join-Path $fx 'System.dll')",
    "/r:$(Join-Path $fx 'System.Core.dll')",
    "/r:$(Join-Path $fx 'System.Drawing.dll')",
    "/r:$(Join-Path $fx 'System.Windows.Forms.dll')"
)

& $csc `
    /nologo `
    /target:winexe `
    /platform:anycpu `
    /optimize+ `
    /utf8output `
    /codepage:65001 `
    "/win32manifest:$manifest" `
    $refs `
    "/out:$outExe" `
    $sources

if ($LASTEXITCODE -ne 0) {
    throw "编译失败，退出码 $LASTEXITCODE"
}

Write-Host "已生成 $outExe"
