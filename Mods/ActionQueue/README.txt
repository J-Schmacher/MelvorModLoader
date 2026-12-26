Action Queue 0.25.4  -  a mod for Melvor Idle 2
==============================================

Chains actions: do one thing until a goal is reached, then start the next. For example:
cut oak until you own 1,000 logs, burn them all, fish until level 30, then fight for 45 minutes.
Works with 16 skills including combat, dungeons and slayer tasks. Not a cheat.
It also plans for you ("I want 100 Steel Platebodies" -> the steps), keeps several queues
under a name, and turns a queue into a short code you can share.

Tested with game version 0.11.9 (the update of 21 December 2026) and Melvor Mod Loader 0.3.2.


REQUIRES
--------
Melvor Mod Loader 0.1.3 or newer. Install the loader first.


INSTALL
-------
1. Open the game folder
   (Steam > right-click Melvor Idle 2 > Manage > Browse local files).
2. Extract this zip there. The mod ends up in the "mods" folder:
      mods\ActionQueue\ActionQueue.dll
3. Start the game.


HOW TO USE
----------
Open a character and press F6 (or pick it from the Mods button in the top bar; the key can be changed there).
Drag the window by its title bar to move it; it opens where you left it. Double-click the title bar
to put it back in the middle. Drag its right edge to make it wider, or the grip in its bottom-right
corner to make it wider and taller (the step list gets the room). A double-click on that grip gives
it back its normal size. In the list's title row, the thin handles after "Do" and "Until" set those
columns' widths; a double-click on one puts the normal widths back. All of it is kept for next time.
  1. Pick a skill and what to do (or press "Use my current action"). Click the list and
     type to search; arrows and Enter work too. The list is grouped like the skill's own
     page, in the game's order. Things you have not unlocked yet are dimmed with the level
     they need (you can still queue them for later); quest-only targets appear only while
     their quest step is active, as in the game.
  2. Pick when the step ends: when it stops by itself, when you own a number of an item,
     when you have made a number more of an item (whatever the bank already holds),
     when it has been done a number of times, when a skill reaches a level, after a
     number of minutes, or when only a number of an item are left (for example: fight
     until only 5 of your food are left).
     A goal is filled in for you (since 0.25.3): an action that never runs out by itself
     (cutting, mining, fishing, a fight, thieving, agility) gets "I get this many more"
     of what it makes, 100, or "done this many times" when it makes nothing of its own;
     one that uses up materials (smithing, cooking, burning logs...) gets "it stops by
     itself (out of materials)". If you pick "it stops by itself" for an action that never
     runs out, the form says so in red: such a step would keep the next steps from starting.
     "Done this many times" counts each finished action, the way mastery does: every
     catch at a fishing spot (whatever fish it gives), every hit on a tree or rock,
     every finished bar or potion, every lap of an agility course, every monster killed.
     For that goal the food you are eating is filled in (or, with none chosen, the food
     your bank has most of) and the number starts at 5.
     For the item goal, the item is filled in with what the chosen action makes
     (Smithing: Gold Bar -> Gold Bar). Type in the search box to count another item.
     "It has used up this many of an item" counts only what the step's own skill used
     (the game's "Ingredients Spent"); the item is filled in with what the recipe uses.
     It also counts the food the step's food slot ate (Thieving, Agility, a fight) and, in a
     fight, the runes your spells used and the arrows, bolts or other ammo you shot. Food
     your preservation chance kept is not counted: only what really left the bank.
     "A skill reaches this level" also lists Agility's techniques right after Agility
     (Climbing, Jumping...; see AGILITY TECHNIQUES).
     Astrology has two more goals (see ASTROLOGY). Every skill also has "a mastery task
     is complete" (see MASTERY TASKS). A fight, Thieving and Agility also have "the food
     runs out" (see FOOD). A skill that uses up potions or oven mitts also has "a toolbelt
     item runs out" (see TOOLBELT). "I have this much currency" waits for your wallet
     (see CURRENCY).
  2b. Tick "or" to give the step a second goal: a row "or until ..." appears. "+ or" at
     the end of that row adds another one, up to four goals on a step, and "-" takes the
     last one away again. The step is over when any one of its goals is reached, and its
     state says which one ended it. For example: thieve the Bandit Chief until a Gold Topaz
     Ring is in the bank, or until 780 Salmon are used up, or for 2 hours. Every goal keeps
     counting through pauses, "start over" and closing the game.
  2c. Tick "only if" to take the step only when something holds as its turn comes: a skill
     is at least (or below) a level, the bank holds at least (or fewer than) a number of an
     item, the bank holds fewer of one item than of another, or the wallet holds at least an
     amount of a currency (see ONLY IF).
  2d. For a recipe that makes something to put on (arrows, bolts, javelins), to put in a
     toolbelt (potions, oven mitts) or fishing bait, a box "then equip it" (or "then put it in
     the Mining toolbelt", or "then use it as Fishing bait") shows under the form. Ticked, Add
     step also adds an Equip step for it right after. That step puts on all of them the bank
     holds, or makes the bait the one Fishing uses; gear waits for the game to be open, the
     toolbelt and the bait do not (see EQUIP and BAIT).
  2e. For a slayer step or a dungeon, tick "switch loadout for each monster" to give melee,
     ranged and magic monsters a loadout each, and a few single monsters one of their own
     (see LOADOUT BY MONSTER).
  3. "Add step". Repeat for the next steps, then "Start the queue".
  New steps go to the end of the list. Tick "Add at the top" (top right, in the row with
  "Saved queues") to put them first instead: the button then reads "Add step at the top",
  and each step you add goes above the last one. In lanes it goes to the top of its lane.
  A running step is not interrupted: the new step starts as soon as there is room (one
  step at a time: when the running one is over). The box is remembered for each character.
  A step can also sell, equip, take something off, or go on with a saved queue: choose
  "Sell from the bank", "Equip", "Unequip" or "Go to a saved queue" at the end of the skill
  list (see SELLING, EQUIP, UNEQUIP and GO TO A SAVED QUEUE).
While the queue runs, one line at the top of the screen shows the current step.
The list's Time column shows how long a running step has been at it, and how long a finished
one took. Only the time a step really runs counts, not the time it waits for materials or a
free slot; after a pause it carries on from where it was. With "start over at the end" on, a
step that waits for its turn in the next round shows last round's time in brackets.
The Time column also says about how long a step still needs: "~12m" before it starts and
"0:42 · ~12m" while it runs. While it runs the number comes from the pace the step has kept so
far; before that from the recipe's own time at your current speed. A step whose time cannot be
told honestly (a fight, a hunt, a level, a mastery task, one that stops by itself) shows none.
A step that may run short of a material says so in its State column before its turn: "may run
short of Iron Ore: ~200 needed, ~100 by then". It is counted from what the bank holds now and
what the steps before it make and use this round, with your preservation chance. Only what can
be counted is judged: after a step with no plain end, a fight or thieving, another lane's work,
an equip or a "go to", the items involved are left alone. Luck can still go either way, so no
warning does not promise there is enough. It is only a warning: the step still runs and ends
as always when the materials are gone. "~12m" in the Time column is the time left, not the
total; a step with an "or" goal shows none (another goal may end it sooner).
Steps can be moved up and down at any time, also while the queue runs: a running step
is not interrupted, and the new order decides what comes next. Right-click a step (or several
selected ones) for "Move to top": they go first in their lane, in their order. A sale, an
equip or a "go to a saved queue" put above a running step waits until that step is over, and
in lanes a lane still does one step at a time.
The buttons for the selected step are right under the list: Edit, Move up, Move down, Run
from here and Remove. An empty list says how to fill it, and the line at the bottom of the
window reminds you of the double-click, dragging and the right-click menu. "Clear all" asks
first: press it twice. "Start the queue" waits until there is a step, and while the queue
runs it reads "Pause the queue".
Under the list, "Queue options" opens what you set once: what the character does while the
queue waits and after it, "Also when the queue is not running", the game's Create button,
"Stop the queue when" and "When it ends, start the saved queue". Closed, its row says in a
few words what is set there.
To change a step, double-click it (or select it and press "Edit", the first button under the
list): the step is shown in the form above and its row in the list is marked. Change
what you like and press "Save step N": it stays in its place ("Cancel" leaves it as it
was). A running step that is changed starts again with its new settings; one that is
already done this round stays done.
To jump, select a step and press "Run from here" (or right-click the step): the queue goes on
from that step. The steps before it are skipped this round (one that runs is stopped), and the
step and the ones after it start afresh, also when they were done. With lanes only that step's
lane jumps; the other lanes go on. A queue that is not running is started from that step.
"Remove finished" (at the right of the "Queue options" row, under the list) takes out the steps that are over: done, skipped or
not taken. A step that runs or waits stays. With "Repeat the queue" on, a finished step
only waits for the next round, so it stays (with lanes, the lanes that run once are cleared).
Like "Remove", it changes the list on screen; a saved queue keeps its steps until you save it.
Several steps at once: Ctrl+click (or Shift+click) selects more than one step. Drag them to
move them: a line shows where they go between two steps, and on a lane's heading they go to
the end of that lane. A running step keeps running wherever it goes. Remove, Move up, Move
down and the lane button work on all the selected steps; Edit and "Run from here" on one.
Right-click a step for "Move to top", Copy, "Paste after the selection", Duplicate (also
Ctrl+C, Ctrl+V and Ctrl+D while the list has the focus), "Save selected as a queue..." and
Remove. Pasted steps go right after the last selected step, in its lane (with nothing
selected: at the end, or at the top with "Add at the top" ticked). Each row shows its
skill's picture (a sale or an equip shows the item's).


THE GAME'S OWN BUTTONS
----------------------
On the Smithing, Crafting, Fletching, Runecrafting, Beastcrafting, Cooking and Herblore
pages of the game:
  - "+ Queue" (in the right end of the game's Create button) puts the selected recipe at the
    end of the queue, with the stop option you chose on the page: Recipe Creations, Products Owned,
    Products Gained, Ingredients Spent, Ingredients Remaining or Reach Level (no stop
    option: until it stops by itself). It works even while you lack the materials.
    It always adds at the end, also with "Add at the top" ticked in the queue window.
    If it is in the way there, untick "Show the "+ Queue" button on the game's recipe pages"
    under "Queue options" in the queue window.
  - With "The game's Create button adds to the queue" ticked in the queue window, Create
    reads "Add to queue" and does the same. With nothing left in the queue, the recipe is
    started through the queue at once, so the next one you add lines up behind it.
    A paused queue stays paused (press Start). Off by default.
  - The game's Stop button on a step the queue is running ("Stop Cutting", "Stop",
    "Run"...) takes that step out of the queue, and the queue goes on with the next one.
    Clicking the very tree or rock the step is working on does the same, as the game stops
    it then. Starting something else (another skill, tree or monster) does not take a step
    out: the queue pauses, or with Multitask room the step goes on beside it.
    A saved queue keeps the step; only the list on screen changes.
  - A stop option that counts money (not an item) cannot be queued yet; the mod says so.


PLAN AN ITEM
------------
Press "Plan an item" at the top of the window.
  1. Choose "Make" (this many more than you have) or "Own in total" (until the bank
     holds this many), type the number and pick the item.
  2. The planner follows the recipes back to what has to be gathered (armour <- bars <- ores),
     takes off what your bank already holds, and lists the steps with the time they take.
  3. "Add these steps to the queue" puts them at the end of the queue. They are ordinary
     steps: reorder, remove or mix them with steps you add by hand. With "Add at the top"
     ticked the button reads "Add these steps at the top": they go first, in their order, and
     the plan then counts only what runs now, not the steps that will come after it.
"every material" (under the item) is for a queue that starts over. Every material
gets its step, none is skipped because the bank already has some. Each material step tops
the bank up to what one round needs ("I own this many"), so a round only gathers what the
round before used and nothing piles up. With "Make" the item itself is "make this many
more", so every round makes it again. With "Own in total" it stays "until I own this many":
a round only makes what was used since, and the bank stays at the number you asked for.
"every material" is ticked by itself while "Repeat the queue" is on for the plan's lane.
"skip if enough in the bank" (under the item, with "Own in total" only) gives every step of
the plan the same "only if the bank holds fewer than N" of the item, N being your number. A
round in which the bank already holds N then takes none of the chain: with 10 Iron Daggers in
the bank, the ore is not mined and the bars are not smelted. Each step is looked at when its
turn comes (see ONLY IF), and one that has started carries on. A "then sell them" step is not
skipped. A round in which nothing in the queue is taken ends the queue: it does not wait for the
bank to run low again (for that, give it something else to do, or use lanes). The box is ticked by itself while "Repeat the queue" is on, like "every material".
Several plans can be added one after another. A later plan knows what the earlier ones will
make and use up, so two plans never count on the same ore. A step with an "only if" counts
when it would be taken by what the bank holds by its turn. With "Add at the top" a plan goes
before the other steps, so it counts only what runs now.
The planner only uses what you can do now: when a faster recipe needs something you have not
unlocked (Headless Bolts from Ironsteel Bars), it takes the one you can do (from Iron Bars).
Yellow lines are items to bring yourself: no skill makes them (monster drops, shop items),
or every recipe for them is still locked. An item you cannot make at all yet is not planned.
"then sell them" (under the item) adds a last step that sells what the plan made;
with "Make", what you had before is kept.
Times are for normal game speed and are a forecast, not a promise.


SIDE BY SIDE (WITH THE MULTITASK MOD)
-------------------------------------
On its own the queue does one step after another. With the Multitask mod installed and
its slots switched on, the queue runs as many steps at once as Multitask has room for:
one extra slot = two steps, two = three, up to all 16 actions of the game.
  - The fish are cooked while more are being caught, and a third step can mine meanwhile.
  - A step that needs what an earlier step makes waits for it (in piles of about ten)
    instead of being skipped.
  - "Until I own N" then counts what was gathered, so a step that uses the item up as
    it comes does not make the gathering step run twice as long.
  - Two steps for the same skill still run one after the other.
  - The button "Side by side" at the bottom of the window switches this off again.
  - A step also waits when something you run yourself is making what it needs: mine the
    uncut gems by hand and the queue's crafting step waits for more instead of ending.


LANES (SEVERAL QUEUES AT ONCE, WITH THE MULTITASK MOD)
------------------------------------------------------
With Multitask slots switched on, a "Lane" list appears next to "Add step" (and next to the
planner's Add button). Lanes are queues of their own that run at the same time:
  - Every lane does its own steps one after another. For example lane 1 cuts logs and
    burns them, lane 2 fishes and cooks, lane 3 fights.
  - The list shows each lane under its own heading. "Lane 1 > 2" at the bottom moves the
    selected step into the next lane; Move up / Move down move it inside its lane.
  - A step that needs what another lane makes waits for it (cooking in lane 1 waits for
    the fishing in lane 2).
  - "Repeat the queue" works per lane: a short lane starts again as soon as it is
    through and does not wait for a long one. Under the list, "Lanes that start over" has a
    box per lane: untick one and that lane runs once and stays finished while the others
    keep going round. A lane whose round did nothing but Equip and Unequip steps stays
    finished as well (see UNEQUIP).
  - As many lanes run at once as Multitask has room for; two lanes that use the same skill
    take turns. With every step in lane 1 the queue works as one list, as before.
  - Up to 16 lanes: the list offers as many lanes as Multitask runs actions at once. A
    lane that still has a step in it stays in the list until you move the step out.
  - Lanes are kept in saved queues and share codes.


SELLING
-------
Choose "Sell from the bank" at the end of the skill list, pick the item and how many to keep
(0 sells all of them). For example: smith 1,000 Iron Bars, then sell all but 100.
  - The sale waits until the steps before it are finished (in lanes: the steps before it
    in its own lane), and nothing after it starts before it is done.
  - It sells through the game's own sale, at the game's price. A stack you have locked in
    the bank is never sold. With nothing to sell, the step simply ends.
  - It also sells while the game computes the time you were away.


EQUIP
-----
Choose "Equip" at the end of the skill list, then what to put on:
  - The game's loadouts are at the top of the list: the step switches to that loadout
    (its gear, food, prayers and spells), as the game's own loadout buttons do. A locked
    loadout is skipped.
  - Below them is every piece of gear, grouped by kind, with how many your bank holds.
    You can also pick something you do not have yet: arrows an earlier step makes, say.
  - A stack (arrows, bolts, javelins...) goes on whole, but for "keep": that many stay in
    the bank (0 puts all of them on). It is added to what you already wear. Any other
    piece of gear is simply put on, in a free slot of its kind if there is one.
  - Nothing to put on (none in the bank, or it is already worn) simply ends the step.
    Requirements you do not meet skip it with the reason; if the game does not put it on
    (a bank too full to take back what comes off), it is skipped as well and says so.
  - Like a sale, it waits for the steps before it, and nothing after it starts before it
    is done. Gear is only changed while the game is open: while the game works out the
    time you were away, the step waits ("waits for the game to be open").
  - Below the gear come the toolbelt items (potions, oven mitts, utilities, tools), grouped
    by the skill whose toolbelt takes them: the step puts the item in its toolbelt slot, also
    while the game is closed (see TOOLBELT).
  - At the end of the list is the food. Pick one and, next to it, the skill that eats it
    (a fight, Thieving, Agility): the step makes it that skill's food, as the skill's own food
    box does (see FOOD).
  - After the food comes the fishing bait: the step makes it the bait Fishing uses (see BAIT).
  - With the One Style mod: its Magic, Rare and Unique items work in Equip, Sell and item
    goals. The lists show the ones you own (in the bank or worn), in their rarity colour,
    with their affixes when you point at them. A step for one you have since sold is
    skipped with "this rare item is no longer owned".
Example (start over at the end ON): fight the Golbins (the step ends when the arrows run
out) -> Fletching: Bronze Arrows, make 500 more -> Equip: Bronze Arrows, keep 0 -> again.


LOADOUT BY MONSTER
------------------
A slayer step or a dungeon fights many monsters, and each may want other gear. Choose
"Slayer tasks of ..." or a dungeon, then tick "switch loadout for each monster" under the
step's goals. A second row appears:
  - "melee monsters", "ranged monsters", "magic monsters": the loadout for every monster that
    fights with that style. It is one of the game's four loadouts, with its gear, food,
    prayers and spells. "(keep)" switches nothing for them. The combat triangle helps here:
    magic does best against melee monsters, melee against ranged ones, ranged against magic.
  - "+ one monster" adds a row for one monster, up to three: its own loadout, which comes
    before its style's. "(keep)" on such a row means no switch for that monster at all. The
    step's own monsters (the master's areas, the dungeon's) are at the top of that list.
  - Next to the box, a slayer step shows the master's task now and the loadout it would get.
While the step runs, the queue switches each time a different monster appears, while it
spawns and before the fight starts, so no attack is cut short. On a slayer step that is also
how a new task's loadout goes on: as its first monster spawns. A step starts in the loadout
of its first monster, so a loadout that cannot attack (a bow and no arrows) does not keep it
from starting when the rule names another one.
  - A loadout you pick by hand stays until a different monster comes. When the step starts
    again (the next round, Run from here, Start after a pause) its rules are applied again.
  - A locked loadout, or one this game does not have, is not switched to, and the step's
    state says so. A loadout that cannot attack (out of runes, out of arrows) is switched to
    anyway, and the step ends as any fight does, saying which loadout ran dry:
    "done: out of runes (in 'Magic' for Golbin)".
  - The State column says the loadout in use: "running 12 / 50 (in 'Magic' for Golbin)".
    Point at the step's goal to see all of its rules.
  - Gear is only changed while the game is open. While the game works out the time you were
    away, a monster that needs another loadout than the one on is not fought in the wrong
    gear: the step stops its fight and "waits for the game to be open (loadout ...)". Once
    you are back it goes on in the right loadout. A monster that needs no change is fought
    as usual while you are away.
  - A loadout has its own food and toolbelt. "The food runs out" and "a toolbelt item runs
    out" look at the loadout in use, and an Equip step for a potion fills the toolbelt of the
    loadout worn at that moment.
  - When the step is over the last loadout stays on. If the next step needs other gear, put
    an Equip step with a loadout before it.
  - With lanes, an Equip or Unequip step in another lane changes the same gear the fight
    uses.
  - Elements (fire, water...) are not part of the rules.
  - A share code with these rules starts with AQ12: (older versions refuse it).


FOOD
----
A fight, Thieving and Agility each eat from their own food box. Two things work with it:
  - Equip, then a food from the end of the list, then the skill that eats it: the step puts
    that food in the skill's food box. Only while the game is open, like other gear. No food
    of that kind in the bank skips the step; a food that is chosen already simply ends it.
  - "the food runs out" as a goal (or as the second goal, "or until"): the step ends when the
    food its skill has chosen is gone from the bank. It follows whatever food the box holds
    when the step runs, so an Equip step before it can change the food and the goal still
    fits. With no food chosen, or none left, the step ends at once and says so.
Example (start over at the end ON): Cooking: Shrimp, make 200 more -> Equip: Shrimp for
Thieving -> Thieving: Bandit Chief until the food runs out -> again.


BAIT
----
Fishing uses up the bait chosen in its bait box, one for each catch (unless your preservation
keeps it). Equip, then a bait from the "Fishing bait" group at the end of the list: the step
makes it the bait Fishing uses, as the bait box does. This also works while the game is
closed. No bait of that kind in the bank skips the step; a bait that is chosen already simply
ends it. For a Cooking recipe that makes bait, "then use it as Fishing bait" under the form
adds this step right after the recipe step. "Use up N" on a Fishing step counts the bait it
used (one its preservation kept is not counted).
Example (start over at the end ON): Cooking: Basic Bait, make 200 more -> Equip: Basic Bait
as Fishing bait -> Fishing until 200 Basic Bait are used up -> again.


TOOLBELT
--------
Potions, oven mitts, utilities and tools go in a skill's toolbelt (the "Equipment Loadout"
panel at the right of the skill's page; the game's quests call it the toolbelt). The game
takes one out of its slot each time it is used (the oven mitts: each cooked recipe, unless
your preservation chance keeps it) and leaves the slot empty when the last one is gone. It
never puts more in from the bank by itself. What the queue does with it:
  - Equip, then an item from the toolbelt groups ("Cooking toolbelt", "Combat toolbelt"...):
    the step puts it from the bank into its slot through the game's own toolbelt. A potion
    goes in whole but for "keep" (that many stay in the bank), on top of the same potion if
    it is already there. Another item in that slot goes back to the bank, as in the game. A
    tool simply goes in. Unlike gear, this also works while the game is closed.
    None in the bank skips the step (or ends it, when some is still in the toolbelt); a slot
    you have not unlocked yet skips it with the reason.
  - "a toolbelt item runs out" as a goal (or as an "or" goal): pick the item; the ones in the
    skill's toolbelt now come first. The step ends when none of it is left in the toolbelt.
    With none in it when the step comes up, the step ends at once and says so.
  - With a combat loadout, switch the loadout first and put the potion in after it. A loadout
    brings its own toolbelt, so a potion put in before the switch stays with the old loadout.
Example (start over at the end ON): Equip: Rabbit Oven Mitts -> Cooking: Shrimp until no
Rabbit Oven Mitts is left in the toolbelt -> again. Each round puts in what the bank has, so
the mitts are always in use. Once the bank has none left, a round has nothing to do and the
queue ends. Tick "or" and add "a toolbelt item runs out" for a potion to watch both.
To take a potion or a tool out again, use an Unequip step (see UNEQUIP).


UNEQUIP
-------
Choose "Unequip" right under "Equip" in the skill list, then what to take off. What you are
wearing and what sits in a toolbelt now are at the top of the list; everything else follows,
greyed out but still there to pick (a step before it may put it on).
  - A toolbelt item (potion, oven mitts, utility, tool) comes out of its slot, all of it, and
    goes back to the bank. This also works while the game is closed, like putting it in. It
    is taken out of the toolbelt of the skill the step names, never out of another one.
  - Gear comes off and goes back to the bank, a stack of arrows whole. Only while the game is
    open, like putting it on.
  - A combat loadout brings its own gear and toolbelt, and only the loadout in use is touched.
    To take something out of another loadout, switch to it first (an Equip step can do that).
  - Nothing to take off (not worn, or not in the toolbelt) simply ends the step, so a queue
    that starts over can take the same thing off every round.
  - If the bank has no room for it, it stays where it is, the step says "bank full" and the
    queue goes on. Keep a free bank slot (or a placeholder) for it.
  - It waits for the steps before it, like Equip, and "only if" works with it too.
  - With "start over at the end" on, a round in which only Equip and Unequip steps did
    something does not start over: the queue ends. Putting a potion in and taking it out
    again would otherwise go on for ever once the work in between has nothing left to do.
Example: Equip: Cooking potion -> Cooking: Shrimp for 30 minutes -> Unequip: Cooking potion.
What is left of the potion goes back to the bank instead of being used by the next cooking.


GO TO A SAVED QUEUE
-------------------
Choose "Go to a saved queue" at the end of the skill list and pick one of your saved
queues. When every step before it is over (with lanes: every lane), the queue goes on
with that saved queue, from its first step, as if you had loaded it. Put it last to chain
queues: "Smithing day" -> "Fishing evening" -> back to "Smithing day".
  - The steps on screen are kept the way loading always keeps them (a changed or unsaved
    queue as "Unsaved queue (auto)"). In lanes it waits until every other lane is through;
    steps after it in its own lane are not done (the queue goes on with the saved queue).
  - A name that no longer exists skips the step.
  - To make it stop at a point (train Magic until level 30, then something else), give the
    saved queue its own stop: load it, choose "Stop the queue when", and save it again
    under the same name. The go-to step then says when that queue stops. What comes after it
    is the character's "When it ends, start the saved queue" (it is not saved with a queue).
  - Saved queues that only send each other round stop: when the chain comes back to a
    queue it already left without anything being done since, the queue ends and says so.
    Any number of queues that do nothing for now (things you have not unlocked yet) can be
    passed on the way to one that works. Putting on gear, a loadout or food does not count as
    doing something here (it can be undone and done again for ever).
  - It also works while the game is closed. Share codes keep it (as a name: the other
    player needs a saved queue with that name).


ASTROLOGY
---------
With Astrology chosen, the goal list has two more entries:
  - "node unlocks of this constellation are earned" [number] [minor/major]: minor counts
    the node unlocks the constellation's Knowledge has earned (the ones you have already
    clicked count too). Major counts the major unlocks those minor ones are worth, one
    for every few, as the game gives them; you do not have to click the minor nodes for it.
    Already earned: the step ends at once ("nothing to do").
  - "an astrology event has been seen this many times" [number] [event]: the list holds
    the events that constellation can show (also the ones inside its event tables). Only
    the events seen after the step starts count. Tip: while one bonus event of the game is
    waiting or active, the game does not roll another bonus event.
  Both work with "or" too: "until 10 minor node unlocks are earned, or for 30 minutes".


