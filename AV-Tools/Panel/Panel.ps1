param([switch]$Test,[switch]$Compile)
$ErrorActionPreference='Stop'
$dll=Join-Path $PSScriptRoot 'AvTools-3.2.0.dll'
Add-Type -AssemblyName System.Windows.Forms
[void][Reflection.Assembly]::LoadFrom($dll)
if(!$Compile){[AVPanel]::Run($PSScriptRoot,[bool]$Test)}
