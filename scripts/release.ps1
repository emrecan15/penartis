$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$release = Join-Path $root 'artifacts\release'
$stage = Join-Path $root ('artifacts\publish-' + [guid]::NewGuid())
$compiler = @(
    (Get-Command ISCC.exe -ErrorAction SilentlyContinue).Source
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
    ([Environment]::GetFolderPath('ProgramFilesX86') + '\Inno Setup 6\ISCC.exe')
) | Where-Object { $_ -and (Test-Path -LiteralPath $_) } | Select-Object -First 1
if (!$compiler) { throw 'Install Inno Setup 6 first.' }
New-Item -ItemType Directory -Force -Path $release | Out-Null
dotnet publish "$root\src\penartis\penartis.csproj" -c Release -r win-x64 --self-contained true -o $stage -p:DebugType=None -p:DebugSymbols=false
if ($LASTEXITCODE) { throw 'Publish failed.' }
foreach ($file in 'penartis.exe','penartis.dll','hostfxr.dll','coreclr.dll','PresentationCore.dll','PresentationFramework.dll','wpfgfx_cor3.dll') {
    if (!(Test-Path -LiteralPath (Join-Path $stage $file))) { throw "Missing $file" }
}
$version = ([xml](Get-Content -Raw "$root\src\penartis\penartis.csproj")).SelectSingleNode('/Project/PropertyGroup/Version').InnerText
if ($version -notmatch '^\d+\.\d+\.\d+$') { throw 'Invalid release version.' }
function Test-Metadata([string]$path) {
    $info = (Get-Item -LiteralPath $path).VersionInfo
    if ($info.ProductVersion.Trim() -ne $version -or $info.ProductName.Trim() -cne 'Penartis' -or $info.CompanyName.Trim() -cne 'Emre Can') {
        throw "Unexpected product metadata in $path ($($info.ProductVersion), $($info.ProductName), $($info.CompanyName))"
    }
}
Test-Metadata "$stage\penartis.exe"
& $compiler /Qp "/DAppVersion=$version" "/DPublishDir=$stage" "/O$release" "$PSScriptRoot\penartis.iss"
if ($LASTEXITCODE) { throw 'Installer compilation failed.' }
Test-Metadata "$release\penartis-setup-x64.exe"
$zip = Join-Path $release 'penartis-portable-x64.zip'
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory($stage, "$stage.zip")
Move-Item -LiteralPath "$stage.zip" -Destination $zip -Force
$files = @("$release\penartis-setup-x64.exe", $zip)
$hashes = foreach ($file in $files) {
    $hash = (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash.ToLowerInvariant()
    "$hash  $(Split-Path -Leaf $file)"
}
$hashes | Set-Content -LiteralPath "$release\SHA256SUMS.txt" -Encoding ascii
$hashes
# Only remove the unique publish tree created by this invocation.
if ((Resolve-Path -LiteralPath $stage).Path -eq $stage -and (Split-Path $stage -Parent) -eq (Join-Path $root 'artifacts') -and (Split-Path $stage -Leaf) -match '^publish-[a-f0-9-]{36}$') {
    Remove-Item -LiteralPath $stage -Recurse -Force
}
