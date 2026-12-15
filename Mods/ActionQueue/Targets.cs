using System;
using System.Collections.Generic;
using System.Linq;
using GamesByMalcs.Melvor2;
using GamesByMalcs.Melvor2.Components.Actions;
using GamesByMalcs.Melvor2.Components.ArtisanAction;
using GamesByMalcs.Melvor2.Components.CategorizedCraftingAction;
using GamesByMalcs.Melvor2.Components.CombatAreas;
using GamesByMalcs.Melvor2.Components.CraftingAction;
using GamesByMalcs.Melvor2.Components.SlayerTasks;
using GamesByMalcs.Melvor2.Conditions;
using GamesByMalcs.Melvor2.Data;
using GamesByMalcs.Melvor2.Data.Items;
using GamesByMalcs.Melvor2.Data.Recipes;
using GamesByMalcs.Melvor2.Entities;
using GamesByMalcs.Melvor2.Entities.Agility;
using GamesByMalcs.Melvor2.Entities.Astrology;
using GamesByMalcs.Melvor2.Entities.Combat;
using GamesByMalcs.Melvor2.Entities.Cooking;
using GamesByMalcs.Melvor2.Entities.Firemaking;
using GamesByMalcs.Melvor2.Entities.Fishing;
using GamesByMalcs.Melvor2.Entities.Herblore;
using GamesByMalcs.Melvor2.Entities.Hunting;
using GamesByMalcs.Melvor2.Entities.Mining;
using GamesByMalcs.Melvor2.Entities.Slayer;
using GamesByMalcs.Melvor2.Entities.Thieving;
using GamesByMalcs.Melvor2.Entities.Woodcutting;

namespace ActionQueue;

/// <summary>One thing a skill can do: a tree, a rock, a recipe, a monster... Extra is only used by combat (its area).</summary>
public sealed record Target(string Id, string Name, string Extra = "")
{
    /// <summary>A hunt's trap: null for the one the game has chosen (or one the bank holds), "" for none (hunting
    /// without a trap), else the id of the one trap to use.</summary>
    public string? Trap { get; init; }
    /// <summary>A hunt's bait: null as the game has it set, true to use the animal's bait, false not to.</summary>
    public bool? Bait { get; init; }
}

/// <summary>
/// Every skill starts its work in its own way. This class knows, for each kind of action, what can be chosen,
/// what is being done right now, and how to start one particular thing - always through the game's own
/// "select" call and only when the game's own requirements for it are met.
/// </summary>
public static class Targets
{
    /// <summary>
    /// The words of this file (0.14.0). Action Queue gives them its language (Lang.F); Multitask and Phone
    /// Screen, which build this file too, keep the English. A text is a whole sentence with named places: {item}, {amount:N0}.
    /// </summary>
    public static Func<string, string, (string Name, object? Value)[], string> Say = English;

    internal static string W(string id, string en, params (string Name, object? Value)[] args) => Say(id, en, args);

    /// <summary>Where a line for the mod's log goes (0.24.1): a check of the game's own that this game build does not have.</summary>
    public static Action<string> Log { get; set; } = _ => { };

    static readonly HashSet<string> s_missing = new();
    static volatile bool s_checksMissing, s_basicMissing;

    /// <summary>
    /// A game build other than the one these mods were built against (an older one, or one from another store) may lack
    /// a method or property they use, or have it changed. .NET then refuses the whole method that uses it, the first time
    /// it runs ("Method not found"), so every check of every skill failed and the mod stopped (0.24.1, Bleiu on Nexus).
    /// Such uses are kept in small methods of their own, called through these.
    /// </summary>
    static bool GameDiffers(Exception e) => e is MemberAccessException or TypeLoadException;   // (MissingMethodException is one)

    /// <summary>One of the game's own checks: left out (true) when this game build does not have it; the rest still holds.</summary>
    static bool GameAllows<T>(string check, Func<T, bool> allows, T arg)
    {
        lock (s_missing) if (s_missing.Contains(check)) return true;
        try { return allows(arg); }
        catch (Exception e) when (GameDiffers(e)) { LeftOut(check, e); return true; }
    }

    static void LeftOut(string check, Exception e)
    {
        lock (s_missing) if (!s_missing.Add(check)) return;
        Log($"This game build is not the one this mod was made for, so {check} is left out ({e.Message})");
    }

    static string English(string id, string en, (string Name, object? Value)[] args)
    {
        if (args.Length == 0) return en;
        return System.Text.RegularExpressions.Regex.Replace(en, @"\{([A-Za-z_][A-Za-z0-9_]*)(:[^{}]*)?\}", m =>
        {
            foreach ((string Name, object? Value) a in args)
                if (a.Name == m.Groups[1].Value)
                    return a.Value is IFormattable f && m.Groups[2].Success ? f.ToString(m.Groups[2].Value[1..], null) : a.Value?.ToString() ?? "";
            return m.Value;
        });
    }

    public const string Dungeon = "dungeon";
    /// <summary>A combat target that is not one fixed monster but "whatever this slayer master's task is".</summary>
    public const string Slayer = "slayer";

    static SlayerEntity? s_slayer;

    static ActiveSlayerMaster? Master(string masterId) =>
        s_slayer?.Tasks.ActiveMasters.FirstOrDefault(m => m.Key.Id == masterId).Value;

    /// <summary>The skills (and combat) the queue can drive, in the game's own order.</summary>
    public static List<(GameEntity Entity, ActionComponent Action)> Skills(Game game)
    {
        var list = new List<(GameEntity, ActionComponent)>();
        s_slayer = game.Entities.TryGetObjectById("MelvorBase:Slayer", out GameEntity? slayer) ? slayer as SlayerEntity : null;
        foreach (GameEntity entity in game.Entities.GetAllObjects())
            foreach (ActionComponent action in entity.Components.Values.OfType<ActionComponent>())
                if (Supported(action)) { list.Add((entity, action)); break; }
        return list;
    }

    public static ActionComponent? Find(Game game, string entityId) =>
        Skills(game).FirstOrDefault(s => s.Entity.Id == entityId).Action;

    static bool Supported(ActionComponent a) => a is WoodcuttingActionComponent or MiningActionComponent or FishingActionComponent
        or ArtisanActionComponent or CookingActionComponent or FiremakingActionComponent or HerbloreActionComponent
        or ThievingActionComponent or AgilityActionComponent or AstrologyActionComponent or HuntingActionComponent or CombatActionComponent;

    static Target Of(IDescribedObject thing) => new(thing.Id, thing.DisplayName.Text);

    // ---------------------------------------------------------------- what can be chosen

    public static List<Target> All(ActionComponent action) => action switch
    {
        WoodcuttingActionComponent c => c.Trees.Keys.Select(Of).ToList(),
        MiningActionComponent c => c.Rocks.Keys.Select(Of).ToList(),
        FishingActionComponent c => c.Locations.Values.SelectMany(l => l.Recipes).Select(r => Of(r.Recipe)).ToList(),
        ArtisanActionComponent c => Recipes(c),
        CookingActionComponent c => Recipes(c),
        FiremakingActionComponent c => Recipes(c),
        HerbloreActionComponent c => Recipes(c),
        ThievingActionComponent c => c.ActiveRecipes.Keys.Select(Of).ToList(),
        AgilityActionComponent c => c.Courses.Keys.Select(Of).ToList(),
        AstrologyActionComponent c => c.ActiveConstellations.Keys.Select(Of).ToList(),
        HuntingActionComponent c => c.Locations.Values.SelectMany(l => l.Animals).Select(a => Of(a.Animal)).ToList(),
        CombatActionComponent c => CombatTargets(c),
        _ => new List<Target>(),
    };

