param(
    [switch]$BuildGenerated
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$output = Join-Path ([System.IO.Path]::GetTempPath()) ("JollyTemplateSmoke-" + [guid]::NewGuid().ToString("N"))
dotnet run --project (Join-Path $PSScriptRoot 'TemplateSmokeTest\TemplateSmokeTest.csproj') -- $output
if ($LASTEXITCODE -ne 0) {
    throw "Template generation checks failed."
}
if ($BuildGenerated) {
    Get-ChildItem $output -Recurse -Filter *.slnx | ForEach-Object {
        dotnet build $_.FullName -c Release -p:Platform=x64
        if ($LASTEXITCODE -ne 0) {
            throw "Build failed: $($_.FullName)"
        }
    }
}
Write-Host "Generated projects: $output"
