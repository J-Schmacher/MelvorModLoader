using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using CheatMenu;
using GamesByMalcs.Melvor2.Saves;
using Godot;

namespace SaveBackup;

/// <summary>
/// The window (loader's Mods menu, also on the main menu): how many backups to keep, how the folders are named, what the
/// backups take on disk, and a way to bring one back through the game's own Import (0.2.0).
/// </summary>
public sealed class BackupWindow
{
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    readonly string _root;
    readonly CanvasLayer _layer = new() { Layer = 118, Name = "SaveBackup", Visible = false };
    readonly OptionButton _keep = new(), _folders = new(), _pick = new();
    readonly Label _status = Style.Label("", Style.Muted), _note = Style.Label("", Style.Accent), _copied = Style.Label("", Style.Good);
    readonly VBoxContainer _saves = new();
    readonly ScrollContainer _savesScroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
    readonly List<int> _keepValues = new();
    Button _close = null!;
    Settings _settings = new();
    bool _settingsOk = true, _escapeDown;
    List<Backup> _backups = new();

    public bool Visible => _layer.Visible;
    /// <summary>For tests: the texts on show.</summary>
    public string StatusText => _status.Text;
    public string NoteText => _note.Text;
    public string CopiedText => _copied.Text;
    public Control Panel { get; }

