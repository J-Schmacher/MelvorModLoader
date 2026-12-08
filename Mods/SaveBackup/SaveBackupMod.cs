using System;
using System.IO;
using Godot;
using MelvorModLoader;

namespace SaveBackup;

/// <summary>
/// Every time the game starts, copies all save files into a dated folder under the game's user data
/// ("mod_save_backups\2026-12-04_19-27-05\..." or, by choice, "mod_save_backups\2026\12 December\04\19-27-05\..."), skips a
/// start where nothing changed and keeps the newest 20, or as many as the player chose in the window (0.2.0: the loader's
/// Mods menu, also on the main menu with F1). The window also copies a save from a backup for the game's own Import.
/// </summary>
public class SaveBackupMod : IMod
{
    public const string FolderName = Backups.FolderName;

    public static SaveBackupMod? Instance { get; private set; }

    /// <summary>The backup made (or found unchanged) on this start; empty if there was nothing to back up.</summary>
    public static string LastBackupDir { get; private set; } = "";

    /// <summary>What this start did, as written to the log.</summary>
    public static string LastMessage { get; private set; } = "";

    ModContext _ctx = null!;
    string _root = "";
    BackupWindow? _window;
    internal WindowKey Key { get; private set; } = null!;

    public BackupWindow? Window => _window;

    public void OnLoad(ModContext ctx)
    {
        Instance = this;
        _ctx = ctx;
        string userDir = Path.GetFullPath(OS.GetUserDataDir());   // (Godot gives "/"; the log shows one kind)
        _root = Path.Combine(userDir, Backups.FolderName);
        try
        {
            (Settings settings, bool ok) = Backups.ReadSettings(_root);
            Backups.Result result = Backups.Run(userDir, settings, ok, DateTime.Now);
            LastBackupDir = result.BackupDir;
            LastMessage = result.Message;
            ctx.Log(result.Message);
        }
        catch (Exception e)
        {
            LastMessage = "The backup failed: " + e.Message;
            ctx.Log(LastMessage);
        }
        Key = new WindowKey(ctx, "Save Backup", ToggleWindow, Godot.Key.None);
        Key.Changed += () => _window?.SetCloseText(Key.With("Close"));
        ctx.Frame += () => { Key.Poll(); _window?.Poll(); };
    }

    public void ToggleWindow()
    {
        if (_window is { Visible: true }) { _window.Hide(); return; }
        _window ??= new BackupWindow(_ctx.Tree, _root, Key.With("Close"));
        _window.Show();
    }
}
