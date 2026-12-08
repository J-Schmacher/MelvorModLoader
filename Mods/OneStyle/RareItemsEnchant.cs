using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using CheatMenu;
using GamesByMalcs.Melvor2;
using GamesByMalcs.Melvor2.Components.Equipment;
using GamesByMalcs.Melvor2.Components.Inventories;
using GamesByMalcs.Melvor2.Data.Currencies;
using GamesByMalcs.Melvor2.Data.Items;
using GamesByMalcs.Melvor2.Entities.Bank;
using GamesByMalcs.Melvor2.Localization;
using Godot;

namespace OneStyle;

/// <summary>
/// Enchanting (0.6.0, a Nexus request of 1 Dec 2026): Ember makes gear better one step at a time, as orbs do in other
/// action RPGs. A normal piece of gear in the bank becomes a Magic item of the same base (2 random affixes); a Magic item
/// gets a third affix and becomes Rare (a name of its own); a Rare item gets a fourth. The affixes an item has stay.
/// Costs 5 / 15 / 30 x b Ember, b = min(5, 1 + item level / 20): at most 25 / 75 / 150. The item level of enchanted
/// normal gear is the level that base counts as for drops (PoolLevelOf): Bronze gets T5 affixes, Dragonite T1-T2.
///
/// Normal -> Magic makes a new item: one normal copy leaves the bank first and the Magic one comes in (never both, as a
/// dungeon chest does), only from a stack that is not locked and with room in the bank. Magic -> Rare and Rare -> Rare 4
/// change the item where it is (same id: its place, its lock and its tab stay), only while the player has exactly that
/// one copy and it lies in the bank. Right after each step the game saves, so a crash cannot take the Ember and leave the
/// item as it was. Design with Codex and Gemini: Ortak-Calisma\onestyle-ayarlar-buyu\karar.md.
/// </summary>
public static partial class RareItems
{
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_DisplayName")]
    static extern void SetDisplayName(Item item, PluralString name);
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_SellsFor")]
    static extern void SetSellsFor(Item item, CurrencyQuantity price);

    /// <summary>Ember for one step from <paramref name="from"/>: Normal 5, Magic 15, Rare 30, times min(5, 1 + item level / 20).</summary>
    public static int EnchantCost(Rarity from, int iLvl) =>
        (from switch { Rarity.Normal => 5, Rarity.Magic => 15, Rarity.Rare => 30, _ => 0 }) * Math.Min(5, 1 + Math.Max(1, iLvl) / 20);

    /// <summary>The item level a normal piece of gear gets when it is enchanted.</summary>
    public static int EnchantLevel(Item baseItem) => Math.Max(1, PoolLevelOf(baseItem));

    /// <summary>A normal piece of gear that can be enchanted: what can be a rare item's base, dungeon gear and costly gear
    /// too (the player already has it); never ammo, quest pieces, collectables or our own items.</summary>
    public static bool CanEnchant(Item item) => !IsOurs(item) && CanBeRare(item, needArt: false) && item.Capabilities.TryGet(out EquipmentCapability? _);

    /// <summary>What the bank's Selected Item panel offers for an item: the step, its cost, why it cannot be done now
    /// ("" when it can) and a short note for the player.</summary>
    public sealed record Offer(Rarity To, int Cost, string Button, string Tip, string Blocked, string Note);

