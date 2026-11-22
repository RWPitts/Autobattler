# Assets: project map

Shattered Realms, a 2D roguelike autobattler (Unity 6000.6, URP 2D). The design is in `Docs/GDD.md`; the code and
asset rules are in `CLAUDE.md`. Keep this map current when adding folders or scenes.

| Folder | What is in it |
| --- | --- |
| `Scripts/Simulation/` | The battle simulation core (Phase 1): plain C#, no Unity code, assembly `Autobattler.Simulation` (namespace `Autobattler.Simulation`). |
| `Scripts/Game/` | Game code (Phases 2 and 3b): text, unit, catalog and matchup data, the battle screen's playback, feedback (juice), the result screen, and the practice loop with its prep screen. Assembly `Autobattler.Game` (namespace `Autobattler`), referencing the simulation and the prep rules. |
| `Scripts/Run/` | The prep rules (Phase 3a): shop, bench, board, merging, party level. Plain C#, no Unity code, no `float` or `double`; assembly `Autobattler.Run` (namespace `Autobattler.Run`), referencing the simulation. |
| `Tests/EditMode/` | EditMode tests for the simulation (including `FightRecap`), assembly `Autobattler.Simulation.Tests`. |
| `Tests/EditMode/Run/` | EditMode tests for the prep rules, assembly `Autobattler.Run.Tests` (it can see the run assembly's internals, so it also tests the shop roller, roster and party level directly, and the prep events). |
| `Tests/EditMode/Game/` | EditMode tests for the game code (text parser, unit conversion, the test matchup, timed effects, the sound throttle, the unit catalog, the practice enemies, the prep screen's texts, the ability summary), assembly `Autobattler.Game.Tests`. |
| `Data/Units/` | `UnitAsset` ScriptableObjects, one `Temp_` unit per class: Paladin, Rogue, Druid, Wizard, Cleric, Ranger, Warlock and Barbarian. Each carries its class, shop price, stats and an ability (the Paladin's Bash stuns, the Ranger's Pinning Shot hits and roots, the Druid's Entangle hits and roots, the Barbarian's Cleave hits a radius of 1). The first five are the simulation tests' tank, diver, archer, mage and healer, renamed. |
| `Data/Practice/` | The practice loop's data: `Temp_UnitCatalog` (the 8 units in a fixed order, which is the shop's catalog) and `Temp_PracticeEnemies` (the enemy team of each of rounds 1 to 4; the last repeats). |
| `Data/Battles/` | `BattleSetup` ScriptableObjects: two teams' placements plus a seed. `Temp_TestBattle` is a 5v5 that the tests simulate; the scene no longer plays it. |
| `Art/Temp/` | `Temp_` placeholder sprites: a shape per unit (square, triangle, diamond, circle, cross, hexagon, star, pentagon), a ring, a soft glow and a 1x1 pixel, plus `Temp_Particles` (the URP Particles/Unlit material of the burst particles). |
| `Audio/Temp/` | `Temp_` placeholder sounds (procedural wavs): swing, hit, crit hit, cast, heal, status and death (the fight), and coin, coin sell, merge chime, merge fanfare, level up, shuffle, thud, ice, XP gain and error (the prep screen). |
| `Shaders/` | `SpriteFlash`: an unlit 2D sprite shader (and its material) with a Flash Amount property that tints a sprite toward white; the unit bodies use it. |
| `Prefabs/Battle/` | `UnitView`: the unit prefab the battle scene spawns (body, cast glow, root ring, and the bars and stars along the top of the unit's cell). |
| `UI/Battle/` | The battle screen's UI Toolkit files: `Battle.uxml` (speed buttons, floating-number layer, result banner, recap panel and its Replay and Continue buttons) with `Battle.uss`, `Prep.uxml` (the prep screen: top bar, shop row, bench, effects layer, level-up text, toast, drag ghost; the inspector and a see-through fight catcher sit beside it, not inside, so the inspector can show during a fight and a click on the empty board still reaches it) with `Prep.uss`, the panel settings and its theme. Both documents share the panel settings; the result screen's document sorts above the prep one. |
| `StreamingAssets/Localization/` | `Text.csv`: every player-facing string, read through `GameText.Get(key)`. |
| `Scenes/` | `Battle`, the game's one screen (first in Build Settings): prep and fights share it; `SampleScene`, the template's starting scene. |
| `Settings/` | URP 2D renderer and pipeline settings, input actions, scene templates (from the Unity template). |
| `Welcome/` | The Unity 2D template's welcome page (from the template; safe to delete later). |

## Simulation core

A fight is a pure function: `BattleEngine.Simulate(seed, teamA, teamB)` returns a `BattleResult` with the winner, the end
tick, the ordered event list and each unit's final state. There are no `float` or `double` values anywhere in
`Scripts/Simulation/`, so a saved team snapshot plays out the same on every machine.

| File | Job |
| --- | --- |
| `SimulationRules.cs` | Every tuning constant: board size, tick rate, time limit, mana, crit and star numbers. |
| `SeededRandom.cs` | mulberry32 random numbers. |
| `Cell.cs`, `Team.cs`, `DamageType.cs`, `StatusKind.cs` | Small shared types. |
| `UnitDefinition.cs`, `TeamSetup.cs` | The data a fight takes in: unit stats, and the (unit, star level, cell) placements of a team. |
| `AbilityDefinition.cs`, `AbilityEffect.cs` | Ability data: a targeting mode plus a list of building blocks (damage, area damage, heal, leap, stun, root). |
| `CounterTable.cs` | The (attacker class, defender class) damage multipliers, in thousandths. |
| `BattleEngine.cs` | The tick loop (the only public entry point besides the first-target query). |
| `FirstTargets.cs` | Each unit's first target at the start of a fight, for a pair of teams: it asks the engine's own targeting, so a preview can never disagree with a fight. It tells nothing else about the fight. |
| `FightRecap.cs` | The end-of-fight summary built from a `BattleResult`: per unit, damage dealt, damage taken, healing done and death tick (integers, ticks), each team sorted by damage dealt. |
| `AssemblyInfo.cs` | Lets the simulation tests build small results by hand. |
| `BattleState.cs`, `BattleUnit.cs`, `BattleGrid.cs`, `StatusEffects.cs` | Live fight state: units, board, statuses. |
| `ActionPlanner.cs`, `Targeting.cs`, `PathFinder.cs`, `MoveResolver.cs` | What each unit decides each tick, and how contested moves are settled. |
| `AbilitySystem.cs`, `PendingEffects.cs`, `DamageCalculator.cs` | Casting, queued damage, healing and statuses, and the damage formula. |
| `BattleEvents.cs`, `BattleResult.cs` | What a fight returns. |

Unit ids in a fight run through team A's placements in order (0 to count - 1), then team B's.

## Battle screen (Phases 2a and 2b)

When a fight starts, `BattlePlayback.Play` takes the simulated result (the practice loop simulates it), waits 1 second,
then plays the event list back on a clock (20 ticks per second times the 1x / 2x / 4x speed). Playback only reads the
result, so it can never change who wins. A crit or a death freezes the clock for 0.04 s of real time (hit-stop). When the fight ends a banner
(Victory, Defeat or Draw; team A is the player) and a recap table appear after 0.5 s, with a Replay button that plays the
same result again from the starting board without simulating again.

Two time bases: a unit's own body animations (slide, lunge, squash, flash, knockback, glow, collapse) run on the playback
clock, so the speed buttons scale them and a hit-stop freezes them. Spawned feedback (floating numbers, particles, rings,
screen shake) runs on real time.

| File (`Scripts/Game/`) | Job |
| --- | --- |
| `GameText.cs`, `GameTextTable.cs` | `GameText.Get(key)` reads `Text.csv`; the table parses it (quotes, CRLF, English fallback, `#key` for unknown keys). |
| `UnitAsset.cs`, `AbilityEffectEntry.cs` | A unit as data (class, shop cost, stats, ability); `ToDefinition()` makes the simulation's `UnitDefinition`. |
| `BattleSetup.cs`, `PlacementEntry.cs` | A matchup: placements (unit, star level, column, row) for both teams and a seed. `PlacementEntry` is also how the enemy teams are written. |
| `BoardLayout.cs` | Board cell to world position (1 unit per cell, board centred, team A at the bottom). |
| `BattlePlayback.cs`, `UnitStart.cs` | `Play(result, starts)` spawns the units (each start is a sprite and a cell), runs the clock and the speed; `Replay()` plays it again, `Stop()` clears it away. |
| `PlaybackDirector.cs` | Turns events into view actions: moves, leaps, lunges, projectiles, delayed hits, deaths. |
| `UnitView.cs`, `UnitBars.cs`, `UnitDisplayState.cs` | One unit's look and body animations; its HP, mana and star bars (along the top edge of its own cell); the HP and mana it shows. `UnitView.ResetToStart()` readies it for a replay. |
| `TimedEffect.cs`, `BattleTime.cs` | A short effect on the playback clock; the one place ticks become seconds. |
| `ProjectileLauncher.cs` | Flies the ranged units' visual-only projectiles. |
| `SpeedPanel.cs` | Wires the speed buttons in `Battle.uxml` to the playback. |
| `BattleEffects.cs` | The feedback for each moment of the fight (attack, hit, crit, cast, heal, status, death): one method each, tuned by fields. Requests hit-stop through `OnHitStop`. |
| `SoundPlayer.cs`, `SoundThrottle.cs` | Plays the sounds with about plus or minus 5 percent random pitch; at most 3 starts of one sound within 50 ms. |
| `ScreenShake.cs` | Shakes the camera (crits and deaths only). |
| `FloatingNumbers.cs`, `NumberMerger.cs`, `NumberStack.cs` | Damage and heal numbers as UI Toolkit labels in the `float-layer` of `Battle.uxml`. Quick non-crit hits on a unit merge into one running number (merger: 0.3 s gap, 1.0 s max, damage and heals separate, crits never merge); a unit's numbers stack one line higher than its newest one still showing, wrapping back to the base after 3 lines (stack). |
| `ParticleBursts.cs`, `CastRings.cs` | Small particle bursts from one shared particle system; the ring that grows to an area ability's radius. |
| `ResultScreen.cs` | The result banner, the recap table (from `FightRecap`), the Replay button and the Continue button (`OnContinueClicked`). |

The simulation reports no mana, so `UnitDisplayState` repeats the mana rules; a test replays a fight and checks it ends on
the simulation's own HP and mana.

## Prep rules (Phase 3a)

`PrepState` is the one object the prep screen talks to. It owns gold, the party level, the shop and the roster, and
every action returns a `PrepResult` (`Ok`, or the reason it was refused, with nothing changed). All randomness comes
from one `SeededRandom` made from the run's seed, so the same seed and the same actions always give the same class
rotation and shops. State can only change through `PrepState`: the mutators on the shop, roster and party level are
internal. `Version` goes up (and `OnChanged` fires) on every successful action, so the screen knows when to redraw.
Right after `OnChanged`, four more events say what the rules decided, so a screen can show it: `OnUnitBought` (the bench
slot a bought unit took), `OnMerged` (one `MergeInfo` per merge, lowest star first), `OnLeveledUp` (the new level) and
`OnShopRefreshed` (a reroll, or the free refresh after a fight unless frozen). `CheckMove` asks whether a move would work,
without doing it.

| File (`Scripts/Run/`) | Job |
| --- | --- |
| `RunRules.cs` | Every tuning number: shop size, reroll and XP prices, bench size, merge size, and the party level table (board size, XP to next, shop odds). |
| `ClassCounters.cs` | The class counter wheel and its two multipliers (1200 and 800 thousandths), and the simulation's `CounterTable` built from them. |
| `PrepState.cs` | The actions: `BuyCard`, `SellUnit`, `MoveUnit`, `Reroll`, `ToggleFreeze`, `BuyXp`, `CompleteFight`, `AddGold`, `BuildTeam`, and the question `MergeStarIfBought` (what buying a shop card would merge into). |
| `Shop.cs`, `ShopRoller.cs` | The 3 cards (freeze, bought slots stay empty) and the roll: a price tier by the level's odds, then a unit uniformly from that tier. A tier with no units hands its odds to the next cheaper stocked tier, or else the next pricier one. |
| `ClassRotation.cs` | Picks the 6 of 8 classes the run's shop sells. |
| `Roster.cs` | The 8 bench slots and the player's half of the board (rows 0-2, columns 0-6): placing, swapping, the board limit, and merging 3 copies into one star higher (cascading to 3 stars). |
| `PartyLevel.cs` | Level and XP (leftover XP carries over; level 6 keeps none). |
| `TeamBuilder.cs` | The board as a `TeamSetup` for team A. |
| `UnitCatalog.cs`, `CatalogEntry.cs`, `UnitClass.cs` | What the shop can sell (id, price 1-3 gold, class) and the 8 classes. |
| `OwnedUnit.cs`, `Slot.cs`, `PrepResult.cs` | A unit the player owns (catalog entry, stars, gold spent), a bench slot or board cell, and the result of an action. |
| `MergeInfo.cs`, `AddOutcome.cs` | What a merge did (the new star level, the slot it landed in, the slots of the copies, whether one was just bought) and what taking in a bought unit did (where it landed, its merges). |

Merging: the merged unit takes the board spot of the earliest-acquired copy that is on the board, else the bench slot
of the earliest-acquired copy, and its refund value is all the gold spent on its copies. A merged unit counts as
acquired when its earliest copy was.

## Practice loop and prep screen (Phase 3b)

A placeholder run on the Battle scene: prep, fight the round's enemy team, look at the result, Continue to the next
round (+5 gold, +2 XP, a free shop refresh, the next enemy). There are no lives, no map, no synergies and no gear yet (fights use the class counter wheel,
`ClassCounters`), and the gold numbers are placeholders until Phase 4. On Play the `Practice` object builds one `PrepState`
from `Temp_UnitCatalog` with the run seed (the Inspector's, or a random one when it is 0; it is logged), 10 gold and
round 1. The fight of a round uses the seed `runSeed * 31 + round`.

Prep and fights share one screen. During prep the board (in the world) shows the player's own units on rows 0 to 2 and
the next enemy team on rows 3 to 5, and `Prep.uxml` draws the rest. During a fight the prep UI and the prep units are
hidden and `BattlePlayback` draws the fight. Dragging works from pointer positions on the UI panel: board cells (drawn
in the world) are mapped to the panel with `RuntimePanelUtils.CameraTransformWorldToPanel`, so cells and UI slots are
treated alike. The screen is laid out for 1920x1080 (16:9); the camera sits at (0, -1) with size 5 so the board fills
the middle.

| File (`Scripts/Game/`) | Job |
| --- | --- |
| `PracticeLoop.cs`, `PracticePhase.cs` | Owns the `PrepState`, the round and the phase (Prep, Fight, Result); starts a fight, and on Continue pays the round's gold, completes the fight and moves on. The tuning (seed, starting gold, gold per round) is on this component. |
| `UnitCatalogAsset.cs` | The shop's units in a fixed order: builds the `UnitCatalog` and looks a unit up by catalog id (its name text key). `DefinitionOf` is what `BuildTeam` takes. |
| `PracticeEnemies.cs`, `EnemyTeam.cs` | The enemy team of each round (`TeamForRound`; the last team repeats). |
| `PrepScreen.cs` | Wires the prep UI together, shows it during prep and redraws all of it when the state, the phase or the selection changes. |
| `TopBarView.cs`, `ShopView.cs`, `BenchView.cs`, `UnitInspector.cs` | The top bar (round, gold, level with its XP bar, units placed, FIGHT), the shop row (cards you can hover, Reroll, Freeze, Buy XP, the sell cover), the 8 bench slots, and the inspector panel (it shows whatever the inspection controller hands it, with the ability line). |
| `UnitDragger.cs`, `BoardPicker.cs`, `UnitSelection.cs` | Mouse control: press selects, dragging moves a copy of the unit's shape with the pointer, dropping moves, swaps or (on the shop row) sells; which cell or slot is under a point; the selected slot. |
| `PrepCommands.cs`, `PrepMessages.cs`, `Toast.cs` | The prep actions the controls call (they also tell the feedback what happened) and the short message shown for a refused one (text keys `prep.error.*`). |
| `PrepBoardView.cs` | Draws the player's board units and the enemy preview as `UnitView`s, and redraws when the prep state changes; it also hides, pops and squashes a board unit for the feedback. |
| `UnitIcons.cs`, `ClassText.cs` | Draws a unit's shape and star pips on UI elements; the class names (`class.*` keys). |

## Prep feedback and inspecting (the polish pass after Phase 3b)

Every prep action answers with at least three kinds of feedback (motion, sound, a number that ticks, particles), and the
inspector can show shop cards and enemy units before the player commits. Juice only shows the state: it listens to the
`PrepState` events and is told about the rest by `PrepCommands`, and it never changes the game. Every length, strength
and colour is a `[Tooltip]` field in `PrepFeedbackSettings`, which sits on the `PrepScreen` component in the scene. All of
it runs on real time, in UI Toolkit (the bench, shop and top bar are UI; the effects layer in `Prep.uxml` draws the
particles, rings, flashes and ghost copies of units over them).

| Action | Feedback |
| --- | --- |
| Buy | the unit pops into its bench slot, a coin sound, the gold number counts down and flashes red |
| Sell | the unit shrinks away, coins fly to the gold counter (which flashes green as they land), a higher coin sound |
| Merge to 2 stars | the copies pull together into the merged unit's place (0.3 s), a flash, ring and particle burst, a rising chime, the star pips pop in one by one |
| Merge to 3 stars | the same, bigger, with a fanfare and a small shake of the camera and the UI. When the same purchase caused a 2-star merge first, that merge pulls and bursts first, and the 3-star one starts after it |
| Level up | the XP bar fills, flashes and starts again, "Level up!" pops, a chime, the units counter and level chip pulse. If it happens after a fight, it plays when prep appears |
| Reroll | copies of the old cards slide out to the left while the new ones slide in from the right, staggered, a shuffle sound |
| Move or place | the cell or slot under the dragged unit is green when the drop is allowed and red when not (also over the enemy half); the landing squashes the unit, a thud |
| Freeze | the cards get a frosty tint and icy sparkles, an ice sound, the button swells and shows ON |
| Buy XP | the bar fills and flashes, a sound, the gold counts down |
| A refused action | an error buzz, a shake of the gold counter, bench, units counter or level chip (by what was refused) and the toast |

| File (`Scripts/Game/`) | Job |
| --- | --- |
| `PrepFeedback.cs`, `PrepFeedbackSettings.cs` | Routes each action or event to its effects; the settings group every tuning value by action (each group is a small `[Serializable]` class next to the code that uses it). |
| `MergeEffect.cs`, `SellEffect.cs`, `LevelUpEffect.cs` | The three bigger effects, each with its settings. |
| `GoldCounter.cs`, `XpBar.cs` | The gold number (counts and flashes) and the XP bar (fills, flashes, plays a level-up). |
| `PanelEffects.cs`, `PanelMotion.cs`, `PanelTween.cs`, `Easing.cs` | The toolkit: particles, flying coins, rings, flashes and ghost copies in the effects layer; pop, squash, pulse and shake of one element; a real-time tween; easing curves. |
| `SlotViews.cs`, `PlacementSettings.cs` | A bench slot and a board cell treated alike (rectangle, hide, pop, squash, star pips), and how arrivals and drop highlights look. |
| `InspectorSubject.cs`, `InspectionController.cs`, `ClickInspector.cs` | What the inspector shows (an owned unit, a shop card, an enemy unit, a unit of the fight), which one wins (hovered card, then a clicked enemy, then the selection; during a fight only the clicked unit), and the click handling for enemies and fight units. |
| `AbilitySummary.cs` | The one-line ability text ("At 60 mana: 90 magic damage to an area around the target"), built from the ability's effects with `Text.csv` templates, amounts scaled by the unit's stars. |
| `FightUnitInfo.cs` | A unit of the fight as the inspector needs it; `BattlePlayback.TryPickUnit` finds one near a world point. |

New sounds are in `SoundCue` (the new cues were appended; the scene's `SoundPlayer` holds their clips).

## Counters, merge badges and target previews (after the prep polish)

Four additions the first play-through asked for (GDD v2.5).

**Class counter wheel.** Each class beats the next one in the wheel Paladin, Ranger, Druid, Cleric, Warlock, Barbarian,
Rogue, Wizard (and back to the Paladin): it deals 1200/1000 damage to that class, which deals 800/1000 back. Every other
pair is neutral. `ClassCounters` (in `Scripts/Run/`) holds the wheel and both multipliers once and builds the
simulation's `CounterTable`; `PracticeLoop.StartFight` hands that table to `BattleEngine.Simulate`, and a replay plays the
same result again. The inspector shows two rows, "Strong vs X" and "Weak vs Y", with the class names in the glow colours.

**Merge badges.** `PrepState.MergeStarIfBought(cardIndex)` says what buying a shop card would produce: 2 stars, 3 when the
merge cascades, 0 when it merges with nothing. It changes nothing and ignores gold. A shop card that would merge wears a
badge of 2 or 3 star pips (`ShopView`), which pops in when it appears or changes and is redrawn after every buy, sell and
reroll; hovering the card adds "Buying merges into a 2★" to the inspector. Merges stay automatic.

**First-target preview.** `FirstTargets.Of(teamA, teamB)` (simulation) gives each unit's first target using the engine's own
`Targeting`. During prep, hovering any unit draws a team-coloured line (dot, line, arrowhead) from it to that target; while
dragging one of your units the line is drawn as if it stood on the cell under the pointer (a move the rules would refuse
draws nothing new); the "Show targets" button (left of the board) draws every unit's line. Nothing is drawn during a
fight. Only first targets are shown, never the rest of the fight. Every line is shifted sideways, to the left of the way it
points (`TargetLineSpread`), so your lines (pointing up the screen) and the enemy's (down) in one column run side by side;
lines of one direction that would lie exactly on top of each other take a further step each.

**Counter glow.** The unit under the pointer, else the one the inspector shows (a selected unit, a clicked enemy, a hovered
shop card), makes the units of the other team it is strong against glow green and the ones it is weak against glow grey.

**Cascading merges.** When one purchase causes a 2-star merge and then a 3-star merge, `MergeEffect` plays them in order:
the 2-star copies pull in and burst, the 2-star unit stands there for a moment (a ghost that the next merge pulls), then the
3-star pull, burst and shake play. The screen already shows the finished state, so ghosts stand in for the copies that are
gone until their merge's turn.

| File | Job |
| --- | --- |
| `Scripts/Run/ClassCounters.cs` | The wheel, `StrongVs`, `WeakVs`, `Permille` and `BuildTable`. |
| `Scripts/Simulation/FirstTargets.cs` | Each unit's first target for a pair of teams. |
| `Scripts/Game/TargetPreview.cs`, `HypotheticalPlacement.cs` | Plain code: the lines of a board (unit cell to target cell, by team), and "what if" copies of the player's team with a unit moved or placed from the bench. |
| `Scripts/Game/BoardFocus.cs`, `BoardHover.cs` | What the pointer is on (hovered unit, dragged unit and the cell it is held over, the toggle), and the pointer tracking that fills it in. |
| `Scripts/Game/TargetLinesView.cs`, `TargetLineLayer.cs`, `TargetsToggle.cs` | Chooses which lines to draw, draws them (a see-through layer, `Painter2D`), and the "Show targets" button. |
| `Scripts/Game/TargetLineSpread.cs` | Plain maths: how far each line is shifted sideways so lines in a shared column do not overlap. |
| `Scripts/Game/CounterGlowView.cs` | The green and grey glow on the board. |
| `Scripts/Game/BoardPreviewSettings.cs` | The `[Tooltip]` values of the lines (width, alpha, arrowhead, gaps) and the glow (colours, outline, fill, fade); on the `PrepScreen` component. |
