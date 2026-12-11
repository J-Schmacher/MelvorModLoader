using System;
using System.Collections.Generic;
using System.Linq;
using GamesByMalcs.Melvor2;
using GamesByMalcs.Melvor2.Data.Items;

namespace ActionQueue;

/// <summary>
/// 0.21.0 (boboteatea on Nexus): several steps at once (move as a block, remove, paste, save as a queue of their own),
/// how long a step still takes, and whether a step will find its materials. Designed with Codex and Gemini
/// (Ortak-Calisma\aq-arayuz-021\karar.md).
/// </summary>
public static partial class Queue
{
    // ---------------------------------------------------------------- several steps at once

    /// <summary>What a step is, without anything of its run (for Copy, Paste, Duplicate and Save selected).</summary>
    public static Step CopyOf(Step s) => Copy(s);

    /// <summary>
    /// Moves steps as one block, in their list order, before or after <paramref name="anchor"/> (or to the end of
    /// <paramref name="lane"/>, or of the list, when there is none). With <paramref name="lane"/> they also go into that
    /// lane. A running step keeps running wherever it goes; what a step has done stays with it, as with Move up/down.
    /// False when nothing moved (the anchor is one of the steps moved).
    /// </summary>
    public static bool MoveSteps(IReadOnlyCollection<Step> moving, Step? anchor, bool after, int? lane = null)
    {
        var set = new HashSet<Step>(moving.Where(Steps.Contains));
        if (set.Count == 0 || anchor != null && set.Contains(anchor)) return false;
        List<Step> block = Steps.Where(set.Contains).ToList();
        List<Step> before = Steps.ToList();
        Steps.RemoveAll(set.Contains);
        int at;
        if (anchor != null) { at = Steps.IndexOf(anchor); at = at < 0 ? Steps.Count : after ? at + 1 : at; }
        else if (lane is { } l && Steps.Any(s => LaneOf(s) == l)) at = Steps.FindLastIndex(s => LaneOf(s) == l) + 1;
        else at = Steps.Count;
        Steps.InsertRange(at, block);
        bool laneChanged = false;
        bool lanesBefore = before.Select(LaneOf).Distinct().Count() > 1;
        if (lane is { } to)
            foreach (Step s in block)
            {
                int clamped = Math.Clamp(to, 1, MaxLanes);
                if (LaneOf(s) == clamped) continue;
                s.Lane = clamped;
                laneChanged = true;
                if (Running && s.Run == RunState.Waiting) { s.Run = RunState.Idle; Say(s, StepStatus.None, ""); }
                if (s.Ran) s_laneRan.Add(clamped);
            }
        if (Steps.SequenceEqual(before) && !laneChanged) return false;   // (Codex and Gemini: a lane change alone must still be saved)
        LanesLeft(lanesBefore);
        if (Running)
        {
            LineUpAgain();
            Trace($"moved {block.Count} step(s) while running: {string.Join(" | ", Steps.Select(s => $"{s.Name} [{s.Run}]"))}");
        }
        Save();
        RaiseChanged();
        return true;
    }

    /// <summary>Takes these steps out (the window's Remove with several selected); what a running one started stops, as with one.</summary>
    public static int RemoveSteps(IEnumerable<Step> steps)
    {
        var set = new HashSet<Step>(steps.Where(Steps.Contains));
        if (set.Count == 0) return 0;
        foreach (Step s in set) StopOwn(s);
        bool lanesBefore = Steps.Select(LaneOf).Distinct().Count() > 1;
        Steps.RemoveAll(set.Contains);
        if (Steps.Count > 0) LanesLeft(lanesBefore);
        if (Steps.Count == 0) Finish(Lang.T("queue.queue_empty", "The queue is empty."));
        else SetIndex();
        Save();
        RaiseChanged();
        return set.Count;
    }

    /// <summary>
    /// After steps left a lane: one lane that ran once is all that is left -> start over off and the once-list cleared (the
    /// window shows no lane boxes for one lane, so "start over: ON" could never make it go round); lanes with no step drop out.
    /// </summary>
    static void LanesLeft(bool lanesBefore)
    {
        var left = Steps.Select(LaneOf).Distinct().ToList();
        if (lanesBefore && left.Count == 1 && Repeat && s_onceLanes.Contains(left[0]))
        {
            Repeat = false;
            s_onceLanes.Clear();
            Trace($"only lane {left[0]} is left, which ran once: start over is off");
        }
        s_onceLanes.RemoveWhere(l => !left.Contains(l));
    }

    /// <summary>Puts new steps (pasted or duplicated copies) in at this place of the list.</summary>
    public static void InsertSteps(int index, IReadOnlyCollection<Step> steps)
    {
        if (steps.Count == 0) return;
        Steps.InsertRange(Math.Clamp(index, 0, Steps.Count), steps);
        if (Running) LineUpAgain();
        Save();
        RaiseChanged();
    }

