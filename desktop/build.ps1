param([switch]$IncludeRuntime, [string]$ReleaseVersion)
$ErrorActionPreference = 'Stop'
$output = Join-Path (Split-Path $PSScriptRoot) 'dist'
$bundle = $IncludeRuntime.IsPresent.ToString().ToLowerInvariant()
$versionArgs = @()
if ($ReleaseVersion) { $versionArgs = @("-p:Version=$ReleaseVersion") }
dotnet publish "$PSScriptRoot/ZiqxMini.csproj" -c Release -o $output "-p:SelfContained=$bundle" @versionArgs @args
if ($LASTEXITCODE) { throw 'Publish failed' }
# The WebView2 package copies its API documentation alongside the app.
foreach ($name in 'Core','Wpf','WinForms') {
    $xml = Join-Path $output "Microsoft.Web.WebView2.$name.xml"
    if (Test-Path -LiteralPath $xml) { Remove-Item -LiteralPath $xml }
}
if (!(Test-Path "$output/ZiqxMini.exe") -or (Get-ChildItem $output -Filter *.dll)) {
    throw 'Expected a single-file Windows executable'
}
