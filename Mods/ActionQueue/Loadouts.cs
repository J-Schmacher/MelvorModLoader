using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using GamesByMalcs.Melvor2;
using GamesByMalcs.Melvor2.Components.Actions;
using GamesByMalcs.Melvor2.Entities;
using GamesByMalcs.Melvor2.Entities.Combat;

namespace ActionQueue;

/// <summary>
/// One rule of a fight step's "switch loadout for each monster" (0.23.0, asked on Nexus): against a combat style
/// (every monster that fights with it) or against one monster, the loadout to switch to.
/// </summary>
public sealed class LoadoutRule
{
    /// <summary>A combat style id (MelvorBase:Melee, Ranged, Magic) or, with <see cref="Monster"/>, a monster id.</summary>
    public string Against { get; set; } = "";
    public string AgainstName { get; set; } = "";
    /// <summary>True: <see cref="Against"/> is one monster; false: a combat style.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Monster { get; set; }
    /// <summary>The game's loadout slot id (MelvorBase:Loadout1...) and the name it had when the rule was made.</summary>
    public string Loadout { get; set; } = "";
    public string LoadoutName { get; set; } = "";

    public LoadoutRule Copy() => new() { Against = Against, AgainstName = AgainstName, Monster = Monster, Loadout = Loadout, LoadoutName = LoadoutName };
    public bool SameAs(LoadoutRule? other) => other != null && other.Against == Against && other.Monster == Monster && other.Loadout == Loadout;
}

public static partial class Queue
{
    /// <summary>The combat styles a style rule can be for, in the game's order (every monster fights with one of them).</summary>
    public static readonly string[] CombatStyles = { "MelvorBase:Melee", "MelvorBase:Ranged", "MelvorBase:Magic" };

    /// <summary>The most rules for single monsters a step keeps (next to its three style rules).</summary>
    public const int MostMonsterRules = 3;

    /// <summary>The style a monster fights with (its heaviest stance; every monster of the game has stances of one style only).</summary>
    public static CombatStyle? StyleOf(Enemy enemy)
    {
        try { return enemy.Stances.OrderByDescending(s => s.Weight).FirstOrDefault()?.Stance.CombatStyle; }
        catch (Exception) { return null; }
    }

    /// <summary>The rule for this monster: a rule for the monster itself first, then the one for its style (null: none).</summary>
    public static LoadoutRule? RuleFor(IReadOnlyList<LoadoutRule>? rules, Enemy enemy)
    {
        if (rules == null || rules.Count == 0) return null;
        LoadoutRule? own = rules.FirstOrDefault(r => r.Monster && r.Against == enemy.Id);
        if (own != null) return own;
        string? style = StyleOf(enemy)?.Id;
        return style == null ? null : rules.FirstOrDefault(r => !r.Monster && r.Against == style);
    }

    /// <summary>
    /// A step's rules in their one shape: no empty or doubled ones, the style rules first, no more than fit (null when
    /// none). A monster's rule may have no loadout: "keep the one in use" for it, over its style's rule.
    /// </summary>
    public static List<LoadoutRule>? CleanLoadouts(List<LoadoutRule>? rules)
    {
        if (rules == null) return null;
        var styles = rules.Where(r => r != null && !r.Monster && CombatStyles.Contains(r.Against) && r.Loadout != "")
            .GroupBy(r => r.Against).Select(g => g.First());
        var monsters = rules.Where(r => r != null && r.Monster && r.Against != "")
            .GroupBy(r => r.Against).Select(g => g.First()).Take(MostMonsterRules);
        var list = styles.OrderBy(r => Array.IndexOf(CombatStyles, r.Against)).Concat(monsters).Select(r => r.Copy()).ToList();
        return list.Count > 0 ? list : null;
    }

    /// <summary>
    /// While a fight step with rules runs (game open): when the monster it fights is another one than the step last
    /// looked at, switch to the loadout of its rule. Only on a change of monster, so a loadout the player picks by hand
    /// stays until the next one. Offline nothing is switched (gear is only changed while the game is open); the monster
    /// met then is looked at again once the game is back.
    /// </summary>
    static void SwitchForMonster(Step step, ActionComponent action)
    {
        if (step.Loadouts is not { Count: > 0 } || action is not CombatActionComponent fight) return;
        HookSpawns(fight);
        Enemy? enemy;
        try { enemy = fight.Enemy.Enemy; }
        catch (Exception) { return; }
        if (enemy != null) SwitchFor(step, action, enemy);
    }

