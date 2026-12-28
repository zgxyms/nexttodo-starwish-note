$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$exe = Join-Path $root 'dist\StarwishNote.exe'
if (!(Test-Path -LiteralPath $exe)) { throw 'Build StarwishNote.exe first.' }
& node (Join-Path $PSScriptRoot 'plugin.test.cjs')
if ($LASTEXITCODE -ne 0) { throw 'Plugin tests failed.' }
& node (Join-Path $PSScriptRoot 'rich.test.cjs')
if ($LASTEXITCODE -ne 0) { throw 'Rich note tests failed.' }
& node (Join-Path $PSScriptRoot 'editor-v3.test.cjs')
if ($LASTEXITCODE -ne 0) { throw 'V3 editor tests failed.' }
& node (Join-Path $PSScriptRoot 'editor-ui.test.cjs')
if ($LASTEXITCODE -ne 0) { throw 'Editor UI tests failed.' }
& node (Join-Path $PSScriptRoot 'editor-v4.test.cjs')
if ($LASTEXITCODE -ne 0) { throw 'V4 data tests failed.' }
& node (Join-Path $PSScriptRoot 'editor-ui-v4.test.cjs')
if ($LASTEXITCODE -ne 0) { throw 'V4 UI tests failed.' }
& node (Join-Path $PSScriptRoot 'editor-v5.test.cjs')
if ($LASTEXITCODE -ne 0) { throw 'V5 data tests failed.' }
& node (Join-Path $PSScriptRoot 'editor-ui-v5.test.cjs')
if ($LASTEXITCODE -ne 0) { throw 'V5 UI tests failed.' }
& node (Join-Path $PSScriptRoot 'installer.test.cjs')
if ($LASTEXITCODE -ne 0) { throw 'Installer export test failed.' }
& python (Join-Path $PSScriptRoot 'verify_bundle.py')
if ($LASTEXITCODE -ne 0) { throw 'Package integrity check failed.' }
# Serialize the exact synthetic request used by the production CLI, then validate the packaged manifest.
$wire = Join-Path $PSScriptRoot ('contract-' + [Guid]::NewGuid().ToString('N') + '.json')
$p = Start-Process -FilePath $exe -ArgumentList @('--sync-contract-test', ('"' + $wire + '"')) -WindowStyle Hidden -Wait -PassThru
if ($p.ExitCode -ne 0) { throw "Unable to generate simulated CLI request: $wire" }
& python (Join-Path $PSScriptRoot 'verify_sync_contract.py') $wire
if ($LASTEXITCODE -ne 0) { throw "Sync contract validation failed: $wire" }
Remove-Item -LiteralPath $wire

$setup = Join-Path $root 'dist\StarwishNoteSetup.exe'
$testDir = Join-Path $PSScriptRoot ('installer-test-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $testDir | Out-Null
$p = Start-Process -FilePath $setup -ArgumentList @('--self-test', ('"' + $testDir + '"')) -WindowStyle Hidden -Wait -PassThru
$result = Get-Content -LiteralPath (Join-Path $testDir 'installer.result') -Encoding UTF8 -Raw
Write-Host $result
if ($p.ExitCode -ne 0) { throw "Installer file test failed; diagnostic: $testDir" }
# Delete only the exact test-created file and directories, without recursive deletion.
$installedSubdir = Get-ChildItem -LiteralPath $testDir -Directory | Select-Object -First 1
Remove-Item -LiteralPath (Join-Path $installedSubdir.FullName 'StarwishNote.exe')
Remove-Item -LiteralPath $installedSubdir.FullName
Remove-Item -LiteralPath (Join-Path $testDir 'installer.result')
Remove-Item -LiteralPath $testDir
foreach ($mode in @('self-test','window-test')) {
    $db = Join-Path $PSScriptRoot ($mode + '-' + [Guid]::NewGuid().ToString('N') + '.db')
    $p = Start-Process -FilePath $exe -ArgumentList @('--' + $mode, ('"' + $db + '"')) -WindowStyle Hidden -Wait -PassThru
    $result = Get-Content -LiteralPath ($db + '.result') -Encoding UTF8 -Raw
    Write-Host $result
    if ($p.ExitCode -ne 0) { throw "$mode failed; diagnostic: $db.result" }
    if ($mode -eq 'window-test' -and $result -notmatch 'desktop owner=True') { Write-Warning 'Desktop ownership and Win+D behavior have not been validated in this environment.' }
    foreach ($file in @($db,($db + '.result'),($db + '-wal'),($db + '-shm'))) {
        if (Test-Path -LiteralPath $file) { Remove-Item -LiteralPath $file }
    }
}
