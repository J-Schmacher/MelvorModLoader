using System;
using System.Collections.Generic;
using System.Linq;
using CheatMenu;
using GamesByMalcs.Melvor2;
using GamesByMalcs.Melvor2.Entities;
using GamesByMalcs.Melvor2.Entities.Combat;
using Godot;

namespace ActionQueue;

/// <summary>
/// The window's "switch loadout for each monster" (0.23.0, asked on Nexus): under "only if", for a slayer or dungeon
/// step. Ticked, one loadout for each combat style the monsters fight with, and up to three single monsters with a
/// loadout of their own (or "keep", over their style's).
/// </summary>
public sealed partial class QueueWindow
{
    readonly HBoxContainer _gearRow = new(), _gearStyles = new();
    readonly CheckBox _gearBox = new() { Text = Lang.T("window.gear.switch", "switch loadout for each monster") };
    readonly OptionButton[] _gearStylePicks = Queue.CombatStyles.Select(_ => new OptionButton { CustomMinimumSize = new Vector2(150, 0), FitToLongestItem = false, ClipText = true }).ToArray();
    readonly Button _gearMore = new() { Text = Lang.T("window.gear.add_monster", "+ one monster") };
    Label _gearNow = null!;

    /// <summary>One "one monster" row: the monster, its loadout, and "-".</summary>
    sealed class GearRow
    {
        public readonly HBoxContainer Row = new() { Visible = false };
        public readonly PickList<string> Monster = new(Lang.T("window.gear.choose_monster", "Choose a monster"), s_theme);
        public readonly OptionButton Loadout = new() { CustomMinimumSize = new Vector2(150, 0), FitToLongestItem = false, ClipText = true };
        public readonly Button Less = new() { Text = Lang.T("window.goal.remove", "-") };
    }

    readonly GearRow[] _gearMonsters = Enumerable.Range(0, Queue.MostMonsterRules).Select(_ => new GearRow()).ToArray();
    int _gearMonsterCount;
    /// <summary>The rules read when Add step (or Save step) was pressed, for the step being put in place.</summary>
    List<LoadoutRule>? _gearForAdd;

    void BuildGearRows()
    {
        _gearRow.AddThemeConstantOverride("separation", 10);
        _gearBox.TooltipText = Lang.T("window.gear.tip", "While this step fights, each time a new monster appears the queue switches to the loadout you picked for it\n(one of the game's loadouts, with its gear, food, prayers and spells). A monster of its own comes before its combat style.\nOnly while the game is open. A loadout you pick by hand stays until the next different monster.");
        _gearBox.Toggled += _ => GearShown();
        _gearRow.AddChild(_gearBox);
        _gearNow = Style.Label("", Style.Muted);
        _gearNow.ClipText = true;
        _gearNow.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _gearNow.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _gearNow.MouseFilter = Control.MouseFilterEnum.Stop;
        _gearRow.AddChild(_gearNow);
        _stepForm.AddChild(_gearRow);

        _gearStyles.AddThemeConstantOverride("separation", 10);
        _gearStyles.AddChild(new Control { CustomMinimumSize = new Vector2(24, 0) });
        for (int i = 0; i < Queue.CombatStyles.Length; i++)
        {
            _gearStyles.AddChild(Style.Label(Queue.StyleWords(Queue.CombatStyles[i]), Style.Text));
            _gearStylePicks[i].TooltipText = Lang.T("window.gear.style_tip", "The loadout for every monster that fights with this style. \"(keep)\": no switch for them.");
            _gearStylePicks[i].ItemSelected += _ => PaintGearNow(GearTarget);
            _gearStyles.AddChild(_gearStylePicks[i]);
        }
        _gearMore.TooltipText = Lang.F("window.gear.add_monster_tip", "A loadout for one monster, over its style's (up to {most}).", ("most", Queue.MostMonsterRules));
        _gearMore.Pressed += () =>
        {
            _gearMonsterCount = Math.Min(_gearMonsters.Length, _gearMonsterCount + 1);
            GearShown();
        };
        _gearStyles.AddChild(_gearMore);
        _stepForm.AddChild(_gearStyles);

        foreach (GearRow r in _gearMonsters)
        {
            GearRow row = r;
            row.Row.AddThemeConstantOverride("separation", 10);
            row.Row.AddChild(new Control { CustomMinimumSize = new Vector2(24, 0) });
            row.Row.AddChild(Style.Label(Lang.T("window.gear.for", "for"), Style.Text));
            row.Monster.Control.CustomMinimumSize = new Vector2(300, 0);
            row.Monster.HintWidth = 90;
            row.Monster.Control.TooltipText = Lang.T("window.gear.monster_tip", "Click and type to search. This step's own monsters come first (the slayer master's areas, the dungeon's).");
            row.Row.AddChild(row.Monster.Control);
            row.Loadout.TooltipText = Lang.T("window.gear.monster_loadout_tip", "The loadout for this monster. \"(keep)\": no switch for it, whatever its style's rule says.");
            row.Row.AddChild(row.Loadout);
            row.Less.TooltipText = Lang.T("window.gear.remove_monster_tip", "Takes this monster away.");
            row.Less.Pressed += () => RemoveGearMonster(row);
            row.Monster.Picked += _ => PaintGearNow(GearTarget);
            row.Loadout.ItemSelected += _ => PaintGearNow(GearTarget);
            row.Row.AddChild(row.Less);
            _stepForm.AddChild(row.Row);
        }
        GearShown();
    }

