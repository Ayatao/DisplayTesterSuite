$ErrorActionPreference = 'Stop'

$projectRoot = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$projectFile = Join-Path $projectRoot 'src\DisplayTesterSuite\DisplayTesterSuite.csproj'
$outputDirectory = Join-Path $projectRoot 'artifacts\win-x64'

dotnet publish $projectFile `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true `
    -o $outputDirectory

Write-Host "Published: $outputDirectory\DisplayTesterSuite.exe"
