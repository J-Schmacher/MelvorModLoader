# Melvor Mod Loader

**Wiki: [falorfrozen-cmd.github.io/MelvorModLoader](https://falorfrozen-cmd.github.io/MelvorModLoader/)** - installing mods, writing your own, the full API, tested recipes.

An unofficial mod loader for **Melvor Idle 2** (Steam, Windows and Linux), plus the mods built on it. The next loader release will support macOS.

The loader lets the game load C# mods from a `mods` folder. It changes none of the game's own files, ships no `.exe`, and is easy to remove.

Tested on game version 0.11.9 (16 December 2026). The game is in alpha: a game update can break mods until they are updated.

## At a glance

- **What it is:** the mod loader for Melvor Idle 2. It loads C# mods from a `mods`
  folder and runs several of them side by side; a mod that fails is reported in the
  log and skipped, and the game and the other mods keep running.
- **Who uses it:** since its Nexus Mods release on 18 November 2026 it has had more
  than 6,000 unique downloads, and Nexus lists more than 80 mods that use
  it, most of them by other modders.
- **Built for modders:** the whole API is one interface and one context object. The
  [Modder's Kit](ModdersKit/MODDING.md) has a guide and a complete example mod, and the
  [wiki](https://falorfrozen-cmd.github.io/MelvorModLoader/) has tested copy-paste recipes.
- **Kept current:** loader 0.3.2. After a game update the loader and most of the mods
  below are checked by the automated test rig in `Dev`, which starts the game on a test
  character.
- **License:** source-available. The source is public; you may use, build and change it
  for yourself, and publishing it or a changed version needs permission. See
  [License](#license).

## Downloads

Ready-to-use zips are on Nexus Mods. Extract each into the game folder.

| Mod | What it does | Key |
| --- | --- | --- |
| [Melvor Mod Loader](https://www.nexusmods.com/melvoridle2/mods/2) | Required by everything below. Also hosts the Modder's Kit and the optional Debug Menu. | |
| [Cheat Menu](https://www.nexusmods.com/melvoridle2/mods/3) | 60+ settings and tools in one window: XP, speed, bank, skills, combat, loot filter, materials no recipe needs. | F8 |
| [Bulk Sell](https://www.nexusmods.com/melvoridle2/mods/4) | Bulk sell window and "Sell junk", "Bury all", "Open all" buttons in the bank. | F7 |
| [Action Queue](https://www.nexusmods.com/melvoridle2/mods/5) | Chain actions: "cut 1,000 logs, burn them, then go fishing". Its planner turns "I want 100 of this item" into the steps to get there. | F6 |
| [Save Backup](https://www.nexusmods.com/melvoridle2/mods/6) | Dated copies of your saves on every start. | |
| [Multitask](https://www.nexusmods.com/melvoridle2/mods/8) | Two slots keep extra actions running beside your main one: fish while you cook, mine while you fight. A cheat. | F5 |
| [Combat Advisor](https://www.nexusmods.com/melvoridle2/mods/10) | On every monster card of the combat menu: is it safe to leave running, how fast you kill it, the XP and food per hour, worked out from your own gear. Changes nothing in your game. | |
| [Phone Screen](https://www.nexusmods.com/melvoridle2/mods/13) | Play from your phone's browser with the free Tailscale app: see what runs, start skills and fights, change gear, use the bank, the shop and the Action Queue. | F2 |
| [One Style](https://www.nexusmods.com/melvoridle2/mods/52) | Play the whole game with one combat style on equal footing. Adds Champion and Unique monsters, Magic/Rare/Unique gear with affixes, Ember enchanting and six ring slots. | |
| [Merchant](Mods/Merchant) (in development, source only) | A travelling merchant with a page of his own next to the Bank and the Shop: raw materials for sale, goods he buys above bank price, new every 4 hours. | F3 |

## What is in this repository

| Folder | Contents |
| --- | --- |
| `Loader` | The loader itself and the mod API (`IMod`, `ModContext`, `GameAccess`). |
| `Mods` | Source of the mods. Each folder has the `README.txt` that ships in its zip. |
| `ModdersKit` | [`MODDING.md`](ModdersKit/MODDING.md), the guide for mod authors, and a complete example mod. |
| `Dev` | The automated test rig: starts the game hidden on a test character and checks every feature. |
| `nexus` | The page texts used on Nexus Mods. |
| `docs` | The wiki (GitHub Pages). Its code examples are checked by `Dev/TestHarness/DocsRecipes.cs` and `DocsMod.cs`. |
| `README.txt` | The readme that ships inside the loader zip. |

## Writing your own mod

Start with the wiki's [Your first mod](https://falorfrozen-cmd.github.io/MelvorModLoader/modding/first-mod) (or [`ModdersKit/MODDING.md`](ModdersKit/MODDING.md) offline). The short version:

```csharp
using MelvorModLoader;

public class MyMod : IMod
{
    public void OnLoad(ModContext ctx) => ctx.Log("Hello from my mod");
}
```

Build it as a `net10.0` class library and put the DLL in `mods\MyMod\`.

## Building from source

You need the game installed and the .NET 10 SDK.

### Windows

The projects reference the game's DLLs by relative path, so clone into the game folder under the name `MelvorModLoader_src`:

```
<game folder>\Melvor2.exe
<game folder>\data_GamesByMalcs.Melvor2_windows_x86_64\
<game folder>\MelvorModLoader_src\        <- this repository
```

Then run `dotnet build -c Release` in `Loader` or in any mod folder. Mods need the loader installed first, because they reference `MelvorModLoader.dll` in the game folder.

If the clone is somewhere else, tell the build where the game is, on the command line or once as an environment variable:

```
dotnet build -c Release -p:GameDir="D:\SteamLibrary\steamapps\common\Melvor Idle 2"
export GameDir="$HOME/.local/share/Steam/steamapps/common/Melvor Idle 2"
```

### Linux

The native Linux version of the game (`MelvorIdle2.x86_64`) builds the same way. Its folders end in `_linuxbsd_x86_64` instead of `_windows_x86_64`, and [`Directory.Build.props`](Directory.Build.props) picks those names when you build on Linux. There the loader builds for `linux-x64`, with the Linux .NET runtime. Mod DLLs are the same on both systems. Start the game from Steam: started directly, it relaunches itself through Steam. `Dev/run-test.ps1` is Windows-only.

#### Packaging the Linux zip

On Linux, install the .NET 10 SDK and Python 3. From the repo root, run:

```bash
bash Dev/package-linux.sh "/absolute/path/to/Melvor Idle 2" "/absolute/output/dir/MelvorModLoader-linux-x86_64.zip"
```

Use the native Linux x86_64 Steam install as the first argument and an existing output directory outside that install. The script builds against the local game assemblies and leaves the game directory untouched. The ZIP contains the loader and bundled .NET runtime, plus `override.cfg`. It does not contain any game files or mods.

### macOS

The loader DLL and mods build the same way as on Windows and Linux. [`Directory.Build.props`](Directory.Build.props) picks the right game DLL folder for Apple Silicon or Intel. The loader uses the game's .NET runtime.

#### Packaging the macOS zip

On macOS, install the .NET 10 SDK and Apple's Command Line Tools (`xcode-select --install`). From the repo root, run:

```bash
bash Dev/package-macos.sh "/absolute/path/to/Melvor Idle 2/Melvor2.app" "/absolute/output/dir"
```

Use the Steam game app as the first argument and an output directory outside the game folder. The ZIP contains the loader, the native bridge for Apple Silicon and Intel, and the launch and removal scripts.

No game files are included here, and none may be added.

## How it works

### Windows and Linux

`override.cfg` next to `Melvor2.exe` (`MelvorIdle2.x86_64` on Linux) is a standard Godot feature. It tells the engine to load `MelvorModLoader.dll` first. The loader loads the game's own DLL untouched, starts the game normally, and then loads every DLL in `mods`.

### macOS

The Steam launch option runs `melvor-mod-loader.sh` beside `Melvor2.app`. The script enables a Godot autoload and starts the game normally. The autoload uses a native bridge to load `MelvorModLoader.dll`, which then loads the DLLs in `mods`.

## Help

- Discord: https://discord.gg/q6aexZZSAf
- When something does not work, attach `MelvorModLoader.log` from the game folder.

## License

The source is public so anyone can see what the files do. You may use the mods, change them for yourself and
learn from the code for your own mods; publishing them or a changed version of them (translations and repacks
included) needs permission. See [LICENSE](LICENSE). Versions published before 19 November 2026 stay under the
MIT license. Not affiliated with Games by Malcs or Jagex.
