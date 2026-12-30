$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$testOutput = Join-Path $root 'test-output'
New-Item -ItemType Directory -Force -Path $testOutput | Out-Null
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path -LiteralPath $csc)) { $csc = "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe" }
$testExe = Join-Path $testOutput 'ArtworkTests.exe'
& $csc /nologo /target:exe /optimize+ "/out:$testExe" /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll (Join-Path $root 'src\SteamArtwork.cs') (Join-Path $root 'tests\ArtworkTests.cs')
if ($LASTEXITCODE -ne 0) { throw 'Test compilation failed' }
& $testExe $testOutput
if ($LASTEXITCODE -ne 0) { throw 'Artwork tests failed' }

$monitorTests = Join-Path $testOutput 'DownloadMonitorTests.exe'
& $csc /nologo /target:exe /optimize+ "/out:$monitorTests" (Join-Path $root 'src\DownloadMonitor.cs') (Join-Path $root 'tests\DownloadMonitorTests.cs')
if ($LASTEXITCODE -ne 0) { throw 'Download monitor test compilation failed' }
& $monitorTests
if ($LASTEXITCODE -ne 0) { throw 'Download monitor tests failed' }

$powerTests = Join-Path $testOutput 'PowerActionTests.exe'
& $csc /nologo /target:exe /optimize+ "/out:$powerTests" (Join-Path $root 'src\PowerAction.cs') (Join-Path $root 'tests\PowerActionTests.cs')
if ($LASTEXITCODE -ne 0) { throw 'Power action test compilation failed' }
& $powerTests
if ($LASTEXITCODE -ne 0) { throw 'Power action tests failed' }

$scannerTests = Join-Path $testOutput 'SteamScannerTests.exe'
& $csc /nologo /target:exe /optimize+ "/out:$scannerTests" /reference:System.dll /reference:System.Core.dll (Join-Path $root 'src\SteamScanner.cs') (Join-Path $root 'tests\SteamScannerTests.cs')
if ($LASTEXITCODE -ne 0) { throw 'Steam scanner test compilation failed' }
& $scannerTests
if ($LASTEXITCODE -ne 0) { throw 'Steam scanner tests failed' }
