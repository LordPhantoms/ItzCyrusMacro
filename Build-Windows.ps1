$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'ItzCyrusMacro\ItzCyrusMacro.csproj'
$output = Join-Path $PSScriptRoot 'publish'

Write-Host 'Building ItzCyrus Macro for Windows x64...' -ForegroundColor Cyan
$version = (& dotnet --version).Trim()
if ($LASTEXITCODE -ne 0) {
    throw '.NET 10 SDK was not found. Install the .NET 10 SDK, then run this script again.'
}
Write-Host "Using .NET SDK $version" -ForegroundColor DarkGray

& dotnet publish $project `
    --configuration Release `
    --runtime win-x64 `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:IncludeAllContentForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true `
    -p:DebugType=None `
    -p:DebugSymbols=false `
    --output $output

if ($LASTEXITCODE -ne 0) {
    throw 'Publish failed. Review the build errors above.'
}

Write-Host ''
Write-Host 'Build complete:' -ForegroundColor Green
Write-Host (Join-Path $output 'ItzCyrusMacro.exe') -ForegroundColor White