    public BackupWindow(SceneTree tree, string root, string closeText)
    {
        _root = root;
        var shade = new ColorRect { Color = new Color(0, 0, 0, 0.35f), MouseFilter = Control.MouseFilterEnum.Stop };
        shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        shade.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) Hide(); };
        _layer.AddChild(shade);
        var center = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        center.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _layer.AddChild(center);

        var panel = new PanelContainer { CustomMinimumSize = new Vector2(720, 0), Theme = Style.Build() };
        StyleBoxFlat frame = Style.Box(Style.Window, 8, Style.AccentDim, 1);
        frame.ShadowColor = new Color(0, 0, 0, 0.55f);
        frame.ShadowSize = 14;
        panel.AddThemeStyleboxOverride("panel", frame);
        center.AddChild(panel);
        Panel = panel;

        var root2 = new VBoxContainer();
        root2.AddThemeConstantOverride("separation", 0);
        panel.AddChild(root2);

        // ---- header
        StyleBoxFlat headBox = Style.Box(Style.Sidebar, 0, null, 0, 18, 12);
        headBox.CornerRadiusTopLeft = headBox.CornerRadiusTopRight = 7;
        headBox.BorderColor = Style.Line;
        headBox.BorderWidthBottom = 1;
        var head = new PanelContainer();
        head.AddThemeStyleboxOverride("panel", headBox);
        var header = new HBoxContainer();
        header.AddThemeConstantOverride("separation", 12);
        header.AddChild(Style.Label("SAVE BACKUP", Style.Accent, 20));
        Label hint = Style.Label("A copy of all your saves each time the game starts.", Style.Muted);
        hint.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        hint.VerticalAlignment = VerticalAlignment.Center;
        hint.SizeFlagsVertical = Control.SizeFlags.Fill;
        hint.ClipText = true;
        header.AddChild(hint);
        _close = new Button { Text = closeText };
        _close.Pressed += Hide;
        header.AddChild(_close);
        head.AddChild(header);
        root2.AddChild(head);

        // ---- body
        var margin = new MarginContainer();
        foreach (string m in new[] { "margin_left", "margin_right", "margin_top", "margin_bottom" })
            margin.AddThemeConstantOverride(m, 16);
        var body = new VBoxContainer();
        body.AddThemeConstantOverride("separation", 10);
        margin.AddChild(body);
        root2.AddChild(margin);

        // -- how many, which folders
        var setCard = Card(body);
        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 12);
        grid.AddThemeConstantOverride("v_separation", 8);
        setCard.AddChild(grid);
        grid.AddChild(Style.Label("Keep", Style.Text));
        _keep.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _keep.ItemSelected += _ => { _settings.Keep = _keepValues[_keep.Selected]; Save(); };
        grid.AddChild(_keep);
        grid.AddChild(Style.Label("Folders", Style.Text));
        _folders.AddItem("One folder per backup   (2026-12-04_19-27-05)");
        _folders.AddItem("By year, month and day   (2026\\12 December\\04\\19-27-05)");
        _folders.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _folders.ItemSelected += _ => { _settings.ByDate = _folders.Selected == 1; Save(); };
        grid.AddChild(_folders);
        foreach (Label l in new[] { _status, _note }) { l.AutowrapMode = TextServer.AutowrapMode.WordSmart; setCard.AddChild(l); }

        // -- bring one back
        var backCard = Card(body);
        backCard.AddChild(Style.Label("Bring a backup back", Style.Text, 16));
        Label how = Style.Label("Pick a backup and copy a character from it. Then, on the game's main menu, press IMPORT SAVE, paste it and press Import. "
            + "This goes through the game itself, so Steam Cloud (and Melvor Cloud, when you are signed in) keeps it.", Style.Muted);
        how.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        backCard.AddChild(how);
        _pick.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _pick.ItemSelected += _ => ShowSaves();
        backCard.AddChild(_pick);
        _saves.AddThemeConstantOverride("separation", 6);
        _saves.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _savesScroll.AddChild(_saves);
        backCard.AddChild(_savesScroll);
        _copied.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        backCard.AddChild(_copied);

        // -- the folder
        var foot = new HBoxContainer();
        foot.AddThemeConstantOverride("separation", 8);
        var open = new Button { Text = "Open the backup folder" };
        open.Pressed += () => { Directory.CreateDirectory(_root); OS.ShellOpen(_root); };
        foot.AddChild(open);
        body.AddChild(foot);

        tree.Root.CallDeferred(Node.MethodName.AddChild, _layer);
    }

    static VBoxContainer Card(VBoxContainer body)
    {
        var card = new PanelContainer();
        card.AddThemeStyleboxOverride("panel", Style.Box(Style.Card, 5, null, 0, 12, 10));
        var inner = new VBoxContainer();
        inner.AddThemeConstantOverride("separation", 8);
        card.AddChild(inner);
        body.AddChild(card);
        return inner;
    }

    public void Show()
    {
        (_settings, _settingsOk) = Backups.ReadSettings(_root);
        // the choices, and a number written into settings.json by hand as one more (so the list and the notes agree)
        _keep.Clear();
        _keepValues.Clear();
        _keepValues.AddRange(Backups.KeepChoices);
        if (!_keepValues.Contains(_settings.Keep)) _keepValues.Insert(_keepValues.Count - 1, _settings.Keep);
        foreach (int n in _keepValues) _keep.AddItem(n == 0 ? "All of them (never remove one)" : $"The newest {n}");
        _keep.Selected = _keepValues.IndexOf(_settings.Keep);
        _folders.Selected = _settings.ByDate ? 1 : 0;
        _backups = Backups.List(_root);
        _pick.Clear();
        foreach (Backup b in Enumerable.Reverse(_backups)) _pick.AddItem(When(b));
        if (_backups.Count > 0) _pick.Selected = 0;
        _copied.Text = "";
        ShowSaves();
        ShowStatus();
        _layer.Visible = true;
    }

    public void Hide() => _layer.Visible = false;

    /// <summary>The Close button's text, with the window's key (it can be changed in the Mods menu).</summary>
    public void SetCloseText(string text) => _close.Text = text;

    /// <summary>Call every frame: Escape closes it (once per press; an open drop-down list closes first, on its own).</summary>
    public void Poll()
    {
        bool down = Input.IsKeyPressed(Key.Escape);
        bool pressed = down && !_escapeDown;
        _escapeDown = down;
        if (!pressed || !Visible) return;
        if (new[] { _keep, _folders, _pick }.Any(o => o.GetPopup().Visible)) return;
        Hide();
    }

    void Save()
    {
        try
        {
            Backups.WriteSettings(_root, _settings);
            _settingsOk = true;
        }
        catch (Exception e) { _note.Text = "The settings could not be saved: " + e.Message; return; }
        ShowStatus();
    }

    static string When(Backup b) =>
        b.Time.ToString("d MMMM yyyy, HH:mm:ss", Inv) + (b.Copy > 1 ? $" ({b.Copy})" : "");

    void ShowStatus()
    {
        if (_backups.Count == 0)
        {
            _status.Text = "No backup yet. The first one is made the next time the game starts.";
            _note.Text = "";
            return;
        }
        long newest = Backups.SizeOf(_backups[^1].Dir);
        _status.Text = $"{_backups.Count} backup(s), about {Backups.Size(newest * _backups.Count)} in all. The newest is from {When(_backups[^1])} ({Backups.Size(newest)}).";
        var notes = new List<string>();
        int keep = _settings.Keep;
        if (keep == 0) notes.Add($"Backups are never removed. Each one takes about {Backups.Size(newest)}; the folder grows by that much on each start with changed saves.");
        else if (keep >= 100) notes.Add($"{keep} backups of this size take about {Backups.Size(newest * keep)} of disk space.");
        if (keep > 0 && _backups.Count > keep)
            notes.Add($"The next game start removes the {_backups.Count - keep} oldest backup(s).");
        if (!_settingsOk) notes.Add("The settings file could not be read, so no backup is removed until you pick the settings again.");
        notes.Add("Changes count from the next game start.");
        _note.Text = string.Join("\n", notes);
    }

    void ShowSaves()
    {
        foreach (Node n in _saves.GetChildren()) { _saves.RemoveChild(n); n.QueueFree(); }
        _copied.Text = "";
        if (_backups.Count == 0 || _pick.Selected < 0) return;
        Backup b = _backups[_backups.Count - 1 - _pick.Selected];
        // only the game's own saves (a backup of 0.1.1 also holds old saves from before Steam and copies other mods keep)
        List<string> files;
        try { files = Directory.EnumerateFiles(b.Dir, "*.sav", SearchOption.AllDirectories).Where(f => Backups.IsGameSave(b.Dir, f)).OrderBy(f => f, StringComparer.Ordinal).ToList(); }
        catch { files = new List<string>(); }
        var rows = files.Select(f => (File: f, Text: Describe(f, out string who, out bool ok), Who: who, Ok: ok)).ToList();
        foreach (var (file, text, who, ok) in rows)
        {
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 8);
            // two characters of the same name: which folder each one is in
            string where = rows.Count(r => r.Who == who) > 1 ? $"  ({Path.GetRelativePath(b.Dir, Path.GetDirectoryName(file)!)})" : "";
            Label label = Style.Label(text + where, ok ? Style.Text : Style.Muted);
            label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            label.VerticalAlignment = VerticalAlignment.Center;
            label.ClipText = true;
            row.AddChild(label);
            var copy = new Button { Text = "Copy for Import", Disabled = !ok };
            copy.Pressed += () => Copy(file, who);
            row.AddChild(copy);
            _saves.AddChild(row);
        }
        if (files.Count == 0) _saves.AddChild(Style.Label("This backup holds no save file of the game.", Style.Muted));
        // a few rows show as they are; more scroll
        _savesScroll.CustomMinimumSize = new Vector2(0, Math.Min(Math.Max(files.Count, 1), 5) * 34);
    }

    /// <summary>"Falor, total level 523, saved ..." from the save's own header; the file name when it cannot be read (ok false).</summary>
    static string Describe(string file, out string who, out bool ok)
    {
        who = Path.GetFileNameWithoutExtension(file);
        ok = false;
        try
        {
            if (SaveManager.TryGetHeaderFromSaveData(File.ReadAllBytes(file), out SaveHeader? header) && !header.IsCorrupt)
            {
                who = header.CharacterName;
                ok = true;
                return $"{header.CharacterName}, total level {header.TotalLevel.ToString("N0", Inv)}, saved {header.Timestamp.ToLocalTime().ToString("d MMMM yyyy, HH:mm", Inv)}";
            }
        }
        catch { }
        return who + " (this file cannot be read as a save)";
    }

    /// <summary>
    /// The save as the game's own Import takes it (the file's bytes as base64), put on the clipboard. The whole file is read
    /// through first: a file cut short would only fail later, inside the game's Import.
    /// </summary>
    void Copy(string file, string who)
    {
        try
        {
            byte[] data = File.ReadAllBytes(file);
            using (var all = new System.IO.Compression.BrotliStream(new MemoryStream(data), System.IO.Compression.CompressionMode.Decompress))
                all.CopyTo(Stream.Null);
            DisplayServer.ClipboardSet(Convert.ToBase64String(data));
            _copied.Text = $"{who} is on the clipboard. On the main menu press IMPORT SAVE, paste it (Ctrl+V) and press Import. "
                + $"If {who} is still there, the game asks what to do: Replace puts this backup in its place (the game keeps a backup "
                + "of the one it replaces), Copy adds it as another character (only with a free character slot: the game allows 5). "
                + "When you load it, the game counts the time since it was saved as offline time.";
        }
        catch (Exception e) { _copied.Text = "This save could not be read to the end, so it was not copied: " + e.Message; }
    }
}
