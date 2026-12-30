#requires -Version 7.0
[CmdletBinding(DefaultParameterSetName='Development')]
param(
    [Parameter(Mandatory, ParameterSetName='Production')][switch]$Production,
    [Parameter(Mandatory, ParameterSetName='Store')][string]$IdentityName,
    [Parameter(Mandatory, ParameterSetName='Store')][string]$Publisher,
    [Parameter(Mandatory, ParameterSetName='Store')][string]$PublisherDisplayName,
    [Parameter(ParameterSetName='Development')]
    [Parameter(ParameterSetName='Store')][switch]$EnableSupport
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/../..").Path
$out = Join-Path $root 'artifacts/msix'
$project = Join-Path $root 'src/penartis/penartis.csproj'
$version = ([xml](Get-Content -Raw $project)).SelectSingleNode('/Project/PropertyGroup/Version').InnerText
if ($Production) {
    $config = Import-PowerShellDataFile "$PSScriptRoot/store.psd1"
    $IdentityName = $config.IdentityName
    $Publisher = $config.Publisher
    $PublisherDisplayName = $config.PublisherDisplayName
    $EnableSupport = [switch]$config.EnableSupport
}
$store = $Production -or $PSCmdlet.ParameterSetName -eq 'Store'
$flavor = if ($store) { 'store' } else { 'dev' }
$package = "$out/penartis-$version-$flavor-x64.msix"
$manifest = [xml](Get-Content -Raw "$PSScriptRoot/AppxManifest.xml")
$identity = $manifest.Package.Identity
$identity.Version = "$version.0"
if ($store) {
    if ($IdentityName -eq $identity.Name -or $Publisher -eq $identity.Publisher) { throw 'Use Partner Center identity values.' }
    $identity.Name = $IdentityName
    $identity.Publisher = $Publisher
    $manifest.Package.Properties.PublisherDisplayName = $PublisherDisplayName
}

# A fresh publish directory prevents stale runtime files or support flags crossing builds.
$stage = Join-Path $out ([guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $stage | Out-Null
try {
    dotnet publish $project -c Release -r win-x64 --self-contained true -p:PenartisMsix=true -p:DebugType=None -p:DebugSymbols=false --artifacts-path "$out/build" -o $stage
    if ($LASTEXITCODE) { throw 'MSIX publish failed.' }
    $manifest.Save("$stage/AppxManifest.xml")
    if ($EnableSupport) { New-Item -ItemType File "$stage/support.enabled" | Out-Null }

    New-Item -ItemType Directory "$stage/Assets" | Out-Null
    foreach ($size in 44,50,150) { Copy-Item -LiteralPath "$PSScriptRoot/logo$size.png" -Destination "$stage/Assets" }

    $assets = Get-Content -Raw "$out/build/obj/penartis/project.assets.json" | ConvertFrom-Json
    $sdk = $assets.project.frameworks.PSObject.Properties.Value.downloadDependencies |
        Where-Object name -eq 'Microsoft.Windows.SDK.BuildTools'
    $sdkVersion = $sdk.version.TrimStart('[').Split(',')[0]
    $tool = foreach ($folder in $assets.packageFolders.PSObject.Properties.Name) {
        Get-Item "$folder/microsoft.windows.sdk.buildtools/$sdkVersion/bin/*/x64/makeappx.exe" -ErrorAction SilentlyContinue
    }
    if (!$tool) { throw 'Windows SDK MakeAppx not found.' }
    & @($tool)[0].FullName pack /o /d $stage /p $package
    if ($LASTEXITCODE) { throw 'MakeAppx validation or packing failed.' }

    $zip = [IO.Compression.ZipFile]::OpenRead($package)
    try {
        foreach ($file in 'penartis.exe','penartis.dll','hostfxr.dll','coreclr.dll','System.Private.CoreLib.dll',
            'PresentationFramework.dll','wpfgfx_cor3.dll','Microsoft.Windows.SDK.NET.dll','WinRT.Runtime.dll',
            'Assets/logo44.png','Assets/logo50.png','Assets/logo150.png','AppxBlockMap.xml') {
            if (!$zip.GetEntry($file).Length) { throw "Missing or empty $file" }
        }
        $packed = [xml]::new()
        $stream = $zip.GetEntry('AppxManifest.xml').Open()
        try { $packed.Load($stream) } finally { $stream.Dispose() }
        $id = $packed.Package.Identity
        $app = $packed.Package.Applications.Application
        $task = $app.Extensions.Extension.StartupTask
        if ($zip.GetEntry('AppxSignature.p7x') -or
            $id.Name -cne $identity.Name -or $id.Publisher -cne $identity.Publisher -or
            $packed.Package.Properties.PublisherDisplayName -cne $manifest.Package.Properties.PublisherDisplayName -or
            $packed.Package.Dependencies.TargetDeviceFamily.Name -cne 'Windows.Desktop' -or
            $packed.Package.Dependencies.TargetDeviceFamily.MinVersion -ne '10.0.19041.0' -or
            $packed.Package.Dependencies.PackageDependency -or
            $packed.Package.Capabilities.ChildNodes.Count -ne 1 -or
            $app.RuntimeBehavior -cne 'packagedClassicApp' -or
            $app.Extensions.Extension.Category -cne 'windows.startupTask' -or
            $packed.Package.Properties.DisplayName -cne 'Penartis – Screen Pen' -or
            $app.VisualElements.DisplayName -cne 'Penartis – Screen Pen' -or
            $id.Version -ne "$version.0" -or $id.ProcessorArchitecture -ne 'x64' -or
            $app.Executable -ne 'penartis.exe' -or $app.TrustLevel -ne 'mediumIL' -or
            $packed.Package.Capabilities.Capability.Name -cne 'runFullTrust' -or
            $task.TaskId -cne 'penartisStartup' -or $task.Enabled -ne 'false' -or
            [bool]$zip.GetEntry('support.enabled') -ne $EnableSupport.IsPresent) { throw 'Invalid MSIX metadata.' }
    } finally { $zip.Dispose() }
    Write-Output "Validated unsigned package: $package"
} finally {
    if ((Resolve-Path -LiteralPath $stage).Path -eq $stage -and (Split-Path $stage -Parent) -eq $out) {
        Remove-Item -LiteralPath $stage -Recurse -Force
    }
}
