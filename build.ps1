param([switch] $AssetsOnly)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $framework = Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319'
    $compiler = Join-Path $framework 'csc.exe'
    $flags = @('/nologo','/optimize+','/codepage:65001',"/lib:$framework\WPF",'/r:PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll')
    node MakeCursor.cjs
    if ($LASTEXITCODE) {throw 'Failed to build the CUR resource.'}
    if (!(Test-Path -LiteralPath 'obj')) { $null = New-Item -ItemType Directory -Path obj }
    & $compiler @flags /target:exe /out:obj\IconBuilder.exe IconBuilder.cs
    if ($LASTEXITCODE) {throw 'Failed to build IconBuilder.'}
    & .\obj\IconBuilder.exe
    if ($LASTEXITCODE) {throw 'Failed to create the icon.'}
    if (!$AssetsOnly) {
        & $compiler @flags /target:winexe /out:CursorSwitch.exe /win32manifest:app.manifest /win32icon:CursorSwitch.ico /resource:CursorSwitch.ico,Icon /resource:AeroMiddle.cur,Hand /resource:Main.xaml,Layout CursorSwitch.cs
        if ($LASTEXITCODE) {throw 'Failed to compile CursorSwitch.'}
    }
} finally { Pop-Location }
