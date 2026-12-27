# Deathrun Below Zero development guide

[Back to the README](README.md)

## Current status

Version 0.1.4 passed Debug and Release builds and initial in-game testing. Further testing is needed for Harmony patches, save and reload behaviour, and Unity UI assets.

- Nitrogen, personal crush depth, run tracking, scoring and several difficulty settings remain active. Below Zero handles surface breathing and air bladder refills.
- The statistics window and save-slot filtering are temporarily disabled. Existing saves remain selectable.
- The port removes the original game's story hooks, lifepod changes, vehicle-specific challenges, custom equipment, recipe changes and legacy stats imports. There is no replacement story or victory trigger yet.

## Build on Windows

Install a .NET SDK and set up Subnautica: Below Zero with BepInEx and Nautilus. The tested environment used .NET SDK 11.0.101, BepInEx 5.4.23.5 and Nautilus 1.0.0-pre.57.

From the repository root, fetch the HootLib submodule and build both configurations.

```powershell
git submodule update --init --recursive
dotnet build -c Debug
dotnet build -c Release
```

The default game directory is `D:\SteamLibrary\steamapps\common\SubnauticaZero`. If your installation is elsewhere, pass `BelowZeroDir` to each build command.

```powershell
dotnet build -c Release -p:BelowZeroDir="E:\Games\SubnauticaZero"
```

Builds target .NET Framework 4.7.2 and x64. The compiler uses a publicized copy of the game assembly under `obj`. Never distribute that reference DLL. Builds leave the game directory untouched.

## Packages and Vortex

The Release configuration creates two development archives in `DeathrunBelowZero/bin/Release`. Both include the plugin, assets, licence and repository URL in `SOURCE.txt`.

- The standard ZIP contains a top-level `plugins` directory.
- The `-Vortex.zip` archive starts with the mod directory. Install this archive as a **BepInEx Plugin** in Vortex.

For a local install, open the mod details in Vortex, choose **Website** under **Source**, and paste [the project URL](https://github.com/andybellenie/Deathrun-Below-Zero) into **Source website**.

## Runtime testing

Use a separate test profile, back up existing saves and start a fresh Survival game. With save-slot filtering disabled, the main menu lets you select unrelated saves.

1. Check `BepInEx\LogOutput.log` for the expected plugin version and startup errors. Confirm the mod options open.
2. Watch the intro and try skipping it on a separate run. The safe depth and ascent indicators should appear only when the normal HUD becomes active.
3. Check surface breathing, underwater oxygen use and the nitrogen HUD. Save, return to the menu and reload the test save.
4. Check the log again for patch failures, missing scripts and repeated exceptions.

## Identity and history

The plugin name is `Deathrun Below Zero`. The BepInEx and Harmony ID is `deathrun.belowzero`. Run history is stored in `DeathrunBelowZeroStats.sav`.

| Local reference branch | Commit | Milestone |
| --- | --- | --- |
| `reference/subnautica` | `37d23c5` | Original Subnautica SDK build |
| `reference/below-zero-compiling` | `63e7d9b` | Dual-target build |
