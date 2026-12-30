#Requires -Version 7.4
[CmdletBinding()]
param(
    [ValidateSet('Check','Build','Launch','Report','View')]
    [string]$Action = 'Check',
    [string]$GameDir = "$env:APPDATA/VSLGameVersions/Vintagestory",
    [switch]$Once,
    [switch]$Watch,
    [switch]$Details
)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$root = Split-Path $PSScriptRoot
$data = "$env:APPDATA/VintagestoryData"
$toolPath = "$root/toolkit/bin/devmods"
$tool = "$toolPath/potterytoolkit"
$version = (Get-Content "$root/modinfo.json" -Raw | ConvertFrom-Json).version
$zip = "$root/dist/PottersCraft-$version.zip"
$installed = "$data/Mods/PottersCraft-$version.zip"

function Get-PlayerAssemblyHash($path) {
    $archive = [IO.Compression.ZipFile]::OpenRead($path)
    try {
        $stream = $archive.GetEntry('PottersCraft.dll').Open()
        try { (Get-FileHash -InputStream $stream).Hash } finally { $stream.Dispose() }
    } finally { $archive.Dispose() }
}

if ($Action -eq 'View') {
    $snapshot = "$data/PotteryToolkit/view.txt"
    if (!(Test-Path $snapshot)) { throw 'No snapshot yet. Join a local Creative world with Launch -Watch or enable .pcview.' }
    Get-Content $snapshot -Raw
    return
}

if ($Action -eq 'Report') {
    $file = Get-ChildItem "$data/PotteryToolkit" -File -Filter '*.json' |
        Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if (!$file) { throw 'No toolkit report found.' }
    $report = Get-Content $file.FullName -Raw | ConvertFrom-Json
    Write-Host "Latest report $($file.Name) · mod $($report.mod) · game $($report.game)"
    Write-Host "$($report.suite) · $($report.results.Count - $report.failed)/$($report.results.Count) passed · toolkit $($report.toolkit)"
    $report.results | Where-Object { $Details -or !$_.Passed } | Format-Table Check,Passed,Milliseconds,Detail -Wrap
    if ($report.mod -ne $version) { Write-Warning "Report predates project version $version" }
    if (!$report.results.Count -or $report.failed -ne 0) { throw 'Missing or failed checks.' }
    return
}

if ($Action -eq 'Launch') {
    if (Get-Process -Name 'Vintagestory*' -ErrorAction SilentlyContinue) { throw 'Exit Vintage Story completely first.' }
    if (!(Test-Path "$tool/PotteryToolkit.dll") -or !(Test-Path "$tool/modinfo.json")) { throw 'Run Build first.' }
    if (!(Test-Path $installed) -or @(Get-ChildItem "$data/Mods" -Filter 'PottersCraft*').Count -ne 1) {
        throw "Expected one installed player zip for $version."
    }
    if ((Get-PlayerAssemblyHash $installed) -ne (Get-PlayerAssemblyHash $zip)) {
        Write-Warning "Installed DLL differs from dist. Testing the installed copy of $version."
    }
    # Pass the helper only to this process. Never modify Mods or the parent environment.
    $options = @{
        FilePath = "$GameDir/Vintagestory.exe"
        WorkingDirectory = $GameDir
        ArgumentList = "--addModPath `"$toolPath`""
        Environment = @{ POTTERY_VIEW = $(if ($Watch) { '1' } else { '0' }); POTTERY_TOOLKIT_ONCE = $(if ($Once) { '1' } else { '0' }) }
    }
    Start-Process @options
    return
}

Push-Location $root
try {
    $timer = [Diagnostics.Stopwatch]::StartNew()
    dotnet build -c Release "-p:GameDir=$GameDir"
    $log = "$root/obj/offline-tests.log"
    dotnet run --project tests -c Release "-p:GameDir=$GameDir" > $log
    Write-Host "Offline tests passed. Full output in $log"
    if ($Action -eq 'Build') {
        dotnet build toolkit -c Release "-p:GameDir=$GameDir"
        New-Item -ItemType Directory -Force -Path $tool,"$root/dist" | Out-Null
        foreach ($source in 'toolkit/bin/Release/net10.0/PotteryToolkit.dll','toolkit/modinfo.json') {
            $target = Join-Path $tool (Split-Path $source -Leaf)
            if ((Test-Path $target) -and (Get-FileHash $target).Hash -eq (Get-FileHash $source).Hash) { continue }
            if (Get-Process -Name 'Vintagestory*' -ErrorAction SilentlyContinue) {
                throw 'Exit Vintage Story before staging a changed toolkit.'
            }
            Copy-Item $source -Destination $tool
        }
        # Include new player assets during development, never the whole bin tree.
        $files = @(git ls-files --cached --others --exclude-standard -- assets)
        if (!$files.Count) { throw 'No player assets.' }
        $stream = [IO.File]::Open("$zip.tmp", [IO.FileMode]::Create)
        $archive = [IO.Compression.ZipArchive]::new($stream, [IO.Compression.ZipArchiveMode]::Create)
        try {
            foreach ($name in @('PottersCraft.dll','modinfo.json') + $files) {
                $source = if ($name -eq 'PottersCraft.dll') { "$root/bin/Release/net10.0/$name" } else { "$root/$name" }
                if ($name -like '*.json') { Get-Content $source -Raw | ConvertFrom-Json | Out-Null }
                if ($name -like '*.dll' -and $name -ne 'PottersCraft.dll') { throw "Unexpected binary $name" }
                [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,$source,$name) | Out-Null
            }
        } finally { $archive.Dispose() }
        Move-Item -LiteralPath "$zip.tmp" -Destination $zip -Force
        Write-Host "Player zip $zip"
        Write-Host "Toolkit $tool"
    }
    Write-Host "$Action completed in $([math]::Round($timer.Elapsed.TotalSeconds,1)) seconds"
} finally { Pop-Location }
