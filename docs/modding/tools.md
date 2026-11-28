---
title: Tools and debugging
parent: For mod authors
nav_order: 8
---

# Tools and debugging
{: .no_toc }

How to find your way in the game's code, and how to find out what your mod is doing.
{: .fs-5 .fw-300 }

1. TOC
{:toc}

---

## A decompiler: reading the game's code

The game's code is in `GamesByMalcs.Melvor2.dll`:

- Windows: `data_GamesByMalcs.Melvor2_windows_x86_64\GamesByMalcs.Melvor2.dll` in the game folder.
- macOS: `Melvor2.app/Contents/Resources/data_GamesByMalcs.Melvor2_macos_<cpu>/GamesByMalcs.Melvor2.dll`,
  where `<cpu>` is `arm64` or `x86_64`.

It is not obfuscated (apart from a few online-service classes), so a .NET decompiler turns it back into readable C#.

- **[ILSpy](https://github.com/icsharpcode/ILSpy/releases)** is free and open source. Use a recent version:
  the game is built with .NET 10, and older ILSpy versions cannot read it.
- **dotPeek** (JetBrains, free) and **Rider**'s built-in decompiler work too.

Open the DLL and browse by namespace, or use the search to find a class or member by name.

### Finding things

| You want | Search for |
|:--|:--|
| the class behind a screen | a text shown on that screen, then the `...View` class that uses it |
| a skill's logic | `<Skill>ActionComponent`, for example `MiningActionComponent` |
| what a button does | the `...Pressed` / `...Handler` method in the view, then follow the call |
| a stat for a bonus | `new ModifiableStat("` (about 300 of them) |
| an event | `public event` in the component you care about |
| an entity id | `"MelvorBase:` |

{: .tip }
> Text you see in the game comes from translation files, so searching the DLL for it does not always work.
> Search for the English text in the game's `.po` file if you have it, or for a nearby word that is a class
> or member name.

## Your editor: auto-completion

With the project file from [Your first mod](first-mod), Visual Studio, Rider and VS Code (C# extension) read
the game's DLL and complete its classes as you type. Hover a type or press F12 / Ctrl+click to see its members;
Rider and Visual Studio decompile on the spot.

## The log

`ctx.Log("...")` writes to `MelvorModLoader.log` in the game folder, with the time and your mod's name. It is
rewritten on every start.

- Log what your mod decided and why, not only errors. "Skipped X because Y" saves hours.
- Log once, not every frame.
- Watch the file while the game runs: in PowerShell,
  `Get-Content "...\Melvor Idle 2\MelvorModLoader.log" -Wait` shows new lines as they come.
  On macOS, use `tail -f "<game folder>/MelvorModLoader.log"`.

On macOS, `MelvorModLoader-runtime.log` beside the app also captures engine and bootstrap errors; its
previous run is kept as `.previous`. The game folder means the folder beside the app, not its `Contents`.

## Looking around at runtime

Small throwaway mods are the fastest way to learn something about the game:

```csharp
// every entity and its components
foreach (GameEntity e in game.Entities.GetAllObjects())
    ctx.Log($"{e.Id}: {string.Join(", ", e.Components.Keys)}");

// the children of a screen node, to find where to add a button
foreach (Node child in someNode.GetChildren())
    ctx.Log($"{child.Name} ({child.GetType().Name})");
```

## The build-start loop

1. Close the game (the DLL is locked while it runs).
2. `dotnet build -c Release` (the project builds straight into `mods\YourMod`).
3. Start the game from Steam.
4. Read the log.

Keep a test character for this. Mods change real data; do not try new code on the character you care about.
The [Save Backup](../players/mods#save-backup) mod is a good safety net while you develop.

## Building and packaging the loader

For a local build, follow [Building from source](../../README.md#building-from-source). Both platforms need
the .NET 10 SDK and the installed game. macOS also needs Apple's Command Line Tools (`xcode-select --install`).
The macOS source build places the loader beside the app; it does not modify the app or its signature.

To make a separate distributable, run from the repository root:

### Windows

```powershell
powershell -File Dev\package.ps1 -Mod MelvorModLoader
```

The command creates the loader zip in `dist/`.

### macOS

```sh
/bin/bash ./Dev/package-macos.sh "<game folder>/Melvor2.app"
```

The command creates an uncompressed `dist/MelvorModLoader-<version>-macos` folder. An optional second
argument changes the output directory. It builds both CPUs against the matching game DLL folders and
ad-hoc signs only the loader's own bridges. No developer certificate is needed. The current native target
is macOS 14 or later. No game DLL or .NET runtime is bundled in the macOS package.

`<game folder>` is the folder opened by Steam → Manage → Browse local files. Normal .NET restore may need
network access for SDK/runtime targeting assets on the first build.

## Automated checks

Both platforms use `Dev/TestHarness/TestHarness.csproj` and the same C# tests. Install the loader and the
harness dependencies (`CheatMenu`, `BulkSell`, `ActionQueue`, `Multitask`, `Merchant`, and `SaveBackup`) first.
Quit the game before running tests. From the repository root:

### Windows

```powershell
powershell -File Dev\run-test.ps1 -Only main -TimeoutSec 180
```

### macOS

```sh
/bin/bash ./Dev/run-test-macos.sh "<game folder>/Melvor2.app" --only main --timeout 180
```

| Windows option | macOS option | Purpose |
| --- | --- | --- |
| `-Only GROUP` | `--only GROUP` | Select the same test group. |
| `-TimeoutSec 180` | `--timeout 180` | Limit the game process duration; default 180 seconds. |
| `-Window` | `--window` | Render a 1600×900 window for UI and screenshot tests. |

Without the window option, both run headless with dummy audio. Windows uses a hidden desktop for windowed
tests; macOS uses a normal visible window. macOS also accepts `--arch arm64` or `--arch x86_64` to select
matching process and DLL references; the default is the shell's current architecture.

Both runners build the harness into `mods/_TestHarness`, enable it with `MML_TEST=1`, and write results to
`Dev/test-out.txt`. The shared harness opens or creates its `ModTest` character and saves before exiting.
Device and existing Steam user settings are preserved around execution, and the temporary harness is removed.

## Speeding things up while testing

- `game.RequestOfflineHours(1)` runs one hour of offline progress at once.
- Calling `game.PropagateTick()` in a loop advances the game instantly (60 ticks = one second of game time).
  Only from the main thread, and never while the game computes offline progress.
- The game's own debug menu (the [Debug Menu mod](../players/mods#debug-menu), F9) gives items, sets levels and
  completes quests.
