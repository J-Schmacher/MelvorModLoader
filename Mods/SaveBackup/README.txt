Save Backup 0.1.1  -  a mod for Melvor Idle 2
=============================================

Keeps dated copies of your save files, so a bad day (or a bad mod) cannot cost you a character.

Tested with game version 0.11.6-alpha.1 and Melvor Mod Loader 0.1.3.


REQUIRES
--------
Melvor Mod Loader 0.1.3 or newer. Install the loader first.


INSTALL
-------
Windows:
1. Quit the game and open its folder from Steam
   (right-click Melvor Idle 2 > Manage > Browse local files).
2. Extract this zip there, beside Melvor2.exe. The mod ends up at:
      mods\SaveBackup\SaveBackup.dll
3. Start the game from Steam.

macOS:
1. Quit the game and open its folder from Steam
   (right-click Melvor Idle 2 > Manage > Browse local files).
2. Extract this zip there, beside Melvor2.app, not inside the app. The mod ends up at:
      mods/SaveBackup/SaveBackup.dll
3. Start the game from Steam using the launch option in the macOS loader README.


HOW TO USE
----------
Nothing to press. Every time the game starts, save files are copied into dated
folders under mod_save_backups in the game's user data directory:

Windows:
   %APPDATA%\Games By Malcs\Melvor Idle 2\mod_save_backups\<date_time>\
macOS (the current game's standard user data location):
   ~/Library/Application Support/Games By Malcs/Melvor Idle 2/mod_save_backups/<date_time>/

To restore: close the game and copy the .sav file from a backup folder over the file
with the same name in the "saves" folder.


GOOD TO KNOW
------------
- The newest 20 backups are kept; older ones are removed.
- No new backup is made when nothing has changed since the last one.


UNINSTALL
---------
Quit the game first.

Windows:
   Delete "mods\SaveBackup" from the game folder beside Melvor2.exe.
macOS:
   Delete "mods/SaveBackup" from the game folder beside Melvor2.app.

Existing backups in the user data folder remain.


HELP AND UPDATES
----------------
Discord: https://discord.gg/q6aexZZSAf
Wiki:    https://falorfrozen-cmd.github.io/MelvorModLoader/  (guides for players and mod authors)
GitHub:  https://github.com/falorfrozen-cmd/MelvorModLoader  (source code; see LICENSE: free to use, not to re-upload)
When something does not work, look at "MelvorModLoader.log" in the game folder
(it is rewritten on every start) and include it when you ask for help.
