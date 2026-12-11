using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GamesByMalcs.Melvor2;
using GamesByMalcs.Melvor2.Components.CombatAreas;
using GamesByMalcs.Melvor2.Entities.Combat;
using Godot;
using MelvorModLoader;

namespace CombatAdvisor;

/// <summary>
/// Combat Advisor: in the game's combat area menu every monster card gets a line with the advisor's verdict and
/// the kills, XP and food per hour for your setup; its "Advisor" button opens the full window. Nothing in the game
/// is changed: the fights are worked out on a private copy of your bonuses.
/// </summary>
public class AdvisorMod : IMod
{
    public static AdvisorMod? Instance { get; private set; }

    ModContext _ctx = null!;
    AdvisorWindow? _window;
    CombatAreasMenu? _menu;
    /// <summary>The game the tree was searched for the menu once (0.1.2); after that the menu is noted when it enters the tree.</summary>
    Game? _searched;
    readonly Dictionary<EnemyOptionsPanel, Strip> _strips = new();
    int _frame;
    string _signature = "";
    Setup? _setup;

    static readonly PropertyInfo? s_enemy = typeof(EnemyOptionsPanel).GetProperty("Enemy", BindingFlags.Instance | BindingFlags.NonPublic);
    static readonly PropertyInfo? s_area = typeof(EnemyOptionsPanel).GetProperty("Area", BindingFlags.Instance | BindingFlags.NonPublic);
    static readonly PropertyInfo? s_dungeon = typeof(EnemyOptionsPanel).GetProperty("Dungeon", BindingFlags.Instance | BindingFlags.NonPublic);
    static readonly PropertyInfo? s_unlocked = typeof(EnemyOptionsPanel).GetProperty("UnlockedContainer", BindingFlags.Instance | BindingFlags.NonPublic);

    public AdvisorWindow? Window => _window;
    /// <summary>The strips on the cards now on show, by the monster they show (for the tests).</summary>
    public IEnumerable<Strip> Strips => _strips.Values.Where(s => GodotObject.IsInstanceValid(s.Root) && s.Root.IsVisibleInTree());

    public void OnLoad(ModContext ctx)
    {
        Instance = this;
        _ctx = ctx;
        Forecast.Log = ctx.Log;
        _window = new AdvisorWindow(ctx.Tree);
        ctx.Frame += Tick;
        // (0.1.2) The menu is part of the combat page and enters the tree with it. Searching the whole tree for it twice a
        // second while another page is open took 20-30 ms each time, a dropped frame at 60 FPS (Nexus: lag spikes).
        ctx.Tree.NodeAdded += node => { if (node is CombatAreasMenu menu) _menu = menu; };
        ctx.Log("Ready. Open the combat area menu: each monster card shows the advisor's line.");
    }

    readonly HashSet<string> _reported = new();

    /// <summary>
    /// Every frame, never throwing: the loader switches off a frame handler that throws, and the lines would then stay
    /// as they were on cards the game reuses for other areas (a player saw slime numbers on every monster). An error
    /// is written to the log once, with where it happened.
    /// </summary>
    void Tick()
    {
        try { Frame(); }
        catch (Exception e) { Report("the area menu", e); }
    }

    void Report(string where, Exception e)
    {
        string key = where + "|" + e.GetType().Name + "|" + e.Message;
        if (_reported.Count < 50 && _reported.Add(key)) _ctx.Log($"Could not work out {where} (the advisor goes on): {e}");
    }

    void Frame()
    {
        if (_ctx.Tree.Paused) return;
        Game? game = GameAccess.CurrentGame;
        if (game is not { IsSaveLoaded: true })
        {
            if (_window is { Visible: true }) _window.Close();
            _strips.Clear();
            _menu = null;
            _searched = null;
            return;
        }
        Forecast.Update();
        if (_window is { Visible: true })
        {
            try
            {
                if (Input.IsActionJustPressed("ui_cancel")) _window.Close();
                else _window.Tick();
            }
            catch (Exception e) { Report("the advisor window", e); }
        }
        _frame++;
        if (_menu == null || !GodotObject.IsInstanceValid(_menu))
        {
            // one search per opened game, for a menu already there when the mod came; then only what enters the tree
            if (ReferenceEquals(_searched, game)) return;
            _searched = game;
            _menu = GameAccess.FindNode<CombatAreasMenu>();
            if (_menu == null) return;
        }
        if (!_menu.IsVisibleInTree()) return;

        if (_setup == null || _frame % 20 == 0)
        {
            _setup = Forecast.Current(game);
            if (_setup == null) return;
            if (_setup.Signature != _signature)
            {
                _signature = _setup.Signature;
                Prune();
                foreach (Strip s in _strips.Values) s.Bind("", s.Area!, s.Enemy!);   // everything again with the new setup
            }
        }
        if (_frame % 5 == 0) { Prune(); FindCards(_menu); }

        // the strips that wait for their numbers: as many as fit in a few milliseconds of this frame
        ulong start = Time.GetTicksMsec();
        foreach (Strip strip in _strips.Values)
        {
            if (strip.Filled || strip.Area == null || strip.Enemy == null || !GodotObject.IsInstanceValid(strip.Root) || !strip.Root.IsVisibleInTree()) continue;
            try
            {
                Outlook o = Forecast.For(game, _setup, strip.Area, strip.Enemy);
                if (o.Ready) strip.Show(o, _setup);      // (one played out blow by blow fills in a moment later)
            }
            catch (Exception e)
            {
                // this monster only: its line says so, every other line goes on
                strip.Fail("Combat Advisor could not work this one out.");
                Report($"{strip.Enemy.DisplayName.Text} in {strip.Area.DisplayName.Text}", e);
            }
            if (Time.GetTicksMsec() - start > 8) break;
        }
    }