    static List<Target> Recipes<TRecipe, TActive>(CraftingActionComponent<TRecipe, TActive> c)
        where TRecipe : class, ICraftingRecipe, INamespacedDataClass<TRecipe> where TActive : class, IActiveCraftingRecipe =>
        c.ActiveRecipes.Keys.Select(r => new Target(r.Id, r.DisplayName.Text)).ToList();

    static List<Target> CombatTargets(CombatActionComponent c)
    {
        var list = new List<Target>();
        if (c.Entity is not CombatEntity combat) return list;
        if (s_slayer != null)
            list.AddRange(s_slayer.Tasks.ActiveMasters.Keys.Select(m => new Target(m.Id, $"Slayer tasks of {m.DisplayName.Text}  (follows the task)", Slayer)));
        foreach (BaseCombatArea area in combat.Areas.ActiveAreas.Keys)
        {
            if (area is CombatArea normal)
                list.AddRange(normal.Enemies.Select(e => new Target(e.Id, $"{e.DisplayName.Text}  ({area.DisplayName.Text})", area.Id)));
            else if (area is Dungeon dungeon)
                list.Add(new Target(dungeon.Id, $"Dungeon: {dungeon.DisplayName.Text}", Dungeon));
        }
        return list;
    }

    // ---------------------------------------------------------------- what it makes

    /// <summary>
    /// The item this target mainly produces (the log, the ore, the bar, the most common fish...), or null when
    /// there is no single product (combat, thieving, agility, astrology). Used to fill in "until I own N of".
    /// </summary>
    public static Item? Product(ActionComponent action, Target target) => action switch
    {
        WoodcuttingActionComponent c => c.Trees.Keys.FirstOrDefault(r => r.Id == target.Id)?.Product.Item,
        MiningActionComponent c => c.Rocks.Keys.FirstOrDefault(r => r.Id == target.Id)?.Product.Item,
        FishingActionComponent c => c.Locations.Values.SelectMany(l => l.Recipes).FirstOrDefault(r => r.Recipe.Id == target.Id)
            ?.Recipe.RandomProducts.Items.MaxBy(p => p.Weight)?.Item,
        ArtisanActionComponent c => RecipeProduct(c, target.Id),
        CookingActionComponent c => RecipeProduct(c, target.Id),
        FiremakingActionComponent c => RecipeProduct(c, target.Id),
        HerbloreActionComponent c => RecipeProduct(c, target.Id),
        HuntingActionComponent c => c.Locations.Values.SelectMany(l => l.Animals).FirstOrDefault(a => a.Animal.Id == target.Id)
            ?.Animal.Products.FirstOrDefault()?.Item,
        _ => null,
    };

    static Item? RecipeProduct<TRecipe, TActive>(CraftingActionComponent<TRecipe, TActive> c, string id)
        where TRecipe : class, ICraftingRecipe, INamespacedDataClass<TRecipe> where TActive : class, IActiveCraftingRecipe
    {
        TActive? recipe = c.ActiveRecipes.FirstOrDefault(r => r.Key.Id == id).Value;
        if (recipe == null) return null;
        return recipe.Stats.Product?.Value.Item ?? recipe.Stats.Products?.Values.FirstOrDefault()?.Value.Item;
    }

    // ---------------------------------------------------------------- what is being done now

    public static Target? Current(ActionComponent action)
    {
        if (!action.IsStarted) return null;
        IDescribedObject? thing = action switch
        {
            WoodcuttingActionComponent c => c.CuttingTree?.Recipe,
            MiningActionComponent c => c.CurrentRock?.Recipe,
            FishingActionComponent c => c.CurrentRecipe?.Recipe,
            ArtisanActionComponent c => c.CreatingRecipe?.Recipe,
            CookingActionComponent c => c.CreatingRecipe?.Recipe,
            FiremakingActionComponent c => c.CreatingRecipe?.Recipe,
            HerbloreActionComponent c => c.CreatingRecipe?.Recipe,
            ThievingActionComponent c => c.CurrentRecipe == null ? null : c.ActiveRecipes.FirstOrDefault(r => r.Value == c.CurrentRecipe).Key,
            AgilityActionComponent c => c.CurrentCourse?.Course,
            AstrologyActionComponent c => c.StudiedConstellation?.Constellation,
            HuntingActionComponent c => c.CurrentAnimal?.Animal,
            _ => null,
        };
        if (thing != null) return Of(thing);
        if (action is CombatActionComponent { Entity: CombatEntity combat })
        {
            BaseCombatArea? area = combat.Areas.CurrentArea?.Area;
            if (area is Dungeon dungeon) return new Target(dungeon.Id, $"Dungeon: {dungeon.DisplayName.Text}", Dungeon);
            Enemy? enemy = combat.Areas.SelectedEnemy;
            if (area != null && enemy != null) return new Target(enemy.Id, $"{enemy.DisplayName.Text}  ({area.DisplayName.Text})", area.Id);
        }
        return null;
    }

    /// <summary>
    /// The monster a fight target starts with, when that is known before it starts (0.23.0, for the loadout of each
    /// monster): the master's task for a slayer target, the monster itself for one monster. Null for a dungeon (its
    /// first monster is drawn when it starts) and for a master with no task yet.
    /// </summary>
    public static Enemy? FirstMonster(Game game, Target target)
    {
        if (target.Extra == Slayer) return Master(target.Id)?.CurrentTask;
        if (target.Extra == Dungeon) return null;
        if (!game.Entities.TryGetObjectById("MelvorBase:Combat", out GameEntity? e) || e is not CombatEntity combat) return null;
        return combat.Areas.ActiveAreas.Keys.OfType<CombatArea>().Where(a => a.Id == target.Extra).SelectMany(a => a.Enemies).FirstOrDefault(m => m.Id == target.Id);
    }

    /// <summary>
    /// Every monster the character can be sent to, with the place it is met (0.23.0, the window's "one monster" list):
    /// the monsters a fight target meets first (a slayer master's areas, a dungeon's waves), then the rest, each once.
    /// </summary>
    public static List<(Enemy Monster, string Place, bool Own)> Monsters(Game game, Target? first)
    {
        var list = new List<(Enemy, string, bool)>();
        if (!game.Entities.TryGetObjectById("MelvorBase:Combat", out GameEntity? e) || e is not CombatEntity combat) return list;
        var seen = new HashSet<string>();
        void Add(Enemy monster, string place, bool own) { if (seen.Add(monster.Id)) list.Add((monster, place, own)); }
        var areas = combat.Areas.ActiveAreas.Keys.ToList();
        if (first != null && first.Extra == Slayer && Master(first.Id) is { } master)
            foreach (CombatArea area in master.Data.Areas)
                foreach (Enemy monster in area.Enemies) Add(monster, area.DisplayName.Text, true);
        if (first != null && first.Extra == Dungeon && areas.OfType<Dungeon>().FirstOrDefault(d => d.Id == first.Id) is { } dungeon)
            foreach (DungeonEnemies wave in dungeon.Enemies)
                foreach (WeightedEnemy w in wave.Enemies) Add(w.Enemy, dungeon.DisplayName.Text, true);
        foreach (BaseCombatArea area in areas)
        {
            if (area is CombatArea normal) foreach (Enemy monster in normal.Enemies) Add(monster, area.DisplayName.Text, false);
            else if (area is Dungeon d) foreach (DungeonEnemies wave in d.Enemies) foreach (WeightedEnemy w in wave.Enemies) Add(w.Enemy, area.DisplayName.Text, false);
        }
        return list;
    }

    // ---------------------------------------------------------------- starting one thing

    /// <summary>
    /// Stops whatever is running and starts this target. Returns false, with a reason, when the game does not
    /// allow it right now (level or other requirement not met, materials missing, target no longer exists).
    /// </summary>
    /// <summary>True while <see cref="Start"/> stops everything to start its own target: the stops are not the player's doing.</summary>
    [ThreadStatic] public static bool Starting;