    /// <summary>
    /// Saves only these steps as a queue of their own. The queue on screen keeps its name and steps, and the queue's own
    /// stop is not taken along (it belongs to the whole queue). Steps of one lane become one plain list that starts over
    /// as that lane did; steps of several lanes keep their lanes (Codex and Gemini).
    /// </summary>
    public static bool SaveSelected(string? name, IReadOnlyCollection<Step> steps, out string message)
    {
        name = Share.CleanName(name);
        if (name == "") { message = Lang.T("queue.type_name_queue_first", "Type a name for the queue first."); return false; }
        List<Step> chosen = Steps.Where(steps.Contains).ToList();
        if (chosen.Count == 0) { message = Lang.T("queue.select_steps_to_save", "Select the steps to save in the list first."); return false; }
        List<int> lanes = chosen.Select(LaneOf).Distinct().ToList();
        List<Step> copies = chosen.Select(Copy).ToList();
        var preset = new Preset();
        if (lanes.Count == 1)
        {
            foreach (Step c in copies) c.Lane = 1;
            preset.Repeat = LaneRepeats(lanes[0]);
        }
        else
        {
            preset.Repeat = Repeat;
            preset.OnceLanes = s_onceLanes.Where(lanes.Contains).OrderBy(l => l).ToList();
        }
        preset.Steps = copies;
        string? existing = s_presets.Keys.FirstOrDefault(k => string.Equals(k, name, StringComparison.OrdinalIgnoreCase));
        s_presets[existing ?? name] = preset;
        s_emptyVisited.Clear();
        Save();
        message = existing != null
            ? Lang.P("queue.saved_selected_over", copies.Count, "Saved the selected step over '{name}'.", "Saved the {count} selected steps over '{name}'.", ("name", Shown(existing)))
            : Lang.P("queue.saved_selected_as", copies.Count, "Saved the selected step as '{name}'.", "Saved the {count} selected steps as '{name}'.", ("name", Shown(name)));
        RaiseChanged();
        return true;
    }

    // ---------------------------------------------------------------- how long a step still takes

    /// <summary>A recipe's numbers for the estimates and the material check: its maker, looked up by skill and target.</summary>
    static Dictionary<string, Maker> s_makers = new();
    /// <summary>Everything an action gives (a fishing spot's other fish too), by skill and target.</summary>
    static Dictionary<string, List<Item>> s_makes = new();
    static ulong s_makersAt;

    static Maker? MakerFor(Game game, Step step)
    {
        ulong now = Godot.Time.GetTicksMsec();
        if (s_makersAt == 0 || now - s_makersAt > 20_000)
        {
            s_makersAt = now;
            var index = new Dictionary<string, Maker>();
            var makes = new Dictionary<string, List<Item>>();
            try
            {
                foreach (Maker m in Planner.Makers(game).Values.SelectMany(l => l).OrderBy(m => m.Main ? 0 : 1))
                {
                    string key = m.Entity.Id + "|" + m.Target.Id;
                    index.TryAdd(key, m);
                    if (!makes.TryGetValue(key, out List<Item>? items)) makes[key] = items = new List<Item>();
                    items.Add(m.Product);
                }
            }
            catch (Exception e) { Log("estimates: the recipes could not be read: " + e.Message); }
            s_makers = index;
            s_makes = makes;
        }
        return s_makers.GetValueOrDefault(step.Entity + "|" + step.TargetId);
    }

    /// <summary>What is left of a step's own goal, in its own unit (seconds for "for N minutes"); null when it cannot be counted.</summary>
    static double? Left(Game game, Step step) => step.Until switch
    {
        Until.Minutes => Math.Max(0, step.Amount * 60 - step.Seconds),
        Until.Item => Math.Max(0, step.Amount - Counted(game, step)),
        Until.Made => Math.Max(0, step.Amount - Made(step, step)),
        Until.Times => Math.Max(0, step.Amount - Times(step, step)),
        Until.Spent => Math.Max(0, step.Amount - Spent(step, step)),
        _ => null,
    };

    /// <summary>The pace a running step has kept so far: its running time and what was left when the measuring began.</summary>
    static readonly Dictionary<Step, (double Seconds, double Left)> s_pace = new();

