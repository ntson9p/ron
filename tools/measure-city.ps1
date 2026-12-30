# Run from PowerShell after exporting the Windows build.
[CmdletBinding()]
param(
    [string]$Game = "$PSScriptRoot\..\build\vista\Farwater.exe",
    [string]$Output = "$PSScriptRoot\..\build\measurements\$(Get-Date -Format yyyyMMdd-HHmmss)",
    [switch]$CheckDetail
)
$ErrorActionPreference = 'Stop'
$Game = (Resolve-Path -LiteralPath $Game).Path
$Output = (New-Item -ItemType Directory -Path $Output -Force).FullName
function Invoke-CityScenario([string]$Name, [string]$Options, [string]$Expected) {
    $folder = Join-Path $Output $Name
    $log = "$folder.log"
    $flags = "--windowed --position -3000,-3000 --resolution 1366x768 --disable-vsync --audio-driver Dummy --log-file ""$log"" -- --clear $Options --out=""$folder"""
    $run = Start-Process -FilePath $Game -WorkingDirectory (Split-Path -Parent $Game) -WindowStyle Hidden -ArgumentList $flags -PassThru -Wait
    if ($run.ExitCode -or !(Select-String -LiteralPath $log -Quiet -Pattern $Expected) -or
            (Select-String -LiteralPath $log -Quiet -Pattern '^(SCRIPT )?ERROR:')) {
        throw "Failed $Name. See $log"
    }
    Select-String -LiteralPath $log -Pattern 'Profile settled|Output \(|ALL DETAIL' | ForEach-Object { Write-Host "$Name  $($_.Line)" }
}
$street = '--benchmark --street --profile-city --snapshot'
Invoke-CityScenario 'intact' "$street --capital --peace" '450 frames'
Invoke-CityScenario 'damaged' "$street --capital" '450 frames'
Invoke-CityScenario 'original' "$street --legacy-street" '450 frames'
Invoke-CityScenario 'paired' '--modern --benchmark --paired' '450 frames'
if ($CheckDetail) {
    Invoke-CityScenario 'streamed' '--capital --cache-check --verify-sun' 'ALL DETAIL CACHE CHECKS PASSED'
    Invoke-CityScenario 'resident' '--capital --cache-check --pin-details' 'ALL DETAIL CACHE CHECKS PASSED'
    foreach ($frame in 'close','repeat','reload','return') {
        $a = Get-FileHash -LiteralPath "$Output\streamed\$frame.png"
        $b = Get-FileHash -LiteralPath "$Output\resident\$frame.png"
        if ($a.Hash -ne $b.Hash) { throw "Compare $frame.png in $Output" }
    }
    Write-Host 'All four captures match.'
}
Write-Host "Saved results to $Output"