ONLY IF
-------
"Only if", under a step's goals, decides whether the step is taken at all. When the step's
turn comes and it does not hold, the step is not taken this round and the queue goes on with
the next one. For example, in one loop that makes every kind of bar: mine coal only if Mining
is level 85+, so no coal is mined for Dragonite Bars before you can mine the ore.
  - Seven kinds: "a skill is at least level" and "a skill is below level" (every skill, and
    Agility's techniques); "the bank holds at least" and "the bank holds fewer than" a number
    of an item; two that compare two items in the bank: "the bank holds fewer [item] than
    [item]" and "the bank holds at least as many [item] as [item]"; and "the wallet holds at
    least" an amount of a currency (see CURRENCY).
  - The two that compare two items make a pair that takes turns, round after round: make 1,000
    Air Runes only if the bank holds fewer Air Runes than Earth Runes, and 1,000 Earth Runes
    only if it holds at least as many Air Runes as Earth Runes. On a tie the second step is
    taken, so the loop never stops there. Two steps that both say "fewer ... than" are both
    not taken on a tie, and a round in which nothing is taken ends the queue. Both steps can
    run in one round: the Air Runes made by the first can turn the comparison before the
    second one's turn.
  - Next to it you see the number now and whether it holds ("now 61: not met"; for two items
    "now 800 vs 1,000: met").
  - It is looked at once, when the step's turn comes. A step that has started is never
    stopped by it, also when it waits for materials or you pause and start again.
  - A Sell, Equip or "Go to a saved queue" step is looked at once the steps before it are
    through.
  - A step that was not taken shows "not taken: only if Mining is level 85+ (now 61)" in
    grey: nothing went wrong.
  - With "Repeat the queue" it is looked at again every round, so the same loop starts
    doing the step once you have the level. In lanes, a lane that took nothing because of it
    starts again as soon as it holds, while another lane keeps the queue going.
  - Side by side (Multitask), a step whose "at least" condition an earlier step is still
    working on (that step trains the skill or makes the item) waits for it first. The other
    kinds are simply looked at when the step's turn comes.
  - A round in which nothing at all could be taken still ends the queue, as before.
  - It is kept in saved queues and share codes (AQ8:..., or AQ9:... with the kinds 0.20.0 added,
    or AQ14:... with a currency).


CURRENCY
--------
"I have this much currency" is a goal like the others: pick the amount and the currency (every
currency of the game: gold, Slayer Coins, Prayer Points...), e.g. thieve until you have
10,000,000 gold, or fight slayer tasks until you have 50,000 Slayer Coins.
  - It reads the wallet, so all of it counts: what the step earns, sales, and what you had
    before. Already there when the step's turn comes: the step is done at once.
  - It also works as an "or" goal, as "only if" ("the wallet holds at least", e.g. take a step
    only if the wallet holds 1,000,000+ gold) and in "Stop the queue when".
  - Side by side, a step whose "only if" is about a currency does not wait for an earlier
    step: it comes from too many places to tell which step brings it.
  - A currency your game does not have (a code from another version): the step is skipped,
    an "or" goal for it never ends the step, and an "only if" for it is never met.


MASTERY TASKS
-------------
"a mastery task is complete" ends a step once one of the Mastery Guild's tasks is done, e.g.
fish at Deep Blue until the task "Catch Deep Blue 8,000 times" is complete.
  - The list holds the tasks of the step's skill. For a fight it holds the tasks of Attack,
    Strength, Defence, Hitpoints, Ranged, Magic, Prayer and Slayer.
  - The tasks for the chosen target come first, from the easiest, and the next one you have
    not done yet is picked for you. The others follow by tier. Click the list and type to
    search.
  - For a recipe that also means the tasks of its group: a Copper Sword gets "Create 500
    Copper Gear Melee Weapons" (not the armour, not another metal), and something made from
    Dragonite Bars gets "Preserve 50 Dragonite Bars". The task that names the recipe itself
    comes first, then its group, then its bars or other materials.
  - Next to each task you see how far it has come ("1,234 / 2,500", or a percent).
  - Tasks you have done are dimmed. You can still pick one (for a share code or another
    character), but a step waiting for it ends at once.
  - A task reads as it does in the game's Mastery Guild ("Cut 2,000 Yew Tree"). Its extra
    conditions are part of it ("... while Enemy Combat Level is 1-9"). The step only ends
    when the game marks the task complete, so let the step do what the task asks.
  - It also works as the second goal ("or"), and in "Stop the queue when", where the
    list holds every skill's tasks with the skills of the queue on top.
  - The queue only reads the task. The game does the counting, also while it is closed.
  - A task your game does not have (a code from another version) is skipped with a note.


AGILITY TECHNIQUES
------------------
Agility's techniques (Climbing, Jumping, Evading, Balancing, Rappelling) each have their own
level. "A skill reaches this level" lists them right after Agility, e.g. run a course until
"Agility: Climbing technique" reaches level 20.
  - A technique goes up to level 40. Picking one lowers a higher number to 40, and a step
    waiting for more than that ends when the technique gets to 40.
  - A technique you have not unlocked yet says "(locked)". You can still pick it.
  - The course path you chose on the game's Agility page trains the techniques of its
    obstacles. If the path running now gives no XP to the technique the step waits for, the
    step says "this path gives no Climbing technique XP: pick another path on the course".
    It keeps running (another goal of it, or another lane, may still end it).
  - It also works as the second goal ("or") and in "Stop the queue when".
  - The level is read from the game, also while the game is closed.


WHEN THE QUEUE WAITS OR ENDS
----------------------------
Under "Queue options" (below the list): "While waiting, and when done, do" [skill] [action].
Pick something there (or press "Use my current action") and your character never stands
still:
  - While every step that is left is waiting (for materials, for its skill to be free),
    this action runs in the free slot. When a step can go on, it makes room again.
  - When the queue has finished, this action starts and simply keeps going.
  - It only ever takes a free slot. Your own actions are never stopped for it. Without the
    Multitask mod it only runs after the queue has finished.
  - It is not started when it would use up what a waiting step needs.
  - Press Stop on it in the game and the queue leaves it alone until you start the queue
    again. If it is a fight and your character dies, it does not walk back in.
  - "Also when the queue is not running" (a check box under it, off by default): the
    action then also runs while the queue is paused, finished or not used at all,
    whenever your character does nothing. Press Stop on it (or on anything else) and it
    waits until you start something yourself; when that ends, it comes back. It waits a
    few seconds after a character is opened.
  - "Nothing" switches it off. The choices are kept per character.
Under it, "When it ends, start the saved queue" [saved queue] starts one of your saved queues, from
its first step, once this queue has ended: its steps are done ("Repeat the queue" off), or
its own stop was reached (see below). Pausing, emptying the queue or stopping its last step
yourself does not count. A queue never starts itself again this way, so when the saved queue
you picked ends, the queue finishes and the idle action takes over. "nothing" switches it off;
a saved queue you have since deleted is shown as "(no longer saved)" and the queue simply ends.
It is a setting of the character, like the idle action, not part of a saved queue.


STOP THE WHOLE QUEUE WHEN
-------------------------
Under the buttons: "Stop the queue when" [what] [number] [item or skill] [when]. Once
that is reached, every step stops and the queue ends, also with "Repeat the queue" on and
in lanes, and also while the game is closed. The action under "While waiting, and when done, do"
then takes over (or the saved queue under "When it ends, start the saved queue").
  - [when] is "at once" (the queue stops the moment it is true, in the middle of a step) or
    "when a round is over": the queue first finishes the round it is in, so a sale or an equip
    at the end of the round still happens. In lanes, a lane that is through does not start
    over while it is true, and the queue ends once every lane is through. Started while it is
    true already, the queue does one round and then stops.
  - "the bank holds this many of an item": e.g. thieve, fish and cook round after round until 1
    Bandit Gloves is in the bank, then stop.
  - "a skill reaches this level", "only this many of an item are left", "a mastery task is
    complete" (see MASTERY TASKS), "I have this much currency" (see CURRENCY).
  - "never: the steps decide" switches it off (the queue ends when its steps are done, as
    before).
  - Pick the kind first, then the item, skill or currency. Until you pick one the queue has
    no stop of its own, so nothing left over from before can stop it by surprise.
  - Already reached when you set it or press Start: the window says so, and the queue stops
    or does not start ("at once"), or does this one round ("when a round is over").
  - A sale or an equip step that brings you there ends the queue at once: the next step does
    not start.
  - It also works while the game is closed, and since 0.16.0 it ends a running fight then
    too.
  - It looks twice a second, so a very fast action can make one or two more.
  - It is kept with the queue, in saved queues and in share codes. "Clear all" takes it
    away too.


SAVED QUEUES AND SHARE CODES
----------------------------
Press "Saved queues" at the top of the window.
  - Type a name and press Save: the queue below is kept under that name.
  - "Save selected" next to it keeps only the steps selected in the list, as a queue of its
    own. The queue below keeps its name and all its steps. Steps of one lane become one list
    that starts over as that lane did; the queue's own stop is not taken along.
  - Select a saved queue and press Load (or double-click it) to put it in place of the
    queue below. The list at the very top of the window does the same in one click.
  - A queue that is running keeps running when you switch: it goes on from the first step
    of the new one.
  - If the queue on screen was never saved, or was changed, it is kept as
    "Unsaved queue (auto)" when you load another one. Nothing is lost by switching.
  - "Copy share code" turns a queue into a short text (AQ1:... or, when it uses an "or"
    goal, an astrology goal, an Equip or a "Go to a saved queue" step, AQ2:...; with a
    "Stop the queue when", AQ3:...; with food for a skill, "the food runs out" or a stop
    "when a round is over", AQ4:...; with a step of three or four goals, AQ5:...; with a
    toolbelt item or "a toolbelt item runs out", AQ6:...; with an Agility technique as a level
    goal, AQ7:...; with a step's "only if", AQ8:...; with "below", "fewer than" or two items
    compared in it, AQ9:...; with a bait for Fishing, AQ10:...; with an Unequip step,
    AQ11:...; with a loadout for each monster, AQ12:...; with a currency as a goal, an "only
    if" or the stop, AQ14:...; with a hunt's own trap or bait, AQ15:...). Paste it in a
    chat. A
    version older than 0.10 cannot read an AQ2 code, one older than 0.12 an AQ3 code, one
    older than 0.13 an AQ4 code, one older than 0.15 an AQ5 code, one older than 0.17 an AQ6
    code, one older than 0.18 an AQ7 code, one older than 0.19 an AQ8 code, one older than
    0.20 an AQ9 code, one older than 0.21 an AQ10 code, one older than 0.22 an AQ11 code,
    one older than 0.23 an AQ12 code, and one older than 0.24 an AQ14 or AQ15 code: it
    refuses it instead of running the queue without those parts. A code made by a newer version
    than yours says so: update the mod to read it.
  - To use somebody's code: paste it into the box and press Import, then Load it.
    A code only holds names and numbers. Steps for things your game does not have are
    skipped, and so are steps you have not unlocked yet.


LANGUAGES
---------
The window and the queue's messages can be in another language. A language is a file in the
mod's "lang" folder, for example mods\ActionQueue\lang\ru.json for Russian. When there is one,
a list at the top right of the window picks it, and the choice is kept for next time. Names of
items, skills and monsters, and the game's own requirement texts, stay as the game writes them
(the game itself is in English for now).

To translate it yourself, copy lang\en.json, name the copy after the language (de.json, ru.json)
and change the texts; the first lines of en.json say how. Keep every {name} in curly brackets as
it is, though you can move it in the sentence. A text that has "one" and "other" depends on a
number: give the forms your language uses (Russian has one, few, many and other). A text you
leave out, or get wrong, shows in English, so a new version of the mod never breaks an older
translation. After you edit the file, pick English and then your language again in the list
to see the change. If you send me the file, it can ship with the mod, with your name in the thanks.


GOOD TO KNOW
------------
- The queue also runs while the game is closed: when you come back, the game works out the
  time you were away and the queue moves on through its steps in that time, as if you had
  watched. After the game is closed and opened again, a running queue carries on where it
  was at the game's last save. Since 0.16.0 that includes fights: a fight step starts, counts
  its kills and ends at its goal while the game is closed, like any other step, and the next
  step takes over. Until then fights waited for the game to be open, because the game's
  music broke when a fight started or ended in that time (its "now playing" notice stopped
  showing until the game was restarted). The queue now holds the fight's music while the
  game is closed and sets it once when you come back. (Game 0.11.9 moved that part, and fights
  waited for the game to be open again until 0.25.4.) If a game update changes it once
  more, they wait again and MelvorModLoader.log says so.
  Good to know about that time:
    - Gear and food are still only changed while the game is open: an equip step waits for
      that, and the steps after it wait with it. Toolbelt items (since 0.17.0) and fishing
      bait (since 0.21.0) are the exceptions: an Equip step puts a potion or oven mitts in, or
      changes the bait, while the game is closed too, and an Unequip step (0.22.0) takes a
      toolbelt item out then too.
    - If your character dies in a fight while the game is closed, the queue pauses, as it does
      while the game is open.
    - A paused fight (a boss that waits for you, or the game's pause button) stays paused
      while the game is closed. The step says "the fight is paused"; a kill goal waits for
      you, a minutes goal keeps counting, as with the game open.
    - The game itself works out at most 24 hours (more with bonuses that raise the limit),
      and only after a normal close (the game saves then).
    - If the steps were changed after the game last saved, the queue does not carry on
      after a restart: it waits for Start. The reason is written in queue-log.txt.
    - With "start over at the end" ON, prefer "make this many more" / "this many times" /
      "minutes" for steps that should take turns. "I own this many" is reached once, and a
      round in which every step was already reached ends the queue. (A plan made with
      "every material" works round after round: see PLAN AN ITEM.)
- It never bypasses the game's requirements. A step you are not allowed to do yet, or have
  no materials for, is marked "skipped" and the next one starts. Since 0.21.0 that includes every
  lock of the skill's own page: a recipe in a tab you have not unlocked (the Astral jewellery
  needs an Astrology node), a fishing spot, course or thieving target in a locked area, a potion
  group. The lists show such targets dimmed with what they need, a step for one is skipped
  with that reason, and nothing else is ever made in its place.
- If you start something else by hand, the queue pauses instead of fighting you. With the
  Multitask mod and a free slot it does not: a fight (or anything in another skill) you start by
  hand runs beside the queue, also again after your character died, and the queue goes on.
  If you press the game's Stop on a step, the queue moves on without that step.
- After a pause, "Start the queue" carries on: finished steps stay finished, wherever
  they have been moved.
- A step for what your character is already doing (the same tree, potion, hunt, monster or
  dungeon) takes it over as it runs, also when you press Start after a pause. The action
  under way is not started again, so a half-made potion or a hunt keeps its progress
  (since 0.19.1). A step for something else in that skill stops it and starts its own, and
  so does a Sacrificial Anvil step whose switch is set the other way.
- "Clear all" (or removing the step that is running) also stops what that step had started.
  "Pause the queue" leaves your character doing what it was doing.
- If your character dies, the queue pauses and does not walk back into the fight.
- A fight step ends when you can no longer attack: your bow or crossbow has no ammo of its
  kind equipped, or you cast spells and the bank lacks the runes (or no spell is picked).
  The game itself would keep the fight going while the monster hits you. The step reads
  "done: out of ammo" (or "out of runes") and the queue goes on with the next step.
  A fight you cannot attack in is not started at all ("skipped: out of ammo"), so with
  "start over at the end" on it is not started again and again; and a fight as the idle
  action is stopped (or not started) the same way. When the game itself ends such a fight,
  the step says why too.
- Queues with many short steps no longer make your save grow. The game notes every action
  start in the save for 24 hours of that skill's time, which could make it too big for the
  cloud; the notes its rates never look at are removed twice a minute. Combat is left alone.
- With "start over at the end" on, a step that waits for its turn in the next round shows how
  it ended the last time ("last time: done: out of runes"), until it starts again.
- With the Multitask mod's slots on, what you keep running yourself (a fight next to the
  queue's smithing) goes on while the queue moves from one step to the next; it is no
  longer stopped and started again from the beginning. Without a free slot a step that
  starts stops only your oldest action (since 0.25.1).
- Sacrificial Anvil: when the recipe you pick has the game's anvil switch (and you have it
  unlocked), a "Sacrificial Anvil" box shows next to it. Ticked, that step switches the
  anvil on when it starts; unticked, it switches it off. So one step can smith with the
  anvil and the next without. Steps show "(Sacrificial Anvil)" in their name.
- Hunting: unless the step picks its own trap (see the next point), it uses the trap chosen
  on the Hunting page; when none is chosen, or it is used up, it takes a trap the bank holds
  by itself. A plan counts the traps a hunt uses up and adds a step that makes them first
  (Fur Camo Hat: make the traps, hunt the fur, craft the hat).
- Hunting trap and bait: a hunt step has a trap list and, for an animal that takes bait, a
  bait list next to it. "Trap as set" uses the trap chosen on the Hunting page (with none
  chosen, or none left, a trap the bank holds); "Bait as set" leaves the bait box as it is.
  A trap picked there is the only one the step uses: it is skipped when the bank has none,
  and ends ("done: out of ...") when they run out, instead of the game swapping to another
  trap. "No trap" hunts without one, where the game allows it. "[bait]: on" skips the step
  when the bank has no bait for it and ends it when the bait runs out, instead of hunting on
  without; "[bait]: off" hunts without bait. When an earlier step makes the trap or bait the
  step ran out of, it waits for that. The choices are set on the Hunting page as the step
  starts, stay in saved queues and share codes (AQ15:...), and show in the step's name.
  For a step that picked its own trap or bait, changing that on the Hunting page while the
  step runs pauses the queue.
- Agility needs a path chosen on the skill's own page first.
- Agility arenas (and any course with an entry cost): the game pays for the next lap the moment
  a lap ends. When a step reaches its goal with that lap, the queue stops the course before the
  new lap gets anywhere and puts its entry cost (the Arena Entry Tickets) back in the bank, also
  while the game is closed. A fall on an obstacle starts the lap again and pays again: that is the
  game's own. Stopping a course yourself gives nothing back, as in the game, and neither does a
  step whose goal counts the tickets themselves (use them up, until only N are left) (since 0.25.2).
- The queue is remembered per character in "queue.json" next to the mod.
- With side by side switched off, the Multitask mod keeps what you were doing before
  running beside the queue instead.


THANKS
------
"Run from here", food for a skill, "the food runs out", the queue to go on with, the stop when a
round is over, the bigger window and the column widths came from madmousepad (lmadrabbitl on
GitHub), who made them for their own game and shared them. Thank you!
"Remove finished", the "only if" that compares two items and the plan steps that skip together
(0.20.0) were asked for by Drakorex on Discord. Thank you!
Several steps at once, dragging, copy and paste, "Save selected", the skill pictures, the time
left, the material warning and "then equip it" (0.21.0) were asked for by boboteatea on Nexus,
Lizlet found the Astral ring that the queue should not have made, and MrTimcakes asked for the
fishing bait. Thank you!
The Unequip step (0.22.0) was asked for by rmobis on Nexus. Thank you!
The loadout for each monster (0.23.0) was asked for on Nexus. Thank you!
Currencies as a goal, an "only if" and the queue's stop, and a hunt step's own trap and bait
(0.24.0) were made by Pdiddy973 on GitHub, who also fixed everything the reviews found.
Thank you!
"Add at the top" and "Move to top" (0.25.0) were asked for by TiberXtreme on Nexus. Thank you!
The arena ticket fix (0.25.2) was reported by DrikeX on Nexus, and the double-click and the
Edit button first by Quizplz on Nexus. Thank you!
The clearer window (0.25.3) came from playing it ourselves, and from Quizplz's request. Thank you!
Pdiddy973 on GitHub made the smaller save and the "+ Queue" button inside Create (0.25.4).
dersoda's report on Nexus led to the fix for fights while the game is closed, and mwoz asked for
a lane list that matches Multitask. Thank you!


UNINSTALL
---------
Delete the folder "mods\ActionQueue".


HELP AND UPDATES
----------------
Discord: https://discord.gg/q6aexZZSAf
Wiki:    https://falorfrozen-cmd.github.io/MelvorModLoader/  (guides for players and mod authors)
GitHub:  https://github.com/falorfrozen-cmd/MelvorModLoader  (source code; see LICENSE: free to use, not to re-upload)
When something does not work, look at "MelvorModLoader.log" in the game folder
(it is rewritten on every start) and include it when you ask for help.
