$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    throw '.NET Framework x64 C# compiler not found.'
}
$outputDir = Join-Path $PSScriptRoot 'dist'
New-Item -ItemType Directory -Path $outputDir -Force | Out-Null
$outputFile = Join-Path $outputDir 'MicrophonePicker.exe'
$sourceFile = Join-Path $PSScriptRoot 'MicrophonePicker.cs'
& $compiler /nologo /target:winexe /platform:x64 /optimize+ /reference:System.Windows.Forms.dll /reference:System.Drawing.dll "/out:$outputFile" $sourceFile
if ($LASTEXITCODE -ne 0) { throw 'C# compilation failed.' }
$hash = (Get-FileHash -LiteralPath $outputFile -Algorithm SHA256).Hash.ToLowerInvariant()
[IO.File]::WriteAllText((Join-Path $outputDir 'SHA256SUMS.txt'), "$hash  MicrophonePicker.exe`n", [Text.UTF8Encoding]::new($false))
Write-Output $outputFile