    public static Offer? EnchantOffer(Game game, Item item)
    {
        if (SafeMode || Affixes.Count == 0 || Bank(game) is not { } bank) return null;
        long ember = Elites.Progress.Ember;
        RolledItem? record = RecordOf(item);
        if (record == null)
        {
            if (!CanEnchant(item)) return null;
            IReadonlyItemStack? stack = bank.Inventory.Stacks.FirstOrDefault(s => ReferenceEquals(s.Item, item) && s.Quantity > 0);
            if (stack == null) return null;
            int iLvl = EnchantLevel(item);
            int cost = EnchantCost(Rarity.Normal, iLvl);
            int need = NeededLevel(new RolledItem { ILvl = iLvl });
            string blocked = stack.IsLocked ? "Locked in your bank: unlock it to enchant it."
                : !RoomFor(bank, stack) ? "Your bank is full: free one slot."
                : ember < cost ? $"Not enough Ember (you have {ember:N0})." : "";
            string note = $"Makes 1 of your {stack.Quantity:N0} a Magic item: 2 random affixes, item level {iLvl} (affixes up to T{BestTier(iLvl)}, "
                          + $"wear it from level {Math.Max(need, LevelOf(item))}).";
            if (bank.ItemUpgrading.ItemHasUpgrade(item)) note += " An enchanted copy no longer goes into item upgrades.";
            if (stack.Quantity == 1) note += " It is your last one.";
            return new Offer(Rarity.Magic, cost, $"Enchant  ·  {cost} Ember",
                "Turns one of these into a Magic item with 2 random affixes. The normal one is used up.", blocked, note);
        }
        if (record.UniqueId != "" || record.Rarity is not (Rarity.Magic or Rarity.Rare)) return null;
        if (!game.Data.TryGetObject(record.BaseId, out Item? baseItem)) return null;
        Rarity to = record.Rarity == Rarity.Magic ? Rarity.Rare : Rarity.Rare4;
        int c = EnchantCost(record.Rarity, record.ILvl);
        string why = !OnlyCopyInBank(game, bank, record, item) ? "Only for the one copy in your bank: take it off first."
            : !CanAddAffix(record, baseItem) ? "No other affix fits this item."
            : ember < c ? $"Not enough Ember (you have {ember:N0})." : "";
        return to == Rarity.Rare
            ? new Offer(to, c, $"Make Rare  ·  {c} Ember", "Keeps its two affixes and adds a third at its item level: a Rare item with a name of its own.", why,
                "Make Rare keeps both affixes and adds a third.")
            : new Offer(to, c, $"Add a 4th affix  ·  {c} Ember", "Keeps its three affixes and adds a fourth at its item level.", why,
                "Adds a fourth affix, as the best rare drops have.");
    }

    /// <summary>A new item finds a stack in the bank: a free one, or the one the normal copy leaves (only when that
    /// stack goes away: a placeholder keeps its place).</summary>
    static bool RoomFor(BankEntity bank, IReadonlyItemStack stack) =>
        bank.Inventory.StackCount < bank.Inventory.MaxStacks
        || (stack.Quantity == 1 && !stack.IsPlaceholder && !bank.Inventory.AutomaticItemPlaceholder);

    /// <summary>The player has exactly this one copy and it lies in the bank: not worn, in no loadout, not waiting.</summary>
    static bool OnlyCopyInBank(Game game, BankEntity bank, RolledItem record, Item item) =>
        bank.Inventory.GetQuantity(item) == 1 && !Data.Pending.Contains(record.LocalId)
        && Owned(game).Where(o => ReferenceEquals(o.Item, item)).Sum(o => o.Quantity) == 1;

    /// <summary>One more affix can join (by the rules of a drop, RareItems.AddAffixes).</summary>
    static bool CanAddAffix(RolledItem record, Item baseItem)
    {
        string slot = SlotOf(baseItem);
        var defs = record.Affixes.Select(a => Affixes.GetValueOrDefault(a.Id)).ToList();
        int prefixes = defs.Count(d => d is { Prefix: true }), suffixes = defs.Count(d => d is { Prefix: false });
        var groups = defs.Where(d => d != null && d.Group != "").Select(d => d!.Group).ToHashSet();
        return Affixes.Values.Any(a => a.Slots.Contains(slot) && Fits(a, baseItem) && record.Affixes.All(x => x.Id != a.Id)
                                       && (a.Group == "" || !groups.Contains(a.Group)) && (a.Prefix ? prefixes < 2 : suffixes < 2));
    }

    /// <summary>For tests and the window: enchants done since the character was opened.</summary>
    public static int Enchanted { get; private set; }

