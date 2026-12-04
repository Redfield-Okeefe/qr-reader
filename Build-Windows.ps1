param(
    [string]$Original = (Join-Path $PSScriptRoot 'baseline\SmartformQR-0.2.0-windows-x64-slim.zip'),
    [string]$Output = (Join-Path $PSScriptRoot 'dist\SmartformQR-0.3.0-preview')
)
$ErrorActionPreference = 'Stop'
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { throw 'Install .NET 10 SDK x64 first: https://dotnet.microsoft.com/download/dotnet/10.0' }
$sdk = & dotnet --list-sdks
if (-not ($sdk -match '^10\.')) { throw 'A .NET 10 SDK is required.' }
$Original = (Resolve-Path -LiteralPath $Original).Path
$Output = [System.IO.Path]::GetFullPath($Output)
if (Test-Path -LiteralPath $Output) { throw "Output already exists. Choose a new -Output path: $Output" }
$temp = $null
try {
    if (Test-Path -LiteralPath $Original -PathType Leaf) {
        $temp = Join-Path ([System.IO.Path]::GetTempPath()) ('SmartformQR-' + [guid]::NewGuid().ToString('N'))
        Expand-Archive -LiteralPath $Original -DestinationPath $temp
        $Original = $temp
    }
    foreach ($name in @('SmartformQR.dll','SmartForm.QrReader.dll','SmartformQR.deps.json','SmartformQR.runtimeconfig.json')) {
        if (-not (Test-Path -LiteralPath (Join-Path $Original $name) -PathType Leaf)) { throw "Missing original file: $name" }
    }
    if ($Output.StartsWith($Original.TrimEnd('\') + '\', [System.StringComparison]::OrdinalIgnoreCase) -or $Output -eq $Original) {
        throw 'Output must be outside the original application folder.'
    }
    $test = Join-Path $PSScriptRoot 'tests\Base64Smoke\Base64Smoke.csproj'
    & dotnet run --project $test -c Release
    if ($LASTEXITCODE -ne 0) { throw 'Base64 smoke tests failed.' }
    $project = Join-Path $PSScriptRoot 'src\SmartformQR.Modern\SmartformQR.Modern.csproj'
    & dotnet publish $project -c Release -r win-x64 --self-contained false -o $Output
    if ($LASTEXITCODE -ne 0) { throw 'Desktop build failed.' }
    $legacy = Join-Path $Output 'legacy'
    New-Item -ItemType Directory -Path $legacy | Out-Null
    # Omit only debug symbols and the unverified example image. Retain all runtime and notice files.
    Get-ChildItem -LiteralPath $Original -Force | Where-Object { $_.Extension -ne '.pdb' -and $_.Name -ne 'contoh.jpg' } | Copy-Item -Destination $legacy -Recurse -Force
    Write-Host "Build completed. Run: $(Join-Path $Output 'SmartformQR.Modern.exe')" -ForegroundColor Green
    Write-Host 'Original app remains unchanged. New launcher requires .NET 10 Desktop Runtime x64.'
}
finally {
    if ($temp -and (Test-Path -LiteralPath $temp)) { Remove-Item -LiteralPath $temp -Recurse -Force }
}
