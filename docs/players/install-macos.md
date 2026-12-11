---
title: Installing on macOS
parent: For players
nav_order: 1.5
---

# Installing the loader and mods on macOS
{: .no_toc }

For Windows, follow [Installing on Windows](install).

Five minutes, once. After that, adding a mod is one unzip.
{: .fs-5 .fw-300 }

1. TOC
{:toc}

---

## 1. Find the game folder

In Steam: right-click **Melvor Idle 2** in your library, then **Manage → Browse local files**. A folder opens
that contains `Melvor2.app`. That is the game folder; everything below happens there.

The usual place is:

```
~/Library/Application Support/Steam/steamapps/common/Melvor Idle 2
```

## 2. Install Melvor Mod Loader

1. Download the **macOS package** of **Melvor Mod Loader**.
2. Close the game.
3. Extract the package **into the game folder**. When you are done, the folder looks like this:

```text
Melvor Idle 2/
  Melvor2.app                                  the game
  melvor-mod-loader.sh                         NEW: starts the game with the loader
  uninstall-melvor-mod-loader.command          NEW: removes the loader
  data_MelvorModLoader_macos/                  NEW: the loader
  README.txt                                  NEW: the loader's short manual
```

{: .warning }
> The package's files must sit **right next to `Melvor2.app`**, not inside the app or in a sub-folder.
> Some unzip tools create an extra folder named after the package. If that happened, move the contents one level up.

Keep the whole package together. It supports Intel and Apple Silicon Macs; you do not need to choose a CPU folder.
If another loader was previously installed inside the app, restore the original app first.

On Apple Silicon, Steam needs Rosetta to start the launch-option wrapper. If needed, install it in Terminal:

```sh
/usr/sbin/softwareupdate --install-rosetta --agree-to-license
```

The wrapper clears the quarantine attribute inherited from the downloaded archive only from its own two
native bridges so the game can load them.

## 3. Set the Steam launch option

In Steam: right-click **Melvor Idle 2**, then **Properties → General → Launch Options**. Paste this entire line:

```text
/bin/bash ./melvor-mod-loader.sh %command%
```

Keep `%command%` exactly as written, and do not put quotes around the whole line. Close Properties when done.
If you already use a custom launch option, keep a copy before changing it.

## 4. Check that it works

Start the game from Steam with **Play**, rather than double-clicking the app or script. For about 15 seconds a small green line appears in the top-left corner:

![The loader's line in the top-left corner of the game](../assets/img/loader-banner.png)

The number at the end counts the mods it found (the picture was taken with 7 installed). Right now you will
see `Melvor Mod Loader 0.3.0 - 0 mod`: the loader works and no mods are installed yet. That is the right
result at this point.

No green line? See [Getting help](#getting-help).

## 5. Install mods

Every mod is a zip that you extract into the **game folder** too, exactly like the loader. It creates (or
fills) a `mods` folder:

```
Melvor Idle 2/
  mods/
    CheatMenu/CheatMenu.dll
    ActionQueue/ActionQueue.dll
    ...
```

Restart the game. The green line now counts your mods, for example `7 mod`.

{: .note }
> Most mods are opened with a key while a character is open. Each mod's page and its `README.txt` (in its
> folder under `mods`) say which key. The mods on this wiki use **F5** to **F9**.

## Updating

- **A mod:** close the game, extract the new zip over the old one, start the game. Your mod settings live in
  the mod's own folder and are kept.
- **The loader:** the same. Replace the old package files with the new ones. Keep the same Steam launch option.

## Removing

- **One mod:** delete its folder in `mods`, for example `mods/CheatMenu`.
- **Everything:** close the game, open Terminal in the game folder, and run `/bin/bash ./uninstall-melvor-mod-loader.command`.
  Then open Steam **Properties → General → Launch Options** and remove:

  ```text
  /bin/bash ./melvor-mod-loader.sh %command%
  ```

  If it was the only option, leave the field empty. Restore an earlier custom option if appropriate.
  The game then starts exactly as before. The `mods` folder and log files are kept; without the loader the
  game ignores them.

For manual removal, delete the loader files listed under Install and remove only the `MelvorModLoader` entry
from `[autoload]` in the game's user settings file
`~/Library/Application Support/Games By Malcs/Melvor Idle 2/device_settings/override.cfg`.

{: .note }
> **Your saves are safe either way.** The loader writes nothing into your save files. A mod that changes your
> character (more gold, a higher level) changes it like playing would, and those changes stay when you remove
> the mod. Bonuses that a mod *adds* (faster actions, extra bank slots) disappear with the mod.

## Is it safe?

- The macOS loader includes a launch script and a removal command. They use the tools already included with macOS.
- They are **open source**. Anyone can read the code and build it themselves:
  [github.com/falorfrozen-cmd/MelvorModLoader](https://github.com/falorfrozen-cmd/MelvorModLoader).
- The loader uses the .NET runtime already included with the game. The game app and its signature are left untouched.
- Nexus Mods scans every upload for viruses.

## Getting help

If Steam reports **OS Error 0** before the wrapper starts on Apple Silicon, check that Rosetta is installed.

Attach `MelvorModLoader.log` and `MelvorModLoader-runtime.log` from the game folder, if present.
Include the game and loader versions and the error shown.

## Packaging for maintainers

The **macOS loader payload** GitHub Actions workflow builds both native bridges
and the shared managed shim without game files. Its ZIP preserves the launch
and removal scripts' executable bits. For a player release, add the same AnyCPU
`MelvorModLoader.dll` from the Windows loader build to both
`data_MelvorModLoader_macos/arm64/` and `data_MelvorModLoader_macos/x86_64/`.
Archive the finished package after adding the DLL.
