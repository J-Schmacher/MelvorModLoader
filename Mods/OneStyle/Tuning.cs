using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace OneStyle;

/// <summary>
/// The player's own numbers (0.6.0, a Nexus request of 1 Dec 2026): how often Champions and Uniques come, how often rare
/// items drop, how much Ember an elite gives. One file for every character, "onestyle-settings.json" next to the mod
/// (Ember, trophies and the drop filter stay per character in elites-progress.json). The zip never has this file, so an
/// update never writes over it. Each value multiplies the mod's own number (1 = as the mod comes); 0 switches it off.
/// The Settings page of the One Style window changes them, and so does a text editor: the mod looks at the file every few
/// seconds and takes it again when it changed. Design: Ortak-Calisma\onestyle-ayarlar-buyu (Codex and Gemini).
/// </summary>
public static class Tuning
{
    public static string Dir = "";
    public static Action<string> Log = _ => { };
    public static string FilePath => Path.Combine(Dir, "onestyle-settings.json");

    /// <summary>One setting: its key in the file, its name on the Settings page, its range and its step there.</summary>
    public sealed record Setting(string Key, string Name, double Default, double Max, double Step, string Help);

    public static readonly Setting[] All =
    {
        new("ChampionChance", "Champion chance", 1, 5, 0.1,
            "How often a monster comes as a Champion (blue). 1 is 6 in 100 in combat areas."),
        new("UniqueChance", "Unique chance", 1, 10, 0.1,
            "How often a monster comes as a Unique (orange). 1 is 0.8 in 100 in combat areas. 0 switches Uniques off, the rising chance after many kills too."),
        new("RareDrops", "Rare items from normal monsters", 1, 20, 0.5,
            "How often a normal monster drops a Magic or Rare item. 1 is 0.25% Magic and 0.25% Rare a kill. Champions and Uniques always drop theirs."),
        new("ChestRareDrops", "Rare gear from dungeon chests", 1, 3.4, 0.1,
            "How often gear from a dungeon's chest comes rare. 1 is 30 in 100 (Magic 20, Rare 8, Rare with 4 affixes 2); 3.4 is every piece."),
        new("UniqueItemChance", "A Unique's own item", 1, 6.7, 0.1,
            "How often a Unique monster drops its own unique item. 1 is 15% a Unique kill; 6.7 is every time."),
        new("EmberGain", "Ember", 1, 10, 0.1,
            "How much Ember Champions and Uniques give."),
        new("EliteGap", "Normal spawns after an elite", 3, 3, 1,
            "How many times a monster comes normal after one of its Champions or Uniques. 0 lets elites come in a row."),
    };

    static readonly Dictionary<string, double> s_values = All.ToDictionary(s => s.Key, s => s.Default);

    public static double ChampionChance => s_values["ChampionChance"];
    public static double UniqueChance => s_values["UniqueChance"];
    public static double RareDrops => s_values["RareDrops"];
    public static double ChestRareDrops => s_values["ChestRareDrops"];
    public static double UniqueItemChance => s_values["UniqueItemChance"];
    public static double EmberGain => s_values["EmberGain"];
    public static int EliteGap => (int)Math.Round(s_values["EliteGap"]);

    public static double Get(string key) => s_values.TryGetValue(key, out double v) ? v : 1;

    /// <summary>Goes up whenever a value changes: every screen that shows a chance draws itself again.</summary>
    public static int Version { get; private set; }

    /// <summary>What went wrong with the file the last time (shown in red on the Settings page); "" when all is well.</summary>
    public static string Problem { get; private set; } = "";

    /// <summary>True when every value is as the mod comes.</summary>
    public static bool AllDefault => All.All(s => s_values[s.Key] == s.Default);

    const string About = "One Style's settings, for all your characters. Each number multiplies the mod's own chance: "
        + "1 is how the mod comes, 2 twice as often, 0 never. EliteGap is a count (0 to 3). Ranges: ChampionChance 0-5, UniqueChance 0-10, RareDrops 0-20, ChestRareDrops 0-3.4, UniqueItemChance 0-6.7, EmberGain 0-10. The mod reads this file again a few "
        + "seconds after you save it, also while the game runs. A value out of its range is set to the nearest one it allows.";

    static DateTime s_stamp;
    static double s_clock;
    static bool s_dirty;
    static double s_dirtyFor;

    /// <summary>At start: the file is read, or written with the defaults when there is none (so players can find it).</summary>
    public static void Load()
    {
        if (!File.Exists(FilePath)) { Write(); return; }
        Read();
    }

    /// <summary>Every frame on the main thread: a change from the window is written after a second of rest; every
    /// three seconds the file is looked at, and read again when someone else changed it.</summary>
    public static void Poll(double delta)
    {
        if (s_dirty)
        {
            s_dirtyFor += delta;
            if (s_dirtyFor >= 1) Write();
        }
        s_clock += delta;
        if (s_clock < 3) return;
        s_clock = 0;
        if (s_dirty) return;   // the window's change wins until it is written
        try
        {
            if (!File.Exists(FilePath)) return;
            if (File.GetLastWriteTimeUtc(FilePath) != s_stamp) Read();
        }
        catch (Exception) { }
    }

