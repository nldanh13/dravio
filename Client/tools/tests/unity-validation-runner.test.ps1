#requires -Version 5.1
# No Unity/Pester required. Exercise the runner's actual guards and ZIP writer.
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$scriptPath = Join-Path $PSScriptRoot '..\run-unity-validation.ps1'
$tokens = $null; $parseErrors = $null
$ast = [System.Management.Automation.Language.Parser]::ParseFile($scriptPath, [ref]$tokens, [ref]$parseErrors)
if ($parseErrors.Count -ne 0) { throw ('Runner parse failed: ' + ($parseErrors | Out-String)) }
foreach ($name in @('Save-Manifest', 'Quote-NativeArgument', 'Get-ProjectLockState', 'Assert-ProjectClosed', 'Read-TestResult', 'Get-ValidationStatus', 'Complete-EvidenceArchive')) {
    $definition = @($ast.FindAll({ param($node) $node -is [System.Management.Automation.Language.FunctionDefinitionAst] }, $false) | Where-Object { $_.Name -eq $name })
    if ($definition.Count -ne 1) { throw ('Missing actual runner function: ' + $name) }
    . ([scriptblock]::Create($definition[0].Extent.Text))
}
$temp = Join-Path ([IO.Path]::GetTempPath()) ('dravio-unity-runner-' + [Guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($temp) | Out-Null
$checks = 0
function Check($Condition, [string]$Label) {
    if (-not $Condition) { throw ('FAIL: ' + $Label) }
    $script:checks++
}
function Must-Throw([scriptblock]$Action, [string]$Label) {
    $threw = $false
    try { & $Action | Out-Null } catch { $threw = $true }
    Check $threw $Label
}
function Xml([string]$Body, [string]$Total = '1', [string]$Passed = '1', [string]$Skipped = '0') {
    return '<test-run result="Passed" total="' + $Total + '" passed="' + $Passed + '" failed="0" skipped="' + $Skipped + '" inconclusive="0"><test-suite type="Assembly" name="Dravio.Tests.PlayMode.dll">' + $Body + '</test-suite></test-run>'
}
function Write-Result([string]$Text) { [IO.File]::WriteAllText($suite.xml, $Text) }
try {
    Check ((Quote-NativeArgument 'B:\A & B\project') -ceq '"B:\A & B\project"') 'spaces/metacharacters stay one native argument'
    Check ((Quote-NativeArgument 'C:\Temp\') -ceq '"C:\Temp\\"') 'trailing backslash is escaped'
    Check ((Quote-NativeArgument 'a"b') -ceq '"a\"b"') 'embedded quote is escaped'
    Check ((Quote-NativeArgument 'a\"b') -ceq '"a\\\"b"') 'backslash before quote is doubled'
    Must-Throw { Quote-NativeArgument "line`nbreak" } 'newline rejected'

    # Execute the actual manifest initializer with a diagnostic plan, without
    # launching Unity or running the script's preflight/process entry point.
    $plan = @'
{
  "source":{"commit":"0123456789012345678901234567890123456789","dirty_at_start":false},
  "scope":{"automated":"fixture only","manual_http_playtest":"not_run"},
  "expected_unity_version":"6000.6.10f1",
  "test_framework_version":"1.4.6",
  "test_framework_version_source":"Client/Packages/manifest.json",
  "output":"B:\\Fixture-evidence\\run",
  "suites":[{"id":"editmode"},{"id":"startup"},{"id":"gameplay"},{"id":"lqa"}],
  "package_versions":{
    "observed_at":"preflight_before_unity",
    "declared_source":"Client/Packages/manifest.json",
    "resolved_source":"Client/Packages/packages-lock.json",
    "lock_status":"read",
    "entries":{
      "com.unity.test-framework":{"declared":"1.4.6","resolved_from_lock":"1.8.0","lock_package_source":"builtin"},
      "com.unity.ugui":{"declared":"2.0.0","resolved_from_lock":"2.6.0","lock_package_source":"builtin"}
    }
  }
}
'@ | ConvertFrom-Json
    $UnityPath = 'B:\Fixture\Editor\Unity.exe'
    $TimeoutMinutes = 30
    $initializers = @($ast.FindAll({ param($node)
        $node -is [System.Management.Automation.Language.AssignmentStatementAst] -and $node.Left.Extent.Text -eq '$manifest'
    }, $false))
    Check ($initializers.Count -eq 1) 'actual manifest initializer is unique'
    $manifest = & ([scriptblock]::Create($initializers[0].Right.Extent.Text))
    Check ($manifest.test_framework_version -eq '1.4.6' -and $manifest.test_framework_version_source -eq 'Client/Packages/manifest.json') 'legacy framework field stays explicitly declared'
    Check ($manifest.package_versions.entries.'com.unity.test-framework'.resolved_from_lock -eq '1.8.0') 'framework resolution stays distinct from its declaration'
    Check ($manifest.package_versions.entries.'com.unity.ugui'.declared -eq '2.0.0' -and $manifest.package_versions.entries.'com.unity.ugui'.resolved_from_lock -eq '2.6.0') 'uGUI declaration and lock version both survive manifest initialization'
    Check ($manifest.package_versions.observed_at -eq 'preflight_before_unity' -and $manifest.package_versions.resolved_source -eq 'Client/Packages/packages-lock.json') 'lock observation identifies its timing and file source'
    Check ($null -eq $manifest.actual_unity_version -and $null -eq $manifest.version_probe -and $manifest.suites.Count -eq 0) 'package metadata does not invent a Unity runtime result'
    Check (($manifest.planned_suites -join ',') -ceq 'editmode,startup,gameplay,lqa') 'manifest identifies every planned suite before any process starts'
    $packageEvidence = $manifest.package_versions
    $manifestPath = Join-Path $temp 'package-manifest.json'
    $utf8 = New-Object System.Text.UTF8Encoding($false)
    Save-Manifest
    $saved = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
    Check (($saved.package_versions | ConvertTo-Json -Depth 20 -Compress) -ceq ($packageEvidence | ConvertTo-Json -Depth 20 -Compress)) 'saved JSON preserves selected package evidence exactly'

    # Actual Windows file-sharing checks. Merely retaining the lock file after
    # a child exits must not block the next suite; an open handle still must.
    $lockProject = Join-Path $temp 'lock-project'
    [IO.Directory]::CreateDirectory($lockProject) | Out-Null
    $lockDirectory = Join-Path $lockProject 'Temp'
    $lockPath = Join-Path $lockDirectory 'UnityLockfile'
    $plan = [pscustomobject]@{ project = $lockProject }
    $manifest = [ordered]@{ project_checks = @() }
    $manifestPath = Join-Path $temp 'lock-manifest.json'
    $utf8 = New-Object System.Text.UTF8Encoding($false)
    Check ((Get-ProjectLockState $lockProject).status -eq 'absent') 'missing Temp is absent'
    Check (@(Assert-ProjectClosed 'preflight').Count -eq 0) 'guard emits no pipeline output'
    Check (-not [IO.Directory]::Exists($lockDirectory)) 'probe does not create Temp'
    $saved = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
    Check ($saved.project_checks.Count -eq 1 -and $saved.project_checks[0].phase -eq 'preflight' -and $saved.project_checks[0].status -eq 'absent') 'initial guard phase and result are persisted'

    [IO.Directory]::CreateDirectory($lockDirectory) | Out-Null
    Check ((Get-ProjectLockState $lockProject).status -eq 'absent') 'missing lock file is absent'
    Check (-not [IO.File]::Exists($lockPath)) 'probe does not create a lock file'
    $lockBytes = [byte[]]@(0, 1, 2, 13, 10, 255)
    [IO.File]::WriteAllBytes($lockPath, $lockBytes)
    $lastWrite = [IO.File]::GetLastWriteTimeUtc($lockPath)
    Assert-ProjectClosed 'editmode'
    Check ($manifest.project_checks[-1].status -eq 'unlocked') 'unlocked existing file allows the suite'
    Check ([Convert]::ToBase64String([IO.File]::ReadAllBytes($lockPath)) -ceq [Convert]::ToBase64String($lockBytes)) 'probe preserves the exact lock bytes'
    Check ([IO.File]::GetLastWriteTimeUtc($lockPath) -eq $lastWrite) 'probe does not rewrite the lock file'

    # Opening immediately after the successful probe also verifies its handle
    # was disposed before Unity would launch.
    $held = [IO.File]::Open($lockPath, [IO.FileMode]::Open, [IO.FileAccess]::ReadWrite, [IO.FileShare]::None)
    try {
        $state = Get-ProjectLockState $lockProject
        Check ($state.status -eq 'locked' -and $state.native_error -in @(32, 33)) 'exclusive held lock is rejected with its native error'
        Must-Throw { Assert-ProjectClosed 'startup' } 'active lock blocks the next suite'
        $saved = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
        Check ($saved.project_checks[-1].phase -eq 'startup' -and $saved.project_checks[-1].status -eq 'locked' -and $saved.project_checks[-1].native_error -in @(32, 33)) 'blocking phase and lock error are persisted before throwing'
        Check ($held.CanRead -and $held.CanWrite) 'guard leaves the held stream running'
    } finally { $held.Dispose() }
    Assert-ProjectClosed 'startup'
    Check ($manifest.project_checks[-1].status -eq 'unlocked') 'released handle allows retry while the file remains'

    $held = [IO.File]::Open($lockPath, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::ReadWrite)
    try {
        Check ((Get-ProjectLockState $lockProject).status -eq 'locked') 'exclusive probe detects even a reader that permits read/write sharing'
    } finally { $held.Dispose() }

    $attributes = [IO.File]::GetAttributes($lockPath)
    try {
        [IO.File]::SetAttributes($lockPath, $attributes -bor [IO.FileAttributes]::ReadOnly)
        $state = Get-ProjectLockState $lockProject
        Check ($state.status -eq 'unavailable' -and $state.native_error -eq 5) 'read-only access denial is unavailable, never absent or unlocked'
        Must-Throw { Assert-ProjectClosed 'lqa' } 'access denial fails closed'
        $saved = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
        Check ($saved.project_checks[-1].phase -eq 'lqa' -and $saved.project_checks[-1].status -eq 'unavailable' -and $saved.project_checks[-1].native_error -eq 5) 'unavailable phase and access error are persisted'
    } finally { [IO.File]::SetAttributes($lockPath, $attributes) }
    Check ([Convert]::ToBase64String([IO.File]::ReadAllBytes($lockPath)) -ceq [Convert]::ToBase64String($lockBytes)) 'all denied probes preserve the file'

    $suite = [pscustomobject]@{ id = 'startup'; xml = (Join-Path $temp 'results.xml'); assembly = 'Dravio.Tests.PlayMode'; required_case = 'Dravio.Tests.AuthoritativeStartupSmokeTests.' }
    $record = [ordered]@{ exit_code = 0 }
    $case = '<test-case fullname="Dravio.Tests.AuthoritativeStartupSmokeTests.One" result="Passed" />'
    Must-Throw { Read-TestResult $suite $record } 'missing XML never passes'
    Write-Result (Xml $case)
    Check (Read-TestResult $suite $record).passed 'nonempty selected assembly and case pass'
    $record.exit_code = 1
    Check (-not (Read-TestResult $suite $record).passed) 'passing XML cannot hide process failure'
    $record.exit_code = 0
    Write-Result (Xml '' '0' '0')
    Check (-not (Read-TestResult $suite $record).passed) 'zero tests never pass'
    Write-Result (Xml ($case.Replace('result="Passed"', 'result="Failed"')))
    Check (-not (Read-TestResult $suite $record).passed) 'failed case cannot hide behind root Passed'
    Write-Result (Xml ($case.Replace('result="Passed"', 'result="Skipped"')) '1' '0' '1')
    Check (-not (Read-TestResult $suite $record).passed) 'skipped tests do not count as acceptance'
    Write-Result ((Xml $case).Replace('Dravio.Tests.PlayMode.dll', 'Wrong.dll'))
    Check (-not (Read-TestResult $suite $record).passed) 'wrong assembly rejected'
    Write-Result (Xml '<test-case fullname="Unrelated.Test" result="Passed" />')
    Check (-not (Read-TestResult $suite $record).passed) 'wrong test filter result rejected'
    Write-Result (Xml $case '2' '2')
    Check (-not (Read-TestResult $suite $record).passed) 'inconsistent counts rejected'
    $suite.required_case = 'Dravio.Tests.UiShellTests.P1_text_overflow_matrix_vi_en_100_to_200'
    Write-Result (Xml ('<test-case fullname="' + $suite.required_case + '_other" result="Passed" />'))
    Check (-not (Read-TestResult $suite $record).passed) 'LQA method match is exact'
    Write-Result (Xml ('<test-case fullname="' + $suite.required_case + '" result="Passed" />'))
    Check (Read-TestResult $suite $record).passed 'exact LQA method accepted'
    Write-Result '<!DOCTYPE test-run [<!ENTITY x SYSTEM "file:///must-not-read">]><test-run>&x;</test-run>'
    Must-Throw { Read-TestResult $suite $record } 'DTD/external entity prohibited'
    Write-Result '<test-run>'
    Must-Throw { Read-TestResult $suite $record } 'malformed XML rejected'

    $suite = [pscustomobject]@{
        id = 'gameplay'; xml = (Join-Path $temp 'results.xml'); assembly = 'Dravio.Tests.PlayMode'
        required_case = 'Dravio.Tests.UiShellTests.'
        required_cases = @('Dravio.Tests.UiShellTests.Feed', 'Dravio.Tests.UiShellTests.ReducedMotion', 'Dravio.Tests.AuthoritativeCanvasTests.Collect')
    }
    $gameCases = @($suite.required_cases | ForEach-Object { '<test-case fullname="' + $_ + '" result="Passed" />' })
    Write-Result (Xml ($gameCases -join '') '3' '3')
    $result = Read-TestResult $suite $record
    Check ($result.passed -and $result.required_case_found -and $result.required_cases_passed) 'every exact gameplay case must pass'
    Check ($result.required_cases.Count -eq 3 -and @($result.required_cases | Where-Object { $_.match -ne 'exact' -or $_.matched_count -ne 1 -or -not $_.passed }).Count -eq 0) 'case-level evidence records exact successful discovery'
    foreach ($missing in 0..2) {
        $remaining = @(0..2 | Where-Object { $_ -ne $missing } | ForEach-Object { $gameCases[$_] })
        Write-Result (Xml ($remaining -join '') '2' '2')
        $result = Read-TestResult $suite $record
        Check (-not $result.passed -and -not $result.required_case_found) 'a partial gameplay category cannot hide a missing effect or Canvas case'
        Check ($result.required_cases[$missing].matched_count -eq 0 -and -not $result.required_cases[$missing].passed) 'manifest evidence names the missing requirement'
    }
    $manifestPath = Join-Path $temp 'case-evidence-manifest.json'
    $manifest = [ordered]@{ planned_suites = @('editmode', 'startup', 'gameplay', 'lqa'); suites = @(@{ id = 'gameplay'; status = 'failed'; results = $result }) }
    Save-Manifest
    $saved = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
    Check ($saved.suites[0].results.required_cases[2].fullname -ceq 'Dravio.Tests.AuthoritativeCanvasTests.Collect' -and
        $saved.suites[0].results.required_cases[2].matched_count -eq 0 -and -not $saved.suites[0].results.required_cases[2].passed) 'saved manifest preserves the exact missing Canvas case evidence'
    Write-Result (Xml (($gameCases -join '') + $gameCases[0]) '4' '4')
    $result = Read-TestResult $suite $record
    Check (-not $result.passed -and $result.required_cases[0].matched_count -eq 2) 'duplicate exact case results do not satisfy acceptance'
    Write-Result (Xml (($gameCases -join '').Replace('Tests.ReducedMotion"', 'Tests.ReducedMotion_other"')) '3' '3')
    Check (-not (Read-TestResult $suite $record).passed) 'a similarly named gameplay case is not the required method'
    Write-Result (Xml (($gameCases -join '').Replace('fullname="Dravio.Tests.UiShellTests.ReducedMotion" result="Passed"', 'fullname="Dravio.Tests.UiShellTests.ReducedMotion" result="Skipped"')) '3' '2' '1')
    $result = Read-TestResult $suite $record
    Check ($result.required_case_found -and -not $result.required_cases_passed -and -not $result.required_cases[1].passed) 'a discovered but skipped required case is distinguished from missing discovery'

    # A case in an unrelated assembly must never fill a hole in the selected
    # assembly, even if the root reports all cases passed and totals agree.
    $wrongAssembly = (Xml (($gameCases[0..1]) -join '') '3' '3').Replace('</test-run>',
        '<test-suite type="Assembly" name="Unrelated.dll">' + $gameCases[2] + '</test-suite></test-run>')
    Write-Result $wrongAssembly
    $result = Read-TestResult $suite $record
    Check ($result.required_assembly_found -and -not $result.passed -and $result.required_cases[2].matched_count -eq 0) 'required cases must belong to the selected assembly'
    Write-Result (Xml ($gameCases -join '') '3' '3')
    $requiredCases = $suite.required_cases
    foreach ($invalid in @(@('duplicate', 'duplicate'), @('Prefix.'), @(''), @($null), @('valid', 1))) {
        $suite.required_cases = $invalid
        Must-Throw { Read-TestResult $suite $record } 'malformed exact requirements fail closed without legacy fallback'
    }
    $suite.required_cases = $null
    Must-Throw { Read-TestResult $suite $record } 'null list cannot fall back to a broad legacy prefix'
    $suite.required_cases = $requiredCases[0]
    Must-Throw { Read-TestResult $suite $record } 'scalar list cannot silently change required-case semantics'
    $suite.required_cases = @()
    $result = Read-TestResult $suite $record
    Check ($result.passed -and $result.required_cases.Count -eq 0) 'an explicit empty case list supports assembly-wide EditMode selection'
    $suite.required_cases = $requiredCases

    $planned = @('editmode', 'startup', 'gameplay', 'lqa') | ForEach-Object { [pscustomobject]@{ id = $_ } }
    $records = @($planned | ForEach-Object { [pscustomobject]@{ id = $_.id; status = 'passed'; results = @{ passed = $true } } })
    Check ((Get-ValidationStatus $planned $records) -eq 'passed') 'all four exact planned suites pass'
    Check ((Get-ValidationStatus $planned $records[3..0]) -eq 'passed') 'suite completion follows identity, not array position'
    Check ((Get-ValidationStatus $planned[0..2] $records[0..2]) -eq 'passed') 'the aggregator is plan driven rather than hardcoded to four'
    Check ((Get-ValidationStatus @() @()) -eq 'failed') 'an empty plan cannot pass'
    Check ((Get-ValidationStatus $planned $records[0..2]) -eq 'failed') 'a missing suite cannot pass'
    $records[3].id = 'gameplay'
    Check ((Get-ValidationStatus $planned $records) -eq 'failed') 'duplicate suites cannot substitute for a missing suite'
    $records[3].id = 'unexpected'
    Check ((Get-ValidationStatus $planned $records) -eq 'failed') 'unplanned suite cannot fill the planned count'
    $records[3].id = 'lqa'
    $planned[3].id = 'gameplay'
    Check ((Get-ValidationStatus $planned $records) -eq 'failed') 'duplicate planned suite identity is invalid'
    $planned[3].id = 'lqa'
    $records[2].results.passed = $false
    Check ((Get-ValidationStatus $planned $records) -eq 'failed') 'suite status cannot override failed result evidence'
    $records[2].results = $null
    Check ((Get-ValidationStatus $planned $records) -eq 'failed') 'suite status cannot replace missing result evidence'
    $records[2].results = @{ passed = $true }
    $records[2].status = 'not_run'
    Check ((Get-ValidationStatus $planned $records) -eq 'failed') 'a planned but unexecuted suite cannot pass'

    # Real Compress-Archive failure: an existing destination is never overwritten.
    # Test results remain true, but a missing deliverable must make the run fail.
    $manifestPath = Join-Path $temp 'manifest.json'
    $logPath = Join-Path $temp 'unity.log'
    $zipPath = Join-Path $temp 'existing.zip'
    [IO.File]::WriteAllText($logPath, 'original Unity evidence')
    [IO.File]::WriteAllText($zipPath, 'existing archive must remain untouched')
    $manifest = [ordered]@{ status = 'passed'; failure = $null; suites = @(@{ status = 'passed' });
        test_framework_version = '1.4.6'; test_framework_version_source = 'Client/Packages/manifest.json'; package_versions = $packageEvidence;
        archive = [ordered]@{ status = 'not_run'; path = $zipPath; failure = $null } }
    Check ((Complete-EvidenceArchive @($logPath, $manifestPath) $manifestPath $manifest) -eq 2) 'actual ZIP failure returns nonzero status'
    $saved = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
    Check ($saved.status -eq 'blocked_or_incomplete' -and $saved.archive.status -eq 'failed' -and $saved.archive.failure) 'ZIP failure is persisted in the manifest'
    Check ($saved.suites[0].status -eq 'passed') 'archive failure preserves the actual suite result'
    Check ([IO.File]::ReadAllText($logPath) -ceq 'original Unity evidence') 'archive failure preserves the raw log'
    Check ([IO.File]::ReadAllText($zipPath) -ceq 'existing archive must remain untouched') 'existing ZIP is never overwritten'

    $zipPath = Join-Path $temp 'complete.zip'
    $manifest = [ordered]@{ status = 'passed'; failure = $null; suites = @(@{ status = 'passed' });
        test_framework_version = '1.4.6'; test_framework_version_source = 'Client/Packages/manifest.json'; package_versions = $packageEvidence;
        archive = [ordered]@{ status = 'not_run'; path = $zipPath; failure = $null } }
    Check ((Complete-EvidenceArchive @($logPath, $manifestPath) $manifestPath $manifest) -eq 0) 'new ZIP is created successfully'
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $archive = [IO.Compression.ZipFile]::OpenRead($zipPath)
    try {
        Check ($null -ne $archive.GetEntry('unity.log')) 'ZIP contains the allowlisted log'
        $reader = New-Object IO.StreamReader($archive.GetEntry('manifest.json').Open())
        try { $packedText = $reader.ReadToEnd(); $packed = $packedText | ConvertFrom-Json } finally { $reader.Dispose() }
        Check ($packed.status -eq 'passed' -and $packed.archive.status -eq 'created') 'ZIP contains the completed manifest'
        Check ($packed.test_framework_version -eq '1.4.6' -and $packed.package_versions.entries.'com.unity.test-framework'.resolved_from_lock -eq '1.8.0') 'ZIP keeps declared and resolved framework versions separate'
        Check (($packed.package_versions | ConvertTo-Json -Depth 20 -Compress) -ceq ($packageEvidence | ConvertTo-Json -Depth 20 -Compress)) 'ZIP preserves the complete selected package snapshot'
    } finally { $archive.Dispose() }
    Check ([IO.File]::ReadAllText($manifestPath) -ceq $packedText) 'loose manifest matches the archived result'
    Write-Host ('PASS ' + $checks + ' runner guards (PowerShell ' + $PSVersionTable.PSVersion + '); no Unity Editor/runtime claim')
} finally {
    Remove-Item -LiteralPath $temp -Recurse -Force
}
