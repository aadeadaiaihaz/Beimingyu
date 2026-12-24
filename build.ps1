param(
    [string]$CompilerPath = ""
)

$ErrorActionPreference = "Stop"
Push-Location $PSScriptRoot
try {
    dotnet publish Beimingyu.csproj -c Release -o obj/InstallerPayload
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed." }
    $output = New-Item -ItemType Directory -Path artifacts -Force
    Copy-Item obj/InstallerPayload/Beimingyu.exe $output.FullName -Force
    if (!(Test-Path artifacts/UserSettings.json)) {
        Copy-Item UserSettings.json $output.FullName
    }
    Copy-Item LICENSE,THIRD_PARTY_NOTICES.md $output.FullName -Force
    Copy-Item ThirdParty $output.FullName -Recurse -Force
    if ($CompilerPath) {
        $compiler = (Get-Item -LiteralPath $CompilerPath -ErrorAction Stop).FullName
        foreach ($script in @("Installer/Install.iss", "Installer/UninstallLauncher.iss")) {
            & $compiler /Q ("/O" + $output.FullName) $script
            if ($LASTEXITCODE -ne 0) { throw "Installer compilation failed." }
        }
    }
    Write-Output ("Build output: " + $output.FullName)
}
finally {
    Pop-Location
}
