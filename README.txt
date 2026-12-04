Melvor Mod Loader 0.3.2  -  for Melvor Idle 2 (tested on game version 0.11.9, 16 December 2026)
====================================================================================

Loads C# mods into Melvor Idle 2 without changing any of the game's own files.


INSTALL
-------
1. Open the game folder
   (Steam > right-click Melvor Idle 2 > Manage > Browse local files).
2. Extract this zip there, so that "override.cfg" sits next to "Melvor2.exe"
   (on Linux: next to "MelvorIdle2.x86_64"; use the Linux zip, the one with
   "linux" in its name).
3. Start the game from Steam as usual.
   A green "Melvor Mod Loader" line shows in the top-left corner for 15 seconds.

After extracting, the game folder contains:
   Melvor2.exe                               (game)
   data_GamesByMalcs.Melvor2_windows_x86_64  (game)
   override.cfg                              (mod loader)
   data_MelvorModLoader_windows_x86_64       (mod loader)
   mods                                      (your mods; create it if missing)
On Linux the folders end in "_linuxbsd_x86_64" instead of "_windows_x86_64".


INSTALLING MODS
---------------
Each mod is a zip that you extract into the game folder the same way.
It ends up in its own folder under "mods":
   mods\CheatMenu\CheatMenu.dll


THE MODS MENU AND KEYS
----------------------
With a character open, the "Mods" button in the game's top bar (or F1) lists
every mod window. Click a name to open it. Click its key to give it another one
(press the new key; Ctrl, Shift or Alt can come with it; Esc cancels), or press
"Off" to free the key; the window still opens from the menu. When two windows
want the same key, both rows say so in orange. "Reset all keys" puts every key
back. Your choices are kept in mods\hotkeys.json (delete it to start over).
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
- What waits is kept in "mods\rescue-pending.json". Do not delete that file
  while it exists; the loader removes it when everything is in your bank and
  the game has saved.
- Nothing is given twice, also when you close the game without saving or load a
  backup of the save.
- Put the mod back before the items were given, and the mod has its own items
  again.
- A mod that is still in the mods folder and did not start is not a removed
  mod. Its items are left alone (they are not turned into normal items), a note
  on the screen says that the mod did not start, and a copy of your save as it
  is then is kept in "mods\rescue-kept". Look for a newer version of the mod.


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
Delete "override.cfg" and the folder "data_MelvorModLoader_windows_x86_64"
(on Linux: "data_MelvorModLoader_linuxbsd_x86_64").
The game then starts exactly as before. The "mods" folder and the log file
"MelvorModLoader.log" can stay or go.
Do you use a mod that keeps items of its own (see above)? Then remove that mod
first, open every character once while the loader is still installed, and wait
until nothing waits for room in your bank. Without the loader nobody gives
those items back.


TROUBLESHOOTING
---------------
The loader writes a log on every start, next to Melvor2.exe (or MelvorIdle2.x86_64):
   MelvorModLoader.log
If the game does not start after a game update, delete "override.cfg" to run
without mods and look for a newer loader version.
One broken mod does not stop the others: it is reported in the log and skipped.
A mod that holds a frame up for more than a quarter second is named in the log
("Slow frame").

Linux and Steam Deck: the native Linux version of the game needs the Linux zip
of the loader. With the Windows zip it cannot start and says ".NET assemblies
not found". You can also run the Windows version through Proton: back up your
saves, then in Steam right-click Melvor Idle 2 > Properties > Compatibility and
tick "Force the use of a specific Steam Play compatibility tool". Put the loader's files next to
Melvor2.exe as usual. To go back, untick it again and delete "override.cfg".
We have not tested Proton ourselves yet.


HOW IT WORKS
------------
"override.cfg" is a standard Godot feature. It tells the engine to load
MelvorModLoader.dll first. The loader then loads the game's own DLL untouched,
starts the game normally, and afterwards loads every DLL in "mods".
No game file is modified and nothing is installed outside the game folder.
There is no .exe and no script in this package.

The loader folder includes the Microsoft .NET 10 runtime (MIT license),
which the engine needs in order to start the loader.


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
When something does not work, look at "MelvorModLoader.log" in the game folder
(it is rewritten on every start) and include it when you ask for help.
