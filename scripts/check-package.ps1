param([switch]$Install, [switch]$CleanRunner)
$ErrorActionPreference='Stop'
if ($CleanRunner -and (!$Install -or $env:PENARTIS_RUNNER -ne 'github-hosted')) {
    throw 'Default-path installation is only for a clean GitHub-hosted runner.'
}
$root=Split-Path -Parent $PSScriptRoot
$release=Join-Path $root 'artifacts\release'
if (Get-Process penartis -ErrorAction SilentlyContinue) { throw 'Close Penartis before package checks.' }
$work=Join-Path $root ('artifacts\qa-'+[guid]::NewGuid())
New-Item -ItemType Directory -Path $work | Out-Null
foreach($name in 'penartis-portable-x64.zip','penartis-setup-x64.exe'){
    $sha=(Get-FileHash -Algorithm SHA256 -LiteralPath "$release\$name").Hash.ToLowerInvariant()
    if((Get-Content -LiteralPath "$release\SHA256SUMS.txt") -notcontains "$sha  $name"){throw "Checksum mismatch: $name"}
}
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::ExtractToDirectory("$release\penartis-portable-x64.zip","$work\portable")
if (Get-ChildItem "$work\portable" -Recurse -Filter 'penflow*') { throw 'Obsolete product in ZIP.' }
# The executable and Inno stub both embed the official ICO's 256px PNG.
$ico=[IO.File]::ReadAllBytes("$root\src\penartis\Resources\penartis.ico")
$offset=[BitConverter]::ToInt32($ico,18)
$size=[BitConverter]::ToInt32($ico,14)
$binary=[Text.Encoding]::GetEncoding(28591)
$png=$binary.GetString($ico,$offset,$size)
foreach ($exe in "$work\portable\penartis.exe","$release\penartis-setup-x64.exe") {
    if (!$binary.GetString([IO.File]::ReadAllBytes($exe)).Contains($png)) { throw "Missing product icon in $exe" }
}
Add-Type @"
using System;
using System.Runtime.InteropServices;
public class PackageWindow {
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h,int m,int w,int l);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr FindWindow(string cls,string name);
    public static IntPtr Toolbar(){return FindWindow(null,"Penartis");}
}
"@
function Test-Distribution([string]$directory) {
    $metadata=(Get-Item "$directory\penartis.exe").VersionInfo
    $version=([xml](Get-Content -Raw "$root\src\penartis\penartis.csproj")).SelectSingleNode('/Project/PropertyGroup/Version').InnerText
    if ($metadata.ProductVersion -ne $version -or $metadata.ProductName -cne 'Penartis' -or
        $metadata.CompanyName -cne 'Emre Can' -or $metadata.FileDescription -cne 'Penartis') {throw 'Unexpected executable metadata.'}
    $profile=$env:PENARTIS_PROFILE
    $env:PENARTIS_PROFILE=if ($CleanRunner -and $directory -eq $destination) { $null } else { '1' }
    try { $app=Start-Process -FilePath "$directory\penartis.exe" -WorkingDirectory $directory -WindowStyle Hidden -PassThru }
    finally { $env:PENARTIS_PROFILE=$profile }
    $deadline=(Get-Date).AddSeconds(20)
    do {
        Start-Sleep -Milliseconds 100
        $handle=[PackageWindow]::Toolbar()
    } until ([PackageWindow]::IsWindowVisible($handle) -or $app.HasExited -or (Get-Date) -gt $deadline)
    if($app.HasExited -or ![PackageWindow]::IsWindowVisible($handle)){throw 'No visible toolbar.'}
    try {
        Start-Sleep -Milliseconds 650
        $app.Refresh()
        $modules=$app.Modules | Where-Object ModuleName -in 'coreclr.dll','hostfxr.dll','wpfgfx_cor3.dll'
        if (!($modules | Where-Object ModuleName -eq 'coreclr.dll')) {throw 'Missing runtime.'}
        foreach($module in $modules){
            if((Split-Path $module.FileName -Parent) -ne $directory){throw "External runtime: $($module.FileName)"}
        }
        "Verified visible toolbar and bundled runtime in $directory"
    } finally {
        [void][PackageWindow]::PostMessage($handle,0x312,88,0)
        if(!$app.WaitForExit(8000) -or $app.ExitCode){throw 'Application did not exit cleanly.'}
    }
}
Test-Distribution "$work\portable"
if(!$Install){return}

$uninstallKey='HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\{6849BD9E-2348-45F4-8596-7C66A6C2FBFF}_is1'
$link=Join-Path ([Environment]::GetFolderPath('Programs')) 'Penartis.lnk'
if((Test-Path -LiteralPath $uninstallKey) -or (Test-Path -LiteralPath $link)){throw 'Use a Windows account without an existing Penartis installation.'}
$settings="$env:LOCALAPPDATA\penartis\settings.json"
if(Test-Path $settings){$before=(Get-FileHash $settings).Hash}
$destination="$work\installed"
$location=@("/DIR=`"$destination`"")
if ($CleanRunner) {
    $destination="$env:LOCALAPPDATA\Programs\penartis"
    if ($before -or (Test-Path $destination) -or (Test-Path "$settings.bak")) { throw 'Expected a clean account.' }
    $location=@()
}
function Invoke-Setup([string]$file,[string[]]$options) {
    $result=Start-Process -FilePath $file -ArgumentList $options -WindowStyle Hidden -PassThru -Wait
    if($result.ExitCode){throw "$file exited with $($result.ExitCode)"}
}
$flags=@('/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART')
try {
    foreach ($step in 'install','upgrade'){
        Invoke-Setup "$release\penartis-setup-x64.exe" ($flags+$location+@('/TASKS=""', "/LOG=`"$work\$step.log`""))
        if(!(Test-Path -LiteralPath $link)){throw 'Missing Start Menu shortcut.'}
        if(!(Test-Path -LiteralPath $uninstallKey)){throw 'Missing uninstall key.'}
        $entry=Get-ItemProperty -LiteralPath $uninstallKey
        if ($entry.DisplayName -cne 'Penartis' -or $entry.Publisher -cne 'Emre Can' -or
            $entry.DisplayVersion -ne (Get-Item "$destination\penartis.exe").VersionInfo.ProductVersion){throw 'Unexpected Installed Apps metadata.'}
        Test-Distribution $destination
        if ($CleanRunner) {
            if ((Get-Content -Raw $settings | ConvertFrom-Json).Accent -cne '#F2B66D') { throw 'Wrong default accent.' }
            "Verified default path and Soft Amber"
        }
        "$step passed"
    }
}finally{
    if(Test-Path -LiteralPath "$destination\unins000.exe"){
        Invoke-Setup "$destination\unins000.exe" $flags
    }
}
if((Test-Path "$destination\penartis.exe") -or (Test-Path -LiteralPath $link) -or (Test-Path -LiteralPath $uninstallKey)){throw 'Incomplete uninstall.'}
if($before -and $before -ne (Get-FileHash $settings).Hash){throw 'Preferences changed.'}
'Uninstall and settings preservation passed.'
