param([switch]$Test)
$ErrorActionPreference = 'Stop'
$fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $fx 'csc.exe'
if (!(Test-Path -LiteralPath $compiler)) { throw 'Requires 64-bit Windows and .NET Framework 4.8.' }
$options = @('/nologo', '/codepage:65001', '/optimize+', "/lib:$fx\WPF",
    '/r:WindowsBase.dll,PresentationCore.dll,PresentationFramework.dll,System.Xaml.dll,System.Windows.Forms.dll,System.Drawing.dll')
Push-Location -LiteralPath $PSScriptRoot
try {
    New-Item -ItemType Directory -Path 'dist' -Force | Out-Null
    & $compiler @options /target:winexe '/out:dist\夜航世界钟.scr' NightClock.cs
    if ($LASTEXITCODE) { throw 'Screen saver build failed.' }
    if ($Test) {
        & $compiler @options /target:exe /main:Check /out:dist\Check.exe NightClock.cs tests\Check.cs
        if ($LASTEXITCODE) { throw 'Test build failed.' }
        & .\dist\Check.exe
        if ($LASTEXITCODE) { throw 'Screen saver tests failed.' }
    }
} finally {
    Pop-Location
}