    static CombatActionComponent? s_spawnHooked;

    /// <summary>
    /// The game's "a monster starts to spawn": the switch is made right then, inside the spawn wait, so it never cuts
    /// into an attack (the queue's own look every half second would also see it, a little later).
    /// </summary>
    static void HookSpawns(CombatActionComponent fight)
    {
        if (ReferenceEquals(fight, s_spawnHooked)) return;
        if (s_spawnHooked != null) s_spawnHooked.EnemySpawnStarted -= SpawnStarted;
        s_spawnHooked = fight;
        fight.EnemySpawnStarted += SpawnStarted;
    }

    static void SpawnStarted(object? sender, EnemyEventArgs e)
    {
        try
        {
            if (sender is not CombatActionComponent fight) return;
            foreach (Step step in Steps.Where(s => s.Run == RunState.Running && s.Entity == CombatId && s.Loadouts is { Count: > 0 }).ToList())
                // (only for the step's own fight: a monster the player picked by hand pauses the queue instead)
                if (Targets.IsDoing(fight, new Target(step.TargetId, step.Name, step.Extra)))
                    SwitchFor(step, fight, e.Enemy);
        }
        catch (Exception ex) { Trace($"loadout switch at a spawn failed: {ex.Message}"); }
    }

    /// <summary>
    /// A step with rules that starts: the loadout of the monster it starts with (when that is known before, see
    /// <see cref="Targets.FirstMonster"/>), put on before "can the character attack" is asked. Returns true when the
    /// first monster was known, so that question is asked of the gear it will fight in.
    /// </summary>
    static bool SwitchBeforeStart(Game game, Step step, ActionComponent action)
    {
        step.SwitchedFor = "";   // (each start looks again: a loadout picked by hand lasts while the step runs)
        if (Targets.OnMainThread || step.Run != RunState.Waiting) step.OfflineWants = "";   // (offline, one that waits for its loadout goes on waiting)
        if (step.Loadouts is not { Count: > 0 } || action is not CombatActionComponent) return true;
        Enemy? first;
        try { first = Targets.FirstMonster(game, new Target(step.TargetId, step.Name, step.Extra)); }
        catch (Exception) { first = null; }
        if (first == null) return false;
        SwitchFor(step, action, first);
        return true;
    }

    static void SwitchFor(Step step, ActionComponent action, Enemy enemy)
    {
        if (step.Loadouts is not { Count: > 0 } rules) return;
        if (action.Entity is not CombatEntity combat) return;
        if (enemy.Id == step.SwitchedFor) return;
        if (!Targets.OnMainThread)
        {
            // Offline gear is not changed (as with Equip steps). A monster that wants another loadout than the one on is
            // not fought in the wrong gear either (Codex and Gemini: a death offline loses items): the step stops its
            // fight and waits for the game to be open (see WaitsForLoadout). Game names are not read off the main thread.
            if (step.OfflineWants == "" && RuleFor(rules, enemy) is { Loadout.Length: > 0 } wants
                && combat.Loadouts.ActiveLoadouts.Values.FirstOrDefault(l => l.Data.Id == wants.Loadout) is { IsUnlocked: true } other
                && combat.Loadouts.CurrentLoadout != other)
                step.OfflineWants = Lang.F("queue.waits_game_open_loadout", "waits for the game to be open (loadout '{name}' for {monster})",
                    ("name", wants.LoadoutName), ("monster", wants.Monster ? wants.AgainstName : StyleWords(wants.Against, wants.AgainstName)));
            return;
        }
        step.SwitchedFor = enemy.Id;
        string monster = enemy.DisplayName.Text;
        LoadoutRule? rule = RuleFor(rules, enemy);
        // No rule, or a monster's own "keep the loadout in use" (it wins over its style's rule): nothing to change.
        if (rule == null || rule.Loadout == "") { step.LoadoutNote = ""; return; }
        var loadout = combat.Loadouts.ActiveLoadouts.Values.FirstOrDefault(l => l.Data.Id == rule.Loadout);
        if (loadout == null)
        {
            step.LoadoutNote = Lang.F("state.loadout_not_game", "the loadout '{name}' is not in this game", ("name", rule.LoadoutName));
            Trace($"{Number(step)}: {monster}: {step.LoadoutNote}");
            return;
        }
        if (!loadout.IsUnlocked)
        {
            step.LoadoutNote = Lang.F("state.loadout_locked_for", "'{name}' for {monster} is locked", ("name", loadout.Name), ("monster", monster));
            Trace($"{Number(step)}: {step.LoadoutNote}");
            return;
        }
        if (combat.Loadouts.CurrentLoadout == loadout)
        {
            step.LoadoutNote = Lang.F("state.loadout_for", "in '{name}' for {monster}", ("name", loadout.Name), ("monster", monster));
            return;
        }
        string before = combat.Loadouts.CurrentLoadout.Name;
        combat.Loadouts.SwapToLoadout(loadout.Data);
        bool swapped = combat.Loadouts.CurrentLoadout == loadout;
        step.LoadoutNote = swapped ? Lang.F("state.loadout_for", "in '{name}' for {monster}", ("name", loadout.Name), ("monster", monster))
            : Lang.F("state.loadout_not_switched", "the game did not switch to '{name}'", ("name", loadout.Name));
        Trace($"{Number(step)}: {monster} ({StyleOf(enemy)?.DisplayName.Text}): " + (swapped ? $"switched from '{before}' to '{loadout.Name}'" : $"the game did not switch to '{loadout.Name}'"));
    }