    /// <summary>
    /// About how many seconds a step still needs at the current speed, and where the number comes from (its own pace so
    /// far, or the recipe's time). Null when it cannot be told honestly: fights, hunts, levels, mastery tasks, a step
    /// that stops by itself. Time spent waiting is never counted.
    /// </summary>
    public static (double Seconds, EstimateFrom From)? Estimate(Step step)
    {
        Game? game = s_game;
        if (game == null || step.IsInstant || step.Run == RunState.Done || step.HasOthers) { s_pace.Remove(step); return null; }   // (another goal may end it sooner)
        double? left;
        try { left = Left(game, step); } catch { return null; }
        if (left is not { } rest || rest <= 0) return null;
        if (step.Until == Until.Minutes) return (rest, EstimateFrom.Exact);
        if (s_pace.Count > 400) foreach (Step gone in s_pace.Keys.Where(k => !Steps.Contains(k)).ToList()) s_pace.Remove(gone);
        // Its own pace, once it has been at it for a while: what it got done in the time it ran.
        if (step.Run == RunState.Running || step.SecondsBefore > 0)
        {
            if (!s_pace.TryGetValue(step, out var start) || step.Seconds < start.Seconds || rest > start.Left) s_pace[step] = start = (step.Seconds, rest);
            double ran = step.Seconds - start.Seconds, done = start.Left - rest;
            if (ran >= 15 && done > 0) return (rest * ran / done, EstimateFrom.Pace);
        }
        else s_pace.Remove(step);
        return Modelled(game, step, rest) is { } model ? (model, EstimateFrom.Recipe) : null;
    }

    /// <summary>Where a step's time left comes from: its own number of minutes, the pace it kept, or the recipe's time.</summary>
    public enum EstimateFrom { Exact, Pace, Recipe }

    /// <summary>The recipe's own time for what is left, where one counted unit is plainly known (Codex and Gemini: no guesses).</summary>
    static double? Modelled(Game game, Step step, double rest)
    {
        Maker? m = MakerFor(game, step);
        if (m == null || m.Seconds <= 0 || m.PerAction <= 0) return null;
        switch (step.Until)
        {
            case Until.Item or Until.Made:
                return m.Product.Id == step.Subject ? rest / m.PerAction * m.Seconds : null;
            case Until.Times:
                // Trees and rocks count every hit, Herblore every bottle: one count is not one of these actions.
                return m.Costs.Count > 0 || step.Entity == FishingId ? rest * m.Seconds : null;
            case Until.Spent:
                int each = m.Costs.Where(c => c.Item.Id == step.Subject).Sum(c => c.Quantity);
                return each > 0 ? rest / (each * (1 - m.Preservation)) * m.Seconds : null;
        }
        return null;
    }

    const string FishingId = "MelvorBase:Fishing", HuntingId = "MelvorBase:Hunting";

    /// <summary>A short time for the list's Time column: "40s", "12m", "2h 5m", "3d 4h".</summary>
    public static string Short(double seconds)
    {
        double s = Math.Max(0, seconds);
        if (s < 59.5) return Lang.F("window.short_s", "{s:0}s", ("s", Math.Max(1, Math.Round(s))));
        if (s < 5370) return Lang.F("window.short_m", "{m:0}m", ("m", Math.Round(s / 60)));
        if (s < 172800) { double h = Math.Floor(s / 3600), m = Math.Round((s - h * 3600) / 60); if (m >= 60) { h++; m = 0; } return Lang.F("window.short_hm", "{h:0}h {m:0}m", ("h", h), ("m", m)); }
        double d = Math.Floor(s / 86400), hours = Math.Round((s - d * 86400) / 3600);
        if (hours >= 24) { d++; hours = 0; }
        return Lang.F("window.short_dh", "{d:0}d {h:0}h", ("d", d), ("h", hours));
    }

    // ---------------------------------------------------------------- will a step find its materials?

    /// <summary>
    /// Steps that may run short of a material this round, with the line to show: the steps still to come, in order, from
    /// what the bank holds now. Only what can be counted is judged: a crafting step with a known number of creations;
    /// anything a step with no plain end (or another lane, a sale of unknown size, an equip, a "go to") changes is not
    /// judged at all, so a warning is never a guess (Codex and Gemini).
    /// </summary>
    public static Dictionary<Step, string> Shortages()
    {
        var found = new Dictionary<Step, string>();
        Game? game = s_game;
        if (game == null || Steps.Count == 0) return found;
        try
        {
            foreach (int lane in Steps.Select(LaneOf).Distinct())
                ShortagesIn(game, lane, found);
        }
        catch (Exception e) { Trace("shortages: " + e.Message); }
        return found;
    }

