using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;

namespace SaveBackup;

/// <summary>What the player chose in the window (0.2.0). Kept next to the backups, so a reinstall of the mod keeps it.</summary>
public sealed class Settings
{
    /// <summary>How many backups to keep; 0 keeps all of them (none is ever removed).</summary>
    public int Keep { get; set; } = Backups.DefaultKeep;
    /// <summary>False: one folder per backup ("2026-12-04_19-27-05"). True: "2026\12 December\04\19-27-05".</summary>
    public bool ByDate { get; set; }
}

/// <summary>One backup folder, with the moment it was made (read from its name) and its copy number (" (2)").</summary>
public sealed record Backup(string Dir, DateTime Time, int Copy);

/// <summary>
/// The backups themselves: where they go, which folders are backups, making one, and removing the oldest. Nothing here
/// uses Godot or the game, so a plain test can run it on a temporary folder.
/// </summary>
public static class Backups
{
    public const string FolderName = "mod_save_backups";
    public const string SettingsFile = "settings.json";
    public const int DefaultKeep = 20;
    /// <summary>The choices of the window; 0 is "All".</summary>
    public static readonly int[] KeepChoices = { 5, 10, 20, 50, 100, 500, 0 };

    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    const string FlatFormat = "yyyy-MM-dd_HH-mm-ss";
    const string TimeFormat = "HH-mm-ss";
    const string TempPrefix = ".new-";

    // "2026-12-04_19-27-05" or "2026-12-04_19-27-05 (2)"
    static readonly Regex Flat = new(@"^(\d{4}-\d{2}-\d{2}_\d{2}-\d{2}-\d{2})(?: \((\d+)\))?$", RegexOptions.CultureInvariant);
    // "19-27-05" or "19-27-05 (2)" inside "2026\12 December\04"
    static readonly Regex Leaf = new(@"^(\d{2}-\d{2}-\d{2})(?: \((\d+)\))?$", RegexOptions.CultureInvariant);

    public static JsonSerializerOptions Json { get; } = new() { WriteIndented = true };

    /// <summary>
    /// The settings in <paramref name="root"/>. A missing file gives the defaults (Ok); a file that cannot be read gives the
    /// defaults and Ok = false, and then nothing is removed on that start.
    /// </summary>
    public static (Settings Settings, bool Ok) ReadSettings(string root)
    {
        string path = Path.Combine(root, SettingsFile);
        if (!File.Exists(path)) return (new Settings(), true);
        try
        {
            Settings? s = JsonSerializer.Deserialize<Settings>(File.ReadAllText(path), Json);
            if (s == null || s.Keep < 0) return (new Settings(), false);
            return (s, true);
        }
        catch { return (new Settings(), false); }
    }

