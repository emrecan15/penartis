#requires -Version 7.0
[CmdletBinding(DefaultParameterSetName='Development')]
param(
    [Parameter(Mandatory, ParameterSetName='Store')][string]$IdentityName,
    [Parameter(Mandatory, ParameterSetName='Store')][string]$Publisher,
    [Parameter(Mandatory, ParameterSetName='Store')][string]$PublisherDisplayName,
    [switch]$EnableSupport
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/../..").Path
$out = Join-Path $root 'artifacts/msix'
$project = Join-Path $root 'src/penflow/penflow.csproj'
$version = ([xml](Get-Content -Raw $project)).Project.PropertyGroup[0].Version
$store = $PSCmdlet.ParameterSetName -eq 'Store'
$flavor = if ($store) { 'store' } else { 'dev' }
$package = "$out/penflow-$version-$flavor-x64.msix"
$manifest = [xml](Get-Content -Raw "$PSScriptRoot/AppxManifest.xml")
$identity = $manifest.Package.Identity
$identity.Version = "$version.0"
if ($store) {
    if ($IdentityName -eq $identity.Name -or $Publisher -eq $identity.Publisher) { throw 'Use Partner Center identity values.' }
    $identity.Name = $IdentityName
    $identity.Publisher = $Publisher
    $manifest.Package.Properties.PublisherDisplayName = $PublisherDisplayName
    $manifest.Package.Properties.DisplayName = 'PenFlow'
    $manifest.Package.Applications.Application.VisualElements.DisplayName = 'PenFlow'
    $manifest.Package.Applications.Application.Extensions.Extension.StartupTask.DisplayName = 'PenFlow'
}

# A fresh publish directory prevents stale runtime files or support flags crossing builds.
$stage = Join-Path $out ([guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $stage | Out-Null
try {
    dotnet publish $project -c Release -r win-x64 --self-contained true -p:PenFlowMsix=true -p:DebugType=None -p:DebugSymbols=false --artifacts-path "$out/build" -o $stage
    if ($LASTEXITCODE) { throw 'MSIX publish failed.' }
    $manifest.Save("$stage/AppxManifest.xml")
    if ($EnableSupport) { New-Item -ItemType File "$stage/support.enabled" | Out-Null }

    Add-Type -AssemblyName System.Drawing
    New-Item -ItemType Directory "$stage/Assets" | Out-Null
    $icon = [Drawing.Icon]::new("$root/src/penflow/Resources/penflow.ico", 256, 256)
    $source = $icon.ToBitmap()
    try {
        foreach ($size in 44,50,150) {
            $image = [Drawing.Bitmap]::new($source, $size, $size)
            try { $image.Save("$stage/Assets/logo$size.png", [Drawing.Imaging.ImageFormat]::Png) }
            finally { $image.Dispose() }
        }
    } finally { $source.Dispose(); $icon.Dispose() }

    $assets = Get-Content -Raw "$out/build/obj/penflow/project.assets.json" | ConvertFrom-Json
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
        foreach ($file in 'penflow.exe','penflow.dll','hostfxr.dll','coreclr.dll','System.Private.CoreLib.dll',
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
        if ($id.Name -cne $identity.Name -or $id.Publisher -cne $identity.Publisher -or
            $id.Version -ne "$version.0" -or $id.ProcessorArchitecture -ne 'x64' -or
            $app.Executable -ne 'penflow.exe' -or $app.TrustLevel -ne 'mediumIL' -or
            $packed.Package.Capabilities.Capability.Name -cne 'runFullTrust' -or
            $task.TaskId -cne 'penflowStartup' -or $task.Enabled -ne 'false' -or
            [bool]$zip.GetEntry('support.enabled') -ne $EnableSupport.IsPresent) { throw 'Invalid MSIX metadata.' }
    } finally { $zip.Dispose() }
    Write-Output "Validated unsigned package: $package"
} finally {
    if ((Resolve-Path -LiteralPath $stage).Path -eq $stage -and (Split-Path $stage -Parent) -eq $out) {
        Remove-Item -LiteralPath $stage -Recurse -Force
    }
}