    /// <summary>
    /// Normal -> Magic: pays, takes one normal copy out of the bank and puts the new Magic item in. Null when nothing was
    /// done (and nothing spent).
    /// </summary>
    public static (Item Item, RolledItem Record)? EnchantNormal(Game game, Item baseItem)
    {
        if (EnchantOffer(game, baseItem) is not { Blocked: "", To: Rarity.Magic } offer || Bank(game) is not { } bank) return null;
        RolledItem record = Roll(game, baseItem, Rarity.Magic, EnchantLevel(baseItem), DropStyle());
        if (record.Affixes.Count < AffixCount(Rarity.Magic)) return null;
        if (!Elites.TakeEmber(offer.Cost)) return null;
        // the normal copy leaves first: never both
        if (bank.Inventory.RemoveQuantity(baseItem, 1) <= 0) { Elites.RefundEmber(offer.Cost); return null; }
        Item? made = null;
        try
        {
            Data.Items.Add(record);
            made = Make(game, record);
        }
        catch (Exception e) { Log("One Style: enchanting failed: " + e.Message); }
        if (made == null)
        {
            Data.Items.Remove(record);
            bank.Inventory.AddQuantity(baseItem, 1, AddItemFlags.None);
            Elites.RefundEmber(offer.Cost);
            return null;
        }
        // (the room was checked: should the bank still refuse it, it waits for room as every drop does)
        if (bank.Inventory.AddQuantity(made, 1, AddItemFlags.None) <= 0) Data.Pending.Add(record.LocalId);
        // locked at once: paid for with Ember, it is not for "Sell unlocked Magic items" or a careless sale (Gemini)
        else try { bank.Inventory.SetItemLocked(made, true); } catch (Exception) { }
        Enchanted++;
        RerollVersion++;
        Log($"One Style: {baseItem.DisplayName.Singular} enchanted for {offer.Cost} Ember: {record.Name} ({string.Join(", ", record.Affixes.Select(a => a.Id))}).");
        SaveNow(game);
        return (made, record);
    }

    /// <summary>
    /// Magic -> Rare or Rare -> Rare 4, where the item is: pays and adds one affix; the name (Magic -> Rare), price, bonuses
    /// and text follow. Returns the item as it was before (a copy), or null when nothing was done (and nothing spent).
    /// </summary>
    public static RolledItem? EnchantUp(Game game, Item item)
    {
        if (EnchantOffer(game, item) is not { Blocked: "" } offer || offer.To is not (Rarity.Rare or Rarity.Rare4)) return null;
        if (RecordOf(item) is not { } record || !game.Data.TryGetObject(record.BaseId, out Item? baseItem)
            || !item.Capabilities.TryGet(out EquipmentCapability? cap) || !baseItem.Capabilities.TryGet(out EquipmentCapability? baseCap)) return null;
        RolledItem before = CopyOf(record);
        var affixes = record.Affixes.Select(a => new RolledAffix { Id = a.Id, Tier = a.Tier, Value = a.Value, Style = a.Style }).ToList();
        if (!AddAffixes(baseItem, offer.To, record.ILvl, DropStyle(), affixes)) return null;
        if (!Elites.TakeEmber(offer.Cost)) return null;
        try
        {
            record.Affixes = affixes;
            record.Rarity = offer.To;
            if (before.Rarity == Rarity.Magic) record.Name = NameFor(record, baseItem);
            Dress(game, item, cap, baseItem, baseCap, record);
        }
        catch (Exception e)
        {
            Log("One Style: enchanting failed, the item stays as it was: " + e.Message);
            record.Affixes = before.Affixes;
            record.Rarity = before.Rarity;
            record.Name = before.Name;
            try { Dress(game, item, cap, baseItem, baseCap, record); } catch (Exception) { }
            Elites.RefundEmber(offer.Cost);
            return null;
        }
        // an item Bulk Sell has not looked at yet is not a new drop any more (it would sell it by its old rarity)
        lock (s_newDrops) s_newDrops.Remove(record.LocalId);
        // the bank's "sell selected" total keeps the price an item had when it was selected: selected again (Gemini)
        if (Bank(game) is { } bank && bank.Inventory.Stacks.FirstOrDefault(x => ReferenceEquals(x.Item, item) && x.IsSelected) is { } selected)
        {
            try { bank.ItemSales.BulkSaleTracker.RemoveStack(selected); bank.ItemSales.BulkSaleTracker.AddStack(selected); }
            catch (Exception e) { Log("One Style: the bank's sale total could not follow the new price: " + e.Message); }
        }
        UpdateCaps(game);
        Enchanted++;
        RerollVersion++;
        Log($"One Style: {before.Name} became {RarityName(record.Rarity)} for {offer.Cost} Ember: {record.Name} (+{record.Affixes.First(a => before.Affixes.All(b => b.Id != a.Id)).Id}).");
        SaveNow(game);
        return before;
    }