    /// <summary>A "-" pressed: the rows below move up, so the ones in use stay on top.</summary>
    void RemoveGearMonster(GearRow row)
    {
        int at = Array.IndexOf(_gearMonsters, row);
        for (int i = at; i >= 0 && i < _gearMonsterCount - 1; i++)
        {
            GearRow next = _gearMonsters[i + 1];
            if (next.Monster.SelectedKey is { } key && !_gearMonsters[i].Monster.Select(key))
                _gearMonsters[i].Monster.ShowMissing(key, next.Monster.ButtonText);
            else if (next.Monster.SelectedKey == null) _gearMonsters[i].Monster.Select(null);
            _gearMonsters[i].Loadout.Select(next.Loadout.Selected);
        }
        _gearMonsterCount = Math.Max(0, _gearMonsterCount - 1);
        _gearMonsters[_gearMonsterCount].Monster.Select(null);
        _gearMonsters[_gearMonsterCount].Loadout.Select(0);
        GearShown();
    }

    /// <summary>The fight step chosen in the form: a slayer master's tasks or a dungeon (null for anything else).</summary>
    Target? GearTarget
    {
        get
        {
            if (Pseudo || _skillPick.Selected < 0 || _skillPick.Selected >= _skills.Count) return null;
            if (_skills[_skillPick.Selected].Entity.Id != "MelvorBase:Combat" || _target.Selected is not { } chosen) return null;
            return chosen.Value.Extra is Targets.Slayer or Targets.Dungeon ? chosen.Value : null;
        }
    }

    /// <summary>The row for a slayer or dungeon step only; its pickers only while it is ticked.</summary>
    void GearShown()
    {
        Target? target = GearTarget;
        _gearRow.Visible = target != null;
        bool on = target != null && _gearBox.ButtonPressed;
        _gearStyles.Visible = on;
        _gearMore.Visible = on && _gearMonsterCount < _gearMonsters.Length;
        if (on) FillGearPicks(target!);
        for (int i = 0; i < _gearMonsters.Length; i++) _gearMonsters[i].Row.Visible = on && i < _gearMonsterCount;
        PaintGearNow(target);
    }

    string _gearMonstersFor = "";

    /// <summary>The loadout lists (names change in the game) and, for another target, the monster lists.</summary>
    void FillGearPicks(Target target)
    {
        if (_game == null) return;
        var loadouts = LoadoutChoices(_game);
        foreach (OptionButton pick in _gearStylePicks.Concat(_gearMonsters.Select(r => r.Loadout)))
        {
            string keep = pick.Selected > 0 ? pick.GetItemMetadata(pick.Selected).AsString() : "";
            pick.Clear();
            pick.AddItem(Lang.T("window.gear.keep", "(keep)"));
            pick.SetItemMetadata(0, "");
            for (int i = 0; i < loadouts.Count; i++)
            {
                pick.AddItem(loadouts[i].Locked ? Lang.F("window.gear.locked", "{name} (locked)", ("name", loadouts[i].Name)) : loadouts[i].Name);
                pick.SetItemMetadata(i + 1, loadouts[i].Id);
            }
            int at = loadouts.FindIndex(l => l.Id == keep);
            pick.Select(at >= 0 ? at + 1 : 0);
        }
        string key = target.Extra + "|" + target.Id;
        if (key == _gearMonstersFor) return;
        _gearMonstersFor = key;
        string own = target.Extra == Targets.Slayer ? Lang.T("window.gear.group_master", "This master's areas") : Lang.T("window.gear.group_dungeon", "This dungeon");
        var entries = Targets.Monsters(_game, target).Select(m => new PickEntry<string>(m.Monster.Id, m.Monster.DisplayName.Text, m.Monster.Id,
            Group: m.Own ? own : Lang.T("window.gear.group_other", "Other monsters"), Subgroup: m.Own && target.Extra == Targets.Dungeon ? "" : m.Place,
            Hint: Queue.StyleOf(m.Monster) is { } style ? StyleHint(style.Id) : "", Keywords: m.Place)).ToList();
        foreach (GearRow r in _gearMonsters)
        {
            string? was = r.Monster.SelectedKey;
            string wasText = r.Monster.ButtonText;
            r.Monster.SetEntries(entries, was);
            if (was != null && r.Monster.SelectedKey != was) r.Monster.ShowMissing(was, wasText);
        }
    }

