#requires -Version 5.1
# No Unity/Pester required. Exercise the runner's actual guards and ZIP writer.
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$scriptPath = Join-Path $PSScriptRoot '..\run-unity-validation.ps1'
$tokens = $null; $parseErrors = $null
$ast = [System.Management.Automation.Language.Parser]::ParseFile($scriptPath, [ref]$tokens, [ref]$parseErrors)
if ($parseErrors.Count -ne 0) { throw ('Runner parse failed: ' + ($parseErrors | Out-String)) }
foreach ($name in @('Quote-NativeArgument', 'Read-TestResult', 'Complete-EvidenceArchive')) {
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

    # Real Compress-Archive failure: an existing destination is never overwritten.
    # Test results remain true, but a missing deliverable must make the run fail.
    $manifestPath = Join-Path $temp 'manifest.json'
    $logPath = Join-Path $temp 'unity.log'
    $zipPath = Join-Path $temp 'existing.zip'
    [IO.File]::WriteAllText($logPath, 'original Unity evidence')
    [IO.File]::WriteAllText($zipPath, 'existing archive must remain untouched')
    $manifest = [ordered]@{ status = 'passed'; failure = $null; suites = @(@{ status = 'passed' });
        archive = [ordered]@{ status = 'not_run'; path = $zipPath; failure = $null } }
    Check ((Complete-EvidenceArchive @($logPath, $manifestPath) $manifestPath $manifest) -eq 2) 'actual ZIP failure returns nonzero status'
    $saved = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
    Check ($saved.status -eq 'blocked_or_incomplete' -and $saved.archive.status -eq 'failed' -and $saved.archive.failure) 'ZIP failure is persisted in the manifest'
    Check ($saved.suites[0].status -eq 'passed') 'archive failure preserves the actual suite result'
    Check ([IO.File]::ReadAllText($logPath) -ceq 'original Unity evidence') 'archive failure preserves the raw log'
    Check ([IO.File]::ReadAllText($zipPath) -ceq 'existing archive must remain untouched') 'existing ZIP is never overwritten'

    $zipPath = Join-Path $temp 'complete.zip'
    $manifest = [ordered]@{ status = 'passed'; failure = $null; suites = @(@{ status = 'passed' });
        archive = [ordered]@{ status = 'not_run'; path = $zipPath; failure = $null } }
    Check ((Complete-EvidenceArchive @($logPath, $manifestPath) $manifestPath $manifest) -eq 0) 'new ZIP is created successfully'
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $archive = [IO.Compression.ZipFile]::OpenRead($zipPath)
    try {
        Check ($null -ne $archive.GetEntry('unity.log')) 'ZIP contains the allowlisted log'
        $reader = New-Object IO.StreamReader($archive.GetEntry('manifest.json').Open())
        try { $packedText = $reader.ReadToEnd(); $packed = $packedText | ConvertFrom-Json } finally { $reader.Dispose() }
        Check ($packed.status -eq 'passed' -and $packed.archive.status -eq 'created') 'ZIP contains the completed manifest'
    } finally { $archive.Dispose() }
    Check ([IO.File]::ReadAllText($manifestPath) -ceq $packedText) 'loose manifest matches the archived result'
    Write-Host ('PASS ' + $checks + ' runner guards (PowerShell ' + $PSVersionTable.PSVersion + '); no Unity or Windows runtime claim')
} finally {
    Remove-Item -LiteralPath $temp -Recurse -Force
}
