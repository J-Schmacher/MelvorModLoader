using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using GamesByMalcs.Melvor2.Components.Actions;
using GamesByMalcs.Melvor2.Components.CombatAreas;
using GamesByMalcs.Melvor2.Data.Items;
using GamesByMalcs.Melvor2.Data.Recipes;
using GamesByMalcs.Melvor2.Entities.Agility;
using GamesByMalcs.Melvor2.Entities.Combat;
using GamesByMalcs.Melvor2.Entities.Herblore;
using GamesByMalcs.Melvor2.Entities.Hunting;
using GamesByMalcs.Melvor2.Entities.Thieving;

namespace Multitask;

/// <summary>
/// Four skills work through a longer piece of work in steps, and the game throws those steps away whenever their action
/// stops: a heist's stage (Thieving), a hunt's survey, tracks and tracking steps (Hunting), how far a potion has got
/// (Herblore: preparing, heating, stirring, bottling) and the obstacle an Agility course has reached. The game stops every
/// running action when another one starts, so each new action used to reset them while Multitask kept them running
/// (reported on Nexus: "Finished steps get lost"). Agility also takes the course's entry fee again on every start.
///
/// The progress is noted each time it moves (right after the game's own step, and after a start), and when Multitask starts
/// the same heist, hunt, potion or course path again it is put back where it was, and the course's entry fee is not taken a
/// second time. A start by the player is the game's own: nothing is put back then, as without Multitask.
/// </summary>
public static class Progress
{
    abstract record Note(string Target);
    sealed record Heist(string Target, int Stage) : Note(Target);
    sealed record Potion(string Target, HerbloreRecipeState State, int Bottles) : Note(Target);
    sealed record Hunt(string Target, int Tracks, int Step, int Required, HuntState State, HuntingAnimalSpecies? Species, bool SpeciesSet,
        int TrapFails, string Trap, bool Bait, bool FailedOnce, int SurveyFails) : Note(Target);
    /// <summary>An Agility run: the course, its path, the obstacle reached, every obstacle's mark and the run's time so far.</summary>
    sealed record Run(string Target, string Path, int Obstacle, AgilityObstacleStatus[] Marks, ulong Ticks) : Note(Target);
    /// <summary>A dungeon (0.7.2, reported on Nexus): the dungeon and how many of its monsters have come (the one being fought included).</summary>
    sealed record DungeonRun(string Target, int Progress) : Note(Target);

    /// <summary>
    /// Set up just before Multitask starts an Agility run again, given back right after the start (Dispose): the course's
    /// entry fee is set aside for that moment, so a run that was paid for is not charged again (the game charges on every
    /// start). It also remembers how many courses were finished before, to tell when the start itself finished one.
    /// </summary>
    public sealed class Hold : IDisposable
    {
        internal AgilityCourse? Course;
        internal RecipeIngredients? Fee;
        internal int Laps;
        public void Dispose()
        {
            if (Course == null || Fee == null) return;
            try { SetEntryCost(Course, Fee); }
            catch (Exception e) { Log("Multitask: the Agility entry fee could not be put back: " + e.Message); }
            Course = null;
        }
    }

    static readonly Dictionary<string, Note> s_notes = new();
    static readonly Dictionary<string, int> s_laps = new();
    static readonly ConditionalWeakTable<ActionComponent, object> s_watched = new();

    /// <summary>True while Multitask starts an action again: the game's own reset in that start is not a step to note.</summary>
    internal static bool Restarting;

