$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$projectDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$androidAppDir = Join-Path $projectDir 'android-app\app\src\main'
$assetsRoot = Join-Path $androidAppDir 'assets'
$distDir = Join-Path $projectDir 'dist'
$finalApk = Join-Path $distDir 'GalaxyTipsHub.apk'

$scratchBase = 'C:\Users\SV\.gemini\antigravity\brain\4908a7fe-278c-4dfa-85cb-06afc232ca86\scratch'
$sdkRoot = if ($env:ANDROID_HOME -and (Test-Path $env:ANDROID_HOME)) { $env:ANDROID_HOME } else { Join-Path $scratchBase 'android-sdk' }

$buildToolsDir = Get-ChildItem (Join-Path $sdkRoot 'build-tools') -Recurse -Filter 'aapt2.exe' -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty DirectoryName
$androidJar = Get-ChildItem (Join-Path $sdkRoot 'platforms') -Recurse -Filter 'android.jar' -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty FullName

if (-not $buildToolsDir -or -not $androidJar) {
    throw "Android build-tools or android.jar not found under $sdkRoot"
}

$jdkBin = 'C:\Program Files\Java\jdk-27.0.1.0.3\bin'
$javaExe = if (Test-Path (Join-Path $jdkBin 'java.exe')) { Join-Path $jdkBin 'java.exe' } else { 'java' }
$javacExe = if (Test-Path (Join-Path $jdkBin 'javac.exe')) { Join-Path $jdkBin 'javac.exe' } else { 'javac' }
$keytoolExe = if (Test-Path (Join-Path $jdkBin 'keytool.exe')) { Join-Path $jdkBin 'keytool.exe' } else { 'keytool' }

$aapt2 = Join-Path $buildToolsDir 'aapt2.exe'
$zipalign = Join-Path $buildToolsDir 'zipalign.exe'
$d8Jar = Join-Path $buildToolsDir 'lib\d8.jar'
$apksignerJar = Join-Path $buildToolsDir 'lib\apksigner.jar'

Write-Output "[1/6] Syncing wwwroot -> Android assets..."
& (Join-Path $projectDir 'sync-android-assets.ps1')

$workDir = Join-Path $scratchBase 'apk-build'
if (Test-Path $workDir) { Remove-Item $workDir -Recurse -Force }
$resZip = Join-Path $workDir 'res.zip'
$genJava = Join-Path $workDir 'gen'
$classesDir = Join-Path $workDir 'classes'
$dexDir = Join-Path $workDir 'dex'
$unalignedApk = Join-Path $workDir 'unaligned.apk'
$alignedApk = Join-Path $workDir 'aligned.apk'
$manifestBuild = Join-Path $workDir 'AndroidManifest.xml'

New-Item -ItemType Directory -Force -Path $workDir, $genJava, $classesDir, $dexDir, $distDir | Out-Null

# Inject package="com.galaxytipshub.app" for direct aapt2 linking while keeping Gradle manifest clean
[xml]$manifestXml = Get-Content (Join-Path $androidAppDir 'AndroidManifest.xml') -Raw
$manifestXml.manifest.SetAttribute('package', 'com.galaxytipshub.app')
$manifestXml.Save($manifestBuild)

Write-Output "[2/6] Compiling Android resources with aapt2..."
& $aapt2 compile --dir (Join-Path $androidAppDir 'res') -o $resZip
if ($LASTEXITCODE -ne 0) { throw "aapt2 compile failed with exit code $LASTEXITCODE" }

