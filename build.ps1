# Compile the desktop app without starting a world or running any tests.
$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler -PathType Leaf)) {
    throw '需要 64 位 Windows 和 .NET Framework 4.x 内置的 C# 编译器。'
}
& (Join-Path $PSScriptRoot 'outputs\验证.ps1') -BuildOnly