    public static bool Start(Game game, ActionComponent action, Target target, out string problem)
    {
        problem = "";
        if (!Allowed(action, target, out problem)) return false;
        Starting = true;
        try { game.ActionManager.TryStopActive(force: true); }
        finally { Starting = false; }
        Select(action, target);
        if (IsDoing(action, target)) return true;
        problem = target.Extra == Slayer ? Targets.W("targets.slayer_master_has_no_task", "this slayer master has no task to give right now") : Targets.W("targets.could_not_started_materials_missing", "it could not be started (materials missing?)");
        return false;
    }

    [System.Runtime.CompilerServices.UnsafeAccessor(System.Runtime.CompilerServices.UnsafeAccessorKind.Field, Name = "_activeActions")]
    static extern ref List<ActionComponent> RunningList(ActiveActionManager manager);

    /// <summary>
    /// Starts this target next to whatever is running, instead of in place of it. The game stops every running
    /// action when one starts by walking its list of running actions; that list is put aside for the moment of
    /// the start, so the game's own start code runs untouched and stops nothing. Only used when the Multitask
    /// mod has made room for more than one action.
    /// </summary>
    public static bool StartBeside(Game game, ActionComponent action, Target target, out string problem)
    {
        problem = "";
        if (!Allowed(action, target, out problem)) return false;
        // its own skill already on this animal another way (another trap): stopped, since starting beside needs it free
        if (action is HuntingActionComponent && action.IsStarted && IsDoing(action, target) && !action.TryStop()) action.TryStop(force: true);
        List<ActionComponent> running = RunningList(game.ActionManager);
        List<ActionComponent> kept = running.ToList();
        running.Clear();
        try { Select(action, target); }
        finally
        {
            int at = 0;
            foreach (ActionComponent other in kept)
                if (other.IsStarted && !running.Contains(other)) running.Insert(at++, other);
        }
        if (IsDoing(action, target)) return true;
        problem = target.Extra == Slayer ? Targets.W("targets.slayer_master_has_no_task", "this slayer master has no task to give right now") : Targets.W("targets.could_not_started_materials_missing", "it could not be started (materials missing?)");
        return false;
    }

    /// <summary>True while the action is running and working on this target (a slayer target: on its master's current task).</summary>
    public static bool IsDoing(ActionComponent action, Target target)
    {
        Target? now = Current(action);
        if (now == null) return false;
        return target.Extra == Slayer ? Master(target.Id)?.CurrentTask?.Id == now.Id : now.Id == target.Id;
    }

    // ---------------------------------------------------------------- living beside the Multitask mod

    /// <summary>
    /// The Multitask mod keeps extra actions running beside the main one. It writes the skills it is holding
    /// right now ("id|id") under this name on the scene root, so the two mods need not know each other.
    /// </summary>
    public const string HeldMeta = "MultitaskHeld";

    /// <summary>The Action Queue writes the skill of the step it is running under this name ("" when it runs nothing).</summary>
    public const string DrivingMeta = "ActionQueueDriving";

    // ---- the notes on the scene root, also from the game's own thread
    // While the game computes offline progress (on a thread of its own) the queue may still run, but the scene tree
    // must not be touched from there: a note read there comes from what was last seen on the main thread, and a
    // note written there waits until the main thread is back.
    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string?> s_metaSeen = new();
    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string> s_metaPending = new();

    public static bool OnMainThread
    {
        get { try { return Godot.OS.GetThreadCallerId() == Godot.OS.GetMainThreadId(); } catch { return false; } }
    }

    /// <summary>A note on the scene root ("" when there is none); off the main thread, the last one seen.</summary>
    static string? ReadMeta(string name)
    {
        if (!OnMainThread) return s_metaPending.TryGetValue(name, out string? waiting) ? waiting : s_metaSeen.GetValueOrDefault(name);
        FlushMeta();
        try
        {
            Godot.Node root = ((Godot.SceneTree)Godot.Engine.GetMainLoop()).Root;
            string? value = root.HasMeta(name) ? root.GetMeta(name).AsString() : null;
            s_metaSeen[name] = value;
            return value;
        }
        catch { return s_metaSeen.GetValueOrDefault(name); }
    }

    static void WriteMeta(string name, string value)
    {
        s_metaSeen[name] = value;
        if (!OnMainThread) { s_metaPending[name] = value; return; }
        s_metaPending.TryRemove(name, out _);
        try { ((Godot.SceneTree)Godot.Engine.GetMainLoop()).Root.SetMeta(name, value); } catch { }
    }

    /// <summary>On the main thread: writes what waited, then reads every note afresh, for the game's own thread to use.</summary>
    public static void PrimeMeta()
    {
        if (!OnMainThread) return;
        FlushMeta();
        foreach (string name in new[] { HeldMeta, DrivingMeta, CapacityMeta, PlayerKeptMeta, LockedMeta }) ReadMeta(name);
    }

    /// <summary>Writes the notes made on the game's own thread (call on the main thread).</summary>
    public static void FlushMeta()
    {
        if (s_metaPending.IsEmpty || !OnMainThread) return;
        foreach (string name in s_metaPending.Keys.ToList())
            if (s_metaPending.TryRemove(name, out string? value))
                try { ((Godot.SceneTree)Godot.Engine.GetMainLoop()).Root.SetMeta(name, value); } catch { }
    }

    public static void PublishDriving(string entityId) => WriteMeta(DrivingMeta, entityId);

    /// <summary>
    /// An action a mod started only to keep the character busy ("id|id"): the first to make room when the player starts
    /// something with Multitask's slots full. The queue's "while idle" action (0.25.1).
    /// </summary>
    public const string StandInMeta = "MultitaskStandIn";

    public static void PublishStandIn(string entityId) => WriteMeta(StandInMeta, entityId);

    /// <summary>The skill the Action Queue is running a step on right now, or "".</summary>
    public static string QueueDriving() => ReadMeta(DrivingMeta) ?? "";

    /// <summary>The Multitask mod writes how many actions may run at once (1 = the plain game) under this name.</summary>
    public const string CapacityMeta = "MultitaskCapacity";

    public static int MultitaskCapacity() => int.TryParse(ReadMeta(CapacityMeta), out int n) ? Math.Clamp(n, 1, MostActions) : 1;

    /// <summary>
    /// Multitask 0.7.0+ writes how many of the player's actions are locked in their slots under this name. They are
    /// part of <see cref="CapacityMeta"/> and of the player's kept actions; the queue runs its lanes only in the rest.
    /// </summary>
    public const string LockedMeta = "MultitaskLocked";

    public static int MultitaskLocked() => int.TryParse(ReadMeta(LockedMeta), out int n) ? Math.Clamp(n, 0, MostActions - 1) : 0;

    /// <summary>The most actions Multitask runs at once: every action the game has (15 skills plus combat).</summary>
    public const int MostActions = 16;

    /// <summary>
    /// The Multitask mod writes the skills of the player's own actions it is keeping under this name: running, or
    /// waiting to be started again ("id|id"). The queue's own steps are not in it. An older Multitask does not write it.
    /// </summary>
    public const string PlayerKeptMeta = "MultitaskPlayerKept";

    /// <summary>The skills of the player's own actions Multitask keeps a slot for, or null when Multitask does not say.</summary>
    public static HashSet<string>? PlayerKept() =>
        ReadMeta(PlayerKeptMeta) is { } kept ? new HashSet<string>(kept.Split('|', StringSplitOptions.RemoveEmptyEntries)) : null;

    public static void PublishPlayerKept(IEnumerable<string> entityIds) => WriteMeta(PlayerKeptMeta, string.Join("|", entityIds));