Write-Output "[3/6] Linking resources and manifest..."
& $aapt2 link `
    -o $unalignedApk `
    -I $androidJar `
    --manifest $manifestBuild `
    --java $genJava `
    --min-sdk-version 26 `
    --target-sdk-version 35 `
    --version-code 1 `
    --version-name '1.0.0' `
    $resZip
if ($LASTEXITCODE -ne 0) { throw "aapt2 link failed with exit code $LASTEXITCODE" }

Write-Output "[4/6] Compiling Java sources (MainActivity + R.java)..."
$javaFiles = @(Get-ChildItem $genJava -Recurse -Filter '*.java' | Select-Object -ExpandProperty FullName)
$javaFiles += @(Get-ChildItem (Join-Path $androidAppDir 'java') -Recurse -Filter '*.java' | Select-Object -ExpandProperty FullName)

& $javacExe -source 11 -target 11 -Xlint:-options -encoding UTF-8 -classpath $androidJar -d $classesDir @javaFiles
if ($LASTEXITCODE -ne 0) { throw "javac failed with exit code $LASTEXITCODE" }

Write-Output "[5/6] Translating bytecode to classes.dex with D8..."
$classFiles = @(Get-ChildItem $classesDir -Recurse -Filter '*.class' | Select-Object -ExpandProperty FullName)
& $javaExe -cp $d8Jar com.android.tools.r8.D8 --min-api 26 --release --lib $androidJar --output $dexDir @classFiles
if ($LASTEXITCODE -ne 0) { throw "D8 failed with exit code $LASTEXITCODE" }

$dexFile = Join-Path $dexDir 'classes.dex'
if (-not (Test-Path $dexFile)) { throw 'classes.dex was not generated!' }

# Add classes.dex and all assets/* using POSIX forward slashes (required by Android AssetManager!)
$zip = [System.IO.Compression.ZipFile]::Open($unalignedApk, [System.IO.Compression.ZipArchiveMode]::Update)
try {
    [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $dexFile, 'classes.dex', [System.IO.Compression.CompressionLevel]::Optimal) | Out-Null
    $assetsBaseLen = $assetsRoot.TrimEnd('\', '/').Length + 1
    Get-ChildItem $assetsRoot -Recurse -File | ForEach-Object {
        $rel = $_.FullName.Substring($assetsBaseLen).Replace('\', '/')
        $entryName = "assets/$rel"
        [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $_.FullName, $entryName, [System.IO.Compression.CompressionLevel]::Optimal) | Out-Null
    }
} finally {
    $zip.Dispose()
}

Write-Output "[6/6] Aligning & signing APK (v1 + v2 + v3)..."
& $zipalign -f -p 4 $unalignedApk $alignedApk
if ($LASTEXITCODE -ne 0) { throw "zipalign failed with exit code $LASTEXITCODE" }

$keystore = Join-Path $scratchBase 'galaxy-debug.keystore'
if (-not (Test-Path $keystore)) {
    & $keytoolExe -genkeypair -v `
        -keystore $keystore `
        -storepass android `
        -alias androiddebugkey `
        -keypass android `
        -keyalg RSA `
        -keysize 2048 `
        -validity 10000 `
        -dname 'CN=Galaxy Tips Hub, OU=Mobile, O=GalaxyTipsHub, L=HCMC, S=VN, C=VN' | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "keytool failed with exit code $LASTEXITCODE" }
}

& $javaExe -jar $apksignerJar sign `
    --ks $keystore `
    --ks-pass pass:android `
    --key-pass pass:android `
    --ks-key-alias androiddebugkey `
    --min-sdk-version 26 `
    --v1-signing-enabled true `
    --v2-signing-enabled true `
    --v3-signing-enabled true `
    --out $finalApk `
    $alignedApk
if ($LASTEXITCODE -ne 0) { throw "apksigner failed with exit code $LASTEXITCODE" }

Write-Output "Verifying APK signature & alignment..."
& $javaExe -jar $apksignerJar verify --verbose $finalApk
if ($LASTEXITCODE -ne 0) { throw "apksigner verify failed with exit code $LASTEXITCODE" }

& $zipalign -c -v -p 4 $finalApk | Select-Object -Last 3
if ($LASTEXITCODE -ne 0) { throw "zipalign check failed with exit code $LASTEXITCODE" }

$sizeKb = [Math]::Round((Get-Item $finalApk).Length / 1KB, 1)
Write-Output "[SUCCESS] Built & signed APK: $finalApk ($sizeKb KB)"
