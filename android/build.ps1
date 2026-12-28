# Windows PowerShell 5.1 / pwsh. No Gradle or remote dependencies.
param(
    [string]$Sdk = $env:ANDROID_HOME,
    [string]$Jdk = $env:JAVA_HOME,
    [string]$PlatformJar,
    [string]$BuildTools = '35.0.0',
    [string]$KeyStore = (Join-Path $HOME '.android\shiridays\local.p12'),
    [string]$Alias = 'shiridays'
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$local = Join-Path $PSScriptRoot 'local.json'
if (Test-Path -LiteralPath $local) {
    $paths = Get-Content -Raw -LiteralPath $local -Encoding UTF8 | ConvertFrom-Json
    if ($paths.Jdk -and !$PSBoundParameters.ContainsKey('Jdk')) { $Jdk = $paths.Jdk }
    if ($paths.Sdk -and !$PSBoundParameters.ContainsKey('Sdk')) { $Sdk = $paths.Sdk }
    if (!$PlatformJar -and !$PSBoundParameters.ContainsKey('Sdk')) { $PlatformJar = $paths.PlatformJar }
}
if (!$Jdk -or !$Sdk) { throw 'Set JAVA_HOME and ANDROID_HOME or pass -Jdk and -Sdk.' }
if (!$PlatformJar) { $PlatformJar = Join-Path $Sdk 'platforms\android-35\android.jar' }
$bt = Join-Path $Sdk "build-tools\$BuildTools"
$jdkBin = Join-Path $Jdk 'bin'
foreach ($file in @($PlatformJar,"$jdkBin\javac.exe","$bt\aapt2.exe","$bt\lib\d8.jar","$bt\lib\apksigner.jar")) {
    if (!(Test-Path -LiteralPath $file -PathType Leaf)) { throw "Missing build input: $file" }
}
function Run-AndroidTool($program) {
    & $program @args
    if ($LASTEXITCODE) { throw "$program failed ($LASTEXITCODE)" }
}
$bin = Join-Path $root 'bin'
$out = Join-Path $bin ('android-build-' + [guid]::NewGuid().ToString('N'))
$apk = Join-Path $bin 'ShiriDays-1.5.0-Android.apk'
$null = New-Item "$out\res\drawable-nodpi","$out\gen","$out\classes","$out\dex" -ItemType Directory -Force
try {
    Copy-Item "$PSScriptRoot\res\*" "$out\res" -Recurse -Force
    foreach ($art in 'mark','coast','dusk','peaks','spring','love','birthday','exam') {
        Copy-Item -LiteralPath "$root\src\$art.png" -Destination "$out\res\drawable-nodpi"
    }
    Run-AndroidTool "$bt\aapt2.exe" compile --no-crunch --dir "$out\res" -o "$out\res.zip"
    Run-AndroidTool "$bt\aapt2.exe" link -I $PlatformJar --manifest "$PSScriptRoot\AndroidManifest.xml" --java "$out\gen" -o "$out\app.apk" "$out\res.zip"
    $sources = (Get-ChildItem "$PSScriptRoot\src","$out\gen" -Recurse -Filter '*.java').FullName
    Run-AndroidTool "$jdkBin\javac.exe" '-J-Duser.language=en' -encoding UTF-8 -source 8 -target 8 '-Xlint:-options' -bootclasspath "$PlatformJar;$bt\core-lambda-stubs.jar" -d "$out\classes" @sources
    Run-AndroidTool "$jdkBin\jar.exe" cf "$out\app.jar" -C "$out\classes" .
    Run-AndroidTool "$jdkBin\java.exe" -cp "$bt\lib\d8.jar" com.android.tools.r8.D8 --release --min-api 26 --lib $PlatformJar --output "$out\dex" "$out\app.jar"
    Run-AndroidTool "$jdkBin\jar.exe" uf "$out\app.apk" -C "$out\dex" classes.dex
    Run-AndroidTool "$bt\zipalign.exe" -f 4 "$out\app.apk" "$out\aligned.apk"

    # Reuse one per-user certificate for APK updates. Never store signing material in the repository.
    $original = $env:SHIRI_STORE_PASS
    try {
        if (!$original) {
            if (Test-Path -LiteralPath "$KeyStore.dpapi") {
                $secret = ConvertTo-SecureString (Get-Content -Raw -LiteralPath "$KeyStore.dpapi")
                $env:SHIRI_STORE_PASS = [Net.NetworkCredential]::new('', $secret).Password
            } elseif (Test-Path -LiteralPath $KeyStore) {
                throw 'Set SHIRI_STORE_PASS for this existing keystore.'
            } else {
                $null = New-Item -ItemType Directory -Path (Split-Path -Parent $KeyStore) -Force
                $env:SHIRI_STORE_PASS = [guid]::NewGuid().ToString('N')
                $secret = ConvertTo-SecureString $env:SHIRI_STORE_PASS -AsPlainText -Force
                [IO.File]::WriteAllText("$KeyStore.dpapi", (ConvertFrom-SecureString $secret))
            }
        }
        if (!(Test-Path -LiteralPath $KeyStore)) {
            Run-AndroidTool "$jdkBin\keytool.exe" -genkeypair -keystore $KeyStore -storetype PKCS12 '-storepass:env' SHIRI_STORE_PASS -alias $Alias -dname 'CN=ShiriDays Android' -keyalg RSA -keysize 3072 -validity 12000 -noprompt
        }
        Run-AndroidTool "$jdkBin\java.exe" -jar "$bt\lib\apksigner.jar" sign --ks $KeyStore --ks-key-alias $Alias --ks-pass env:SHIRI_STORE_PASS --v4-signing-enabled false --out "$out\signed.apk" "$out\aligned.apk"
    } finally { $env:SHIRI_STORE_PASS = $original }
    Run-AndroidTool "$jdkBin\java.exe" -jar "$bt\lib\apksigner.jar" verify --verbose "$out\signed.apk"
    Run-AndroidTool "$bt\zipalign.exe" -c 4 "$out\signed.apk"
    Copy-Item -LiteralPath "$out\signed.apk" -Destination $apk -Force
    Get-FileHash -LiteralPath $apk -Algorithm SHA256 | Format-List
} finally {
    $target = (Resolve-Path -LiteralPath $out).Path
    if ((Split-Path -Parent $target) -eq $bin -and (Split-Path -Leaf $target) -match '^android-build-[0-9a-f]{32}$') {
        Remove-Item -LiteralPath $target -Recurse -Force
    }
}