    /// <summary>
    /// (0.1.2) Lets go of the strips of cards the game has freed (the combat page closed, another visit): binding one of
    /// those after a change of gear threw, and the cards after it kept the numbers of the old gear.
    /// </summary>
    void Prune()
    {
        List<EnemyOptionsPanel>? gone = null;
        foreach (var pair in _strips)
            if (!GodotObject.IsInstanceValid(pair.Key) || !GodotObject.IsInstanceValid(pair.Value.Root)) (gone ??= new()).Add(pair.Key);
        if (gone != null) foreach (EnemyOptionsPanel card in gone) _strips.Remove(card);
    }

    /// <summary>The cards of the area on show: each gets its strip, bound to the monster the card shows now.</summary>
    void FindCards(Node root)
    {
        foreach (EnemyOptionsPanel card in Cards(root))
        {
            try { FindCard(card); }
            catch (Exception e) { Report("a monster card", e); }
        }
    }

    void FindCard(EnemyOptionsPanel card)
    {
        {
            if (!card.IsVisibleInTree()) return;
            var enemy = s_enemy?.GetValue(card) as Enemy;
            var area = s_area?.GetValue(card) as CombatArea;
            bool dungeon = s_dungeon?.GetValue(card) != null;
            if (!_strips.TryGetValue(card, out Strip? strip) || !GodotObject.IsInstanceValid(strip.Root))
            {
                if (enemy == null || area == null || dungeon) return;
                strip = new Strip();
                strip.Opened += (a, e) => _window?.Open(GameAccess.CurrentGame!, a, e);
                if (!Attach(card, strip.Root)) { strip.Root.QueueFree(); return; }
                _strips[card] = strip;
            }
            // a dungeon's waves get no strip (the advisor works out single monsters)
            strip.Root.Visible = enemy != null && area != null && !dungeon;
            if (!strip.Root.Visible) return;
            strip.Bind(_signature + "@" + area!.Id + "/" + enemy!.Id, area, enemy);
        }
    }

    /// <summary>Puts the strip at the bottom of the card's content (the column the card's lines are in).</summary>
    static bool Attach(EnemyOptionsPanel card, Control strip)
    {
        if (s_unlocked?.GetValue(card) is not Control unlocked) return false;
        // the card's main column (name, style, drops) sits left of the Fight buttons: the strip goes last in it
        Node? column = unlocked.FindChild("MainContainer", true, false) as VBoxContainer
                       ?? unlocked.GetChildren().OfType<VBoxContainer>().FirstOrDefault();
        if (column == null)
        {
            Node? only = unlocked.GetChildCount() == 1 ? unlocked.GetChild(0) : null;
            if (only is not Control inner) return false;
            var wrap = new VBoxContainer { Name = "CombatAdvisorColumn", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            wrap.AddThemeConstantOverride("separation", 6);
            unlocked.RemoveChild(inner);
            wrap.AddChild(inner);
            unlocked.AddChild(wrap);
            column = wrap;
        }
        column.AddChild(strip);
        return true;
    }

    /// <summary>
    /// The monster cards under the menu, in tree order. (0.1.2) Every 5 frames, so walked with GetChild (no array per
    /// node), not into a card (a card holds no other card) and not into a hidden part (its cards get no strip anyway).
    /// </summary>
    static List<EnemyOptionsPanel> Cards(Node root)
    {
        var cards = new List<EnemyOptionsPanel>();
        var stack = new Stack<Node>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            Node n = stack.Pop();
            if (n is EnemyOptionsPanel card) { cards.Add(card); continue; }
            if (n != root && n is CanvasItem { Visible: false }) continue;
            for (int i = n.GetChildCount() - 1; i >= 0; i--) stack.Push(n.GetChild(i));
        }
        return cards;
    }
}
