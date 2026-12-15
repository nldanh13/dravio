#requires -Version 5.1
[CmdletBinding()]
param(
    [string]$UnityPath = 'C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe',
    [string]$OutputRoot,
    [ValidateRange(1, 120)][int]$TimeoutMinutes = 30
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if ($env:OS -ne 'Windows_NT') { throw 'Run this script on the Windows Unity host.' }
if (-not (Test-Path -LiteralPath $UnityPath -PathType Leaf)) { throw 'Unity.exe not found. Supply -UnityPath with the 6000.6.10f1 executable.' }
$UnityPath = (Resolve-Path -LiteralPath $UnityPath).Path
$repository = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$node = (Get-Command node -CommandType Application).Source
$planArguments = @((Join-Path $PSScriptRoot 'unity-validation-plan.mjs'), '--repository', $repository)
if ($OutputRoot) { $planArguments += @('--output', $OutputRoot) }
$planJson = & $node @planArguments
if ($LASTEXITCODE -ne 0) { throw 'Validation preflight failed; Unity was not started.' }
$plan = $planJson | ConvertFrom-Json
$utf8 = New-Object System.Text.UTF8Encoding($false)
$manifestPath = Join-Path $plan.output 'manifest.json'
$manifest = [ordered]@{
    format_version = 1; status = 'running'; source = $plan.source; scope = $plan.scope
    expected_unity_version = $plan.expected_unity_version; actual_unity_version = $null
    # Legacy version is declared in manifest.json; the separate lock snapshot is
    # preflight file evidence and does not assert what this Unity process loaded.
    test_framework_version = $plan.test_framework_version
    test_framework_version_source = $plan.test_framework_version_source
    package_versions = $plan.package_versions; unity_executable = $UnityPath
    started_utc = [DateTime]::UtcNow.ToString('o'); finished_utc = $null
    powershell_version = $PSVersionTable.PSVersion.ToString(); timeout_minutes = $TimeoutMinutes
    version_probe = $null; project_checks = @(); planned_suites = @($plan.suites | ForEach-Object { $_.id }); suites = @(); failure = $null
    archive = [ordered]@{ status = 'not_run'; path = ($plan.output + '.zip'); failure = $null }
}
$archiveFiles = @((Join-Path $plan.output 'plan.json'), $manifestPath)
$mutex = $null; $ownsMutex = $false; $runnerExit = 2

function Save-Manifest {
    [IO.File]::WriteAllText($manifestPath, ($manifest | ConvertTo-Json -Depth 20), $utf8)
}

function Quote-NativeArgument([string]$Value) {
    if ($Value -match '[\x00\r\n]') { throw 'Control characters are not allowed in arguments.' }
    # Windows CommandLineToArgvW quoting; ProcessStartInfo never invokes a shell.
    $quoted = [regex]::Replace($Value, '(\\*)"', '$1$1\"')
    return '"' + [regex]::Replace($quoted, '(\\+)$', '$1$1') + '"'
}

function Get-ProjectLockState([string]$Project) {
    $lockPath = Join-Path (Join-Path $Project 'Temp') 'UnityLockfile'
    $state = [ordered]@{ status = 'unlocked'; native_error = $null; hresult = $null }
    $stream = $null
    try {
        # Open only an existing file; never create, truncate, write or remove it.
        # Existence alone does not tell us whether another process still owns it.
        $stream = [IO.File]::Open($lockPath, [IO.FileMode]::Open, [IO.FileAccess]::ReadWrite, [IO.FileShare]::None)
    } catch {
        $cause = $_.Exception.GetBaseException()
        $state.hresult = $cause.HResult
        if (($cause.HResult -band 0x7fff0000) -eq 0x00070000) {
            $state.native_error = $cause.HResult -band 0xffff
        }
        if ($cause -is [IO.FileNotFoundException] -or $cause -is [IO.DirectoryNotFoundException]) {
            $state.status = 'absent'
        } elseif ($cause -is [IO.IOException] -and $state.native_error -in @(32, 33)) {
            $state.status = 'locked'
        } else {
            $state.status = 'unavailable'
        }
    } finally {
        if ($null -ne $stream) { $stream.Dispose() }
    }
    return $state
}

function Assert-ProjectClosed([string]$Phase) {
    $state = Get-ProjectLockState $plan.project
    $manifest.project_checks += ,[ordered]@{
        phase = $Phase; checked_utc = [DateTime]::UtcNow.ToString('o')
        status = $state.status; native_error = $state.native_error; hresult = $state.hresult
    }
    Save-Manifest
    if ($state.status -eq 'locked') {
        throw ('The project UnityLockfile is in use (Windows error ' + $state.native_error + '). Close that Editor normally and retry. No process or lock was removed.')
    }
    if ($state.status -eq 'unavailable') {
        $detail = if ($null -ne $state.native_error) { 'Windows error ' + $state.native_error } else { 'HRESULT ' + $state.hresult }
        throw ('Cannot verify the Unity project lock (' + $detail + '). Check file permissions and the project path before retrying. No process or lock was removed.')
    }
}

function Invoke-Unity([string[]]$UnityArguments, $Record, [int]$TimeoutSeconds) {
    $info = New-Object System.Diagnostics.ProcessStartInfo
    $info.FileName = $UnityPath
    $info.Arguments = ($UnityArguments | ForEach-Object { Quote-NativeArgument $_ }) -join ' '
    $info.WorkingDirectory = $plan.project
    $info.UseShellExecute = $false
    $info.RedirectStandardOutput = $true
    $info.RedirectStandardError = $true
    $info.StandardOutputEncoding = $utf8
    $info.StandardErrorEncoding = $utf8
    $info.CreateNoWindow = $true
    # These tests own their mocks. Never inherit the interactive HTTP descriptor.
    $info.EnvironmentVariables.Remove('DRAVIO_EDITOR_CONNECTION')
    $info.EnvironmentVariables.Remove('DRAVIO_EDITOR_MODE')
    $process = New-Object System.Diagnostics.Process
    $process.StartInfo = $info
    $Record.started_utc = [DateTime]::UtcNow.ToString('o')
    $Record.arguments = $UnityArguments
    $Record.status = 'running'
    try {
        if (-not $process.Start()) { throw 'Unity process did not start.' }
        $Record.process_id = $process.Id
        Save-Manifest
        $stdout = $process.StandardOutput.ReadToEndAsync()
        $stderr = $process.StandardError.ReadToEndAsync()
        $timer = [Diagnostics.Stopwatch]::StartNew()
        while (-not $process.WaitForExit(1000)) {
            if ($timer.Elapsed.TotalSeconds -ge $TimeoutSeconds) {
                $Record.status = 'timed_out_process_left_running'
                throw ('Unity timed out; PID ' + $process.Id + ' was left running. Inspect it before starting another run.')
            }
        }
        $Record.exit_code = $process.ExitCode
        [IO.File]::WriteAllText($Record.stdout, $stdout.GetAwaiter().GetResult(), $utf8)
        [IO.File]::WriteAllText($Record.stderr, $stderr.GetAwaiter().GetResult(), $utf8)
        $Record.status = 'exited'
    } finally {
        $Record.finished_utc = [DateTime]::UtcNow.ToString('o')
        Save-Manifest
        $process.Dispose() # Releases this handle; does not terminate Unity.
    }
}

function New-RunRecord([string]$Id) {
    return [ordered]@{
        id = $Id; status = 'not_run'; started_utc = $null; finished_utc = $null
        arguments = @(); process_id = $null; exit_code = $null
        stdout = (Join-Path $plan.output ($Id + '.stdout.log'))
        stderr = (Join-Path $plan.output ($Id + '.stderr.log')); results = $null
    }
}

function Read-TestResult($Suite, $Record) {
    if (-not (Test-Path -LiteralPath $Suite.xml -PathType Leaf)) {
        throw ('No NUnit XML for ' + $Suite.id + '; inspect its log for compile, license or test discovery failures.')
    }
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $settings.MaxCharactersInDocument = 33554432
    $reader = [System.Xml.XmlReader]::Create($Suite.xml, $settings)
    $document = New-Object System.Xml.XmlDocument
    $document.XmlResolver = $null
    try { $document.Load($reader) } finally { $reader.Dispose() }
    $root = $document.DocumentElement
    if ($root.Name -ne 'test-run') { throw 'Unexpected NUnit result format.' }
    $cases = @($root.SelectNodes('.//test-case'))
    $assemblies = @($root.SelectNodes('.//test-suite[@type="Assembly"]'))
    $selectedAssemblies = @($assemblies | Where-Object { $_.GetAttribute('name') -cin @($Suite.assembly, ($Suite.assembly + '.dll')) })
    $hasAssembly = $selectedAssemblies.Count -eq 1
    $assemblyCases = @($selectedAssemblies | ForEach-Object { $_.SelectNodes('.//test-case') })
    # New plans require every exact case. Retain the old single-case/prefix
    # reader for historical plans; a present but malformed list never falls back.
    $hasCaseList = $null -ne $Suite.PSObject.Properties['required_cases']
    $required = @()
    if ($hasCaseList) {
        if ($null -eq $Suite.required_cases -or $Suite.required_cases -is [string]) { throw 'Invalid required_cases list.' }
        $required = @($Suite.required_cases)
        foreach ($name in $required) {
            if ($name -isnot [string] -or [string]::IsNullOrWhiteSpace($name) -or $name.EndsWith('.')) { throw 'Invalid exact required case.' }
            if (@($required | Where-Object { $_ -ceq $name }).Count -ne 1) { throw 'Duplicate required case in plan.' }
        }
    } elseif ($null -ne $Suite.PSObject.Properties['required_case'] -and $Suite.required_case) {
        $required = @($Suite.required_case)
    }
    $caseEvidence = @()
    foreach ($requiredName in $required) {
        $prefix = -not $hasCaseList -and $requiredName.EndsWith('.')
        $matched = @($assemblyCases | Where-Object {
            $name = $_.GetAttribute('fullname')
            if ($prefix) { $name.StartsWith($requiredName, [StringComparison]::Ordinal) }
            else { $name.Equals($requiredName, [StringComparison]::Ordinal) }
        })
        $found = if ($prefix) { $matched.Count -gt 0 } else { $matched.Count -eq 1 }
        $caseEvidence += ,[ordered]@{
            fullname = $requiredName; match = $(if ($prefix) { 'prefix' } else { 'exact' })
            matched_count = $matched.Count; found = $found
            passed = $found -and @($matched | Where-Object { $_.GetAttribute('result') -cne 'Passed' }).Count -eq 0
        }
    }
    $hasRequiredCase = @($caseEvidence | Where-Object { -not $_.found }).Count -eq 0
    $requiredPassed = @($caseEvidence | Where-Object { -not $_.passed }).Count -eq 0
    $counts = [ordered]@{}
    foreach ($name in @('total', 'passed', 'failed', 'skipped', 'inconclusive')) {
        $value = $root.GetAttribute($name)
        if ($value -notmatch '^\d+$') { throw ('Missing or invalid NUnit count: ' + $name) }
        $counts[$name] = [long]$value
    }
    $allPassed = @($cases | Where-Object { $_.GetAttribute('result') -ne 'Passed' }).Count -eq 0
    $passed = $Record.exit_code -eq 0 -and $root.GetAttribute('result') -eq 'Passed' -and
        $counts.total -gt 0 -and $counts.total -eq $cases.Count -and $counts.passed -eq $counts.total -and
        $counts.failed -eq 0 -and $counts.skipped -eq 0 -and $counts.inconclusive -eq 0 -and
        $allPassed -and $hasAssembly -and $requiredPassed
    return [ordered]@{ passed = $passed; counts = $counts; required_assembly_found = $hasAssembly
        required_case_found = $hasRequiredCase; required_cases_passed = $requiredPassed; required_cases = $caseEvidence }
}

function Get-ValidationStatus([object[]]$PlannedSuites, [object[]]$Records) {
    if ($null -eq $PlannedSuites -or $PlannedSuites.Count -eq 0 -or $null -eq $Records -or $Records.Count -ne $PlannedSuites.Count) { return 'failed' }
    foreach ($suite in $PlannedSuites) {
        if ([string]::IsNullOrWhiteSpace($suite.id) -or @($PlannedSuites | Where-Object { $_.id -ceq $suite.id }).Count -ne 1) { return 'failed' }
        $record = @($Records | Where-Object { $_.id -ceq $suite.id })
        if ($record.Count -ne 1 -or $record[0].status -cne 'passed' -or $null -eq $record[0].results -or -not $record[0].results.passed) { return 'failed' }
    }
    return 'passed'
}

function Complete-EvidenceArchive([string[]]$Files, [string]$ManifestPath, $Manifest) {
    $encoding = New-Object System.Text.UTF8Encoding($false)
    $archiveExit = 0
    try {
        # Add the final manifest only after the payload was archived. A successful
        # ZIP then contains the same completed archive status as the loose file.
        $payload = @($Files | Where-Object { $_ -ne $ManifestPath })
        Compress-Archive -LiteralPath $payload -DestinationPath $Manifest.archive.path -ErrorAction Stop
        $Manifest.archive.status = 'created'
        [IO.File]::WriteAllText($ManifestPath, ($Manifest | ConvertTo-Json -Depth 20), $encoding)
        Compress-Archive -LiteralPath $ManifestPath -DestinationPath $Manifest.archive.path -Update -ErrorAction Stop
    } catch {
        $Manifest.archive.status = 'failed'
        $Manifest.archive.failure = $_.Exception.Message
        $Manifest.status = 'blocked_or_incomplete'
        if (-not $Manifest.failure) { $Manifest.failure = 'Evidence ZIP was not completed; the run directory retains the logs.' }
        $archiveExit = 2
    } finally {
        [IO.File]::WriteAllText($ManifestPath, ($Manifest | ConvertTo-Json -Depth 20), $encoding)
    }
    return $archiveExit
}

try {
    $hash = [Security.Cryptography.SHA256]::Create()
    try { $key = [BitConverter]::ToString($hash.ComputeHash([Text.Encoding]::UTF8.GetBytes($plan.project.ToLowerInvariant()))).Replace('-', '') }
    finally { $hash.Dispose() }
    $mutex = New-Object System.Threading.Mutex($false, ('Local\Dravio_UnityValidation_' + $key))
    try { $ownsMutex = $mutex.WaitOne(0) }
    catch [System.Threading.AbandonedMutexException] { $ownsMutex = $true }
    if (-not $ownsMutex) { throw 'Another Dravio validation runner owns this project.' }
    Assert-ProjectClosed 'preflight'
    $manifest.version_probe = New-RunRecord 'version'
    Invoke-Unity @('-version') $manifest.version_probe 60
    $versions = @([regex]::Matches([IO.File]::ReadAllText($manifest.version_probe.stdout), '(?<![\w.])\d+\.\d+\.\d+[abfp]\d+(?![\w.])') | ForEach-Object { $_.Value } | Select-Object -Unique)
    if ($manifest.version_probe.exit_code -ne 0 -or $versions.Count -ne 1 -or $versions[0] -ne $plan.expected_unity_version) {
        throw 'Unity -version did not confirm the exact project version. See version.stdout.log and version.stderr.log.'
    }
    $manifest.actual_unity_version = $versions[0]
    $manifest.version_probe.status = 'passed'
    foreach ($suite in $plan.suites) {
        Assert-ProjectClosed $suite.id
        $record = New-RunRecord $suite.id
        $manifest.suites += ,$record
        Write-Host ('Running ' + $suite.id + ' -> ' + $suite.log)
        Invoke-Unity $suite.arguments $record ($TimeoutMinutes * 60)
        $record.results = Read-TestResult $suite $record
        $record.status = if ($record.results.passed) { 'passed' } else { 'failed' }
        Write-Host ($suite.id + ': ' + $record.status + '; tests: ' + $record.results.counts.total)
        Save-Manifest
    }
    $manifest.status = Get-ValidationStatus $plan.suites $manifest.suites
    $runnerExit = if ($manifest.status -eq 'passed') { 0 } else { 1 }
} catch {
    $manifest.status = 'blocked_or_incomplete'
    $manifest.failure = $_.Exception.Message
    Write-Warning $manifest.failure
} finally {
    if ($manifest.status -eq 'running') {
        $manifest.status = 'interrupted'
        $manifest.failure = 'Runner interrupted; inspect its recorded Unity PID before retrying.'
    }
    $manifest.finished_utc = [DateTime]::UtcNow.ToString('o')
    Save-Manifest
    if ($ownsMutex) { $mutex.ReleaseMutex() }
    if ($null -ne $mutex) { $mutex.Dispose() }
    # Explicit allowlist only: never zip the project, descriptor, vault or environment.
    $archiveFiles += @('version.stdout.log', 'version.stderr.log') | ForEach-Object { Join-Path $plan.output $_ }
    foreach ($suite in $plan.suites) {
        $archiveFiles += @($suite.xml, $suite.log, (Join-Path $plan.output ($suite.id + '.stdout.log')), (Join-Path $plan.output ($suite.id + '.stderr.log')))
    }
    $existing = @($archiveFiles | Where-Object { Test-Path -LiteralPath $_ -PathType Leaf })
    $archiveExit = Complete-EvidenceArchive $existing $manifestPath $manifest
    if ($archiveExit -eq 0) { Write-Host ('Evidence ZIP: ' + $manifest.archive.path) }
    else {
        $runnerExit = $archiveExit
        Write-Warning ('Evidence ZIP was not completed. Logs remain in ' + $plan.output + '; see manifest.archive.failure.')
    }
    Write-Host ('Result: ' + $manifest.status + '; manifest: ' + $manifestPath)
}
exit $runnerExit