    /// <summary>Writes the settings through a temporary file, so a crash never leaves half a file.</summary>
    public static void WriteSettings(string root, Settings settings)
    {
        Directory.CreateDirectory(root);
        string path = Path.Combine(root, SettingsFile);
        string temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(settings, Json));
        File.Move(temp, path, overwrite: true);
    }

    /// <summary>
    /// The game's own save files under its user folder: the ones in a "saves" folder (steam\&lt;id&gt;\saves), not our backups,
    /// the game's backups, its old saves from before Steam, or copies other mods keep (0.2.0).
    /// </summary>
    public static List<string> Saves(string userDir) =>
        !Directory.Exists(userDir) ? new List<string>()
            : Directory.EnumerateFiles(userDir, "*.sav", SearchOption.AllDirectories).Where(p => IsGameSave(userDir, p)).ToList();

    /// <summary>True for a save of the game's own, by its path inside the user folder (or inside a backup).</summary>
    public static bool IsGameSave(string baseDir, string file)
    {
        string[] dirs = Path.GetRelativePath(baseDir, Path.GetDirectoryName(file)!).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return dirs.Any(d => d.Equals("saves", StringComparison.OrdinalIgnoreCase))
            && !dirs.Any(d => d.Equals(FolderName, StringComparison.OrdinalIgnoreCase) || d.Equals("save_backups", StringComparison.OrdinalIgnoreCase)
                || d.Equals("legacy_saves", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Every backup in <paramref name="root"/>, oldest first, in both folder styles. Only folders whose names are a real date
    /// and time in one of the two styles count; anything else in there is never touched.
    /// </summary>
    public static List<Backup> List(string root)
    {
        var found = new List<Backup>();
        if (!Directory.Exists(root)) return found;
        foreach (string dir in Directory.GetDirectories(root))
        {
            string name = Path.GetFileName(dir);
            Match flat = Flat.Match(name);
            if (flat.Success)
            {
                if (DateTime.TryParseExact(flat.Groups[1].Value, FlatFormat, Inv, DateTimeStyles.None, out DateTime when))
                    found.Add(new Backup(dir, when, CopyOf(flat.Groups[2])));
                continue;
            }
            if (name.Length != 4 || !int.TryParse(name, NumberStyles.None, Inv, out int year)) continue;
            foreach (string monthDir in Directory.GetDirectories(dir))
            {
                string monthName = Path.GetFileName(monthDir);
                int month = Array.FindIndex(Enumerable.Range(1, 12).ToArray(), m => MonthFolder(m) == monthName) + 1;
                if (month == 0) continue;
                foreach (string dayDir in Directory.GetDirectories(monthDir))
                {
                    string dayName = Path.GetFileName(dayDir);
                    if (dayName.Length != 2 || !int.TryParse(dayName, NumberStyles.None, Inv, out int day)) continue;
                    foreach (string leafDir in Directory.GetDirectories(dayDir))
                    {
                        Match leaf = Leaf.Match(Path.GetFileName(leafDir));
                        if (!leaf.Success) continue;
                        string text = $"{year:D4}-{month:D2}-{day:D2}_{leaf.Groups[1].Value}";
                        if (DateTime.TryParseExact(text, FlatFormat, Inv, DateTimeStyles.None, out DateTime when))
                            found.Add(new Backup(leafDir, when, CopyOf(leaf.Groups[2])));
                    }
                }
            }
        }
        return found.OrderBy(b => b.Time).ThenBy(b => b.Copy).ThenBy(b => b.Dir, StringComparer.Ordinal).ToList();
    }

    static int CopyOf(Group g) => g.Success && int.TryParse(g.Value, NumberStyles.None, Inv, out int n) ? n : 1;

    /// <summary>"12 December": sorts in order and still reads well (English month names on every computer).</summary>
    public static string MonthFolder(int month) => $"{month:D2} {Inv.DateTimeFormat.GetMonthName(month)}";

    /// <summary>The folder for a backup made at <paramref name="now"/>; " (2)", " (3)"... when that one exists already.</summary>
    public static string NewDir(string root, DateTime now, bool byDate)
    {
        string first = byDate
            ? Path.Combine(root, now.ToString("yyyy", Inv), MonthFolder(now.Month), now.ToString("dd", Inv), now.ToString(TimeFormat, Inv))
            : Path.Combine(root, now.ToString(FlatFormat, Inv));
        string dir = first;
        for (int n = 2; Directory.Exists(dir); n++) dir = $"{first} ({n})";
        return dir;
    }

    /// <summary>What one start did: the backup made or found unchanged, and what was removed.</summary>
    public sealed record Result(string Message, string BackupDir, int Removed, int Skipped);

    /// <summary>
    /// Makes a backup of every save, unless the newest backup holds them all unchanged, then removes the oldest beyond
    /// <see cref="Settings.Keep"/> (never the one just made, and nothing when the settings could not be read).
    /// </summary>
    public static Result Run(string userDir, Settings settings, bool settingsOk, DateTime now)
    {
        string root = Path.Combine(userDir, FolderName);
        RemoveLeftovers(root);
        List<string> saves = Saves(userDir);
        List<Backup> backups = List(root);
        string message, made = "";
        int skipped = 0;
        if (saves.Count == 0) message = "There are no saves to back up";
        else if (backups.Count > 0 && SameAs(backups[^1].Dir, userDir, saves))
        {
            made = backups[^1].Dir;
            message = $"The saves have not changed since the last backup ({Path.GetRelativePath(root, made)})";
        }
        else
        {
            string dest = NewDir(root, now, settings.ByDate);
            string temp = Path.Combine(root, TempPrefix + Guid.NewGuid().ToString("N"));
            int copied = 0;
            foreach (string save in saves)
            {
                string target = Path.Combine(temp, Path.GetRelativePath(userDir, save));
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                if (CopyFile(save, target)) copied++;
                else skipped++;
            }
            if (copied == 0)
            {
                TryDelete(temp);
                message = "The backup failed: no save file could be read";
            }
            else
            {
                Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                Directory.Move(temp, dest);
                made = dest;
                backups = List(root);
                message = $"{copied} save file(s) backed up to {dest}" + (skipped > 0 ? $" ({skipped} could not be read and {(skipped == 1 ? "was" : "were")} left out)" : "");
            }
        }

        // (never after a backup that left a save out or failed: an older whole one is worth more than that)
        int removed = 0;
        if (settingsOk && skipped == 0 && settings.Keep > 0 && backups.Count > settings.Keep)
        {
            int over = backups.Count - settings.Keep;
            foreach (Backup old in backups.Where(b => b.Dir != made).Take(over))
                if (TryDelete(old.Dir)) { removed++; RemoveEmptyParents(root, old.Dir); }
        }
        if (removed > 0) message += $"; {removed} old backup(s) removed (keeping {settings.Keep})";
        else if (!settingsOk) message += "; the settings could not be read, so no old backup was removed";
        else if (skipped > 0) message += "; no old backup was removed this time";
        return new Result(message + ".", made, removed, skipped);
    }

    /// <summary>True when the backup holds exactly these saves, each with the same size and time.</summary>
    static bool SameAs(string backupDir, string userDir, List<string> saves)
    {
        if (Directory.EnumerateFiles(backupDir, "*.sav", SearchOption.AllDirectories).Count(f => IsGameSave(backupDir, f)) != saves.Count) return false;
        foreach (string save in saves)
        {
            var copy = new FileInfo(Path.Combine(backupDir, Path.GetRelativePath(userDir, save)));
            var live = new FileInfo(save);
            if (!copy.Exists || copy.Length != live.Length || copy.LastWriteTimeUtc != live.LastWriteTimeUtc) return false;
        }
        return true;
    }

    /// <summary>Copies one save; a file the game (or Steam Cloud) is writing right now gets one more try.</summary>
    static bool CopyFile(string from, string to)
    {
        for (int attempt = 0; attempt < 2; attempt++)
        {
            try { File.Copy(from, to, overwrite: true); return true; }
            catch (IOException) when (attempt == 0) { Thread.Sleep(250); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { return false; }
        }
        return false;
    }

    static bool TryDelete(string dir)
    {
        try { Directory.Delete(dir, recursive: true); return true; }
        catch (DirectoryNotFoundException) { return true; }
        catch { return false; }
    }

    /// <summary>A day, month or year folder left empty goes too (up to the backups folder itself).</summary>
    static void RemoveEmptyParents(string root, string dir)
    {
        string full = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar);
        for (string? parent = Path.GetDirectoryName(dir); parent != null; parent = Path.GetDirectoryName(parent))
        {
            if (Path.GetFullPath(parent).TrimEnd(Path.DirectorySeparatorChar).Equals(full, StringComparison.OrdinalIgnoreCase)) return;
            try
            {
                if (Directory.EnumerateFileSystemEntries(parent).Any()) return;
                Directory.Delete(parent);
            }
            catch { return; }
        }
    }

    /// <summary>A backup that was being made when the game was closed or crashed is half a backup: it goes.</summary>
    static void RemoveLeftovers(string root)
    {
        if (!Directory.Exists(root)) return;
        foreach (string dir in Directory.GetDirectories(root, TempPrefix + "*")) TryDelete(dir);
        string temp = Path.Combine(root, SettingsFile + ".tmp");
        try { if (File.Exists(temp)) File.Delete(temp); } catch { }
    }

    /// <summary>The size of the files in a folder (0 when it cannot be read).</summary>
    public static long SizeOf(string dir)
    {
        try { return Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length); }
        catch { return 0; }
    }

    /// <summary>"62 KB", "1.4 MB", "2.1 GB".</summary>
    public static string Size(long bytes) => bytes switch
    {
        < 1024 => $"{bytes} bytes",
        < 1024 * 1024 => $"{Math.Max(1, bytes / 1024)} KB",
        < 1024L * 1024 * 1024 => (bytes / (1024.0 * 1024)).ToString("0.0", Inv) + " MB",
        _ => (bytes / (1024.0 * 1024 * 1024)).ToString("0.0", Inv) + " GB",
    };
}
