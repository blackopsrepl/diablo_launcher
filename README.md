# Diablo Launcher

A small Windows launcher for a separately installed DevilutionX copy. It does
not include Diablo, Hellfire, DevilutionX, or game data.

## Install

1. Download `diablo-launcher-win-x64.zip` from Releases.
2. Extract it anywhere.
3. Open `launcher.json` in Notepad and set `ExecutablePath` to your existing
   `devilutionx.exe`.
4. Double-click `Diablo Launcher.exe`.

The buttons launch `--diablo` and `--hellfire -n`. No installer or .NET setup
is required, and the launcher does not alter game files or settings.

Windows paths use doubled backslashes in JSON, for example:
`D:\\Games\\Diablo\\devilutionx.exe`.

## Build from source

Requires the .NET 8 SDK on the build machine:

```powershell
dotnet publish .\DiabloLauncher.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

## Legal

The launcher source is MIT-licensed; see [LICENSE](LICENSE). See
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) for attribution and trademark
notices. This project is not affiliated with or endorsed by the owners of
Diablo, Hellfire, or DevilutionX.