    /// <summary>The game item takes the record's name, price, bonuses and text (its id, place and requirements stay).</summary>
    static void Dress(Game game, Item item, EquipmentCapability cap, Item baseItem, EquipmentCapability baseCap, RolledItem record)
    {
        SetDisplayName(item, new PluralString(record.Name, record.Name));
        SetSellsFor(item, new CurrencyQuantity(baseItem.SellsFor.Currency, (long)Math.Round(baseItem.SellsFor.Quantity * PriceFactor(record.Rarity))));
        SetBonuses(cap, AffixBonuses(game, record.Affixes, baseCap.Bonuses));
        SetDescription(item, new LocalizedString(Describe(record)));
    }

    static RolledItem CopyOf(RolledItem r) => new()
    {
        LocalId = r.LocalId, BaseId = r.BaseId, Rarity = r.Rarity, Name = r.Name, ILvl = r.ILvl, UniqueId = r.UniqueId, Seen = r.Seen,
        Affixes = r.Affixes.Select(a => new RolledAffix { Id = a.Id, Tier = a.Tier, Value = a.Value, Style = a.Style }).ToList(),
    };

    /// <summary>The game saves at once (its own save, as its timer does every ten seconds), and then the Ember taken
    /// for it is written (Elites.TakeEmber): first the item, then the price.</summary>
    internal static void SaveNow(Game game)
    {
        if (!TestNoSave)
            try { game.LocalSave(); }
            catch (Exception e) { Log("One Style: the game could not save after enchanting (it saves again by itself): " + e.Message); }
        Elites.WriteProgress();
    }

    /// <summary>For tests that enchant many times in a row.</summary>
    public static bool TestNoSave;

    // ================================================================ the window

    static CanvasLayer? s_enchantLayer;
    public static bool EnchantOpen => s_enchantLayer != null && GodotObject.IsInstanceValid(s_enchantLayer);
    /// <summary>For tests and the review: the window's text once the new affixes have landed.</summary>
    public static string EnchantText { get; private set; } = "";
    public static bool EnchantRolling { get; private set; }
    static bool s_skipSpin;

    public static void CloseEnchant()
    {
        if (EnchantOpen) s_enchantLayer!.QueueFree();
        s_enchantLayer = null;
        EnchantRolling = false;
    }