    static string StyleHint(string styleId) => styleId switch
    {
        "MelvorBase:Melee" => Lang.T("window.gear.melee", "melee"),
        "MelvorBase:Ranged" => Lang.T("window.gear.ranged", "ranged"),
        "MelvorBase:Magic" => Lang.T("window.gear.magic", "magic"),
        _ => "",
    };

    /// <summary>The game's loadouts in its own order, with the names the player gave them.</summary>
    static List<(string Id, string Name, bool Locked)> LoadoutChoices(Game game)
    {
        var list = new List<(string, string, bool)>();
        if (game.Entities.TryGetObjectById("MelvorBase:Combat", out GameEntity? e) && e is CombatEntity combat)
            foreach (var loadout in combat.Loadouts.LoadoutDisplayOrder)
                list.Add((loadout.Data.Id, loadout.Name, !loadout.IsUnlocked));
        return list;
    }

    /// <summary>Next to the box: for a slayer step, the task now and the loadout it would get.</summary>
    void PaintGearNow(Target? target)
    {
        if (_gearNow == null) return;
        string text = "";
        if (target != null && _game != null && Targets.FirstMonster(_game, target) is { } monster)
        {
            string style = Queue.StyleOf(monster) is { } s ? StyleHint(s.Id) : "";
            LoadoutRule? rule = _gearBox.ButtonPressed ? Queue.RuleFor(GearPicked(out _) ?? new List<LoadoutRule>(), monster) : null;
            text = rule == null || !_gearBox.ButtonPressed
                ? Lang.F("window.gear.now_task", "(task now: {monster}, {style})", ("monster", monster.DisplayName.Text), ("style", style))
                : rule.Loadout == "" ? Lang.F("window.gear.now_keep", "(task now: {monster}, {style}: keeps the loadout in use)", ("monster", monster.DisplayName.Text), ("style", style))
                : Lang.F("window.gear.now_loadout", "(task now: {monster}, {style}: '{loadout}')", ("monster", monster.DisplayName.Text), ("style", style), ("loadout", rule.LoadoutName));
        }
        _gearNow.Text = _gearNow.TooltipText = text;
    }

    /// <summary>The rules the row shows, or null (not ticked, not a slayer or dungeon step). <paramref name="ok"/> false: ticked with nothing picked.</summary>
    List<LoadoutRule>? GearPicked(out bool ok)
    {
        ok = true;
        if (!_gearRow.Visible || !_gearBox.ButtonPressed) return null;
        var rules = new List<LoadoutRule>();
        for (int i = 0; i < _gearStylePicks.Length; i++)
        {
            OptionButton pick = _gearStylePicks[i];
            if (pick.Selected <= 0) continue;
            string id = pick.GetItemMetadata(pick.Selected).AsString();
            rules.Add(new LoadoutRule { Against = Queue.CombatStyles[i], AgainstName = Queue.StyleWords(Queue.CombatStyles[i]), Loadout = id, LoadoutName = LoadoutName(id) });
        }
        foreach (GearRow r in _gearMonsters.Take(_gearMonsterCount))
        {
            if (r.Monster.SelectedKey is not { Length: > 0 } monster) continue;
            string id = r.Loadout.Selected > 0 ? r.Loadout.GetItemMetadata(r.Loadout.Selected).AsString() : "";
            string name = r.Monster.Selected?.Text ?? _gearKept?.FirstOrDefault(k => k.Monster && k.Against == monster)?.AgainstName ?? monster;
            rules.Add(new LoadoutRule { Against = monster, AgainstName = name, Monster = true, Loadout = id, LoadoutName = id == "" ? "" : LoadoutName(id) });
        }
        List<LoadoutRule>? clean = Queue.CleanLoadouts(rules);
        // Only "keep" for everything: nothing would ever be switched.
        if (clean == null || clean.All(r => r.Loadout == "")) { ok = false; return null; }
        return clean;
    }

    string LoadoutName(string id) => _game != null && LoadoutChoices(_game).FirstOrDefault(l => l.Id == id) is { Id: not null } l ? l.Name : id;

    /// <summary>An edited step's rules, for monsters this game does not have (kept as they were unless changed).</summary>
    List<LoadoutRule>? _gearKept;