    /// <summary>
    /// Offline, a monster wanted another loadout (see <see cref="SwitchFor"/>): the fight is stopped and the step waits
    /// for the game to be open, where it starts again in the right gear. True when it did so (the caller returns).
    /// </summary>
    static bool WaitsForLoadout(Step step, ActionComponent action, bool stop)
    {
        if (Targets.OnMainThread || step.OfflineWants == "") return false;
        string why = step.OfflineWants;
        if (stop && action.IsStarted && !action.TryStop()) action.TryStop(force: true);
        Wait(step, why);
        return true;
    }

    /// <summary>"out of runes" of a step that switched loadouts: which loadout ran dry ("out of runes (in 'Magic' for Golbin)").</summary>
    static string WithLoadout(Step step, string why) => step.Loadouts is { Count: > 0 } && step.LoadoutNote != "" ? $"{why} ({step.LoadoutNote})" : why;

    /// <summary>The name the player gives a loadout now (renamed in the game since the rule was made), else the one saved with the rule.</summary>
    static string LoadoutNameNow(LoadoutRule rule)
    {
        if (rule.Loadout == "" || !Targets.OnMainThread || s_game == null) return rule.LoadoutName;
        try
        {
            return s_game.Entities.TryGetObjectById(CombatId, out GameEntity? e) && e is CombatEntity combat
                && combat.Loadouts.ActiveLoadouts.Values.FirstOrDefault(l => l.Data.Id == rule.Loadout) is { } loadout ? loadout.Name : rule.LoadoutName;
        }
        catch (Exception) { return rule.LoadoutName; }
    }

    /// <summary>The rules in words, one per line ("Melee monsters: Loadout 2"), for the step's tooltip.</summary>
    public static string LoadoutsText(IReadOnlyList<LoadoutRule>? rules)
    {
        if (rules is not { Count: > 0 }) return "";
        return string.Join("\n", rules.Select(r => Lang.F("goal.loadout_rule", "{against}: {loadout}",
            ("against", r.Monster ? r.AgainstName : StyleWords(r.Against, r.AgainstName)),
            ("loadout", r.Loadout == "" ? Lang.T("goal.loadout_keep", "keeps the loadout in use") : LoadoutNameNow(r)))));
    }

    /// <summary>"melee monsters" / "ranged monsters" / "magic monsters" in the language in use.</summary>
    public static string StyleWords(string styleId, string fallback = "") => styleId switch
    {
        "MelvorBase:Melee" => Lang.T("loadouts.melee_monsters", "melee monsters"),
        "MelvorBase:Ranged" => Lang.T("loadouts.ranged_monsters", "ranged monsters"),
        "MelvorBase:Magic" => Lang.T("loadouts.magic_monsters", "magic monsters"),
        _ => fallback,
    };
}
