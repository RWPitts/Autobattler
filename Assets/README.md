# Assets: project map

Shattered Realms, a 2D roguelike autobattler (Unity 6000.6, URP 2D). The design is in `Docs/GDD.md`; the code and
asset rules are in `CLAUDE.md`. Keep this map current when adding folders or scenes.

| Folder | What is in it |
| --- | --- |
| `Scripts/Simulation/` | The battle simulation core (Phase 1): plain C#, no Unity code, assembly `Autobattler.Simulation` (namespace `Autobattler.Simulation`). |
| `Scripts/Game/` | Game code (Phase 2): text, unit and matchup data, and the battle screen's playback. Assembly `Autobattler.Game` (namespace `Autobattler`), referencing the simulation. |
| `Tests/EditMode/` | EditMode tests for the simulation, assembly `Autobattler.Simulation.Tests`. |
| `Tests/EditMode/Game/` | EditMode tests for the game code (text parser, unit conversion, the test matchup), assembly `Autobattler.Game.Tests`. |
| `Data/Units/` | `UnitAsset` ScriptableObjects, one per kind of unit. The five `Temp_` units match the simulation tests' tank, diver, archer, mage and healer. |
| `Data/Battles/` | `BattleSetup` ScriptableObjects: two teams' placements plus a seed. `Temp_TestBattle` is the 5v5 the battle scene plays. |
| `Art/Temp/` | `Temp_` placeholder sprites: a shape per role (square tank, triangle diver, diamond archer, circle mage, cross healer), a ring and a 1x1 pixel. |
| `Prefabs/Battle/` | `UnitView`: the unit prefab the battle scene spawns (body, root ring, bars and stars). |
| `UI/Battle/` | The battle screen's UI Toolkit files: `Battle.uxml`, `Battle.uss`, the panel settings and its theme. |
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
| `BattleState.cs`, `BattleUnit.cs`, `BattleGrid.cs`, `StatusEffects.cs` | Live fight state: units, board, statuses. |
| `ActionPlanner.cs`, `Targeting.cs`, `PathFinder.cs`, `MoveResolver.cs` | What each unit decides each tick, and how contested moves are settled. |
| `AbilitySystem.cs`, `PendingEffects.cs`, `DamageCalculator.cs` | Casting, queued damage, healing and statuses, and the damage formula. |
| `BattleEvents.cs`, `BattleResult.cs` | What a fight returns. |

Unit ids in a fight run through team A's placements in order (0 to count - 1), then team B's.

## Battle screen (Phase 2a)

On Play the `Battle` scene waits 1 second, simulates the whole fight from its `BattleSetup`, then plays the event list
back on a clock (20 ticks per second times the 1x / 2x / 4x speed). Playback only reads the result, so it can never
change who wins. There is no juice, banner or recap yet (Phase 2b).

| File (`Scripts/Game/`) | Job |
| --- | --- |
| `GameText.cs`, `GameTextTable.cs` | `GameText.Get(key)` reads `Text.csv`; the table parses it (quotes, CRLF, English fallback, `#key` for unknown keys). |
| `UnitAsset.cs`, `AbilityEffectEntry.cs` | A unit as data; `ToDefinition()` makes the simulation's `UnitDefinition`. |
| `BattleSetup.cs`, `PlacementEntry.cs` | A matchup: placements (unit, star level, column, row) for both teams and a seed. |
| `BoardLayout.cs` | Board cell to world position (1 unit per cell, board centred, team A at the bottom). |
| `BattlePlayback.cs` | Spawns the units, simulates, runs the clock and the speed. |
| `PlaybackDirector.cs` | Turns events into view actions: moves, leaps, lunges, projectiles, delayed hits, deaths. |
| `UnitView.cs`, `UnitBars.cs`, `UnitDisplayState.cs` | One unit's look and animations; its HP, mana and star bars; the HP and mana it shows. |
| `ProjectileLauncher.cs` | Flies the ranged units' visual-only projectiles. |
| `SpeedPanel.cs` | Wires the speed buttons in `Battle.uxml` to the playback. |

The simulation reports no mana, so `UnitDisplayState` repeats the mana rules; a test replays a fight and checks it ends on
the simulation's own HP and mana.
