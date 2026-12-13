param(
    [Parameter(Mandatory)][string]$BuildDir,
    [Parameter(Mandatory)][string]$OutDir,
    [Parameter(Mandatory)][version]$Version
)
$ErrorActionPreference = 'Stop'
if ($Version.Revision -lt 0 -or $Version -eq [version]'0.0.0.0') {
    throw 'Use a nonzero four-part test version.'
}
$source = (Resolve-Path -LiteralPath $BuildDir).Path
$out = (New-Item -ItemType Directory -Force -Path $OutDir).FullName
if ($out -eq $source -or $out.StartsWith($source + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'The output directory must not be inside the build directory.'
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot '../LICENSE') -Destination (Join-Path $source 'LICENSE.txt')
Copy-Item -LiteralPath (Join-Path $PSScriptRoot '../docs/zh-tw-preview.md') -Destination (Join-Path $source 'RELEASE.zh-TW.md')
$required = @('LICENSE.txt', 'RELEASE.zh-TW.md', 'BossModReborn.dll', 'BossModReborn.json', 'RebornMaterial.dll',
    'DefaultRotationPresets.json', 'RebornPresets.json')
$allowed = $required + @('PInvoke.User32.dll')
$inputFiles = @(Get-ChildItem -LiteralPath $source -File | Where-Object { $_.Name -in $allowed })
foreach ($name in $required) {
    if ($name -notin $inputFiles.Name) { throw "Missing dependency or metadata: $name" }
}
$zip = Join-Path $out 'latest.zip'
Compress-Archive -LiteralPath $inputFiles.FullName -DestinationPath $zip -Force
$check = Join-Path $out "verify-$([guid]::NewGuid().ToString('N'))"
try {
    Expand-Archive -LiteralPath $zip -DestinationPath $check
    $files = @(Get-ChildItem -LiteralPath $check -File)
    if ($files.Count -ne $inputFiles.Count) { throw 'Unexpected ZIP file count.' }
    foreach ($name in $required) {
        if ($name -notin $files.Name) { throw "File missing after extraction: $name" }
    }
    $manifest = Get-Content -LiteralPath (Join-Path $check 'BossModReborn.json') -Raw | ConvertFrom-Json
    $dll = Join-Path $check 'BossModReborn.dll'
    if ($manifest.RepoUrl -cne 'https://github.com/Xeagate/BossmodReborn' -or
        $manifest.InternalName -cne 'BossModReborn' -or $manifest.DalamudApiLevel -ne 15 -or
        [version]$manifest.AssemblyVersion -ne $Version -or
        [Reflection.AssemblyName]::GetAssemblyName($dll).Version -ne $Version) {
        throw 'Manifest identity, API level or assembly version mismatch.'
    }
    $hash = (Get-FileHash -Algorithm SHA256 -LiteralPath $zip).Hash.ToLowerInvariant()
    "$hash  latest.zip" | Set-Content -Encoding ascii -LiteralPath (Join-Path $out 'SHA256.txt')
    Write-Host "Verified BMR preview ZIP: version $Version, API 15, $($files.Count) files, SHA256 $hash"
}
finally {
    if (Test-Path -LiteralPath $check) { Remove-Item -LiteralPath $check -Recurse -Force }
}