    static HashSet<string> Held() => new((ReadMeta(HeldMeta) ?? "").Split('|', StringSplitOptions.RemoveEmptyEntries));

    /// <summary>The action the player (or the queue) is doing: the running action that no Multitask slot is holding.</summary>
    public static ActionComponent? Main(Game game)
    {
        HashSet<string> held = Held();
        return game.ActionManager.ActiveActions.LastOrDefault(a => !held.Contains(a.Entity.Id));
    }

    /// <summary>False when a recipe cannot be made right now because ingredients or money are missing. Gathering needs nothing.</summary>
    public static bool HasMaterials(ActionComponent action, Target target) => action switch
    {
        ArtisanActionComponent c => CanCreate(c, target.Id),
        CookingActionComponent c => CanCreate(c, target.Id),
        FiremakingActionComponent c => CanCreate(c, target.Id),
        HerbloreActionComponent c => CanCreate(c, target.Id),
        _ => true,
    };

    /// <summary>How many times a recipe can be made from what the bank holds now; a very large number when it costs no items.</summary>
    public static long Batches(Game game, ActionComponent action, Target target) => action switch
    {
        ArtisanActionComponent c => Batches(game, c, target.Id),
        CookingActionComponent c => Batches(game, c, target.Id),
        FiremakingActionComponent c => Batches(game, c, target.Id),
        HerbloreActionComponent c => Batches(game, c, target.Id),
        HuntingActionComponent c => TrapBatches(c, target),
        _ => long.MaxValue,
    };

    static long Batches<TRecipe, TActive>(Game game, CraftingActionComponent<TRecipe, TActive> c, string id)
        where TRecipe : class, ICraftingRecipe, INamespacedDataClass<TRecipe> where TActive : class, IActiveCraftingRecipe
    {
        TActive? recipe = c.ActiveRecipes.FirstOrDefault(r => r.Key.Id == id).Value;
        if (recipe == null || !c.CanCreateRecipe(recipe)) return 0;
        if (!game.Entities.TryGetObjectById("MelvorBase:Bank", out GameEntity? e) || e is not GamesByMalcs.Melvor2.Entities.Bank.BankEntity bank) return 1;
        long batches = long.MaxValue;
        foreach (var cost in recipe.Stats.ItemCost.Values)
            if (cost.Value.Quantity > 0) batches = Math.Min(batches, bank.Inventory.GetQuantity(cost.Value.Item) / cost.Value.Quantity);
        return Math.Max(1, batches);
    }

    static bool CanCreate<TRecipe, TActive>(CraftingActionComponent<TRecipe, TActive> c, string id)
        where TRecipe : class, ICraftingRecipe, INamespacedDataClass<TRecipe> where TActive : class, IActiveCraftingRecipe
    {
        TActive? recipe = c.ActiveRecipes.FirstOrDefault(r => r.Key.Id == id).Value;
        return recipe != null && c.CanCreateRecipe(recipe);
    }

    /// <summary>
    /// The game's other ways of making a recipe that the player can use now, such as Smithing's Sacrificial Anvil
    /// (the switch under the recipe on the skill's page), as (id, name). Empty for everything else.
    /// </summary>
    public static List<(string Id, string Name)> Modes(ActionComponent action, string recipeId)
    {
        var modes = new List<(string Id, string Name)>();
        if (action is not ArtisanActionComponent c) return modes;
        try { AddModes(c, recipeId, modes); }
        catch (Exception) { }
        return modes;
    }

    /// <summary>(a method of its own, so a game build with other reward modes fails inside <see cref="Modes"/>'s catch, 0.24.1)</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static void AddModes(ArtisanActionComponent c, string recipeId, List<(string Id, string Name)> modes)
    {
        ActiveArtisanRecipe? recipe = c.ActiveRecipes.FirstOrDefault(r => r.Key.Id == recipeId).Value;
        if (recipe == null) return;
        foreach (AlternativeRewardMode mode in c.Config.RewardModes)
            if (mode.ShowAlternativeMode(recipe) && mode.UnlockRequirements.AreMet) modes.Add((mode.Id, mode.DisplayName.Text));
    }

    /// <summary>The id of the other way of making that is switched on for a recipe ("" for the normal way).
    /// For a hunt: the trap chosen for the animal, "" when it is hunted without one.</summary>
    public static string ModeOf(ActionComponent action, string recipeId) => action switch
    {
        ArtisanActionComponent c => c.ActiveRecipes.FirstOrDefault(r => r.Key.Id == recipeId).Value?.CurrentRewardMode?.Id ?? "",
        HuntingActionComponent h => Animal(h, recipeId) is { } animal ? animal.TraplessEnabled ? "" : animal.SelectedTrap?.Id ?? NoTrapChosen : "",
        _ => "",
    };

    /// <summary>Switches a recipe to one of its other ways of making (or back to normal with ""), as the game's switch does.
    /// False when that way does not exist for the recipe or is still locked.</summary>
    public static bool SetMode(ActionComponent action, string recipeId, string modeId)
    {
        if (action is not ArtisanActionComponent c) return modeId == "";
        ActiveArtisanRecipe? recipe = c.ActiveRecipes.FirstOrDefault(r => r.Key.Id == recipeId).Value;
        if (recipe == null) return false;
        AlternativeRewardMode? now = recipe.CurrentRewardMode;
        if ((now?.Id ?? "") == modeId) return true;
        if (modeId == "") { recipe.ToggleRewardMode(now!); return recipe.CurrentRewardMode == null; }
        AlternativeRewardMode? wanted = c.Config.RewardModes.FirstOrDefault(m => m.Id == modeId);
        if (wanted == null || !wanted.ShowAlternativeMode(recipe) || !wanted.UnlockRequirements.AreMet) return false;
        recipe.ToggleRewardMode(wanted);
        return recipe.CurrentRewardMode == wanted;
    }

    /// <summary>The ids of the items a recipe uses up; empty for gathering, thieving, combat...</summary>
    public static HashSet<string> Ingredients(ActionComponent action, Target target) => action switch
    {
        ArtisanActionComponent c => Ingredients(c, target.Id),
        CookingActionComponent c => Ingredients(c, target.Id),
        FiremakingActionComponent c => Ingredients(c, target.Id),
        HerbloreActionComponent c => Ingredients(c, target.Id),
        HuntingActionComponent c => TrapIds(c, target),
        _ => new HashSet<string>(),
    };

    static HashSet<string> Ingredients<TRecipe, TActive>(CraftingActionComponent<TRecipe, TActive> c, string id)
        where TRecipe : class, ICraftingRecipe, INamespacedDataClass<TRecipe> where TActive : class, IActiveCraftingRecipe
    {
        TActive? recipe = c.ActiveRecipes.FirstOrDefault(r => r.Key.Id == id).Value;
        var needs = new HashSet<string>();
        if (recipe != null)
            foreach (var cost in recipe.Stats.ItemCost.Values)
                if (cost.Value.Quantity > 0) needs.Add(cost.Value.Item.Id);
        return needs;
    }

    /// <summary>
    /// The ids of every item a recipe makes (a recipe with several products: all of them), and the groups its recipe
    /// belongs to: its category and subcategory ("Smithing Weapons", "Copper Gear"), the goal categories the game counts
    /// it under, and for a potion its group, potency and class (0.18.0: how the Mastery Guild's tasks name a recipe).
    /// Empty for anything that is not a recipe.
    /// </summary>
    public static (HashSet<string> Products, HashSet<string> Groups) RecipeGroups(ActionComponent action, Target target) => action switch
    {
        ArtisanActionComponent c => RecipeGroups(c, target.Id),
        CookingActionComponent c => RecipeGroups(c, target.Id),
        FiremakingActionComponent c => RecipeGroups(c, target.Id),
        HerbloreActionComponent c => RecipeGroups(c, target.Id),
        _ => (new HashSet<string>(), new HashSet<string>()),
    };

