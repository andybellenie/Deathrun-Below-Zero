# Deathrun Below Zero

A standalone port of [Tinyhoot's Deathrun Remade](https://github.com/tinyhoot/Deathrun-Remade) for Subnautica: Below Zero. The original [DeathRun](https://github.com/Cattlesquat/subnautica) was created by Cattlesquat. See the [MIT licence](LICENCE).

## Development status

This development build has passed compilation. Harmony patches, saves and the Unity UI bundles still need in-game testing. Use a separate test profile and back up saves before testing. Save-slot filtering and the statistics window are temporarily disabled. Existing saves are selectable, so use a fresh test save only. Run tracking remains enabled.

Below Zero handles surface breathing and air bladder refills. The port retains nitrogen, crush depth, run tracking, scoring and several difficulty settings. Original-game story hooks, lifepod changes, vehicle-specific challenges, custom equipment, recipe changes and legacy stats imports have been removed. No replacement story or victory trigger has been added.

## Build on Windows

Clone with submodules or run `git submodule update --init --recursive` to fetch HootLib. Install a .NET SDK and set up Below Zero with BepInEx and Nautilus. The development environment used .NET SDK 11.0.101, BepInEx 5.4.23.5 and Nautilus 1.0.0-pre.57.

```powershell
dotnet build -c Debug
dotnet build -c Release
```

The default game path is `D:\SteamLibrary\steamapps\common\SubnauticaZero`. Override it for a different install.

```powershell
dotnet build -c Release -p:BelowZeroDir="E:\Games\SubnauticaZero"
```

Builds target .NET Framework 4.7.2 and x64. The compiler uses a publicized copy of the game assembly under `obj`. Builds leave the game directory untouched. Release produces a ZIP under `DeathrunBelowZero/bin/Release` with the plugin, licence and assets. For Vortex, install the archive ending in `-Vortex.zip` as a BepInEx Plugin. Never distribute the generated reference DLL.

## Identity and history

Both archives include the project URL in `SOURCE.txt`. For local installs, open the mod details in Vortex, choose **Website** under **Source**, and paste [the project URL](https://github.com/andybellenie/Deathrun-Below-Zero) into **Source website**.

The BepInEx and Harmony ID is `deathrun.belowzero`. The plugin name is `Deathrun Below Zero`, and the separate run history is `DeathrunBelowZeroStats.sav`.

The original SDK build is preserved at commit `37d23c5` on `reference/subnautica`. The dual-target build is preserved at `63e7d9b` on `reference/below-zero-compiling`.