    /// <summary>Does the step the item offers and opens the window: the item before on the left, after on the right, the
    /// new affixes tumbling for a moment before they land. Its buttons go on with the next step.</summary>
    public static void OpenEnchant(Game game, Item item, Node? bankPanel = null)
    {
        if (Godot.Engine.GetMainLoop() is not SceneTree tree) return;
        Item after;
        RolledItem record, before;
        Item? normalLeft = null;
        if (RecordOf(item) == null)
        {
            if (EnchantNormal(game, item) is not { } made) return;
            (after, record) = made;
            before = new RolledItem { BaseId = item.Id, Rarity = Rarity.Normal, Name = item.DisplayName.Singular, ILvl = record.ILvl };
            normalLeft = item;
        }
        else
        {
            if (EnchantUp(game, item) is not { } was) return;
            after = item;
            record = RecordOf(item)!;
            before = was;
        }
        RefreshSelected(bankPanel);
        CloseEnchant();
        CloseReroll();

        s_enchantLayer = new CanvasLayer { Layer = 118, Name = "OneStyleEnchant" };
        var shade = new ColorRect { Color = new Color(0, 0, 0, 0.5f), MouseFilter = Control.MouseFilterEnum.Stop };
        shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        shade.GuiInput += e =>
        {
            if (e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) return;
            if (EnchantRolling) s_skipSpin = true;   // a click while they spin lands them at once
            else CloseEnchant();
        };
        s_enchantLayer.AddChild(shade);
        var center = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        center.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        s_enchantLayer.AddChild(center);
        var panel = new PanelContainer { Theme = Style.Build(), CustomMinimumSize = new Vector2(760, 0) };
        StyleBoxFlat frame = Style.Box(Style.Window, 8, EmberColor.Darkened(0.45f), 1, 20, 16);
        frame.ShadowColor = new Color(0, 0, 0, 0.6f);
        frame.ShadowSize = 16;
        panel.AddThemeStyleboxOverride("panel", frame);
        center.AddChild(panel);
        var root = new VBoxContainer();
        root.AddThemeConstantOverride("separation", 14);
        panel.AddChild(root);

        string what = before.Rarity switch { Rarity.Normal => "ENCHANT", Rarity.Magic => "MAKE RARE", _ => "FOURTH AFFIX" };
        Label title = Style.Label(what, EmberColor, 20);
        title.HorizontalAlignment = HorizontalAlignment.Center;
        root.AddChild(title);

        var cards = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        cards.AddThemeConstantOverride("separation", 14);
        root.AddChild(cards);
        var (leftCard, _) = EnchantCard(game, normalLeft ?? after, before, null, "BEFORE");
        cards.AddChild(leftCard);
        Label arrow = Style.Label("▶", EmberColor, 26);
        arrow.VerticalAlignment = VerticalAlignment.Center;
        cards.AddChild(arrow);
        var (rightCard, fresh) = EnchantCard(game, after, record, before, "AFTER");
        cards.AddChild(rightCard);

        var footer = new HBoxContainer();
        footer.AddThemeConstantOverride("separation", 10);
        Label wallet = Style.Label($"Ember: {Ember(Elites.Progress.Ember)}", Style.Muted, 14);
        wallet.VerticalAlignment = VerticalAlignment.Center;
        footer.AddChild(wallet);
        footer.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
        // go on from here: the next step for the new item, and another of the same normal gear
        var next = new List<Button>();
        void Next(Item target, Offer? offer, string text)
        {
            if (offer == null) return;
            var b = new Button { Text = text, FocusMode = Control.FocusModeEnum.None, Disabled = true, TooltipText = offer.Blocked != "" ? offer.Blocked : offer.Tip };
            b.SetMeta("ok", offer.Blocked == "");
            b.AddThemeColorOverride("font_color", EmberColor);
            b.AddThemeFontSizeOverride("font_size", 15);
            b.Pressed += () =>
            {
                try { OpenEnchant(game, target, bankPanel); }
                catch (Exception e) { Log("One Style: enchanting failed: " + e.Message); }
            };
            footer.AddChild(b);
            next.Add(b);
        }
        Offer? up = EnchantOffer(game, after);
        Next(after, up, up?.Button ?? "");
        if (normalLeft != null && EnchantOffer(game, normalLeft) is { } again) Next(normalLeft, again, $"Enchant another  ·  {again.Cost} Ember");
        // and a reroll of the new item's numbers (Gemini: the morning crafting session goes on from this window)
        if (CanReroll(record) && HasRange(record))
        {
            int rc = RerollCost(record);
            var reroll = new Button { Text = $"Reroll  ·  {rc} Ember", FocusMode = Control.FocusModeEnum.None, Disabled = true,
                TooltipText = "Rolls this item's numbers again. The new numbers stay at once." };
            reroll.SetMeta("ok", Elites.Progress.Ember >= rc);
            reroll.AddThemeColorOverride("font_color", EmberColor);
            reroll.AddThemeFontSizeOverride("font_size", 15);
            reroll.Pressed += () =>
            {
                try { CloseEnchant(); OpenReroll(game, after, bankPanel); }
                catch (Exception e) { Log("One Style: reroll failed: " + e.Message); }
            };
            footer.AddChild(reroll);
            next.Add(reroll);
        }
        var close = new Button { Text = "Close", FocusMode = Control.FocusModeEnum.None };
        close.AddThemeFontSizeOverride("font_size", 15);
        close.Pressed += CloseEnchant;
        footer.AddChild(close);
        root.AddChild(footer);
        tree.Root.AddChild(s_enchantLayer);

        // the new affixes tumble through what this item could have had, then land one after another
        EnchantRolling = true;
        s_skipSpin = false;
        EnchantText = "";
        var pool = game.Data.TryGetObject(record.BaseId, out Item? bi) ? Affixes.Values.Where(a => a.Slots.Contains(SlotOf(bi)) && Fits(a, bi)).ToList() : new();
        var timer = new Timer { WaitTime = 0.05, OneShot = false };
        s_enchantLayer.AddChild(timer);
        int tick = 0;
        const int Spin = 14, Gap = 5;
        timer.Timeout += () =>
        {
            tick++;
            bool all = true;
            for (int i = 0; i < fresh.Count; i++)
            {
                var (label, final, tag, landed) = fresh[i];
                if (landed) continue;
                if (tick < Spin + i * Gap && pool.Count > 0 && !s_skipSpin)
                {
                    AffixDef d = pool[s_rng.Next(pool.Count)];
                    var (lo, hi) = d.Range(BestTier(record.ILvl));
                    label.Text = AffixLine(d, new RolledAffix { Id = d.Id, Tier = BestTier(record.ILvl), Value = Math.Round((lo + hi) / 2, 1) }, false);
                    label.AddThemeColorOverride("font_color", Style.Muted);
                    all = false;
                    continue;
                }
                label.Text = final;
                label.AddThemeColorOverride("font_color", Style.Good);
                tag.Visible = true;
                Pop(tag);
                fresh[i] = (label, final, tag, true);
            }
            if (!all) return;
            timer.Stop();
            timer.QueueFree();
            EnchantRolling = false;
            Pop(rightCard);
            foreach (Button b in next) b.Disabled = !b.GetMeta("ok", false).AsBool();
            EnchantText = string.Join(" | ", FindLabels(s_enchantLayer).Select(l => l.Text).Where(t => t != ""));
        };
        timer.Start();
    }