    /// <summary>An edited step's rules back into the row (or the row cleared).</summary>
    void LoadGear(Step s)
    {
        _gearKept = s.Loadouts?.Select(r => r.Copy()).ToList();
        _gearBox.SetPressedNoSignal(s.Loadouts is { Count: > 0 });
        _gearMonsterCount = 0;
        GearShown();   // (fills the lists)
        foreach (OptionButton pick in _gearStylePicks) pick.Select(0);
        foreach (GearRow r in _gearMonsters) { r.Monster.Select(null); r.Loadout.Select(0); }
        if (s.Loadouts is { Count: > 0 } rules)
        {
            foreach (LoadoutRule rule in rules)
            {
                if (!rule.Monster)
                {
                    int style = Array.IndexOf(Queue.CombatStyles, rule.Against);
                    if (style >= 0) SelectLoadout(_gearStylePicks[style], rule.Loadout);
                    continue;
                }
                if (_gearMonsterCount >= _gearMonsters.Length) continue;
                GearRow row = _gearMonsters[_gearMonsterCount++];
                if (!row.Monster.Select(rule.Against)) row.Monster.ShowMissing(rule.Against, Lang.F("window.not_game", "{name} (not in this game)", ("name", rule.AgainstName)));
                SelectLoadout(row.Loadout, rule.Loadout);
            }
        }
        GearShown();
    }

    static void SelectLoadout(OptionButton pick, string id)
    {
        for (int i = 0; i < pick.ItemCount; i++)
            if (pick.GetItemMetadata(i).AsString() == id) { pick.Select(i); return; }
        pick.Select(0);
    }

    /// <summary>The row back to unticked and empty (after an edit).</summary>
    void ClearGear()
    {
        _gearKept = null;
        _gearBox.SetPressedNoSignal(false);
        _gearMonsterCount = 0;
        foreach (OptionButton pick in _gearStylePicks) if (pick.ItemCount > 0) pick.Select(0);
        foreach (GearRow r in _gearMonsters) { r.Monster.Select(null); if (r.Loadout.ItemCount > 0) r.Loadout.Select(0); }
        GearShown();
    }

    // ---------------------------------------------------------------- for tests

    /// <summary>For tests: the row as the player sees it ("" while hidden): the box, then each picker in use.</summary>
    public string GearShownText
    {
        get
        {
            if (!_gearRow.Visible) return "";
            var parts = new List<string> { $"{_gearBox.Text}: {(_gearBox.ButtonPressed ? "on" : "off")}" };
            if (_gearStyles.Visible)
                for (int i = 0; i < _gearStylePicks.Length; i++)
                    parts.Add($"{Queue.StyleWords(Queue.CombatStyles[i])}={(_gearStylePicks[i].Selected >= 0 ? _gearStylePicks[i].GetItemText(_gearStylePicks[i].Selected) : "")}");
            foreach (GearRow r in _gearMonsters.Where(r => r.Row.Visible))
                parts.Add($"for {r.Monster.ButtonText}={(r.Loadout.Selected >= 0 ? r.Loadout.GetItemText(r.Loadout.Selected) : "")}");
            if (_gearNow.Text != "") parts.Add(_gearNow.Text);
            return string.Join(" | ", parts);
        }
    }

    /// <summary>For tests: the loadouts a picker offers.</summary>
    public List<string> GearLoadoutChoices => Enumerable.Range(0, _gearStylePicks[0].ItemCount).Select(i => _gearStylePicks[0].GetItemText(i)).ToList();

    /// <summary>For tests: the monsters the first "one monster" list offers, in order, and its groups.</summary>
    public List<string> GearMonsterKeys => _gearMonsters[0].Monster.VisibleKeys;
    public List<string> GearMonsterGroups => _gearMonsters[0].Monster.VisibleGroups;

    /// <summary>For tests: ticking the box, picking a style's loadout (by loadout id, "" = keep), adding a monster with its loadout, as clicks do.</summary>
    public void PressGear(bool on) => _gearBox.ButtonPressed = on;
    public void PickGearStyle(string styleId, string loadoutId) { SelectLoadout(_gearStylePicks[Array.IndexOf(Queue.CombatStyles, styleId)], loadoutId); PaintGearNow(GearTarget); }
    public bool AddGearMonster(string monsterId, string loadoutId)
    {
        if (!_gearMore.Visible) return false;
        _gearMore.EmitSignal(BaseButton.SignalName.Pressed);
        GearRow row = _gearMonsters[_gearMonsterCount - 1];
        bool picked = row.Monster.Pick(monsterId);
        SelectLoadout(row.Loadout, loadoutId);
        PaintGearNow(GearTarget);
        return picked;
    }
    public void RemoveGearMonsterAt(int index) => _gearMonsters[index].Less.EmitSignal(BaseButton.SignalName.Pressed);
}