    static readonly string[] s_groupProperties = { "Category", "Subcategory", "GoalCategories", "PotionGroup", "Potency", "PotionClass" };

    static (HashSet<string>, HashSet<string>) RecipeGroups<TRecipe, TActive>(CraftingActionComponent<TRecipe, TActive> c, string id)
        where TRecipe : class, ICraftingRecipe, INamespacedDataClass<TRecipe> where TActive : class, IActiveCraftingRecipe
    {
        var products = new HashSet<string>();
        var groups = new HashSet<string>();
        var pair = c.ActiveRecipes.FirstOrDefault(r => r.Key.Id == id);
        TRecipe? data = pair.Key;
        TActive? recipe = pair.Value;
        if (recipe != null)
        {
            if (recipe.Stats.Product?.Value.Item is { } one) products.Add(one.Id);
            if (recipe.Stats.Products is { } many)
                foreach (var made in many.Values)
                    if (made.Value.Item is { } item) products.Add(item.Id);
        }
        if (data != null)
            foreach (string name in s_groupProperties)
            {
                object? value;
                try { value = data.GetType().GetProperty(name)?.GetValue(data); } catch { continue; }
                if (value is INamespacedObject group) groups.Add(group.Id);
                else if (value is System.Collections.IEnumerable list and not string)
                    foreach (object? element in list) if (element is INamespacedObject one) groups.Add(one.Id);
            }
        return (products, groups);
    }

    /// <summary>Whether the game would let this target be started now (materials aside). Nothing is started.</summary>
    public static bool CanStart(ActionComponent action, Target target, out string problem) => Allowed(action, target, out problem);

    /// <summary>
    /// Like <see cref="CanStart"/>, but what a step can be given (a hunt's trap) does not count: only what the character
    /// has not unlocked yet. Used by the planner, which plans those things too.
    /// </summary>
    public static bool Unlocked(ActionComponent action, Target target, out string problem) => Allowed(action, target, out problem, materials: false);

    /// <summary>
    /// The game's own requirement check for a target; nothing is started here. When this game build lacks something the
    /// full check reads (0.24.1), the simpler check of 0.20 is used; when even that cannot run, the game alone decides,
    /// as it does when the target is started.
    /// </summary>
    static bool Allowed(ActionComponent action, Target target, out string problem, bool materials = true)
    {
        problem = "";
        if (!s_checksMissing)
            try { return Checks(action, target, out problem, materials); }
            catch (Exception e) when (GameDiffers(e)) { s_checksMissing = true; LeftOut("the full lock check (the simpler one of 0.20 is used)", e); }
        if (!s_basicMissing)
            try { return BasicChecks(action, target, out problem); }
            catch (Exception e) when (GameDiffers(e)) { s_basicMissing = true; LeftOut("every lock check (the game alone decides)", e); }
        problem = "";
        return true;
    }

    /// <summary>
    /// The lock check of 0.20 and older: each target's own requirement list, which every game build so far has had. Used
    /// only when <see cref="Checks"/> cannot run on this game build (0.24.1); the game's own start still refuses what it
    /// keeps locked.
    /// </summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static bool BasicChecks(ActionComponent action, Target target, out string problem)
    {
        problem = W("targets.no_longer_exists_game", "it no longer exists in the game");
        ConditionGroup? needs = action switch
        {
            HuntingActionComponent c => c.Locations.Values.SelectMany(l => l.Animals).FirstOrDefault(a => a.Animal.Id == target.Id)?.Animal.Requirements,
            CombatActionComponent when target.Extra == Slayer => Master(target.Id)?.Data.UnlockRequirements,
            AgilityActionComponent c => c.Courses.Keys.FirstOrDefault(k => k.Id == target.Id)?.Requirements,
            ThievingActionComponent c => c.ActiveRecipes.Keys.FirstOrDefault(r => r.Id == target.Id)?.Requirements,
            WoodcuttingActionComponent c => c.Trees.Keys.FirstOrDefault(r => r.Id == target.Id)?.Requirements,
            MiningActionComponent c => c.Rocks.Keys.FirstOrDefault(r => r.Id == target.Id)?.Requirements,
            FishingActionComponent c => c.Locations.Values.SelectMany(l => l.Recipes).FirstOrDefault(r => r.Recipe.Id == target.Id)?.Recipe.Requirements,
            ArtisanActionComponent c => RecipeNeeds(c, target.Id),
            CookingActionComponent c => RecipeNeeds(c, target.Id),
            FiremakingActionComponent c => RecipeNeeds(c, target.Id),
            HerbloreActionComponent c => RecipeNeeds(c, target.Id),
            AstrologyActionComponent c => c.ActiveConstellations.Keys.FirstOrDefault(r => r.Id == target.Id)?.Requirements,
            CombatActionComponent { Entity: CombatEntity combat } => CombatNeeds(combat, target),
            _ => null,
        };
        if (needs == null) return false;
        problem = needs.AreMet ? "" : Missing(needs);
        return needs.AreMet;
    }

    static ConditionGroup? RecipeNeeds<TRecipe, TActive>(CraftingActionComponent<TRecipe, TActive> c, string id)
        where TRecipe : class, ICraftingRecipe, INamespacedDataClass<TRecipe> where TActive : class, IActiveCraftingRecipe =>
        c.ActiveRecipes.Keys.FirstOrDefault(r => r.Id == id)?.Requirements;