    /// <summary>
    /// One item card: icon, name in the rarity's colour, type and item level, then its affixes. With
    /// <paramref name="was"/> (the right card) the affixes the item did not have are marked NEW and returned, to land.
    /// </summary>
    static (PanelContainer Card, List<(Label Label, string Final, Label Tag, bool Landed)> Fresh) EnchantCard(
        Game game, Item item, RolledItem record, RolledItem? was, string caption)
    {
        Color rarity = Colors[record.Rarity];
        bool after = was != null;
        var card = new PanelContainer { CustomMinimumSize = new Vector2(330, 0) };
        StyleBoxFlat box = Style.Box(Style.Card, 6, after ? rarity : rarity.Darkened(0.55f), after ? 2 : 1, 14, 12);
        if (after) { box.ShadowColor = new Color(rarity.R, rarity.G, rarity.B, 0.25f); box.ShadowSize = 10; }
        card.AddThemeStyleboxOverride("panel", box);
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 6);
        card.AddChild(v);
        v.AddChild(Style.Label(caption, after ? rarity : Style.Muted, 12));

        var head = new HBoxContainer();
        head.AddThemeConstantOverride("separation", 10);
        var iconFrame = new PanelContainer();
        iconFrame.AddThemeStyleboxOverride("panel", Style.Box(new Color(rarity.R, rarity.G, rarity.B, 0.10f), 5, rarity.Darkened(after ? 0.1f : 0.5f), 1, 4, 4));
        iconFrame.AddChild(new TextureRect { Texture = item.Icon, CustomMinimumSize = new Vector2(52, 52), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered });
        head.AddChild(iconFrame);
        var names = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, Alignment = BoxContainer.AlignmentMode.Center };
        names.AddThemeConstantOverride("separation", 2);
        names.AddChild(Style.Label(record.Name, after ? rarity : rarity.Darkened(0.25f), 17));
        string baseName = game.Data.TryGetObject(record.BaseId, out Item? b) ? b.DisplayName.Singular : "";
        names.AddChild(Style.Label(record.Rarity == Rarity.Normal ? $"Normal  ·  {baseName}" : $"{RarityName(record.Rarity)} {baseName}  ·  item level {record.ILvl}", Style.Muted, 12));
        head.AddChild(names);
        v.AddChild(head);
        v.AddChild(new HSeparator());

        var fresh = new List<(Label, string, Label, bool)>();
        if (record.Affixes.Count == 0) v.AddChild(Style.Label("No affixes", Style.Muted, 14));
        foreach (RolledAffix x in record.Affixes)
        {
            Affixes.TryGetValue(x.Id, out AffixDef? def);
            string text = def != null ? AffixLine(def, x, false) : x.Id;
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 8);
            bool isNew = after && was!.Affixes.All(a => a.Id != x.Id);
            Label line = Style.Label(text, after ? Style.Text : new Color(0.72f, 0.74f, 0.78f), 14);
            line.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            row.AddChild(line);
            Label tag = Style.Label(isNew ? $"NEW  T{x.Tier}" : $"T{x.Tier}", isNew ? Style.Good : Style.Muted, 12);
            tag.VerticalAlignment = VerticalAlignment.Center;
            row.AddChild(tag);
            v.AddChild(row);
            if (isNew) { tag.Visible = false; fresh.Add((line, text, tag, false)); }
        }
        return (card, fresh);
    }
}
