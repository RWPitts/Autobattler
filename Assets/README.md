# Assets: project map

Shattered Realms, a 2D roguelike autobattler (Unity 6000.6, URP 2D). The design is in `Docs/GDD.md`; the code and
asset rules are in `CLAUDE.md`. Keep this map current when adding folders or scenes.

| Folder | What is in it |
| --- | --- |
| `Scripts/Simulation/` | The battle simulation core (Phase 1): plain C#, no Unity code, assembly `Autobattler.Simulation` (namespace `Autobattler.Simulation`). |
| `Scripts/Game/` | Game code (Phase 2): text, unit and matchup data, the battle screen's playback, feedback (juice) and result screen. Assembly `Autobattler.Game` (namespace `Autobattler`), referencing the simulation. |
| `Scripts/Run/` | The prep rules (Phase 3a): shop, bench, board, merging, party level. Plain C#, no Unity code, no `float` or `double`; assembly `Autobattler.Run` (namespace `Autobattler.Run`), referencing the simulation. |
| `Tests/EditMode/` | EditMode tests for the simulation (including `FightRecap`), assembly `Autobattler.Simulation.Tests`. |
| `Tests/EditMode/Run/` | EditMode tests for the prep rules, assembly `Autobattler.Run.Tests` (it can see the run assembly's internals, so it also tests the shop roller, roster and party level directly). |
| `Tests/EditMode/Game/` | EditMode tests for the game code (text parser, unit conversion, the test matchup, timed effects, the sound throttle), assembly `Autobattler.Game.Tests`. |
| `Data/Units/` | `UnitAsset` ScriptableObjects, one per kind of unit. The five `Temp_` units match the simulation tests' tank, diver, archer, mage and healer; every one has an ability (the tank's Bash stuns, the archer's Pinning Shot hits and roots). |
| `Data/Battles/` | `BattleSetup` ScriptableObjects: two teams' placements plus a seed. `Temp_TestBattle` is the 5v5 the battle scene plays. |
| `Art/Temp/` | `Temp_` placeholder sprites: a shape per role (square tank, triangle diver, diamond archer, circle mage, cross healer), a ring, a soft glow and a 1x1 pixel, plus `Temp_Particles` (the URP Particles/Unlit material of the burst particles). |
| `Audio/Temp/` | `Temp_` placeholder sounds (procedural wavs): swing, hit, crit hit, cast, heal, status and death. |
| `Shaders/` | `SpriteFlash`: an unlit 2D sprite shader (and its material) with a Flash Amount property that tints a sprite toward white; the unit bodies use it. |
| `Prefabs/Battle/` | `UnitView`: the unit prefab the battle scene spawns (body, cast glow, root ring, and the bars and stars along the top of the unit's cell). |
| `UI/Battle/` | The battle screen's UI Toolkit files: `Battle.uxml` (speed buttons, floating-number layer, result banner and recap panel), `Battle.uss`, the panel settings and its theme. |
| `StreamingAssets/Localization/` | `Text.csv`: every player-facing string, read through `GameText.Get(key)`. |
| `Scenes/` | `Battle`, the battle screen (first in Build Settings); `SampleScene`, the template's starting scene. |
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
| `BattleEngine.cs` | The tick loop (the only public entry point). |
| `FightRecap.cs` | The end-of-fight summary built from a `BattleResult`: per unit, damage dealt, damage taken, healing done and death tick (integers, ticks), each team sorted by damage dealt. |
| `AssemblyInfo.cs` | Lets the simulation tests build small results by hand. |
| `BattleState.cs`, `BattleUnit.cs`, `BattleGrid.cs`, `StatusEffects.cs` | Live fight state: units, board, statuses. |
| `ActionPlanner.cs`, `Targeting.cs`, `PathFinder.cs`, `MoveResolver.cs` | What each unit decides each tick, and how contested moves are settled. |
| `AbilitySystem.cs`, `PendingEffects.cs`, `DamageCalculator.cs` | Casting, queued damage, healing and statuses, and the damage formula. |
| `BattleEvents.cs`, `BattleResult.cs` | What a fight returns. |

Unit ids in a fight run through team A's placements in order (0 to count - 1), then team B's.

## Battle screen (Phases 2a and 2b)

On Play the `Battle` scene waits 1 second, simulates the whole fight from its `BattleSetup`, then plays the event list
back on a clock (20 ticks per second times the 1x / 2x / 4x speed). Playback only reads the result, so it can never
change who wins. A crit or a death freezes the clock for 0.04 s of real time (hit-stop). When the fight ends a banner
(Victory, Defeat or Draw; team A is the player) and a recap table appear after 0.5 s, with a Replay button that plays the
same result again from the starting board without simulating again.

Two time bases: a unit's own body animations (slide, lunge, squash, flash, knockback, glow, collapse) run on the playback
clock, so the speed buttons scale them and a hit-stop freezes them. Spawned feedback (floating numbers, particles, rings,
screen shake) runs on real time.

| File (`Scripts/Game/`) | Job |
| --- | --- |
| `GameText.cs`, `GameTextTable.cs` | `GameText.Get(key)` reads `Text.csv`; the table parses it (quotes, CRLF, English fallback, `#key` for unknown keys). |
| `UnitAsset.cs`, `AbilityEffectEntry.cs` | A unit as data; `ToDefinition()` makes the simulation's `UnitDefinition`. |
| `BattleSetup.cs`, `PlacementEntry.cs` | A matchup: placements (unit, star level, column, row) for both teams and a seed. |
| `BoardLayout.cs` | Board cell to world position (1 unit per cell, board centred, team A at the bottom). |
| `BattlePlayback.cs` | Spawns the units, simulates, runs the clock and the speed. |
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
| `ResultScreen.cs` | The result banner, the recap table (from `FightRecap`) and the Replay button. |

The simulation reports no mana, so `UnitDisplayState` repeats the mana rules; a test replays a fight and checks it ends on
the simulation's own HP and mana.

## Prep rules (Phase 3a)

`PrepState` is the one object the prep screen talks to. It owns gold, the party level, the shop and the roster, and
every action returns a `PrepResult` (`Ok`, or the reason it was refused, with nothing changed). All randomness comes
from one `SeededRandom` made from the run's seed, so the same seed and the same actions always give the same class
rotation and shops. State can only change through `PrepState`: the mutators on the shop, roster and party level are
internal. `Version` goes up (and `OnChanged` fires) on every successful action, so the screen knows when to redraw.

| File (`Scripts/Run/`) | Job |
| --- | --- |
| `RunRules.cs` | Every tuning number: shop size, reroll and XP prices, bench size, merge size, and the party level table (board size, XP to next, shop odds). |
| `PrepState.cs` | The actions: `BuyCard`, `SellUnit`, `MoveUnit`, `Reroll`, `ToggleFreeze`, `BuyXp`, `CompleteFight`, `AddGold`, `BuildTeam`. |
| `Shop.cs`, `ShopRoller.cs` | The 3 cards (freeze, bought slots stay empty) and the roll: a price tier by the level's odds, then a unit uniformly from that tier. A tier with no units hands its odds to the next cheaper stocked tier, or else the next pricier one. |
| `ClassRotation.cs` | Picks the 6 of 8 classes the run's shop sells. |
| `Roster.cs` | The 8 bench slots and the player's half of the board (rows 0-2, columns 0-6): placing, swapping, the board limit, and merging 3 copies into one star higher (cascading to 3 stars). |
| `PartyLevel.cs` | Level and XP (leftover XP carries over; level 6 keeps none). |
| `TeamBuilder.cs` | The board as a `TeamSetup` for team A. |
| `UnitCatalog.cs`, `CatalogEntry.cs`, `UnitClass.cs` | What the shop can sell (id, price 1-3 gold, class) and the 8 classes. |
| `OwnedUnit.cs`, `Slot.cs`, `PrepResult.cs` | A unit the player owns (catalog entry, stars, gold spent), a bench slot or board cell, and the result of an action. |

Merging: the merged unit takes the board spot of the earliest-acquired copy that is on the board, else the bench slot
of the earliest-acquired copy, and its refund value is all the gold spent on its copies. A merged unit counts as
acquired when its earliest copy was.
