#requires -Version 7.4
param([ValidateSet('draw','shapes','present','boards','style')][string[]]$Scenes=@())
$ErrorActionPreference='Stop'
$PSNativeCommandUseErrorActionPreference=$true
if(Get-Process penartis -ErrorAction SilentlyContinue){throw 'An instance is already running. Capture will not disturb it.'}
Push-Location "$PSScriptRoot/capture"
try {
    dotnet build ../../penartis.sln -c Release
    dotnet run -c Release -- @Scenes
    node ../exports.mjs @Scenes
    node ../prepare.mjs
    node ../verify.mjs --captures
} finally {Pop-Location}
