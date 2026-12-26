param(
    [Parameter(Mandatory=$true)]
    [ValidateSet('PLAY','EDIT','EFFECTS','UPDATE','TEST','BACKUP')]
    [string]$Action
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
Set-Location -LiteralPath $root
$save = Join-Path $root 'Client\.godot\local-island'
$state = Join-Path $env:LOCALAPPDATA 'WingsToLight\WindowsDev'
$config = Join-Path $state 'godot-path.txt'
$lock = $null
$exitCode = 0

function Run([string]$Exe, [string[]]$Arguments) {
    Write-Host ('> ' + $Exe + ' ' + ($Arguments -join ' ')) -ForegroundColor Cyan
    & $Exe @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$Exe failed (exit $LASTEXITCODE)." }
}
function Require-Command([string]$Name) {
    if (-not (Get-Command $Name -CommandType Application -ErrorAction SilentlyContinue)) {
        throw "Missing $Name. Install it and reopen the launcher."
    }
}
function Require-Idle {
    $active = Get-CimInstance Win32_Process -Filter "Name = 'node.exe' OR Name = 'WingsToLight.IslandServer.exe'" |
        Where-Object { $_.Name -eq 'WingsToLight.IslandServer.exe' -or
            $_.CommandLine -match 'play-local\.mjs|check-live\.mjs|Realtime[\\/]server\.mjs' }
    if ($active) { throw 'Close the running game, backend or live test first. No processes were killed.' }
}
function Require-EditorClosed {
    if (Get-Process -Name '*godot*' -ErrorAction SilentlyContinue) {
        throw 'Close Godot (editor and game) before UPDATE or TEST, then retry.'
    }
}
function Get-Godot {
    $candidates = @($env:GODOT)
    $command = Get-Command godot.exe -CommandType Application -ErrorAction SilentlyContinue
    if ($command) { $candidates += $command.Source }
    if (Test-Path -LiteralPath $config -PathType Leaf) {
        $candidates += (Get-Content -LiteralPath $config -Raw).Trim()
    }
    $candidates += @(Get-Process -Name '*godot*' -ErrorAction SilentlyContinue |
        ForEach-Object { $_.Path })
    foreach ($candidate in $candidates) {
        if ($candidate -and (Test-Path -LiteralPath $candidate -PathType Leaf) -and
            [IO.Path]::GetExtension($candidate) -ieq '.exe') {
            $resolved = (Resolve-Path -LiteralPath $candidate).Path
            Set-Content -LiteralPath $config -Value $resolved -Encoding UTF8
            return $resolved
        }
    }
    Add-Type -AssemblyName System.Windows.Forms
    $dialog = New-Object System.Windows.Forms.OpenFileDialog
    $dialog.Title = 'Select Godot 4.8 Standard executable'
    $dialog.Filter = 'Godot executable (*.exe)|*.exe'
    try {
        if ($dialog.ShowDialog() -ne [System.Windows.Forms.DialogResult]::OK) {
            throw 'Godot executable was not selected.'
        }
        $resolved = $dialog.FileName
        Set-Content -LiteralPath $config -Value $resolved -Encoding UTF8
        return $resolved
    } finally { $dialog.Dispose() }
}
function Require-Toolchain {
    Require-Command 'node.exe'
    Require-Command 'npm.cmd'
    Require-Command 'dotnet.exe'
    $version = & node.exe -v
    if ($LASTEXITCODE -ne 0) { throw 'Cannot read Node.js version.' }
    if ($version -notmatch '^v22\.') {
        Write-Warning "Repository pins Node 22; found $version. Continuing, but compatibility is not guaranteed."
    }
    $sdk = & dotnet.exe --version
    if ($LASTEXITCODE -ne 0 -or $sdk -notmatch '^8\.0\.') {
        throw 'Install the .NET 8 SDK (see global.json).'
    }
}
function Build-Backend {
    Run 'dotnet.exe' @('build','-c','Release','Backend/IslandServer')
}
function Install-Realtime {
    Run 'npm.cmd' @('ci','--prefix','Backend/Realtime')
}
function Backup-Island {
    if (-not (Test-Path -LiteralPath $save -PathType Container)) {
        Write-Host 'No local island to back up.'
        return
    }
    if (-not (Test-Path -LiteralPath (Join-Path $save 'invite.token') -PathType Leaf)) {
        throw 'Local island exists but invite.token is missing; inspect manually before proceeding.'
    }
    $backupRoot = Join-Path $env:LOCALAPPDATA 'WingsToLight\Backups'
    New-Item -ItemType Directory -Path $backupRoot -Force | Out-Null
    $name = (Get-Date -Format 'yyyyMMdd-HHmmss') + '-' + [Guid]::NewGuid().ToString('N').Substring(0,8)
    $staging = Join-Path $backupRoot ($name + '.partial')
    $target = Join-Path $backupRoot $name
    New-Item -ItemType Directory -Path $staging | Out-Null
    try {
        Copy-Item -LiteralPath $save -Destination $staging -Recurse -Force
        $copied = Join-Path $staging 'local-island'
        foreach ($file in Get-ChildItem -LiteralPath $save -File -Force -Recurse) {
            $relative = $file.FullName.Substring($save.Length + 1)
            $copy = Join-Path $copied $relative
            if (-not (Test-Path -LiteralPath $copy -PathType Leaf) -or
                (Get-FileHash -LiteralPath $file.FullName).Hash -ne (Get-FileHash -LiteralPath $copy).Hash) {
                throw "Backup verification failed: $relative"
            }
        }
        Move-Item -LiteralPath $staging -Destination $target
    } catch {
        Write-Warning "Incomplete backup (do not restore): $staging"
        throw
    }
    Write-Host "Backup verified: $target\local-island" -ForegroundColor Green
    Write-Host 'Contains private invite.token. Do not share or commit.'
}
function Run-Godot([string[]]$Arguments) {
    $console = $env:GODOT
    if ($console -notmatch '_console\.exe$') {
        $candidate = [IO.Path]::ChangeExtension($console, $null) + '_console.exe'
        if (Test-Path -LiteralPath $candidate -PathType Leaf) { $console = $candidate }
    }
    Write-Host ('> Godot ' + ($Arguments -join ' ')) -ForegroundColor Cyan
    $process = Start-Process -FilePath $console -ArgumentList $Arguments -WorkingDirectory $root -NoNewWindow -Wait -PassThru
    if ($process.ExitCode -ne 0) { throw "Godot failed (exit $($process.ExitCode))." }
}
try {
    if (-not (Test-Path -LiteralPath 'Client/project.godot' -PathType Leaf)) {
        throw 'Run from the Wings to Light repository.'
    }
    New-Item -ItemType Directory -Path $state -Force | Out-Null
    $lockDir = Join-Path $root 'Client\.godot'
    New-Item -ItemType Directory -Path $lockDir -Force | Out-Null
    try {
        $lock = [IO.File]::Open((Join-Path $lockDir 'windows-dev.lock'), 'OpenOrCreate', 'ReadWrite', 'None')
    } catch { throw 'Another Windows development launcher is active. Close it first.' }

    switch ($Action) {
        'PLAY' {
            Require-Idle
            Require-Toolchain
            $env:GODOT = Get-Godot
            if (-not (Test-Path -LiteralPath 'Backend/IslandServer/bin/Release/net8.0/WingsToLight.IslandServer.exe')) { Build-Backend }
            if (-not (Test-Path -LiteralPath 'Backend/Realtime/node_modules')) { Install-Realtime }
            Run 'node.exe' @('Client/tools/play-local.mjs')
        }
        'EDIT' {
            $env:GODOT = Get-Godot
            Start-Process -FilePath $env:GODOT -ArgumentList @('--editor','--path','Client') -WorkingDirectory $root
        }
        'EFFECTS' {
            $env:GODOT = Get-Godot
            Start-Process -FilePath $env:GODOT -ArgumentList @('--path','Client','res://tools/fx_lab.tscn') -WorkingDirectory $root
        }
        'UPDATE' {
            Require-Idle
            Require-EditorClosed
            Require-Toolchain
            Require-Command 'git.exe'
            $branch = & git.exe branch --show-current
            if ($LASTEXITCODE -ne 0 -or $branch -ne 'main') { throw 'UPDATE requires main. Switch branches manually after saving your work.' }
            $dirty = & git.exe status --porcelain --untracked-files=normal
            if ($LASTEXITCODE -ne 0) { throw 'Cannot check Git status.' }
            if ($dirty) { throw 'Uncommitted changes found. Commit or resolve them manually. Nothing was reset or stashed.' }
            Backup-Island
            Run 'git.exe' @('pull','--ff-only','origin','main')
            Build-Backend
            Install-Realtime
        }
        'TEST' {
            Require-Idle
            Require-Toolchain
            Require-Command 'git.exe'
            $env:GODOT = Get-Godot
            Require-EditorClosed
            Run 'node.exe' @('Client/tools/check-toolchain.mjs')
            Run 'node.exe' @('GameData/check-all.mjs')
            Build-Backend
            Run 'dotnet.exe' @('test','Backend/Shared.Tests','-c','Release')
            Run 'dotnet.exe' @('run','--project','Backend/IslandServer.Tests','-c','Release')
            Install-Realtime
            Run 'npm.cmd' @('test','--prefix','Backend/Realtime')
            # Windows Godot uses APPDATA for user://. Keep tests away from real client settings and pending commands.
            $testProfile = Join-Path ([IO.Path]::GetTempPath()) ('wings-test-' + [Guid]::NewGuid().ToString('N'))
            New-Item -ItemType Directory -Path $testProfile | Out-Null
            $oldAppData = $env:APPDATA
            try {
                $env:APPDATA = $testProfile
                Run-Godot @('--headless','--path','Client','--import')
                Run-Godot @('--headless','--path','Client','--quit')
                Run-Godot @('--headless','--path','Client','res://tests/run_tests.tscn')
                Run 'node.exe' @('Client/tools/check-live.mjs')
                Write-Host 'Linux-only faketime PvE test is not run by this Windows launcher.'
            } finally {
                $env:APPDATA = $oldAppData
                Remove-Item -LiteralPath $testProfile -Recurse -Force -ErrorAction SilentlyContinue
            }
        }
        'BACKUP' {
            Require-Idle
            Backup-Island
        }
    }
    Write-Host "$Action completed." -ForegroundColor Green
} catch {
    Write-Host "$Action failed: $($_.Exception.Message)" -ForegroundColor Red
    $exitCode = 1
} finally {
    if ($lock) { $lock.Dispose() }
}
exit $exitCode
