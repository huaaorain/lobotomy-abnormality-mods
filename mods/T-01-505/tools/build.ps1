[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$ManagedDirectory,
    [string]$BaseAssembly,
    [string]$HarmonyAssembly,
    [string]$CscDll,
    [ValidatePattern('^(?!\.{1,2}$)[A-Za-z0-9][A-Za-z0-9._-]*$')]
    [string]$OutputDirectoryName = 'out',
    [ValidatePattern('^\d+\.\d+\.\d+$')]
    [string]$Version = '0.1.0',
    [switch]$Package
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$assets = Join-Path $root 'runtime/PVZZombie'
$managed = (Resolve-Path -LiteralPath $ManagedDirectory).Path
if (-not $BaseAssembly) { $BaseAssembly = Join-Path $managed 'Assembly-CSharp.dll' }
if (-not $HarmonyAssembly) { $HarmonyAssembly = Join-Path (Split-Path -Parent (Resolve-Path -LiteralPath $BaseAssembly).Path) '0Harmony.dll' }
$references = @('mscorlib.dll', 'System.dll', 'System.Core.dll', 'System.Xml.dll') | ForEach-Object { Join-Path $managed $_ }
$unity = @(Get-ChildItem -LiteralPath $managed -File -Filter 'UnityEngine*.dll' | Sort-Object Name)
if ($unity.Count -eq 0) { throw 'UnityEngine assemblies are missing from the game Managed directory.' }
$references += $BaseAssembly
$references += @($unity | ForEach-Object { $_.FullName })
$references += $HarmonyAssembly
$references = @($references | ForEach-Object { (Resolve-Path -LiteralPath $_).Path })

$dotnet = (Get-Command dotnet -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
if (-not $CscDll) {
    $sdk = @(& $dotnet --list-sdks | Where-Object { $_ -match '^(\S+)\s+\[(.+)\]\s*$' } | Select-Object -Last 1)
    if (-not $sdk -or $sdk[0] -notmatch '^(\S+)\s+\[(.+)\]\s*$') { throw 'Install a .NET SDK, or pass its Roslyn csc.dll explicitly.' }
    $CscDll = Join-Path (Join-Path $Matches[2] $Matches[1]) 'Roslyn/bincore/csc.dll'
}
$compiler = (Resolve-Path -LiteralPath $CscDll).Path
$sources = @(Get-ChildItem -LiteralPath (Join-Path $root 'src/Shared') -File -Filter '*.cs' | Sort-Object Name)
$sources += @(Get-ChildItem -LiteralPath (Join-Path $root 'src/PVZZombie') -File -Filter '*.cs' | Sort-Object Name)

$out = Join-Path $root $OutputDirectoryName
New-Item -ItemType Directory -Force -Path $out | Out-Null
if ((Get-Item -LiteralPath $out).Attributes.HasFlag([IO.FileAttributes]::ReparsePoint)) {
    throw 'The output directory must be a regular directory inside the module.'
}
$stage = Join-Path $out ('build-' + [Guid]::NewGuid().ToString('N'))
$built = Join-Path $stage 'PVZZombie'
$installed = Join-Path $out 'PVZZombie'
$backup = Join-Path $stage 'previous'
New-Item -ItemType Directory -Path $stage | Out-Null
try {
    Copy-Item -LiteralPath $assets -Destination $built -Recurse
    $argsForCsc = @($compiler, '/nologo', '/noconfig', '/nostdlib+', '/target:library',
                    '/platform:anycpu', '/optimize+', '/langversion:5', '/deterministic+',
                    ('/out:' + (Join-Path $built 'PVZZombie.dll')))
    $argsForCsc += @($references | ForEach-Object { '/reference:' + $_ })
    $argsForCsc += @($sources | ForEach-Object { $_.FullName })
    & $dotnet @argsForCsc
    if ($LASTEXITCODE -ne 0) { throw "C# compilation failed ($LASTEXITCODE)." }

    $zipName = 'PVZZombie-' + $Version + '.zip'
    if ($Package) {
        Compress-Archive -LiteralPath $built -DestinationPath (Join-Path $stage $zipName) -CompressionLevel Optimal
    }
    # Switch in a complete tree only. Removed runtime files do not survive a rebuild.
    if (Test-Path -LiteralPath $installed) {
        $old = Get-Item -LiteralPath $installed
        if (-not $old.PSIsContainer -or $old.Attributes.HasFlag([IO.FileAttributes]::ReparsePoint)) {
            throw 'Unexpected object at out/PVZZombie.'
        }
        Move-Item -LiteralPath $installed -Destination $backup
    }
    try {
        Move-Item -LiteralPath $built -Destination $installed
    }
    catch {
        if (Test-Path -LiteralPath $backup) { Move-Item -LiteralPath $backup -Destination $installed }
        throw
    }
    if ($Package) {
        Move-Item -LiteralPath (Join-Path $stage $zipName) -Destination (Join-Path $out $zipName) -Force
        Write-Output (Join-Path $out $zipName)
    }
    Write-Output $installed
}
finally {
    if (Test-Path -LiteralPath $stage) {
        $resolvedStage = (Resolve-Path -LiteralPath $stage).Path
        $expectedParent = (Resolve-Path -LiteralPath $out).Path
        if ((Split-Path -Parent $resolvedStage) -ne $expectedParent -or (Split-Path -Leaf $resolvedStage) -notmatch '^build-[0-9a-f]{32}$') {
            throw 'Unexpected path during build cleanup.'
        }
        Remove-Item -LiteralPath $resolvedStage -Recurse -Force
    }
}
