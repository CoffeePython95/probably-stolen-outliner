param(
    [string]$GameDir = "",
    [string]$Dotnet = "",
    [switch]$Install
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$project = Join-Path $root "src\ItemSearch\ItemSearch.csproj"

if (-not $GameDir) {
    if ($env:PROBABLY_STOLEN_DIR) {
        $GameDir = $env:PROBABLY_STOLEN_DIR
    } elseif (Test-Path "E:\SteamLibrary\steamapps\common\Probably Stolen") {
        $GameDir = "E:\SteamLibrary\steamapps\common\Probably Stolen"
    } elseif (Test-Path "C:\Program Files (x86)\Steam\steamapps\common\Probably Stolen") {
        $GameDir = "C:\Program Files (x86)\Steam\steamapps\common\Probably Stolen"
    } else {
        throw "Could not find Probably Stolen. Pass -GameDir `"<path to game>`" or set PROBABLY_STOLEN_DIR."
    }
}

$managed = Join-Path $GameDir "Probably Stolen_Data\Managed"
if (-not (Test-Path (Join-Path $managed "Assembly-CSharp.dll"))) {
    throw "Assembly-CSharp.dll was not found in '$managed'. Check -GameDir."
}

if (-not $Dotnet) {
    $candidates = @(
        (Join-Path $env:USERPROFILE "AppData\Local\Microsoft\dotnet\dotnet.exe"),
        (Join-Path $env:ProgramFiles "dotnet\dotnet.exe")
    )
    foreach ($candidate in $candidates) {
        if (Test-Path $candidate) {
            $Dotnet = $candidate
            break
        }
    }
}

if (-not $Dotnet) {
    $command = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($command) {
        $Dotnet = $command.Source
    }
}

if (-not $Dotnet -or -not (Test-Path $Dotnet)) {
    throw "dotnet was not found. Install the .NET 8 SDK or pass -Dotnet `"<path to dotnet.exe>`"."
}

Write-Host "Building Item Search..."
& $Dotnet build $project -c Release --nologo "-p:GameDir=$GameDir"
if ($LASTEXITCODE -ne 0) {
    throw "dotnet build failed with exit code $LASTEXITCODE."
}

$assembly = Join-Path $root "src\ItemSearch\bin\Release\netstandard2.1\ItemSearch.dll"
if (-not (Test-Path $assembly)) {
    throw "Build succeeded but '$assembly' was not produced."
}

$manifestPath = Join-Path $root "package\manifest.xml"
[xml]$manifest = Get-Content $manifestPath
$version = [string]$manifest.Manifest.ModVersion

$dist = Join-Path $root "dist\ItemSearch"
if (Test-Path $dist) {
    Remove-Item $dist -Recurse -Force
}

New-Item -ItemType Directory -Force -Path $dist | Out-Null
Copy-Item $assembly $dist
Copy-Item $manifestPath $dist
Copy-Item (Join-Path $root "README.md") $dist -ErrorAction SilentlyContinue
Copy-Item (Join-Path $root "package\preview.png") $dist -ErrorAction SilentlyContinue

$zip = Join-Path $root "dist\ItemSearch-$version.zip"
if (Test-Path $zip) {
    Remove-Item $zip -Force
}
Compress-Archive -Path (Join-Path $dist "*") -DestinationPath $zip

Write-Host "Package: $dist"
Write-Host "Zip:     $zip"

if ($Install) {
    $mods = Join-Path $GameDir "Mods"
    $target = Join-Path $mods "ItemSearch"
    New-Item -ItemType Directory -Force -Path $mods | Out-Null
    if (Test-Path $target) {
        Remove-Item $target -Recurse -Force
    }

    Copy-Item $dist $target -Recurse
    Write-Host "Installed to: $target"
    Write-Host "Enable 'Inventory Item Search' in the game's Mods menu, then restart the game."
}