    static void ShortagesIn(Game game, int lane, Dictionary<Step, string> found)
    {
        var stock = new Dictionary<string, double>();
        var unsure = new HashSet<string>();
        // What other lanes make or use runs beside this one: none of it is judged here.
        bool anything = false;   // a step that may bring in anything at all (a fight's drops, thieving): nothing is judged after it
        foreach (Step other in Steps.Where(s => LaneOf(s) != lane && !s.IsInstant))
        {
            if (MakerFor(game, other) is not { } om) { anything = true; continue; }
            foreach (Item made in s_makes.GetValueOrDefault(other.Entity + "|" + other.TargetId) ?? new List<Item>()) unsure.Add(made.Id);
            foreach (string id in UsedBy(other, om)) unsure.Add(id);
        }
        // what a step uses up: a hunt its own trap and bait (its maker's trap is any one), anything else its costs
        IEnumerable<string> UsedBy(Step s, Maker m) => s.Entity == HuntingId && Targets.Find(game, s.Entity) is { } hunt
            ? Targets.Ingredients(hunt, s.Target) : m.Costs.Select(c => c.Item.Id);
        double Have(string id) => stock.TryGetValue(id, out double n) ? n : ItemOf(game, id) is { } item ? Bank(game)?.Inventory.GetQuantity(item) ?? 0 : 0;
        // An "only if" by its turn: as far as the forecast knows (a level or the wallet as it is now); unknown when it reads an item not judged.
        bool? WouldHold(Goal c)
        {
            if (IfReadsNow(c.Until)) return IfHolds(game, c);
            if (unsure.Contains(c.Subject) || IfIsRelative(c.Until) && unsure.Contains(c.Than ?? "")) return null;
            return Holds(c.Until, Have(c.Subject), IfIsRelative(c.Until) ? Have(c.Than ?? "") : c.Amount);
        }

        // (0.25.0, Gemini) A step that runs now comes first, also when a step was put above it ("Add at the top", a move):
        // it finishes before that one starts, so what it makes counts for it. (OrderBy keeps the list order otherwise.)
        // Not in a paused queue: Start then goes through the list from the top again (Gemini, round 2).
        bool running = Running;
        foreach (Step step in Steps.Where(s => LaneOf(s) == lane).OrderBy(s => running && s.Run == RunState.Running ? 0 : 1))
        {
            if (anything) return;
            if (step.Run == RunState.Done) continue;
            if (step.IsSwitch) return;   // the queue goes on with another one: nothing after it is this queue's
            bool? taken = step.If is { } condition && !step.Ran ? WouldHold(condition) : true;
            if (taken == false) continue;   // (not taken by its turn)
            if (step.IsSell)
            {
                if (step.Amount >= 0) stock[step.TargetId] = Math.Min(Have(step.TargetId), step.Amount);
                continue;
            }
            if (step.IsEquip || step.IsUnequip) { unsure.Add(step.TargetId); continue; }
            Maker? m = MakerFor(game, step);
            if (m == null) { anything = true; continue; }
            string product = m.Product.Id;
            foreach (Item made in s_makes.GetValueOrDefault(step.Entity + "|" + step.TargetId) ?? new List<Item>())
                if (made.Id != product) unsure.Add(made.Id);   // (a spot's other fish, side products: amounts not known)
            // Not judged: an "only if" that may or may not hold, the anvil's way of making (no product), hunts (any trap will do).
            double? creations = step.HasOthers || taken == null || !string.IsNullOrEmpty(step.Mode) || step.Entity == HuntingId ? null : step.Until switch
            {
                Until.Item when step.Subject == product => Math.Ceiling(Math.Max(0, step.Amount - (step.Ran ? Counted(game, step) : Have(product))) / m.PerAction),
                Until.Made when step.Subject == product => Math.Ceiling(Math.Max(0, step.Amount - Made(step, step)) / m.PerAction),
                Until.Times when m.Costs.Count > 0 => Math.Max(0, step.Amount - Times(step, step)),
                _ => null,
            };
            if (creations is not { } n)
            {
                // No plain end: what it makes and uses is not judged from here on (a hunt: also its own trap and bait).
                unsure.Add(product);
                foreach (string id in UsedBy(step, m)) unsure.Add(id);
                continue;
            }
            double possible = n;
            string? warning = null;
            foreach ((Item item, int quantity) in m.Costs)
            {
                if (unsure.Contains(item.Id)) continue;
                double need = n * quantity * (1 - m.Preservation), have = Have(item.Id);
                // (one batch needs the whole cost however lucky the preservation is)
                if ((have + 0.5 < need || n >= 1 && have < quantity) && warning == null)
                    warning = Lang.F("queue.may_run_short", "may run short of {item}: ~{need:N0} needed, ~{have:N0} by then",
                        ("item", item.DisplayName.GetPluralText(2)), ("need", Math.Max(quantity, Math.Ceiling(need))), ("have", Math.Floor(have)));
                possible = Math.Min(possible, quantity <= 0 ? n : have / (quantity * (1 - m.Preservation)));
            }
            if (warning != null) found[step] = warning;
            foreach ((Item item, int quantity) in m.Costs)
                if (!unsure.Contains(item.Id)) stock[item.Id] = Math.Max(0, Have(item.Id) - Math.Max(0, possible) * quantity * (1 - m.Preservation));
            if (!unsure.Contains(product)) stock[product] = Have(product) + Math.Max(0, possible) * m.PerAction;
        }
    }
}
