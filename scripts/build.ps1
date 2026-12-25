param(
    [string]$GameDir = "",
    [string]$ZigPath = "",
    [string]$OutputDir = "",
    [switch]$SkipNative
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
if (-not $OutputDir) { $OutputDir = Join-Path $root "build" }
New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null
$helperDir = Join-Path $root "build\helper"
$assetDir = Join-Path $root "assets"
$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path -LiteralPath $csc)) { throw "Cannot find .NET Framework 4.x csc.exe: $csc" }

if (-not $GameDir) {
    $candidates = @()
    try {
        $steam = (Get-ItemProperty "HKLM:\SOFTWARE\WOW6432Node\Valve\Steam" -ErrorAction Stop).InstallPath
        if ($steam) { $candidates += (Join-Path $steam ("steamapps\common\M" + [char]0xE4 + "rchen Forest")) }
    } catch {}
    $candidates += ("C:\Program Files (x86)\Steam\steamapps\common\M" + [char]0xE4 + "rchen Forest")
    $GameDir = $candidates | Where-Object { $_ -and (Test-Path -LiteralPath $_) } | Select-Object -First 1
}
if (-not $GameDir -or -not (Test-Path -LiteralPath $GameDir)) {
    throw "Game directory not found. Pass it with -GameDir."
}

$managed = Join-Path $GameDir "Marchen Forest_Data\Managed"
$core = Join-Path $GameDir "BepInEx\core"
if (-not (Test-Path -LiteralPath (Join-Path $managed "ORKFramework.dll"))) { throw "Missing game assembly: $managed\ORKFramework.dll" }
if (-not (Test-Path -LiteralPath (Join-Path $core "0Harmony.dll"))) { throw "Missing BepInEx core dependencies: $core\0Harmony.dll" }

New-Item -ItemType Directory -Force -Path $helperDir | Out-Null
foreach ($name in @("0Harmony.dll", "MonoMod.RuntimeDetour.dll", "MonoMod.Utils.dll", "Mono.Cecil.dll", "Mono.Cecil.Mdb.dll", "Mono.Cecil.Pdb.dll", "Mono.Cecil.Rocks.dll")) {
    Copy-Item -LiteralPath (Join-Path $core $name) -Destination (Join-Path $helperDir $name) -Force
}

$helperOut = Join-Path $helperDir "MarchenHelperV15.dll"
$baseRefs = @(
    "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\mscorlib.dll",
    "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.dll",
    "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Core.dll"
)
$helperRefs = $baseRefs + @(
    (Join-Path $managed "UnityEngine.dll"),
    (Join-Path $managed "UnityEngine.CoreModule.dll"),
    (Join-Path $managed "ORKFramework.dll"),
    (Join-Path $managed "ORKFrameworkCore.dll"),
    (Join-Path $core "0Harmony.dll")
)
$argsHelper = @("/nologo", "/target:library", "/optimize+", "/platform:x64", "/out:$helperOut")
$argsHelper += $helperRefs | ForEach-Object { "/r:$_" }
$argsHelper += (Join-Path $root "src\Helper\Helper.cs")
& $csc @argsHelper
if ($LASTEXITCODE -ne 0) { throw "Failed to build MarchenHelperV15.dll" }

$bootstrapOut = Join-Path $helperDir "MarchenBootstrap.dll"
if (-not $SkipNative) {
    if (-not $ZigPath) {
        $localZig = Get-ChildItem -LiteralPath (Join-Path $root "tools") -Recurse -Filter "zig.exe" -ErrorAction SilentlyContinue | Select-Object -First 1
        if ($localZig) { $ZigPath = $localZig.FullName }
    }
    if (-not $ZigPath) { $ZigPath = (Get-Command zig -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Source -ErrorAction SilentlyContinue) }
    if (-not $ZigPath) { throw "Zig 0.13+ not found. Install Zig and pass -ZigPath, or put MarchenBootstrap.dll in build/helper and use -SkipNative." }
    & $ZigPath cc -target x86_64-windows-gnu -shared -O2 -s -o $bootstrapOut (Join-Path $root "src\Bootstrap\bootstrap.c")
    if ($LASTEXITCODE -ne 0) { throw "Failed to build MarchenBootstrap.dll" }
}
if (-not (Test-Path -LiteralPath $bootstrapOut)) { throw "Missing $bootstrapOut" }

