param(
    [string]$Original = (Join-Path $PSScriptRoot 'baseline\SmartformQR-0.2.0-windows-x64-slim.zip'),
    [string]$Output = (Join-Path $PSScriptRoot 'dist\SmartformQR-0.3.1-windows-x64'),
    [switch]$PatchOnly
)
$ErrorActionPreference = 'Stop'
$publish = Join-Path ([IO.Path]::GetTempPath()) ('SmartformQR-build-' + [guid]::NewGuid().ToString('N'))
try {
    & dotnet run --project (Join-Path $PSScriptRoot 'tests\Base64Smoke\Base64Smoke.csproj') -c Release
    if ($LASTEXITCODE -ne 0) { throw 'Base64 tests failed.' }
    & dotnet publish (Join-Path $PSScriptRoot 'src\SmartformQR.Modern\SmartformQR.Modern.csproj') -c Release -r win-x64 --self-contained false -o $publish
    if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
    $smoke = Start-Process -FilePath (Join-Path $publish 'SmartformQR.Modern.exe') -ArgumentList '--layout-smoke' -PassThru
    if (!$smoke.WaitForExit(60000)) { $smoke.Kill(); throw 'Layout smoke test timed out.' }
    if ($smoke.ExitCode -ne 0) {
        $err = Join-Path $publish 'ui-smoke-error.txt'
        if (Test-Path $err) { Get-Content $err | Write-Host }
        throw 'Layout and auto scan smoke test failed.'
    }
    $Output = [IO.Path]::GetFullPath($Output)
    if (Test-Path -LiteralPath $Output) { throw "Output already exists: $Output" }
    New-Item -ItemType Directory -Path $Output | Out-Null
    foreach ($n in @('SmartformQR.Modern.exe','SmartformQR.Modern.dll')) {
        Copy-Item -LiteralPath (Join-Path $publish $n) -Destination $Output
    }
    $exe = [IO.File]::ReadAllBytes((Join-Path $Output 'SmartformQR.Modern.exe'))
    $pe = [BitConverter]::ToInt32($exe,60)
    if ([BitConverter]::ToUInt16($exe,$pe+24+68) -ne 2) { throw 'Expected a Windows GUI executable.' }
    if ($PatchOnly) { return }
    $Original = (Resolve-Path -LiteralPath $Original).Path
    Expand-Archive -LiteralPath $Original -DestinationPath (Join-Path $publish 'baseline')
    $baseline = Join-Path $publish 'baseline'
    foreach ($n in @('SmartformQR.exe','SmartformQR.dll','SmartForm.QrReader.dll','SmartformQR.deps.json','SmartformQR.runtimeconfig.json','hostfxr.dll','hostpolicy.dll')) {
        if (!(Test-Path -LiteralPath (Join-Path $baseline $n))) { throw "Missing baseline file: $n" }
    }
    Get-ChildItem -LiteralPath $baseline -Force | Where-Object { $_.Extension -ne '.pdb' -and $_.Name -ne 'contoh.jpg' } | Copy-Item -Destination $Output -Recurse -Force
    Copy-Item (Join-Path $Output 'SmartformQR.runtimeconfig.json') (Join-Path $Output 'SmartformQR.Modern.runtimeconfig.json')
    $deps = Get-Content -LiteralPath (Join-Path $Output 'SmartformQR.deps.json') -Raw | ConvertFrom-Json -AsHashtable
    $target = $deps.targets[$deps.runtimeTarget.name]
    $target['SmartformQR.Modern/0.3.1'] = @{dependencies=@{SmartformQR='0.2.0'};runtime=@{'SmartformQR.Modern.dll'=@{}}}
    $deps.libraries['SmartformQR.Modern/0.3.1'] = @{type='project';serviceable=$false;sha512=''}
    $deps | ConvertTo-Json -Depth 100 | Set-Content -LiteralPath (Join-Path $Output 'SmartformQR.Modern.deps.json') -Encoding utf8NoBOM
    Rename-Item -LiteralPath (Join-Path $Output 'SmartformQR.exe') -NewName 'SmartformQR.Legacy.exe'
    $p = Start-Process -FilePath (Join-Path $Output 'SmartformQR.Modern.exe') -ArgumentList '--ui-smoke' -PassThru
    if (!$p.WaitForExit(60000)) { $p.Kill(); throw 'GUI smoke test timed out.' }
    if ($p.ExitCode -ne 0) { throw "GUI smoke test failed: $($p.ExitCode)" }
    $zip = "$Output.zip"
    Compress-Archive -Path "$Output\*" -DestinationPath $zip -CompressionLevel Optimal
    if ((Get-Item $zip).Length -ge 100000000) { throw 'Package must be below 100 MB (decimal).' }
    Write-Host "GUI package: $zip ($((Get-Item $zip).Length) bytes)"
}
finally { if (Test-Path -LiteralPath $publish) { Remove-Item -LiteralPath $publish -Recurse -Force } }
