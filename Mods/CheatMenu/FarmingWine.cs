using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using GamesByMalcs.Melvor2;
using GamesByMalcs.Melvor2.Data.Items;
using GamesByMalcs.Melvor2.Data.Recipes;
using GamesByMalcs.Melvor2.Entities;
using GamesByMalcs.Melvor2.Entities.Farming;
using GamesByMalcs.Melvor2.Stats.Nodes;

namespace CheatMenu;

/// <summary>
/// "Farming: automation without Wine" (0.9.1, asked on Nexus). What a crop's automation costs (Wine, for every crop) is
/// taken out of its list and put back when the setting is off. Not the game's "automation cost" bonus at -100%: a cost of
/// 0 Wine stays in the list then, and the plot's automation panel divides by it.
/// What each list held at first is remembered for as long as the list itself is there.
/// </summary>
public static class FarmingWine
{
    public const string Setting = "skills.farmingNoWine";

    static readonly ConditionalWeakTable<RecipeIngredients, ItemQuantity[]> s_original = new();
    static readonly FieldInfo? s_items = typeof(RecipeIngredients).GetField("_items", BindingFlags.Instance | BindingFlags.NonPublic);

    public static void Apply(Game game, bool free)
    {
        try
        {
            if (s_items == null) { if (free) Engine.Log("Farming: the automation costs could not be read; left as they are."); return; }
            bool changed = false;
            foreach (FarmingRecipe crop in game.Data.GetDataRegistryOutput<FarmingRecipe>().GetAllObjects())
            {
                if (crop.AutomationCosts is not { } costs || s_items.GetValue(costs) is not List<ItemQuantity> items) continue;
                if (!s_original.TryGetValue(costs, out ItemQuantity[]? original)) s_original.Add(costs, original = items.ToArray());
                if (items.Count == (free ? 0 : original.Length)) continue;
                items.Clear();
                if (!free) items.AddRange(original);
                changed = true;
            }
            if (changed) Refresh(game);
        }
        catch (Exception e) { Engine.Log("Farming: the automation costs could not be changed: " + (e.InnerException ?? e).Message); }
    }

    /// <summary>The plots have already worked out what their crops' automation costs: once more, through the game's own update.</summary>
    static void Refresh(Game game)
    {
        PropertyInfo? cost = typeof(FarmingActionStats).GetProperty("BaseAutomationItemCost", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (!game.Entities.TryGetObjectById("MelvorBase:Farming", out GameEntity? farming) || farming == null) return;
        foreach (FarmingPassiveComponent farm in farming.Components.Values.OfType<FarmingPassiveComponent>())
            foreach (ActiveFarmingPlot plot in farm.ActivePlots.Values)
                foreach (ActiveFarmingRecipe? crop in new[] { plot.SelectedRecipe, plot.PlantedRecipe })
                    if (crop != null && cost?.GetValue(crop.Stats) is StatNode node) node.QueueUpdate();
    }
}