    static ConditionGroup? CombatNeeds(CombatEntity combat, Target target)
    {
        BaseCombatArea? area = CombatArea(combat, target);
        if (area == null) return null;
        if (!area.UnlockRequirements.AreMet || area is not CombatArea normal) return area.UnlockRequirements;
        return normal.Enemies.FirstOrDefault(e => e.Id == target.Id)?.Requirements;   // (a monster no longer there: null, not allowed)
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static bool Checks(ActionComponent action, Target target, out string problem, bool materials)
    {
        string locked = W("targets.requirements_not_met", "its requirements are not met yet");
        problem = Targets.W("targets.no_longer_exists_game", "it no longer exists in the game");

        // Two skills need a choice the player makes on the skill's own page; the queue does not make it for them.
        if (action is HuntingActionComponent hunting)
        {
            ActiveHuntingAnimal? animal = hunting.Locations.Values.SelectMany(l => l.Animals).FirstOrDefault(a => a.Animal.Id == target.Id);
            if (animal == null) return false;
            // The animal and its location, as the game's own hunting page and AreAnimalRequirementsMet see them (0.21.0).
            if (!Gates(out problem, new[] { animal.Animal.Requirements, animal.Location.Location.Requirements },
                    new[] { animal.Animal.DisplayRequirements, animal.Location.Location.DisplayRequirements })) return false;
            if (!GameAllows("the Hunting lock check", static a => HuntingActionComponent.AreAnimalRequirementsMet(a), animal)) { problem = locked; return false; }
            // The step's own trap (or none) and bait. Without one of its own a trap is needed unless the animal is hunted
            // without one; the queue picks one the bank holds itself.
            Item? ownTrap = target.Trap is { Length: > 0 } ? TrapItem(animal, target.Trap) : null;
            problem = target.Trap == "" && !CanGoTrapless(animal) ? Targets.W("targets.cannot_hunt_without_trap", "it cannot be hunted without a trap yet")
                : target.Trap is { Length: > 0 } && ownTrap == null ? Targets.W("targets.trap_not_for_animal", "that trap does not fit this animal")
                : !materials ? ""
                : ownTrap != null && hunting.Inventory.GetQuantity(ownTrap) <= 0
                    ? Targets.W("targets.no_trap_left_bank", "no {trap} in the bank", ("trap", ownTrap.DisplayName.GetPluralText(2)))
                : target.Trap == null && !animal.TraplessEnabled && HeldTrap(hunting, animal) == null
                    ? Targets.W("targets.no_trap_bank_needs", "no trap for it in the bank (it needs {trapNames})", ("trapNames", TrapNames(animal)))
                : target.Bait == true && BaitOf(animal) is { } bait && hunting.Inventory.GetQuantity(bait) <= 0
                    ? Targets.W("targets.no_bait_left_bank", "no {bait} in the bank (its bait)", ("bait", bait.DisplayName.GetPluralText(2)))
                : "";
            return problem == "";
        }
        if (action is CombatActionComponent && target.Extra == Slayer)
        {
            ActiveSlayerMaster? master = Master(target.Id);
            if (master == null) return false;
            Enemy? task = master.CurrentTask;
            CombatArea? taskArea = task == null ? null : master.GetCurrentTaskArea(task);
            problem = !master.Data.UnlockRequirements.AreMet ? Targets.W("targets.slayer_master_not_unlocked_yet", "this slayer master is not unlocked yet")
                : taskArea != null && (!taskArea.UnlockRequirements.AreMet || taskArea.DisplayRequirements is { AreMet: false }) ? Targets.W("targets.task_monster_area_not_unlocked", "the task monster's area ({area}) is not unlocked yet", ("area", taskArea.DisplayName.Text))
                : task != null && (!task.Requirements.AreMet || task.DisplayRequirements is { AreMet: false }) ? Targets.W("targets.task_monster_cannot_fought_yet", "the task monster ({monster}) cannot be fought yet", ("monster", task.DisplayName.Text)) : "";
            return problem == "";
        }
        if (action is AgilityActionComponent agility)
        {
            ActiveAgilityCourse? course = agility.Courses.FirstOrDefault(c => c.Key.Id == target.Id).Value;
            if (course == null) return false;
            if (!Gates(out problem, new[] { course.Course.Requirements, course.Course.Location?.Requirements },
                    new[] { course.Course.DisplayRequirements, course.Course.Location?.DisplayRequirements })) return false;
            problem = course.SelectedPath == null ? Targets.W("targets.choose_path_agility_page_first", "choose a path for it on the Agility page first") : "";
            return problem == "";
        }

        if (action is ThievingActionComponent thieving)
        {
            var recipe = thieving.ActiveRecipes.FirstOrDefault(r => r.Key.Id == target.Id).Value;
            if (recipe == null) return false;
            if (!Gates(out problem, new[] { recipe.Recipe.Category?.Requirements, recipe.Recipe.AccessRequirements, recipe.Recipe.Requirements },
                    new[] { recipe.Recipe.DisplayRequirements, recipe.Recipe.Category?.DisplayRequirements })) return false;
            problem = GameAllows("the Thieving lock check", static x => x.Skill.CanThieveRecipe(x.Recipe), (Skill: thieving, Recipe: recipe)) ? "" : locked;
            return problem == "";
        }

        // Everything else: every gate the skill's own page uses (0.21.0, Lizlet on Nexus: an Astral ring, whose tab needs
        // an Astrology node, showed as open and the queue then made the recipe selected before it). Requirements first,
        // in the game's words; then what the game does not show yet. Where the game has its own check, it has the last word.
        switch (action)
        {
            case WoodcuttingActionComponent c:
            {
                WoodcuttingRecipe? r = c.Trees.Keys.FirstOrDefault(x => x.Id == target.Id);
                return r != null && Gates(out problem, new[] { r.Requirements }, new[] { r.DisplayRequirements });
            }
            case MiningActionComponent c:
            {
                MiningRecipe? r = c.Rocks.Keys.FirstOrDefault(x => x.Id == target.Id);
                return r != null && Gates(out problem, new[] { r.Requirements }, new[] { r.DisplayRequirements });
            }
            case FishingActionComponent c:
            {
                FishingRecipe? r = c.Locations.Values.SelectMany(l => l.Recipes).FirstOrDefault(x => x.Recipe.Id == target.Id)?.Recipe;
                return r != null && Gates(out problem, new[] { r.Requirements, r.Location?.Requirements }, new[] { r.DisplayRequirements, r.Location?.DisplayRequirements });
            }
            case ArtisanActionComponent c: return RecipeAllowed(c, target.Id, null, out problem);
            case CookingActionComponent c: return RecipeAllowed(c, target.Id, null, out problem);
            case FiremakingActionComponent c: return RecipeAllowed(c, target.Id, null, out problem);
            case HerbloreActionComponent c:
                // (a potion's group has gates of its own, which only the game's herblore page looks at)
                return RecipeAllowed(c, target.Id, c.ActiveRecipes.Keys.FirstOrDefault(x => x.Id == target.Id)?.PotionGroup, out problem);
            case AstrologyActionComponent c:
            {
                var pair = c.ActiveConstellations.FirstOrDefault(x => x.Key.Id == target.Id);
                if (pair.Key == null) return false;
                if (!Gates(out problem, new[] { pair.Key.Requirements, pair.Key.SecondaryRequirements }, new[] { pair.Key.DisplayRequirements })) return false;
                if (GameAllows("the Astrology lock check", static c => AstrologyActionComponent.AreConstellationRequirementsMet(c), pair.Value)) return true;
                problem = locked;
                return false;
            }
            case CombatActionComponent { Entity: CombatEntity combat }:
                return CombatAllowed(combat, target, out problem);
        }
        return false;
    }

    /// <summary>
    /// Requirement lists and display lists in the order the player meets them: the first unmet requirement is named in
    /// the game's words ("needs Crafting Level 47", "needs ... Astrology ..."); a display list not met is "the game does not
    /// show it yet" (0.21.0). Null lists hold.
    /// </summary>
    static bool Gates(out string problem, IEnumerable<ConditionGroup?> requirements, IEnumerable<ConditionGroup?> display)
    {
        foreach (ConditionGroup? needs in requirements)
            if (needs != null && !needs.AreMet) { problem = Missing(needs); return false; }
        foreach (ConditionGroup? shown in display)
            if (shown != null && !shown.AreMet) { problem = W("targets.not_shown_yet", "the game does not show it yet"); return false; }
        problem = "";
        return true;
    }

    /// <summary>
    /// A crafting recipe (Artisan skills, Cooking, Firemaking, Herblore): the recipe's and its category's gates, a potion
    /// group's when there is one, and last the game's own AreRecipeRequirementsMet, which also decides whether the game
    /// lets it be selected at all.
    /// </summary>
    static bool RecipeAllowed<TRecipe, TActive>(CraftingActionComponent<TRecipe, TActive> c, string id, HerblorePotionGroup? group, out string problem)
        where TRecipe : class, ICraftingRecipe, INamespacedDataClass<TRecipe> where TActive : class, IActiveCraftingRecipe
    {
        problem = W("targets.no_longer_exists_game", "it no longer exists in the game");
        var pair = c.ActiveRecipes.FirstOrDefault(r => r.Key.Id == id);
        if (pair.Key == null) return false;
        RecipeCategory? category = (pair.Key as ICategorizedRecipe<RecipeCategory>)?.Category;
        if (!Gates(out problem, new[] { pair.Key.Requirements, category?.Requirements, group?.Requirements },
                new[] { pair.Key.DisplayRequirements, category?.DisplayRequirements, group?.DisplayRequirements })) return false;
        if (GameAllows("the crafting lock check", static x => x.Skill.AreRecipeRequirementsMet(x.Recipe), (Skill: c, Recipe: pair.Value))) return true;
        problem = W("targets.requirements_not_met", "its requirements are not met yet");
        return false;
    }

    /// <summary>A monster or dungeon: its area's gates, then the monster's (0.21.0: what the game does not show counts too).</summary>
    static bool CombatAllowed(CombatEntity combat, Target target, out string problem)
    {
        problem = W("targets.no_longer_exists_game", "it no longer exists in the game");
        BaseCombatArea? area = CombatArea(combat, target);
        if (area == null) return false;
        Enemy? enemy = area is CombatArea normal ? normal.Enemies.FirstOrDefault(e => e.Id == target.Id) : null;
        if (area is CombatArea && enemy == null) return false;
        return Gates(out problem, new[] { area.UnlockRequirements, enemy?.Requirements }, new[] { area.DisplayRequirements, enemy?.DisplayRequirements });
    }

    /// <summary>What is still missing from a requirement list, in the game's own words ("needs Fletching Level 45").
    /// Conditions marked IsOr belong with the one before them, as in the game's ConditionGroup; a met group is left out.</summary>
    public static string Missing(ConditionGroup needs)
    {
        string locked = W("targets.requirements_not_met", "its requirements are not met yet");
        var parts = new List<string>();
        try
        {
            var all = needs.Conditions;
            for (int i = 0; i < all.Count; i++)
            {
                int end = i;
                while (end + 1 < all.Count && all[end + 1].IsOr) end++;
                var group = all.Skip(i).Take(end - i + 1).ToList();
                i = end;
                if (group.Any(c => c.IsMet)) continue;
                var words = group.Select(Words).Where(w => w != "").Distinct().ToList();
                if (words.Count > 0 && !parts.Contains(string.Join(Targets.W("targets.or", " or "), words))) parts.Add(string.Join(Targets.W("targets.or", " or "), words));
            }
        }
        catch (Exception) { return locked; }
        return parts.Count == 0 ? locked : Targets.W("targets.needs", "needs {what}", ("what", string.Join(", ", parts)));
    }

    /// <summary>A condition's description without the game's markup ([b], [color], icons).</summary>
    static string Words(Condition condition)
    {
        try
        {
            string text = condition.GetDescription(false, false);
            text = System.Text.RegularExpressions.Regex.Replace(text, @"\[img[^\]]*\].*?\[/img\]", "");
            text = System.Text.RegularExpressions.Regex.Replace(text, @"\[/?[a-z]+(=[^\]]*)?[^\]]*\]", "");
            return System.Text.RegularExpressions.Regex.Replace(text, @"\s+", " ").Trim();
        }
        catch (Exception) { return ""; }
    }

    static BaseCombatArea? CombatArea(CombatEntity combat, Target target) =>
        combat.Areas.ActiveAreas.Keys.FirstOrDefault(a => a.Id == (target.Extra == Dungeon ? target.Id : target.Extra));

    static void Select(ActionComponent action, Target target)
    {
        switch (action)
        {
            case WoodcuttingActionComponent c: c.SelectTree(c.Trees.First(t => t.Key.Id == target.Id).Value); break;
            case MiningActionComponent c: c.SelectRock(c.Rocks.First(r => r.Key.Id == target.Id).Value); break;
            case FishingActionComponent c:
            {
                ActiveFishingRecipe recipe = c.Locations.Values.SelectMany(l => l.Recipes).First(r => r.Recipe.Id == target.Id);
                c.SetCurrentLocation(recipe.ActiveLocation);
                c.SelectRecipe(recipe);
                break;
            }
            case ArtisanActionComponent c: StartRecipe(c, target.Id); break;
            case CookingActionComponent c: StartRecipe(c, target.Id); break;
            case FiremakingActionComponent c: StartRecipe(c, target.Id); break;
            case HerbloreActionComponent c: StartRecipe(c, target.Id); break;
            case ThievingActionComponent c: c.TryStartActiveRecipe(c.ActiveRecipes.First(r => r.Key.Id == target.Id).Value); break;
            case AgilityActionComponent c: c.SelectCourse(c.Courses.First(r => r.Key.Id == target.Id).Value); break;
            case AstrologyActionComponent c: c.StudyConstellation(c.ActiveConstellations.First(r => r.Key.Id == target.Id).Value); break;
            case HuntingActionComponent c:
            {
                ActiveHuntingAnimal animal = c.Locations.Values.SelectMany(l => l.Animals).First(a => a.Animal.Id == target.Id);
                c.SelectLocation(animal.Location);
                c.SelectAnimal(animal);
                if (c.SelectedAnimal != animal) break;   // the game kept another animal: never hunt that one in its place (0.21.0)
                // The step's own trap (or none) and bait, set as the boxes on the Hunting page set them: here, after the
                // checks, so a step that is not started leaves the Hunting page as it was.
                if (target.Trap != null) SetTrap(animal, target.Trap);
                if (target.Bait is { } useBait && BaitOf(animal) != null && animal.UseBait != useBait) animal.ToggleBaitUsage(useBait);
                // No trap chosen for it, or the chosen one is used up: take one the bank holds, as the game's own
                // "swap to the next trap" does (a plan made the traps in an earlier step).
                if (target.Trap == null && !animal.TraplessEnabled && (animal.SelectedTrap == null || c.Inventory.GetQuantity(animal.SelectedTrap) <= 0)
                    && HeldTrap(c, animal) is { } held)
                    animal.SelectTrap(held);
                c.StartTracking();
                break;
            }
            case CombatActionComponent { Entity: CombatEntity combat } c when target.Extra == Slayer:
            {
                ActiveSlayerMaster master = Master(target.Id)!;
                if (master.CurrentTask == null) master.StartInitialTask();   // the same as asking the master for a first task
                Enemy? task = master.CurrentTask;
                if (task == null) break;
                CombatArea? taskArea = master.GetCurrentTaskArea(task);
                // (a task just given may be a monster the character cannot fight yet: never fought around the locks, 0.21.0)
                // (the display lists in a lambda of their own, so a game build without them cannot stop every skill's start, 0.24.1)
                if (taskArea == null || !taskArea.UnlockRequirements.AreMet || !task.Requirements.AreMet
                    || !GameAllows("the slayer task's display check", static x => x.Area.DisplayRequirements is not { AreMet: false }
                        && x.Task.DisplayRequirements is not { AreMet: false }, (Area: taskArea, Task: task))) break;
                combat.Areas.SelectEnemy(taskArea, task);
                if (!c.IsStarted) c.TryStart();
                break;
            }
            case CombatActionComponent { Entity: CombatEntity combat } c:
            {
                BaseCombatArea area = CombatArea(combat, target)!;
                if (area is Dungeon dungeon) combat.Areas.SelectDungeon(dungeon);
                else if (area is CombatArea normal) combat.Areas.SelectEnemy(normal, normal.Enemies.First(e => e.Id == target.Id));
                if (!c.IsStarted) c.TryStart();   // selecting an enemy usually starts the fight by itself
                break;
            }
        }
    }

    // ---------------------------------------------------------------- hunting traps

    /// <summary>
    /// The trap a hunt for this animal uses: the one chosen for it on the Hunting page, else the best one the bank
    /// holds, else the first one it can use (what a plan would make). Null for an animal hunted without a trap.
    /// </summary>
    public static Item? TrapFor(HuntingActionComponent hunting, ActiveHuntingAnimal animal)
    {
        if (animal.TraplessEnabled) return null;
        return animal.SelectedTrap ?? HeldTrap(hunting, animal) ?? animal.CompatibleTraps.FirstOrDefault();
    }

    /// <summary>A trap for this animal that the bank holds: the chosen one if there are any left, else the best one (the game's own order).</summary>
    static Item? HeldTrap(HuntingActionComponent hunting, ActiveHuntingAnimal animal)
    {
        if (animal.SelectedTrap is { } chosen && hunting.Inventory.GetQuantity(chosen) > 0) return chosen;
        for (int i = animal.CompatibleTraps.Count - 1; i >= 0; i--)
            if (hunting.Inventory.GetQuantity(animal.CompatibleTraps[i]) > 0) return animal.CompatibleTraps[i];
        return null;
    }

    static string TrapNames(ActiveHuntingAnimal animal) =>
        animal.CompatibleTraps.Count == 0 ? Targets.W("targets.trap", "a trap") : string.Join(Targets.W("targets.or", " or "), animal.CompatibleTraps.Select(t => t.DisplayName.GetPluralText(1)));

    static ActiveHuntingAnimal? Animal(HuntingActionComponent hunting, string id) =>
        hunting.Locations.Values.SelectMany(l => l.Animals).FirstOrDefault(a => a.Animal.Id == id);

    /// <summary>How many tries the traps (and the bait, when the step uses it) in the bank give a hunt; very large without either.</summary>
    static long TrapBatches(HuntingActionComponent hunting, Target target)
    {
        ActiveHuntingAnimal? animal = Animal(hunting, target.Id);
        if (animal == null) return long.MaxValue;
        long batches = target.Trap switch
        {
            "" => long.MaxValue,
            { } trap => TrapItem(animal, trap) is { } item ? hunting.Inventory.GetQuantity(item) : 0,
            null => animal.TraplessEnabled ? long.MaxValue : animal.CompatibleTraps.Sum(t => (long)hunting.Inventory.GetQuantity(t)),
        };
        if (target.Bait == true && BaitOf(animal) is { } bait) batches = Math.Min(batches, hunting.Inventory.GetQuantity(bait));
        return batches;
    }

    /// <summary>The traps a hunt can use up, and its bait when the step uses bait.</summary>
    static HashSet<string> TrapIds(HuntingActionComponent hunting, Target target)
    {
        ActiveHuntingAnimal? animal = Animal(hunting, target.Id);
        if (animal == null) return new HashSet<string>();
        HashSet<string> ids = target.Trap switch
        {
            "" => new HashSet<string>(),
            { } trap => new HashSet<string> { trap },
            null => animal.TraplessEnabled ? new HashSet<string>() : animal.CompatibleTraps.Select(t => t.Id).ToHashSet(),
        };
        if (target.Bait == true && BaitOf(animal) is { } bait) ids.Add(bait.Id);
        return ids;
    }

    /// <summary>What <see cref="ModeOf"/> says for an animal with neither a trap chosen nor trapless hunting on.</summary>
    const string NoTrapChosen = "-";

    /// <summary>The traps that fit a hunted animal, in the game's order, as (id, name), and whether it can be hunted
    /// without a trap now. Empty and false for anything that is not a hunt.</summary>
    public static (List<(string Id, string Name)> Traps, bool Trapless) TrapChoices(ActionComponent action, string id)
    {
        if (action is not HuntingActionComponent h || Animal(h, id) is not { } animal) return (new(), false);
        return (animal.CompatibleTraps.Select(t => (t.Id, t.DisplayName.GetPluralText(1))).ToList(), CanGoTrapless(animal));
    }

    /// <summary>The bait a hunted animal takes (its name), or null when it takes none or this is not a hunt.</summary>
    public static string? BaitName(ActionComponent action, string id) =>
        action is HuntingActionComponent h && Animal(h, id) is { } animal && BaitOf(animal) is { } bait ? bait.DisplayName.GetPluralText(1) : null;

    /// <summary>Whether the game is set to use bait on a hunted animal (false for anything else).</summary>
    public static bool UsesBait(ActionComponent action, string id) =>
        action is HuntingActionComponent h && Animal(h, id) is { UseBait: true };

    /// <summary>
    /// What a hunt step has run out of: its own trap, or its bait (the game would swap to another trap, or hunt on
    /// without bait). Null while it has both; <paramref name="missing"/> is the item's id.
    /// </summary>
    public static string? HuntRunOut(ActionComponent action, Target target, out string missing)
    {
        missing = "";
        if (action is not HuntingActionComponent h || Animal(h, target.Id) is not { } animal) return null;
        if (target.Trap is { Length: > 0 } && TrapItem(animal, target.Trap) is { } trap && h.Inventory.GetQuantity(trap) <= 0)
        {
            missing = trap.Id;
            return Targets.W("targets.out_of_trap", "out of {trap}", ("trap", trap.DisplayName.GetPluralText(2)));
        }
        if (target.Bait == true && BaitOf(animal) is { } bait && h.Inventory.GetQuantity(bait) <= 0)
        {
            missing = bait.Id;
            return Targets.W("targets.out_of_bait", "out of {bait} (its bait)", ("bait", bait.DisplayName.GetPluralText(2)));
        }
        return null;
    }

    /// <summary>
    /// A hunt narrowed to what it has run out of (its traps, else its bait), so a step waiting for more waits only
    /// for that; any other target as it is.
    /// </summary>
    public static Target HuntAwaited(ActionComponent action, Target target)
    {
        if (action is not HuntingActionComponent h || Animal(h, target.Id) is not { } animal) return target;
        Target traps = target with { Bait = false };
        if (TrapBatches(h, traps) <= 0) return traps;
        if (target.Bait == true && BaitOf(animal) is { } bait && h.Inventory.GetQuantity(bait) <= 0) return target with { Trap = "", Bait = true };
        return target;
    }

    /// <summary>Whether a hunt's trap or bait on the Hunting page is no longer the step's own (changed by hand, not run out).</summary>
    public static bool HuntChanged(ActionComponent action, Target target)
    {
        if (action is not HuntingActionComponent h || Animal(h, target.Id) is not { } animal) return false;
        if (target.Trap == "" && !animal.TraplessEnabled) return true;
        if (target.Trap is { Length: > 0 } && (animal.TraplessEnabled || animal.SelectedTrap?.Id != target.Trap)
            && TrapItem(animal, target.Trap) is { } trap && h.Inventory.GetQuantity(trap) > 0) return true;
        return target.Bait is { } bait && BaitOf(animal) is { } item && animal.UseBait != bait && (!bait || h.Inventory.GetQuantity(item) > 0);
    }

    static Item? BaitOf(ActiveHuntingAnimal animal) => animal.BaitBonuses != null ? animal.Animal.PreferredBait : null;

    static Item? TrapItem(ActiveHuntingAnimal animal, string id) => animal.CompatibleTraps.FirstOrDefault(t => t.Id == id);

    static bool CanGoTrapless(ActiveHuntingAnimal animal) =>
        animal.Animal.EnableTrapless && (animal.Animal.TraplessRequirements == null || animal.Animal.TraplessRequirements.AreMet);

    /// <summary>Sets an animal's trap the way the Hunting page does: "" hunts it without one, an id picks that trap.</summary>
    static bool SetTrap(ActiveHuntingAnimal animal, string trapId)
    {
        if (trapId == "")
        {
            if (!animal.TraplessEnabled && CanGoTrapless(animal)) animal.EnableTrapless();
            return animal.TraplessEnabled;
        }
        if (TrapItem(animal, trapId) is not { } trap) return false;
        if (animal.TraplessEnabled) animal.DisableTrapless();
        if (animal.SelectedTrap != trap) animal.SelectTrap(trap);
        return animal.SelectedTrap == trap;
    }

    static void StartRecipe<TRecipe, TActive>(CraftingActionComponent<TRecipe, TActive> c, string id)
        where TRecipe : class, ICraftingRecipe, INamespacedDataClass<TRecipe> where TActive : class, IActiveCraftingRecipe
    {
        c.SelectRecipe(c.ActiveRecipes.First(r => r.Key.Id == id).Value);
        // The game ignores the selection of a recipe it keeps locked; starting then would make the recipe selected
        // before (0.21.0, reproduced with an Astral ring: Gold Topaz Rings were made). Not started: the step says why.
        if (c.SelectedRecipe?.Recipe.Id != id) return;
        c.TryStart();
    }
}