$exeOut = Join-Path $OutputDir "MarchenForestTrainer.exe"
if (Test-Path -LiteralPath $exeOut) { Remove-Item -LiteralPath $exeOut -Force }
$argsExe = @(
    "/nologo", "/target:winexe", "/optimize+", "/platform:x64",
    "/win32manifest:$(Join-Path $root 'src\Trainer\app.manifest')",
    "/win32icon:$(Join-Path $assetDir 'icon.ico')",
    "/out:$exeOut"
)
$argsExe += $baseRefs + @(
    "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Windows.Forms.dll",
    "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Drawing.dll"
) | ForEach-Object { "/r:$_" }
foreach ($name in @("MarchenBootstrap.dll", "MarchenHelperV15.dll", "0Harmony.dll", "MonoMod.RuntimeDetour.dll", "MonoMod.Utils.dll", "Mono.Cecil.dll", "Mono.Cecil.Mdb.dll", "Mono.Cecil.Pdb.dll", "Mono.Cecil.Rocks.dll")) {
    $argsExe += "/resource:$(Join-Path $helperDir $name),$name"
}
$argsExe += "/resource:$(Join-Path $assetDir 'background.jpg'),bg.jpg"
$argsExe += "/resource:$(Join-Path $assetDir 'icon.png'),icon.png"
$argsExe += "/resource:$(Join-Path $assetDir 'rickroll.jpg'),rickroll.jpg"
$argsExe += "/resource:$(Join-Path $assetDir 'flag_zh.png'),flag_zh.png"
$argsExe += "/resource:$(Join-Path $assetDir 'flag_tw.png'),flag_tw.png"
$argsExe += "/resource:$(Join-Path $assetDir 'flag_en.png'),flag_en.png"
$argsExe += "/resource:$(Join-Path $assetDir 'flag_ja.png'),flag_ja.png"
$argsExe += "/resource:$(Join-Path $assetDir 'flag_ko.png'),flag_ko.png"
$argsExe += "/resource:$(Join-Path $assetDir 'github.png'),github.png"
$argsExe += "/resource:$(Join-Path $root 'lang\zh-CN.txt'),lang_zh-CN.txt"
$argsExe += "/resource:$(Join-Path $root 'lang\zh-TW.txt'),lang_zh-TW.txt"
$argsExe += "/resource:$(Join-Path $root 'lang\en-US.txt'),lang_en-US.txt"
$argsExe += "/resource:$(Join-Path $root 'lang\ja-JP.txt'),lang_ja-JP.txt"
$argsExe += "/resource:$(Join-Path $root 'lang\ko-KR.txt'),lang_ko-KR.txt"
$argsExe += @(
    (Join-Path $root "src\Trainer\Program.cs"),
    (Join-Path $root "src\Trainer\Native.cs"),
    (Join-Path $root "src\Trainer\HelperClient.cs"),
    (Join-Path $root "src\Trainer\ItemGridControl.cs"),
    (Join-Path $root "src\Trainer\FlatIconButton.cs"),
    (Join-Path $root "src\Trainer\BufferedFlowLayoutPanel.cs"),
    (Join-Path $root "src\Trainer\TabHeaderButton.cs"),
    (Join-Path $root "src\Trainer\Localization.cs"),
    (Join-Path $root "src\Trainer\ScrollingLabel.cs"),
    (Join-Path $root "src\Trainer\Theme.cs"),
    (Join-Path $root "src\Trainer\ThemedControls.cs"),
    (Join-Path $root "src\Trainer\AppDialog.cs"),
    (Join-Path $root "src\Trainer\AssemblyInfo.cs"),
    (Join-Path $root "src\Trainer\MainForm.cs")
)
& $csc @argsExe
if ($LASTEXITCODE -ne 0) { throw "Failed to build MarchenForestTrainer.exe" }
Write-Host "Build OK: $exeOut"
