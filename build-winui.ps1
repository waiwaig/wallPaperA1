$ErrorActionPreference = "Stop"

$env:DOTNET_ROOT = "C:\Program Files\dotnet"
$env:PATH = "C:\Program Files\dotnet;$env:PATH"

$msbuild = "D:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\amd64\MSBuild.exe"

if (-not (Test-Path -LiteralPath $msbuild)) {
    throw "MSBuild.exe not found at $msbuild"
}

& $msbuild ".\WallpaperAI.sln" /restore /p:Configuration=Debug /p:Platform="Any CPU"