    /// <summary>A value from the Settings page (written to the file a second later).</summary>
    public static void Set(string key, double value)
    {
        Setting? s = All.FirstOrDefault(x => x.Key == key);
        if (s == null) return;
        value = Clean(s, value);
        if (s_values[key] == value) return;
        s_values[key] = value;
        Version++;
        s_dirty = true;
        s_dirtyFor = 0;
    }

    public static void ResetAll()
    {
        foreach (Setting s in All) Set(s.Key, s.Default);
    }

    /// <summary>Within the setting's range and on its step; a number that is not a number is the default.</summary>
    static double Clean(Setting s, double v)
    {
        if (!double.IsFinite(v)) return s.Default;
        v = Math.Clamp(v, 0, s.Max);
        return s.Step >= 1 ? Math.Round(v) : Math.Round(v, 2);
    }

    /// <summary>
    /// Reads the file. A value missing there stays as it is; one out of its range is set to the nearest it allows (and
    /// said); one that is not a number is left as it was (and said). A file that cannot be read at all changes nothing
    /// and is never written over: the player may be half way through editing it.
    /// </summary>
    static void Read()
    {
        string text;
        DateTime stamp;
        try
        {
            stamp = File.GetLastWriteTimeUtc(FilePath);
            try { text = File.ReadAllText(FilePath); }
            catch (IOException)
            {
                System.Threading.Thread.Sleep(80);   // a text editor or a cloud folder still writing it
                text = File.ReadAllText(FilePath);
            }
        }
        catch (Exception e) { Problem = $"{Path.GetFileName(FilePath)} could not be read ({e.Message}). The last numbers stay."; return; }
        s_stamp = stamp;
        var notes = new List<string>();
        try
        {
            using JsonDocument doc = JsonDocument.Parse(text, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
            if (doc.RootElement.ValueKind != JsonValueKind.Object) throw new JsonException("it is not a { ... } list of settings");
            bool changed = false;
            foreach (Setting s in All)
            {
                if (!doc.RootElement.TryGetProperty(s.Key, out JsonElement e)) continue;
                double v;
                if (e.ValueKind == JsonValueKind.Number && e.TryGetDouble(out double n)) v = n;
                else if (e.ValueKind == JsonValueKind.String && double.TryParse(e.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double sn)) v = sn;
                else { notes.Add($"{s.Key} is not a number: it stays {Show(s, s_values[s.Key])}"); continue; }
                double clean = Clean(s, v);
                if (clean != Math.Round(v, s.Step >= 1 ? 0 : 2)) notes.Add($"{s.Key} {v.ToString(CultureInfo.InvariantCulture)} is out of its range (0 to {Show(s, s.Max)}): {Show(s, clean)} is used");
                if (s_values[s.Key] != clean) { s_values[s.Key] = clean; changed = true; }
            }
            if (changed)
            {
                Version++;
                Log("One Style: settings read from onestyle-settings.json: " + Summary());
            }
            Problem = notes.Count > 0 ? string.Join("; ", notes) + "." : "";
        }
        catch (JsonException e)
        {
            Problem = $"{Path.GetFileName(FilePath)} could not be understood ({e.Message}). The last numbers stay until the file is fixed.";
        }
    }

    /// <summary>For tests: changes stay in memory and the player's file is never touched.</summary>
    public static bool NoWrite;

    static void Write()
    {
        s_dirty = false;
        s_dirtyFor = 0;
        if (NoWrite) return;
        try
        {
            var o = new Dictionary<string, object> { ["About"] = About };
            foreach (Setting s in All) o[s.Key] = s.Step >= 1 ? (int)Math.Round(s_values[s.Key]) : s_values[s.Key];
            string tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(o, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(tmp, FilePath, true);
            s_stamp = File.GetLastWriteTimeUtc(FilePath);
            Problem = "";
        }
        catch (Exception e)
        {
            Problem = $"Used until the game closes, but could not be saved to {FilePath} ({e.Message}).";
            Log("One Style: " + Problem);
        }
    }

    public static string Show(Setting s, double v) =>
        s.Step >= 1 ? ((int)Math.Round(v)).ToString(CultureInfo.InvariantCulture) : "x" + v.ToString("0.##", CultureInfo.InvariantCulture);

    public static string Summary() => string.Join(", ", All.Select(s => $"{s.Key} {Show(s, s_values[s.Key])}"));

    /// <summary>For tests: every value back to the default, nothing written.</summary>
    public static void ResetForTest()
    {
        foreach (Setting s in All) s_values[s.Key] = s.Default;
        s_dirty = false;
        Problem = "";
        Version++;
    }
}
