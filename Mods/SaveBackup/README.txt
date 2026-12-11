Save Backup 0.2.0  -  a mod for Melvor Idle 2
=============================================

Keeps dated copies of your save files, so a bad day (or a bad mod) cannot cost you a character.

Tested with game version 0.11.8 (the update of 2 December 2026) and Melvor Mod Loader 0.3.1.


REQUIRES
--------
Melvor Mod Loader 0.2.0 or newer (for the window; the backups themselves work with 0.1.3). Install the loader first.


INSTALL
-------
1. Open the game folder
   (Steam > right-click Melvor Idle 2 > Manage > Browse local files).
2. Extract this zip there. The mod ends up in the "mods" folder:
   - Windows: mods\SaveBackup\SaveBackup.dll
   - macOS: mods/SaveBackup/SaveBackup.dll
3. Start the game.


HOW TO USE
----------
Nothing to press. Every time the game starts, all save files are copied to:

- Windows: %APPDATA%\Games By Malcs\Melvor Idle 2\mod_save_backups\
- macOS: ~/Library/Application Support/Games By Malcs/Melvor Idle 2/mod_save_backups/

No new backup is made when nothing has changed since the last one.

The window: open the loader's Mods menu (the Mods button in the top bar in game, or F1, which also works on the main
menu) and pick "Save Backup". There you choose:
- Keep: the newest 5, 10, 20 (the default), 50, 100 or 500 backups, or all of them (none is ever removed).
  The window says how much space the backups take, and with 100 or more how much that many would take.
- Folders: one folder per backup, named by date and time (2026-12-04_19-27-05), or by year, month and day
  (2026\12 December\04\19-27-05). A second backup in the same second gets " (2)".
Changes count from the next game start. Nothing is removed from the window itself: when you lower Keep, the
oldest backups go at the next start, and the window tells you how many.
Your choice is kept in mod_save_backups\settings.json, next to the backups, so reinstalling the mod keeps it.


BRINGING A BACKUP BACK
----------------------
The safe way, which also works with Steam Cloud (and Melvor Cloud, when you are signed in):
1. Open the Save Backup window, pick a backup (newest first) and press "Copy for Import" next to the character.
2. Go to the game's main menu, press IMPORT SAVE, paste it (Ctrl+V) and press Import.
3. If that character is still there, the game asks what to do: Replace puts the backup in its place (the game
   keeps a backup of the one it replaces), Copy adds it as another character. The game allows 5 characters:
   Replace works with 5 too, Copy (or bringing back a character you deleted) needs a free slot.
4. When you load it, the game counts the time since that backup was saved as offline time.

Copying a .sav file back by hand only works with Steam Cloud switched off for the game: with Steam Cloud on,
the game puts the cloud's copy back over it at the next start.


GOOD TO KNOW
------------
- Only the game's own save files are copied (its "saves" folders): not the game's own backups, its old saves from
  before Steam, or copies other mods keep.
- Only folders named like a backup count as backups: anything else you put in mod_save_backups is left alone.
- A backup that was being made when the game closed is removed at the next start.
- The game keeps its own backups too (15 per character, used by its own main menu); these are extra.


UNINSTALL
---------
Delete the folder:

- Windows: mods\SaveBackup
- macOS: mods/SaveBackup

Your backups stay where they are.


HELP AND UPDATES
----------------
Discord: https://discord.gg/q6aexZZSAf
Wiki:    https://falorfrozen-cmd.github.io/MelvorModLoader/  (guides for players and mod authors)
GitHub:  https://github.com/falorfrozen-cmd/MelvorModLoader  (source code; see LICENSE: free to use, not to re-upload)
When something does not work, look at "MelvorModLoader.log" in the game folder
(it is rewritten on every start) and include it when you ask for help.


THANKS
------
Choosing how many backups to keep and the year, month and day folders were asked for by Qwsa178 on Nexus. Thank you!
