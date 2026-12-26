Melvor Mod Loader 0.3.2  -  for Melvor Idle 2 (macOS)
=====================================================

Loads C# mods into Melvor Idle 2 without changing any of the game's own files.


INSTALL
-------
1. Open the game folder
   (Steam > right-click Melvor Idle 2 > Manage > Browse local files).
2. Close the game and extract this zip there, so that "melvor-mod-loader.sh"
   sits next to "Melvor2.app".
3. In Steam > Properties > General > Launch Options, paste this entire line:

/bin/bash ./melvor-mod-loader.sh %command%

   On Apple Silicon, Steam needs Rosetta to run the script (see TROUBLESHOOTING).
4. Start the game from Steam as usual.
   A green "Melvor Mod Loader" line shows in the top-left corner for 15 seconds.

After extracting, the game folder contains:
   Melvor2.app                                  (game)
   melvor-mod-loader.sh                         (launcher)
   uninstall-melvor-mod-loader.command          (remover)
   data_MelvorModLoader_macos_arm64_x86_64      (mod loader)
   README.txt                                  (manual)


INSTALLING MODS
---------------
Each mod is a zip that you extract into the game folder the same way.
It ends up in its own folder under "mods":
   mods/CheatMenu/CheatMenu.dll


THE MODS MENU AND KEYS
----------------------
With a character open, the "Mods" button in the game's top bar (or F1) lists
every mod window. Click a name to open it. Click its key to give it another one
(press the new key; Ctrl, Shift or Alt can come with it; Esc cancels), or press
"Off" to free the key; the window still opens from the menu. When two windows
want the same key, both rows say so in orange. "Reset all keys" puts every key
back. Your choices are kept in mods/hotkeys.json (delete it to start over).
Only the mods you installed are listed. Their usual keys stay as they were
(for example F5 Multitask, F6 Action Queue, F8 Cheat Menu).


WHEN YOU REMOVE A MOD (new in 0.3.0)
------------------------------------
To remove a mod, delete its folder under "mods".
Some mods keep items of their own in your save (One Style: its rare items and
the rings in its extra ring slots). The game cannot keep those without the mod,
so the mod leaves a list in the save, and the loader gives you the normal items
back: the next time you open that character, they are put in your bank, once
(a Rare Bronze Sword comes back as a Bronze Sword).
- Nothing is lost when your bank is full. What does not fit waits: an orange
  note under the game's top bar and the log say how many items wait. Free some
  bank slots and they go in by themselves within ten seconds, or the next time
  you open the character.
- What waits is kept in "mods/rescue-pending.json". Do not delete that file
  while it exists; the loader removes it when everything is in your bank and
  the game has saved.
- Nothing is given twice, also when you close the game without saving or load a
  backup of the save.
- Put the mod back before the items were given, and the mod has its own items
  again.
- A mod that is still in the mods folder and did not start is not a removed
  mod. Its items are left alone (they are not turned into normal items), a note
  on the screen says that the mod did not start, and a copy of your save as it
  is then is kept in "mods/rescue-kept". Look for a newer version of the mod.


AFTER A GAME UPDATE
-------------------
Melvor Idle 2 is in alpha and is updated often; an update can stop a mod from
working until the mod is updated too. The loader tells you on the screen (an
orange note under the top bar, and in the log) when
- a mod did not start, or
- a mod ran into an error while you play and part of it was switched off.
The other mods go on. Look for a newer version of the mod that is named.


UNINSTALL
---------
1. Close the game.
2. Choose one of the following:

   A. Run the uninstaller

      Open Terminal in the game folder and run:

      /bin/bash ./uninstall-melvor-mod-loader.command

   B. Remove the files manually

      Open the game folder (see INSTALL, step 1).
      Delete melvor-mod-loader.sh, uninstall-melvor-mod-loader.command,
      the data_MelvorModLoader_macos_arm64_x86_64 folder and the loader's README.txt.
      Open this file in a text editor:

      ~/Library/Application Support/Games By Malcs/Melvor Idle 2/device_settings/override.cfg

      Look for [autoload]. If you find a line starting with MelvorModLoader=
      there, delete it and save the file.

3. Remove this line from Steam > Properties > General > Launch Options:

/bin/bash ./melvor-mod-loader.sh %command%

The game then starts exactly as before. The "mods" folder and the log files
"MelvorModLoader.log" and "MelvorModLoader-runtime.log" can stay or go.

Do you use a mod that keeps items of its own (see above)? Then remove that mod
first, open every character once while the loader is still installed, and wait
until nothing waits for room in your bank. Without the loader nobody gives
those items back.


TROUBLESHOOTING
---------------
When the loader starts, it writes two logs next to Melvor2.app:
   MelvorModLoader.log
   MelvorModLoader-runtime.log
If the game does not start after a game update, remove the loader line from Steam
Launch Options to run without mods and look for a newer loader version.
One broken mod does not stop the others: it is reported in the log and skipped.
A mod that holds a frame up for more than a quarter second is named in the log
("Slow frame").

If Steam shows "OS Error 0" on Apple Silicon, check that Rosetta is installed.
To install it, run softwareupdate --install-rosetta in Terminal and follow the
onscreen instructions.


HOW IT WORKS
------------
The Steam launch option runs the included script. It clears the download
quarantine attribute only from the loader's native bridge so the game
can load it. It then registers a Godot autoload in the game's user settings
and starts the game. On the first frame the autoload loads the native bridge,
which starts MelvorModLoader.dll. The loader then loads the DLLs in "mods".
No game file is modified. The app and its signature remain untouched.

The loader uses the .NET runtime already included with the game.


FOR MOD AUTHORS
---------------
Mods are C# class libraries (net10.0) that implement MelvorModLoader.IMod.
Since 0.3.1, GameAccess.FindNode (without a root) and CurrentGame keep what they
found: the same node comes back at once while it is in the scene tree, and a
type that is not there is answered at once until a node of it enters the tree.
When another node of a kept type enters the tree, the next search walks again, so
the answer is the same as a fresh search's.
Walking the whole tree yourself takes 20-30 ms on a busy page, more than a frame.
Get the "Modder's Kit" (a guide and a complete example mod you can build in
five minutes) from the same place you downloaded this loader.


HELP AND UPDATES
----------------
Discord: https://discord.gg/q6aexZZSAf
Wiki:    https://falorfrozen-cmd.github.io/MelvorModLoader/  (guides for players and mod authors)
GitHub:  https://github.com/falorfrozen-cmd/MelvorModLoader  (source code; see LICENSE: free to use, not to re-upload)
When something does not work, look for "MelvorModLoader.log" and
"MelvorModLoader-runtime.log" in the game folder and include both when you
ask for help. If you find only one, include that one.