    // the game keeps these setters to itself; going through them lets its views hear of the change
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_BottlesRemaining")] static extern void SetBottles(ActiveHerbloreRecipe r, int value);
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_Tracks")] static extern void SetTracks(ActiveHuntingAnimal a, int value);
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_CurrentStep")] static extern void SetStep(ActiveHuntingAnimal a, int value);
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_RequiredSteps")] static extern void SetRequired(ActiveHuntingAnimal a, int value);
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_State")] static extern void SetHuntState(ActiveHuntingAnimal a, HuntState value);
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_CurrentSpecies")] static extern void SetSpecies(ActiveHuntingAnimal a, HuntingAnimalSpecies? value);
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_SpeciesSet")] static extern void SetSpeciesSet(ActiveHuntingAnimal a, bool value);
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_TrapFailCount")] static extern void SetTrapFails(ActiveHuntingAnimal a, int value);
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_BaitConsumed")] static extern void SetBait(ActiveHuntingAnimal a, bool value);
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_FailedOnce")] static extern void SetFailedOnce(ActiveHuntingAnimal a, bool value);
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "AddOrUpdateFailBonus")] static extern void AddFailBonus(ActiveHuntingAnimal a, Item trap);
    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_surveyFails")] static extern ref int SurveyFails(ActiveHuntingAnimal a);
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_CurrentObstacleIndex")] static extern void SetObstacle(ActiveAgilityCoursePath p, int value);
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "get_CurrentTick")] static extern ulong GetTicks(ActiveAgilityCoursePath p);
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_CurrentTick")] static extern void SetTicks(ActiveAgilityCoursePath p, ulong value);
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_EntryCost")] static extern void SetEntryCost(AgilityCourse c, RecipeIngredients? value);
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_CurrentProgress")] static extern void SetDungeonProgress(CombatAreasComponent c, int value);
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "CleanupSpawning")] static extern void CleanupSpawning(CombatActionComponent c);
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "StartSpawning")] static extern void StartSpawning(CombatActionComponent c);

    public static Action<string> Log { get; set; } = _ => { };

    /// <summary>A new character: what was noted belongs to the one before.</summary>
    public static void Clear() { lock (s_notes) { s_notes.Clear(); s_laps.Clear(); } }

    static int Laps(ActionComponent action) { lock (s_notes) return s_laps.GetValueOrDefault(action.Entity.Id); }

    /// <summary>The action left Multitask's list: nothing of it is put back any more.</summary>
    public static void Forget(string entity) { lock (s_notes) s_notes.Remove(entity); }

    /// <summary>Notes the progress of a stepped action each time the game moves it on, and when it starts.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]   // (never inside Slots.Bind: a game build where these differ fails here, 0.7.4)
    public static void Watch(ActionComponent action)
    {
        if (action is not (ThievingActionComponent or HerbloreActionComponent or HuntingActionComponent or AgilityActionComponent or CombatActionComponent)) return;
        if (s_watched.TryGetValue(action, out _)) return;
        // A dungeon: noted each time its next monster comes (0.7.2). The game unselects the dungeon when the fight stops
        // (its count goes back to 0): that is not noted, the action has stopped by then.
        if (action is CombatActionComponent && action.Entity is CombatEntity fighter)
        {
            fighter.Areas.CurrentProgressChanged += (_, _) => Take(action);
            s_watched.Add(action, fighter);
            Take(action);
            return;
        }
        // After the game's own step (added after its handler, so it runs after it). When that step ended the action
        // (the last trap, the last herb, a full bank, a death), the heist, hunt or potion is over: nothing to put back.
        EventHandler moved = (_, _) =>
        {
            if (action.IsStarted) Take(action);
            else Forget(action.Entity.Id);
        };
        if (action.ActionTimer != null) action.ActionTimer.Fired += moved;
        action.Started += (_, _) => Take(action);
        // another heist, animal or potion chosen while it runs: a fresh one, noted as such
        switch (action)
        {
            case ThievingActionComponent t: t.CurrentRecipeChanged += (_, _) => Take(action); break;
            case HerbloreActionComponent h: h.CreatingRecipeChanged += (_, _) => Take(action); break;
            case HuntingActionComponent u: u.CurrentAnimalChanged += (_, _) => Take(action); break;
            // a path goes active once its entry fee is paid: a start, or another path chosen while the course runs
            case AgilityActionComponent g:
                foreach (ActiveAgilityCourse course in g.Courses.Values)
                    foreach (ActiveAgilityCoursePath path in course.ActivePaths.Values)
                        path.IsActiveChanged += (_, e) => { if (e.NewValue) Take(action); };
                string id = action.Entity.Id;
                g.CourseCompleted += (_, _) => { lock (s_notes) s_laps[id] = s_laps.GetValueOrDefault(id) + 1; };
                // the player picked another course or path: the old run is over, even if the new one cannot start
                g.CurrentPathChanged += (_, e) =>
                {
                    if (Restarting || e.NewValue is not { } now) return;
                    try { PathChanged(id, now); }
                    catch (Exception) { }   // (never into the game's own event)
                };
                break;
        }
        s_watched.Add(action, moved);
        Take(action);   // running already (a character just opened): what it has reached so far
    }

    /// <summary>Another course or path chosen: a noted run of another one is over (a method of its own, 0.7.4).</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void PathChanged(string id, ActiveAgilityCoursePath now)
    {
        lock (s_notes)
            if (s_notes.TryGetValue(id, out Note? n) && n is Run r && (r.Target != now.Course.Course.Id || r.Path != now.Path.Id))
                s_notes.Remove(id);
    }

    static volatile bool s_readMissing;

    static void Take(ActionComponent action)
    {
        if (!action.IsStarted || Restarting || s_readMissing) return;
        try
        {
            Note? note = Read(action);
            // (the offline catch-up runs the game's steps on a thread of its own)
            if (note != null) lock (s_notes) s_notes[action.Entity.Id] = note;
        }
        // (a game build that differs from the one Multitask was made for: told once, not on every step, 0.7.4)
        catch (Exception e) when (e is MemberAccessException or TypeLoadException)
        {
            if (s_readMissing) return;
            s_readMissing = true;
            Log("Multitask: this game build is not the one it was made for, so the progress of a heist, hunt, potion, course or dungeon is not kept (" + e.Message + ")");
        }
        catch (Exception e) { Log("Multitask: the progress of " + action.Entity.Id + " could not be noted: " + e.Message); }
    }

    /// <summary>
    /// What a stepped action has reached. A method of its own: on a game build where one of these members differs, .NET
    /// refuses only this method, inside <see cref="Take"/>'s catch (0.7.4; before, it ran up into the game's own events).
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    static Note? Read(ActionComponent action) => action switch
    {
        ThievingActionComponent { CurrentRecipe: { } r } => new Heist(r.Recipe.Id, r.CurrentStage),
        HerbloreActionComponent { CreatingRecipe: { } p } => new Potion(p.Recipe.Id, p.State, p.BottlesRemaining),
        HuntingActionComponent { CurrentAnimal: { } a } => new Hunt(a.Animal.Id, a.Tracks, a.CurrentStep, a.RequiredSteps, a.State,
            a.CurrentSpecies, a.SpeciesSet, a.TrapFailCount, a.SelectedTrap?.Id ?? "", a.BaitConsumed, a.FailedOnce, SurveyFails(a)),
        // only a path that has started (its fee paid); before that there is no run to keep
        AgilityActionComponent { CurrentPath: { IsActive: true } p } => new Run(p.Course.Course.Id, p.Path.Id, p.CurrentObstacleIndex,
            p.Obstacles.Select(o => o.Status).ToArray(), GetTicks(p)),
        CombatActionComponent when action.Entity is CombatEntity { Areas: { CurrentArea.Area: Dungeon d, CurrentProgress: > 0 } areas }
            => new DungeonRun(d.Id, areas.CurrentProgress),
        _ => null,
    };

    /// <summary>
    /// Just before Multitask starts an action again: for an Agility run that was paid for and will be put back, the course's
    /// entry fee is set aside until the returned hold is disposed (right after the start). Null for anything else.
    /// Without this the game would take the fee a second time, and a run started with the last tickets could not go on.
    /// </summary>
    public static Hold? Before(ActionComponent action)
    {
        if (action is not AgilityActionComponent agility) return null;
        Note? note;
        int laps;
        lock (s_notes)
        {
            if (!s_notes.TryGetValue(action.Entity.Id, out note)) return null;
            laps = s_laps.GetValueOrDefault(action.Entity.Id);
        }
        if (note is not Run run) return null;
        var hold = new Hold { Laps = laps };
        try { SetFeeAside(agility, run, hold); }
        catch (Exception e) { Log("Multitask: the Agility entry fee could not be set aside: " + e.Message); hold.Dispose(); }
        return hold;
    }

    /// <summary>(a method of its own, so a game build where these differ fails inside <see cref="Before"/>'s catch, 0.7.4)</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void SetFeeAside(AgilityActionComponent agility, Run run, Hold hold)
    {
        AgilityCourse? course = agility.Courses.Values.FirstOrDefault(c => c.Course.Id == run.Target)?.Course;
        if (course?.EntryCost is not { } fee) return;
        SetEntryCost(course, null);   // (first: when this fails, the hold has nothing to give back)
        hold.Course = course;
        hold.Fee = fee;
    }

    /// <summary>
    /// Multitask has just started an action again: the heist, hunt, potion or Agility run it was busy with goes on from where
    /// it was (only the same one). Returns what was put back, for the window ("" when nothing).
    /// </summary>
    public static string PutBack(ActionComponent action, Hold? before = null)
    {
        Note? note;
        lock (s_notes) if (!s_notes.TryGetValue(action.Entity.Id, out note)) return "";
        string told;
        try { told = Restore(action, note, before); }
        catch (Exception e) { Log("Multitask: the progress of " + action.Entity.Id + " could not be put back: " + e.Message); told = ""; }
        Take(action);
        return told;
    }

    /// <summary>(a method of its own, so a game build where these members differ fails inside <see cref="PutBack"/>'s catch, 0.7.4)</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    static string Restore(ActionComponent action, Note note, Hold? before)
    {
        string told = "";
        switch (action)
        {
            case ThievingActionComponent { CurrentRecipe: { } r } when note is Heist h && r.Recipe.Id == h.Target && h.Stage > r.CurrentStage:
                r.CurrentStage = h.Stage;
                told = $"heist stage {h.Stage}";
                break;
            case HerbloreActionComponent herblore when herblore.CreatingRecipe is { } p && note is Potion pot && p.Recipe.Id == pot.Target
                                                      && pot.State != HerbloreRecipeState.Idle
                                                      && (pot.State != p.State || pot.Bottles != p.BottlesRemaining):
                SetBottles(p, pot.Bottles);
                p.State = pot.State;
                herblore.ActionTimer?.StartWithInterval(herblore.GetIntervalForRecipeState(p));
                told = pot.State.ToString().ToLowerInvariant();
                break;
            case HuntingActionComponent hunting when hunting.CurrentAnimal is { } a && note is Hunt n && a.Animal.Id == n.Target
                                                    && (n.State is HuntState.Tracking or HuntState.Trapping || n.SurveyFails > 0):
                SetSpecies(a, n.Species);
                SetSpeciesSet(a, n.SpeciesSet);
                SetRequired(a, n.Required);
                SetStep(a, n.Step);
                SetTracks(a, n.Tracks);
                SurveyFails(a) = n.SurveyFails;
                SetBait(a, n.Bait);
                SetFailedOnce(a, n.FailedOnce);
                if (n.TrapFails > 0 && !a.TraplessEnabled && a.SelectedTrap != null && a.SelectedTrap.Id == n.Trap)
                {
                    SetTrapFails(a, n.TrapFails);
                    AddFailBonus(a, a.SelectedTrap);
                }
                SetHuntState(a, n.State);
                hunting.ActionTimer?.StartWithInterval(a.GetNextInterval());
                told = n.State == HuntState.Surveying ? "survey" : $"{n.State.ToString().ToLowerInvariant()} {n.Step}/{n.Required}";
                break;
            // The same course and path (another path chosen meanwhile is a new run, paid for by the player). The game's
            // start runs through obstacles that have a shortcut at once; when that already reached the noted obstacle or
            // finished the course (a skipped obstacle can do that), the game's own result stands: no reward twice.
            case AgilityActionComponent agility when before != null && agility.CurrentPath is { IsActive: true } p && note is Run n
                                                     && p.Course.Course.Id == n.Target && p.Path.Id == n.Path
                                                     && n.Marks.Length == p.Obstacles.Count && n.Obstacle >= 0 && n.Obstacle < p.Obstacles.Count
                                                     && p.CurrentObstacleIndex < n.Obstacle && Laps(action) == before.Laps:
                SetObstacle(p, n.Obstacle);
                for (int i = 0; i < n.Marks.Length; i++) p.Obstacles[i].Status = n.Marks[i];
                SetTicks(p, n.Ticks);
                agility.ActionTimer?.StartWithInterval(p.CurrentObstacle.Stats.Interval.Value);
                told = $"obstacle {n.Obstacle + 1} of {p.Obstacles.Count}";
                break;
            // The same dungeon, just started again by Multitask: the game began it at its first monster (still coming in,
            // not fighting yet). That one goes, and the monster the run had reached comes instead (its health full again).
            case CombatActionComponent fight when note is DungeonRun n && fight.Entity is CombatEntity { Areas: var areas }
                                                  && areas.CurrentArea?.Area.Id == n.Target && areas.CurrentProgress <= 1
                                                  && n.Progress > 1 && n.Progress <= areas.MaxProgress && fight.State == CombatActionState.Spawning:
                CleanupSpawning(fight);
                SetDungeonProgress(areas, n.Progress - 1);
                StartSpawning(fight);
                told = $"dungeon monster {n.Progress} of {areas.MaxProgress}";
                break;
        }
        return told;
    }
}
