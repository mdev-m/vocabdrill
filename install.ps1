& {
    $ErrorActionPreference = 'Stop'
    $ProgressPreference = 'SilentlyContinue'

    $downloadUrl = if ($env:VOCABDRILL_DOWNLOAD_URL) { $env:VOCABDRILL_DOWNLOAD_URL } else { 'https://github.com/mdev-m/vocabdrill/releases/latest/download' }
    $archive = 'vocabdrill-win-x64.zip'
    $appDir = Join-Path $env:USERPROFILE 'vocabdrill'

    function Fail([string] $message) {
        throw "vocabdrill install: $message"
    }

    function Get-Download([string] $name, [string] $path) {
        try {
            Invoke-WebRequest -UseBasicParsing -Uri "$downloadUrl/$name" -OutFile $path
        }
        catch {
            Fail "could not download $downloadUrl/$name"
        }
    }

    function Test-Voice([string] $configPath) {
        $language = 'fr_FR'
        $voice = ''
        try {
            $config = Get-Content -Raw -Encoding UTF8 $configPath | ConvertFrom-Json
            if ($config.TargetLanguage) { $language = [string] $config.TargetLanguage }
            if ($config.Voice) { $voice = [string] $config.Voice }
        }
        catch {
        }

        try {
            Add-Type -AssemblyName System.Speech
            $synthesizer = New-Object System.Speech.Synthesis.SpeechSynthesizer
            $installed = @($synthesizer.GetInstalledVoices() | ForEach-Object { $_.VoiceInfo })
            $synthesizer.Dispose()
        }
        catch {
            return
        }

        $found = if ($voice) {
            @($installed | Where-Object { $_.Name -eq $voice }).Count -gt 0
        }
        else {
            @($installed | Where-Object { ($_.Culture.Name -replace '-', '_') -ceq $language }).Count -gt 0
        }

        if (-not $found) {
            $missing = if ($voice) { $voice } else { $language }
            Write-Host
            Write-Host "No voice found for $missing, so vocabdrill will not speak."
            Write-Host 'To add one: Settings > Time & language > Speech > Add voices.'
            Write-Host 'vocabdrill can use only voices that System.Speech lists; see "Choose a voice" in the user guide.'
        }
    }

    try {
        if ([Environment]::OSVersion.Platform -ne 'Win32NT') {
            Fail 'install.ps1 is for Windows. On macOS, use install.sh.'
        }
        if (-not [Environment]::Is64BitOperatingSystem) {
            Fail 'vocabdrill runs on 64-bit Windows only.'
        }

        [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12

        $work = Join-Path ([IO.Path]::GetTempPath()) ('vocabdrill-' + [guid]::NewGuid().ToString('N'))
        New-Item -ItemType Directory -Path $work | Out-Null
        try {
            Write-Host 'Downloading vocabdrill...'
            $archivePath = Join-Path $work $archive
            $sumsPath = Join-Path $work 'SHA256SUMS'
            Get-Download $archive $archivePath
            Get-Download 'SHA256SUMS' $sumsPath

            $line = Get-Content $sumsPath | Where-Object { $_ -match (' ' + [regex]::Escape($archive) + '$') } | Select-Object -First 1
            $expected = if ($line) { ($line -split '\s+')[0].ToLowerInvariant() } else { '' }
            $actual = (Get-FileHash -Algorithm SHA256 -Path $archivePath).Hash.ToLowerInvariant()
            if ($expected -ne $actual) {
                Fail "the checksum of $archive does not match SHA256SUMS. Nothing was installed."
            }

            Expand-Archive -Path $archivePath -DestinationPath $work
            $package = Join-Path $work 'vocabdrill'

            New-Item -ItemType Directory -Force -Path $appDir | Out-Null
            $executable = Join-Path $appDir 'vocabdrill.exe'
            $staged = Join-Path $appDir '.vocabdrill-new.exe'
            Copy-Item -Force (Join-Path $package 'vocabdrill.exe') $staged
            try {
                if (Test-Path $executable) { Remove-Item -Force $executable }
            }
            catch {
                Remove-Item -Force $staged
                Fail 'vocabdrill is running. Quit vocabdrill, then run the install command again.'
            }
            Move-Item $staged $executable
            Copy-Item -Force (Join-Path $package 'LICENSE') (Join-Path $appDir 'LICENSE')

            $content = Join-Path $appDir 'content'
            if (-not (Test-Path $content)) {
                Copy-Item -Recurse (Join-Path $package 'content') $content
                Write-Host "Added demo word lists to $content."
            }

            $configPath = Join-Path $appDir 'configuration\config.json'
            if (-not (Test-Path $configPath)) {
                New-Item -ItemType Directory -Force -Path (Join-Path $appDir 'configuration') | Out-Null
                Copy-Item (Join-Path $package 'configuration\config.json') $configPath
            }
        }
        finally {
            Remove-Item -Recurse -Force $work -ErrorAction SilentlyContinue
        }

        $environment = [Microsoft.Win32.Registry]::CurrentUser.CreateSubKey('Environment')
        try {
            $userPath = [string] $environment.GetValue('Path', '', [Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames)
            $entries = @($userPath -split ';' | Where-Object { $_ })
            if ($entries -notcontains $appDir) {
                $environment.SetValue('Path', (($entries + $appDir) -join ';'), [Microsoft.Win32.RegistryValueKind]::ExpandString)
            }
        }
        finally {
            $environment.Close()
        }
        if (@($env:Path -split ';') -notcontains $appDir) {
            $env:Path = "$env:Path;$appDir"
        }

        Write-Host "Installed vocabdrill in $appDir."
        Write-Host 'Run: vocabdrill'
        Write-Host 'In other PowerShell windows, open a new window or tab first.'

        Test-Voice $configPath
    }
    catch {
        Write-Host $_.Exception.Message -ForegroundColor Red
    }
}
