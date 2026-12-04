param(
    [string]$Version = "1.0.0",
    [string]$DownloadBaseUrl = "https://updates.example.com/omnipos",
    [string]$ReleaseNotesFr = "Mise à jour OmniPOS Desktop",
    [string]$ReleaseNotesAr = "تحديث برنامج OmniPOS لسطح المكتب",
    [switch]$SkipTests
)

$ErrorActionPreference = "Stop"

$RootDir = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$Csproj = Join-Path $RootDir "OmniPOS.Wpf\OmniPOS.Wpf.csproj"
$TestCsproj = Join-Path $RootDir "OmniPOS.Tests\OmniPOS.Tests.csproj"
$PublishDir = Join-Path $RootDir "OmniPOS.Wpf\bin\Release\net8.0-windows\win-x64\publish"
$OutDir = Join-Path $RootDir "artifacts\release"
$IssScript = Join-Path $RootDir "installer\OmniPOS.iss"

New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

# Clean previous publish output so stale DLLs/PDBs are never swept into the single-file ZIP or installer
if (Test-Path $PublishDir) {
    Remove-Item -Path $PublishDir -Recurse -Force
}

if (-not $SkipTests) {
    Write-Host "[1/4] Running xUnit test suite..."
    & dotnet test $TestCsproj -c Release
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet test failed with exit code $LASTEXITCODE"
    }
} else {
    Write-Host "[1/4] Skipping unit tests (-SkipTests)."
}

Write-Host "[2/4] Publishing single-file self-contained win-x64 EXE (v$Version)..."
$PublishArgs = @(
    "publish", $Csproj,
    "-c", "Release",
    "-r", "win-x64",
    "--self-contained", "true",
    "-p:Version=$Version",
    "-p:AssemblyVersion=$Version.0",
    "-p:FileVersion=$Version.0",
    "-p:PublishSingleFile=true",
    "-p:IncludeNativeLibrariesForSelfExtract=true",
    "-p:IncludeAllContentForSelfExtract=true",
    "-p:EnableCompressionInSingleFile=true",
    "-p:PublishReadyToRun=true",
    "-p:DebugType=none",
    "-p:DebugSymbols=false",
    "-o", $PublishDir
)
& dotnet @PublishArgs
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE"
}

# Remove any stray symbol/xml sidecar files so the release ZIP extracts strictly ONE OmniPOS.exe
Get-ChildItem -Path $PublishDir -File | Where-Object { $_.Name -ne "OmniPOS.exe" } | Remove-Item -Force

$SingleExeSource = Join-Path $PublishDir "OmniPOS.exe"
if (-not (Test-Path $SingleExeSource)) {
    throw "Expected single-file executable was not produced at $SingleExeSource"
}

$PortableExeName = "OmniPOS.exe"
$PortableExeOut = Join-Path $OutDir $PortableExeName
Copy-Item -Path $SingleExeSource -Destination $PortableExeOut -Force

$ZipName = "OmniPOS-win-x64-$Version.zip"
$ZipPath = Join-Path $OutDir $ZipName
if (Test-Path $ZipPath) {
    Remove-Item $ZipPath -Force
}
Write-Host "[3/4] Creating single-file portable ZIP package: $ZipName (contains only OmniPOS.exe)..."
Compress-Archive -Path $SingleExeSource -DestinationPath $ZipPath -CompressionLevel Optimal

$InstallerType = "portable"
$PrimaryArtifactPath = $PortableExeOut
$PrimaryArtifactName = $PortableExeName

$IsccCandidates = @(
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "${env:ProgramFiles}\Inno Setup 6\ISCC.exe"
)
$IsccFromPath = Get-Command ISCC.exe -ErrorAction SilentlyContinue
if ($IsccFromPath) {
    $IsccCandidates += $IsccFromPath.Source
}
$Iscc = $IsccCandidates | Where-Object { $_ -and (Test-Path $_) } | Select-Object -First 1

if ($Iscc) {
    Write-Host "[3b/4] Building single-file Windows Setup installer via $Iscc..."
    & $Iscc "/DMyAppVersion=$Version" "/DPublishDir=$PublishDir" "/DOutputDir=$OutDir" $IssScript
    if ($LASTEXITCODE -ne 0) {
        throw "ISCC.exe failed with exit code $LASTEXITCODE"
    }
    $ExeName = "OmniPOS-Setup-win-x64-$Version.exe"
    $ExePath = Join-Path $OutDir $ExeName
    if (Test-Path $ExePath) {
        $InstallerType = "inno"
        $PrimaryArtifactPath = $ExePath
        $PrimaryArtifactName = $ExeName
    }
} else {
    Write-Warning "Inno Setup 6 (ISCC.exe) not found. Generated single-file portable OmniPOS.exe and $ZipName only; install Inno Setup 6 to also build Setup .exe."
}

Write-Host "[4/4] Computing SHA-256 and writing update-manifest.json..."
$Sha256 = (Get-FileHash -Path $PrimaryArtifactPath -Algorithm SHA256).Hash.ToLowerInvariant()
$ZipSha256 = (Get-FileHash -Path $ZipPath -Algorithm SHA256).Hash.ToLowerInvariant()
$PortableSha256 = (Get-FileHash -Path $PortableExeOut -Algorithm SHA256).Hash.ToLowerInvariant()

$BaseUrlTrimmed = $DownloadBaseUrl.TrimEnd('/')
$Manifest = [ordered]@{
    version        = $Version
    downloadUrl    = "$BaseUrlTrimmed/$PrimaryArtifactName"
    installerType  = $InstallerType
    sha256         = $Sha256
    portableExeUrl = "$BaseUrlTrimmed/$PortableExeName"
    portableExeSha = $PortableSha256
    zipDownloadUrl = "$BaseUrlTrimmed/$ZipName"
    zipSha256      = $ZipSha256
    releaseNotesFr = $ReleaseNotesFr
    releaseNotesAr = $ReleaseNotesAr
    publishedAt    = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ")
    mandatory      = $false
}

$ManifestPath = Join-Path $OutDir "update-manifest.json"
$Manifest | ConvertTo-Json -Depth 4 | Set-Content -Path $ManifestPath -Encoding UTF8

Write-Host ""
Write-Host "Release ready in $OutDir"
Write-Host "  Primary Artifact : $PrimaryArtifactPath"
Write-Host "  Single-File EXE  : $PortableExeOut"
Write-Host "  Single-File ZIP  : $ZipPath"
Write-Host "  SHA-256          : $Sha256"
Write-Host "  Manifest         : $ManifestPath"
