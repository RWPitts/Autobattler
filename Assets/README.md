# Assets: project map

Shattered Realms, a 2D roguelike autobattler (Unity 6000.6, URP 2D). The design is in `Docs/GDD.md`; the code and
asset rules are in `CLAUDE.md`. Keep this map current when adding folders or scenes.

| Folder | What is in it |
| --- | --- |
| `Scripts/Simulation/` | The battle simulation core (Phase 1): plain C#, no Unity code, assembly `Autobattler.Simulation` (namespace `Autobattler.Simulation`). |
| `Scripts/Game/` | Game code (Phases 2, 3b and 4b): text, unit, catalog and matchup data, the battle screen's playback, feedback (juice), the result screen, the battle flow (the practice loop, or a run's fight) with its prep screen, in `Effects/`, the effect library and its player, in `Run/`, the run's screens (start, map, stop panels, end) with the session and its save file, and, in `Menu/`, the pause menu, the options and the player's settings. Assembly `Autobattler.Game` (namespace `Autobattler`), referencing the simulation and the prep rules. |
| `Scripts/Run/` | The prep rules (Phase 3a: shop, bench, board, merging, party level) and the Act run rules (Phase 4a and 4c: map, stops, hearts, wounds, deaths and the Fallen step, income, rewards, events, saving). Plain C#, no Unity code, no `float` or `double`; assembly `Autobattler.Run` (namespace `Autobattler.Run`), referencing the simulation. |
| `Scripts/Run/Balance/` | The balance report's measuring logic (plain C#, part of the run assembly): reference boards (`ReferenceArchetype`, `BoardFormation`), fights with the game's class counters (`BalanceFights`), the duel matrix, the expected gold by floor (`BalanceEconomy`, `DiceEconomy`), the simulated Dice boards and their claims (`DiceBoard`, `DiceBoards`, the imperfect board check `RandomBoardCheck`), each enemy group's balance ratio against its target band (`GroupBalanceChecker`, `BalanceTargets`), the enemy rank and unit-count limits (`EnemyLimits`), the formation check (`FormationCheck`, with the four `ReferenceFormation`s), and the text `BalanceReport`. See "Balance report" below. |
| `Scripts/Editor/` | Editor-only code, assembly `Autobattler.EditorTools` (namespace `Autobattler.EditorTools`, Editor platform only, referencing the game, run and simulation assemblies): the `Autobattler/Balance Report` menu button. Temporary editor scripts live in `Assets/Editor/Temp_*.cs` and are deleted before committing. |
| `Tests/EditMode/` | EditMode tests for the simulation (including `FightRecap`, and one file for each protection rule: `ShieldTests`, `GuardTests`, `DeathWardTests`, `ThornsTests` and `RageTests`, and one for each shape and debuff rule: `AreaDamageTests` (lane and row areas), `DeadeyeTests`, `RimBurstTests`, `HexTests` (which also covers the freeze and hex statuses) and `PoisonTests`, which build their fights from `ProtectionUnits`), assembly `Autobattler.Simulation.Tests`. |
| `Tests/EditMode/Run/` | EditMode tests for the prep rules and the Act run rules, assembly `Autobattler.Run.Tests` (it can see the run assembly's internals, so it also tests the shop roller, roster, party level, map generator and the prep events directly). `RunTestContent` builds a run's content in code, `RunTestPlay` plays a test run, and `MapProbe` checks a map against the rules by walking every path. `RunAbandonTests` checks giving a run up. |
| `Tests/EditMode/Game/` | EditMode tests for the game code (text parser, unit conversion, the test matchup, timed effects, the sound throttle, the unit catalog, the practice enemies, the prep screen's texts, the ability summary, and for Phase 4b the content assets, the save file and session in a scratch folder, the map layout and the run texts, and the balance rules (`[Explicit]` until the QA balance pass): `UnitBalanceTests` checks the unit cost rule and `EnemyGroupBalanceTests` checks every enemy group against its band, the effect library (every entry plays, the status and event entries exist, every unit's effect names resolve) and the flipbook timing, and for the pause menu and options the volume curve, the resolution list, the settings store, the Esc layer stack, the confirm card as a layer and the window modes), assembly `Autobattler.Game.Tests`. |
| `Data/Units/` | `UnitAsset` ScriptableObjects: the Act 1 roster as far as it is built (21 of the 24 units, GDD "Units and roster"), all `Temp_` because they use the class's placeholder shape (a class's units share one drawing). Hand-off 0 renamed the nine placeholders: Crusader (ex Paladin), Nightblade (Rogue), Rootcaller (Druid, now 2 gold), Pyromancer (Wizard), Priest (Cleric), Trapper (Ranger), Cultist (Warlock), Marauder (Barbarian) and the Backstabber. Roster hand-off 1 (protection) added the Shieldbearer (Guard), Templar (Sanctuary), Acolyte (Blessing), High Priest (Death Ward), Bramblekin (Thorns) and Berserker (Rage). Roster hand-off 2 (shapes and debuffs) added the Frostcaller (Rime Burst), Stormcaller (Lightning Bolt), Longbow (Volley), Sharpshooter (Deadeye), Hexer (Hex) and Plaguebringer (Blight). Each carries its class, shop price, stats, an optional passive with its number (`passiveAmount`) and an ability; the text keys of a unit are `unit.<roster name>.name`. The first five placeholders are the simulation tests' tank, diver, archer, mage and healer, renamed. Hand-off 5.8 A gave each its `origin` (4 units per origin); monsters and summons have none. |
| `Data/Monsters/` | Monster-enemy test (branch `test/monster-enemies`): 13 `Temp_` `UnitAsset`s of class Monster (Fairy, Snake, Crab, Turtle, Beetle, Scorpion, Bat, Wolf, Spider, Ghost, Jellyfish, Lizard, Golem), never sold; listed in `Temp_UnitCatalog`'s `monsters` list. Each is drawn with its 2D Minimal-EnemyMonster pack prefab (used directly, shrunk by `characterScale` 0.65 and turned by `characterFacesLeft`, since the pack's art looks left) and its portrait `Art/Monsters/<Monster>_Thumbnail.png`. |
| `Data/Summons/` | The `Temp_` `UnitAsset`s of units grown in a fight, for their look: the Grove Keeper's `Temp_Treant` and its promotion forms (`Temp_BriarTreant`, `Temp_GuardianOak`, `Temp_ElderOak`, and the level-14 `Temp_SnaringTreant` and `Temp_HeartwoodOak`), and `Temp_Thornbush` (a copy of the treant's look, name key `unit.thornbush.name`), which the Battle scene's playback shows for a fallen Druid's thornbush (the simulation builds the thornbush's stats itself). |
| `Data/Run/` | The Act's placeholder content (Phase 4b): 14 `Temp_EnemyGroup_*` assets (3 early, 3 mid and 3 late normal groups, 4 elites: 2 in the early pool for floors 4 to 8 and 2 in the late pool for floors 9 to 12, and 1 boss; each with one threat and units that can join on a later floor of their stage, tuned to the balance report's target bands, the rank rule, the unit-count limits and the formation check) with `Temp_EnemyGroupCatalog` (on the monster test branch, `Temp_EnemyGroup_Monster{Early,Mid,Late}` take the catalog slots of early3, mid3 and late1, and the 6 other normal groups are built from monsters too), 4 `Temp_Event_*` assets with `Temp_EventCatalog`, and `Temp_RunContent`, which ties them to `Temp_UnitCatalog` and names the battle backdrops (`fightBackdrop`: Forest; `bigFightBackdrop`: Watchtower, for elites; `bossBackdrop`: BossGate). The 2 `Temp_EnemyGroup_Tutorial*` groups sit in the catalog's `tutorialGroups`, outside the normal pools: the opening tutorial's first two fights. |
| `Data/Practice/` | The practice loop's data: `Temp_UnitCatalog` (the 21 units in a fixed order, which is the shop's catalog), `Temp_PracticeEnemies` (the enemy team of each of rounds 1 to 4; the last repeats) and `CapstoneCatalog` (the 2 level-20 capstones of each class, which `Temp_UnitCatalog` references; every entry is empty until step 5j.3, so no unit has a capstone pick yet). |
| `Data/Gear/` | `GearCatalog`: the 9 normal gear pieces with their normal and Masterwork amounts, and the 12 ability pieces (placeholder numbers until QA), each with its picture from `Art/Gear/`. Text keys are `gear.<name>.name`; an ability piece's line is `gear.<name>.desc`, a stat's line `gear.stat.<stat>`. |
| `Art/Gear/` | `Temp_Gear_<name>.png`: a 128 px stand-in picture for each of the 21 gear pieces (9 normal, 12 ability), drawn by a script. A Masterwork piece shares its normal piece's picture (gold frame, USS), a combined piece shows its two pictures side by side. |
| `Data/Battles/` | `BattleSetup` ScriptableObjects: two teams' placements plus a seed. `Temp_TestBattle` is a 5v5 that the tests simulate; the scene no longer plays it. `Temp_CapstoneShowcase` is 8v8 at level 20 (every class on each side, team A with its first capstone, team B with its second) laid out so all 16 capstones act in one fight: set it in `BattleFlow`'s `showcase` field to watch their tells (leave it empty when committing). |
| `Art/Temp/` | `Temp_` placeholder sprites: a shape per unit (square, triangle, diamond, circle, cross, hexagon, star, pentagon), a ring, a soft glow, a 1x1 pixel, the wound mark (`Temp_Wound`), the digits 1 to 9 of the world rank badge (`Temp_RankDigit1` to `9`), the Snares trap marker (`Temp_Trap`, a 128 px white jaw trap tinted the Ranger's team colour by `TrapMarkers`), plus `Temp_Particles` (the URP Particles/Unlit material of the burst particles). |
| `Art/VFX/` | The shippable flipbook sheets of the battle effects (52 PNGs, not `Temp_`): slashes, stabs and impacts from the Sword Slash pack, and projectiles, impacts, explosions, status loops, smoke, heals, hearts and bursts from the Deluxe VFX pack, and the protection looks (`Shield_On`, `Shield_Off`, `Aura_V3`, `Impact_Shine_V3`, `Power_Burst_Star_V1`, `Impact_Spark` from the Deluxe pack `Aura_Fire_v2_Loop` from the Fire pack, and the shape and debuff looks `Lightning_Big`, `Glass_Shatter_V1_A`, `Hex_Buff_V1`, `Hex_Bursts_Center_V1`, `Poison_Cloud_A`, `Impact_Star_V1`, `Impact_Muzzle_Flash`, `Projectile_Poison_Ball_Lv1` and `Projectile_Ice_Ball_Lv1` from the Deluxe pack, and the looks of the Fireball, Cleave, Mend and Pickpocket second effects: `Bonfire_v5_Loop` (a burning cell) and `Bonfire_v2_Loop` (a Burning unit) from the Fire pack, `Aura_V4` (the burning cell's ring, turned white so the team colour tints it), `Star_Flash_V1` (the cleanse) and `Wind_Ground_Alpha` (Cleave's wind streak) from the Deluxe pack). Each is a copy scaled down from the original (the originals stay in `ArtSource\Temp2`, outside the project) to a frame of 128 to 256 px, sliced into a grid of sprites named `<sheet>_00`, `<sheet>_01` and so on, with pixels per unit equal to the frame size (a frame is 1 world unit wide), compressed, no mipmaps. |
| `Art/UI/` | The UI's art (from the bought Modern UI Pack and free fonts, not `Temp_`): in `Fonts/`, the Storybook Shards fonts (each a `.ttf` plus a dynamic SDF font asset, with their OFL licences): Lilita One (titles, names and numbers), Nunito SemiBold (body) and Nunito ExtraBold (emphasis), and Liberation Sans (`LiberationSans SDF`, with its OFL licence), their fallback for glyphs they lack, such as `→`; `Heart.png`, the heart icon of the hearts chip (tinted red in `Hearts.uss`). |
| `Art/UI/Dice/` | The Recruit dice's `Temp_` stand-ins: `Temp_DieFrame.png` (a 128 px white rounded outline with 4 corner dots, tinted in `Dice.uss`) and `Temp_DiePip.png` (a 32 px white dot, one pip per roll left), `Temp_DiceTray.png` (the tray's wood rim and felt, 160 px, 9-sliced with 32 px borders set in the import), `Temp_DieShadow.png` (a blurred dark ellipse under each resting die) and `Temp_DieLock.png` (a 48 px white padlock, tinted ink on a held die's gold lock badge). |
| `Art/UI/Leaders/` | `Leader_<Leader>.png`: a 256 px transparent illustrated portrait for each of the six leaders, shown on the leader pick and in the top bars through `RunPicks.uss`. |
| `Art/UI/Boons/` | `Boon_<Boon>.png`: illustrated icons for each of the 18 implemented boons, shown on the boon pick and in the top bars through `RunPicks.uss`. |
| `Art/UI/Faces/` | The special die faces' `Temp_` stand-ins, 128 px shapes drawn by a script: `Temp_Face_Wild.png` (a star), `Temp_Face_Gold.png` (a coin pile), `Temp_Face_Gear.png` (a crate) and `Temp_Face_EchoRing.png` (a ring), shown on face tiles, face cards and the prep dice through `UI/Run/Faces.uss`. A Gilded face has no picture: its gold frame is a USS border. |
| `Art/Map/` | The run map's art. WildwoodRoute is the painted floating-shard backdrop beneath the campaign routes, and the `Landmark_<Stop>` sprites illustrate the seven stop types in the map and legend. `WildwoodArena`, `WildwoodWatchtowerArena` and `WildwoodBossGateArena` are the fight backdrops' illustrations (see `Prefabs/Backdrops/`). The party token `PartyToken` (a unit thumbnail) and the visited check badge `StopCheck` complete the set. Single sprites, no mipmaps, used by the map's USS. |
| `Art/Title/` | `TitleWide.png` fills the title screen behind `TitleWordmark.png`. The widescreen art is based on the Steam key art in `TitleKeyArt.png`. |
| `Art/Store/` | Store artwork assembled from the title backdrop and existing hero thumbnails; `Temp_SteamStoreBanner.png` is a 920x430 Steam Header Capsule stand-in pending final key art. |
| `Art/Monsters/` | The 13 monsters' portraits (`<Monster>_Thumbnail.png`, 256 px, rendered from each pack prefab's first Idle frame and framed like the hero thumbnails), used as both portrait and body sprite. Bought art, not `Temp_`. |
| `CharacterPrefabs/` | The 24 roster units' character prefabs (`<Unit>.prefab`, made with the Layer Lab character maker) and their portraits (`<Unit>_Thumbnail.png`); each `UnitAsset` names its prefab and portrait. Bought art, not `Temp_`. |
| `Layer Lab/` | The bought 2D Minimal Character Maker pack the character prefabs are built from: their sprites, the `man` material and the shared `_Controller` (the battle plays its Idle, Walk, Attack and Dead1 states). Also the bought 2D Minimal-EnemyMonster pack (`EnemyMonster 1` and `2`: 100 animated monster prefabs, each with its own controller with Idle, Walk, Attack, Hit and Dead states; the battle plays Dead when a character has no Dead1) and the 2D Minimal-Environment pack (tiling grounds and props for 8 biomes in `Environment 1` and `2`; no longer used by the battle backdrops, which are Wildwood illustrations now). |
| `Data/Effects/` | `EffectLibrary`: every effect by name (its frames, frame rate, size, tint, offset, loop, facing and layer). |
| `Audio/Temp/` | `Temp_` placeholder sounds (procedural wavs): swing, hit, crit hit, backstab hit, cast, heal, status and death (the fight), and coin, coin sell, train chime, rank up, level up, shuffle, thud, ice, XP gain and error (the prep screen), and heart spent, heart gained, stop arrive, run victory and run defeat (the run screens), and bring back, let go, healed and wounded (hearts, wounds and the Fallen screen), and menu open, menu close and menu click (the pause menu and options), and shield on, shield off, shield hit, guard block, death ward, thorns hit and rage start (the protection moves), and lightning bolt, volley, execute, rim burst, hex cast, poison applied and poison pulse (the shape and debuff moves), and capstone fired (a bright rising chime when a capstone acts). |
| `Audio/DiceRoll.mp3` | The Recruit dice rolling into the tray, played once per throw (`SoundCue.DiceRoll`). |
| `Audio/GameMixer.mixer` | The audio mixer: `Master` with `SFX` under it, with the volumes exposed as `MasterVolume` and `SfxVolume`. `SoundPlayer` plays through SFX; a Music group can be added under Master later. |
| `Shaders/` | `SpriteFlash`: an unlit 2D sprite shader (and its material) with a Flash Amount property that tints a sprite toward white; the unit bodies use it. |
| `Prefabs/Battle/` | `UnitView`: the unit prefab the battle scene spawns (body, cast glow, root ring, and the rank badge and bars along the top of the unit's cell). |
| `Prefabs/Backdrops/` | `Backdrop_Forest`, `Backdrop_Watchtower`, and `Backdrop_BossGate` use the Wildwood arena illustrations in `Art/Map/` for normal, elite, and boss fights. |
| `UI/Battle/` | The battle screen's UI Toolkit files: `Battle.uxml` (speed buttons, floating-number layer, result banner, recap panel and its Replay and Continue buttons) with `Battle.uss`, `Prep.uxml` (the prep screen, its party parts from the `UI/Party` templates: top bar, the traits strip above the board (one chip per origin, its hover box under the chip), the Dice Tray on the left (the leader and boons above it; the 3 Recruit dice at their rest spots on the felt, and under it the Hold tags, rolls left, Rethrow and Pass), prep row (the gear shop's 4 cards with Reroll and Freeze, centred, and the release or sell cover), bench (with each unit's gear slot pips) and the Armory strip beside it, the unit list on the right (a row per board unit: portrait, rank, name, gear slots; the card draws over it), effects layer, level-up text, toast, drag ghost; the inspector (with the unit's gear row and gear lines), a see-through fight catcher, and the gear card shown on hover, the dragged piece and the "No effect" warning sit beside it, not inside, so the inspector can show during a fight and a click on the empty board still reaches it) with `Prep.uss`, the panel settings and its theme `BattleTheme.tss`, which imports `UI/Shared/Theme.uss` after Unity's default theme. Both documents share the panel settings; the result screen's document sorts above the prep one. The prep top bar has a hearts chip (a heart icon and the number) and the result card a run row (gold gained, hearts, a note on the units Wounded or fallen) that only show in a run. `Battle.uxml` also holds the Fallen screen (`fallen-overlay`), and `Prep.uxml` the Wounded mark of each bench slot and the card's Wounded line and Heal button. |
| `UI/Party/` | The party's markup shared by the prep screen and the map (hand-off 5.7 B), used through `<ui:Instance>` with the full-screen, see-through `party-layer` class (in `Prep.uss`) so the parts keep their places: `UnitList.uxml` (the unit list), `BenchAndArmory.uxml` (the 8 bench slots and the Armory strip), `UnitCard.uxml` (the inspector), `DragGhost.uxml` (the dragged unit's shape) and `GearDrag.uxml` (the "No effect" warning, the dragged piece and the gear card shown on hover). Their look stays in `Prep.uss`; the map moves them with `.map-screen` rules in `Run.uss`. `PanelPieces.uss` holds the panel buttons and the pick buttons of classes and gear pieces, shared by the run's panels and the prep popups (Field Forge). |
| `UI/Shared/` | The pause menu and the options, used by both scenes: `Menus.uxml` (the document: a dimmed backdrop, the pause card, the options card and a confirm card) built from the templates `PauseMenu.uxml` and `OptionsMenu.uxml`, with `Menus.uss` (the shared look: cards, buttons, toggles) and one small USS for each template. `Theme.uss` holds the game's look for every screen: the Storybook Shards palette variables (see `Docs/ArtDirection.md`; ink, cream, gold, night-blue panels, the map stop colours and the `--class-*` class band colours), the font variables (`--font-title`, `--font-body`, `--font-strong`) and the default font. Both scenes hold it in a `MenuUI` object that sorts above the scene's own UI. |
| `StreamingAssets/Localization/` | `Text.csv`: every player-facing string, read through `GameText.Get(key)`. |
| `Scenes/` | `Map` (first in Build Settings): the start screen, the map, the stop panels and the end screens; `Battle`: prep and fights share it, and it plays the practice loop when opened without a run; `SampleScene`, the template's starting scene. `Map` and `Battle` each hold a `MenuUI` object (the pause menu and options). |
| `Settings/` | URP 2D renderer and pipeline settings, input actions, scene templates (from the Unity template). |
| `Welcome/` | The Unity 2D template's welcome page (from the template; safe to delete later). |

## Simulation core

A fight is a pure function: `BattleEngine.Simulate(seed, teamA, teamB)` returns a `BattleResult` with the winner, the end
tick, the ordered event list and each unit's final state. There are no `float` or `double` values anywhere in
`Scripts/Simulation/`, so a saved team snapshot plays out the same on every machine.

| File | Job |
| --- | --- |
| `SimulationRules.cs` | Every tuning constant: board size, tick rate, time limit, mana, crit and rank numbers (rank 1 to 9 scale HP, attack damage and ability amounts by 1000 + 250 x (rank - 1) thousandths). |
| `SeededRandom.cs` | mulberry32 random numbers. |
| `Cell.cs`, `Team.cs`, `DamageType.cs`, `StatusKind.cs` | Small shared types. |
| `UnitDefinition.cs`, `UnitPassive.cs`, `TeamSetup.cs` | The data a fight takes in: unit stats (with an optional passive and its number, which ranks scale: Backstab doubles basic attacks against a target that is attacking someone else, Guard, Death Ward, Thorns, Rage, Deadeye, Rime Burst), and the (unit, rank, cell) placements of a team. |
| `GearTrigger.cs`, `GearEffect.cs`, `GearAbility.cs`, `GearSlot.cs`, `GearTriggers.cs`, `GearEffects.cs` | Ability gear (build step 5.3): a piece's one trigger and one effect, its 2 second cooldown, when it fires (`GearTriggers`, after each tick's deaths, plus `CheckFightStart` before the first tick) and what it does (`GearEffects`: mana, shields, hex, wither, push, arc, burn, haste). A `GearFired` event tells each firing. |
| `UnitOrigin.cs`, `TraitRules.cs`, `TraitCounts.cs` | Traits (build step 5.8 A): a unit's origin, the trait numbers (origin breakpoints and effects, class rules and upgrades), and one team's counts of different units per origin (`TraitCounts.For(team)` works without a fight; `BattleState.TraitsOf(team)` in one). Classes are not counted. |
| `RadiantAura.cs`, `FrostbornChill.cs`, `EmberbornFlames.cs`, `StormbornSurge.cs`, `FeybornGlamour.cs`, `HollowRites.cs` | The 6 origin effects at 2 and 4 units, one class each, called from the tick loop and from landing damage. |
| `ClassIds.cs`, `PaladinVow.cs`, `ClericGrace.cs`, `DruidThornbush.cs`, `WizardFocus.cs`, `RangerAim.cs`, `WarlockCurse.cs`, `BarbarianFury.cs`, `RogueAmbush.cs`, `ClassDamage.cs` | The 8 class rules and their level-11 upgrades (build steps 5.8 B and 5p.2 A), one class each (every unit of the class has its rule, on both teams; the upgrade needs level 11, `TraitRules.CLASS_UPGRADE_LEVEL`): fight-start shields, a Cleric move's overflow shield and second heal, a fallen Druid's thornbush blocker, Wizard mana, Ranger range, Curse, Barbarian crowds, a Rogue's first-attack crit and Stealth. `ClassIds` names the class ids the simulation looks for (they match the game's `UnitClass`), `BattleState.HasClassRule` and `HasClassUpgrade` are the one switch every class file asks, and `ClassDamage` adds up the class changes to a hit's base damage. Units grown in a fight never get a class rule. |
| `DamageOverTime.cs` | The timing of a poison or a burn on a unit (`BattleUnit.Poison`, `BattleUnit.Burn`): source, damage per pulse, when it pulses and ends. |
| `GearStat.cs`, `GearBuff.cs`, `GearKind.cs`, `GearPiece.cs`, `GearBonuses.cs` | Gear (build step 5.2): the 9 normal stats, a piece's buffs, and a unit's buffs summed per stat. A placement carries up to `MAX_GEAR_PIECES`; `BattleUnit` turns them into its geared max HP, attack damage, attack interval, crit interval, armor, magic resist, move power (`MoveAmount`), starting mana and lifesteal. |
| `AbilityDefinition.cs`, `AbilityEffect.cs` | Ability data: a targeting mode (the current target, the most-hurt ally, the enemy backline, or the caster and the allies next to it) plus a list of building blocks (damage, with a radius, lane or row area, heal, leap, stun, root, shield, hex, poison). |
| `BattleEngine.cs` | The tick loop (the only public entry point besides the first-target query). |
| `FirstTargets.cs` | Each unit's first target at the start of a fight, for a pair of teams: it asks the engine's own targeting, so a preview can never disagree with a fight. It tells nothing else about the fight. |
| `FightRecap.cs` | The end-of-fight summary built from a `BattleResult`: per unit, damage dealt, damage taken, healing done and death tick (integers, ticks), each team sorted by damage dealt. |
| `AssemblyInfo.cs` | Lets the simulation tests build small results by hand. |
| `BattleState.cs`, `BattleUnit.cs`, `BattleGrid.cs`, `StatusEffects.cs` | Live fight state: units, board, statuses (stun, root, freeze, hex, wither, haste, and the trait statuses chill, charm, speed burst, curse and stealth) and each unit's poison. |
| `ActionPlanner.cs`, `Targeting.cs`, `PathFinder.cs`, `MoveResolver.cs` | What each unit decides each tick, and how contested moves are settled. |
| `AbilitySystem.cs`, `PendingEffects.cs`, `DamageCalculator.cs` | Casting, queued damage, healing, shields and statuses, and the damage formula. Landing damage is where the passives act: a Guard takes half of a hit aimed at the ally behind it, a shield takes damage before HP (and fades after 4 seconds), a ready Death Ward turns a fatal blow into 1 HP and a heal, Thorns hit a melee attacker back (a fixed amount nothing mitigates) and a raging attacker heals a quarter of its basic-attack damage. Hex halves the victim's armor and magic resist; wither halves its healing (once with poison); haste speeds its attacks by 30%; a poison pulses every 20 ticks for 80 (not a hit: no Guard, Thorns or mana, and a shield absorbs it) and halves the victim's healing; a burn pulses the same way for 60 and doesn't cut healing; a Deadeye's basic attack deals double damage below 30% HP. |
| `PassiveRules.cs` | What the passives ask of the board: who guards a unit (the nearest living ally in front of it in its lane, when it has Guard), the first Death Ward still ready on a team, when a Rage starts or ends, whether a Deadeye's attack is a double hit, and the Rime Burst that freezes every enemy next to a Frostcaller the first tick one arrives. |
| `BattleEvents.cs`, `BattleResult.cs` | What a fight returns. Besides moves, attacks, damage, casts, heals, statuses and deaths, the protection pieces report `ShieldApplied`, `ShieldEnded`, `Guarded`, `Saved` (a Death Ward), `RageStarted` and `RageEnded`, and a `Damaged` event says how much a shield took (`Absorbed`) and whether it was Thorns damage (`IsThorns`), a Deadeye's double hit (`IsExecute`) or a poison or burn pulse (`IsPoison`, `IsBurn`). Freeze, hex, wither and haste are `StatusApplied` and `StatusEnded` events with their own `StatusKind`; a poison reports `PoisonApplied` and `PoisonEnded`, a burn `BurnApplied` and `BurnEnded`. |

Unit ids in a fight run through team A's placements in order (0 to count - 1), then team B's.

## Battle screen (Phases 2a and 2b)

When a fight starts, `BattlePlayback.Play` takes the simulated result (the battle flow simulates it), waits 1 second,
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
| `BattleSetup.cs`, `PlacementEntry.cs` | A matchup: placements (unit, rank, column, row) for both teams and a seed. `PlacementEntry` is also how the enemy teams are written (an enemy group's entries also say how often their rank rises and by how many ranks). |
| `BoardLayout.cs` | Board cell to world position (side view: team A's rows on the left, lanes 0-6 top to bottom, cells 1 wide x 0.75 tall, board centred). |
| `BattlePlayback.cs`, `UnitStart.cs` | `Play(result, starts)` spawns the units (each start is a sprite and a cell), runs the clock and the speed; `Replay()` plays it again, `Stop()` clears it away. |
| `PlaybackDirector.cs` | Turns events into view actions: moves, leaps, lunges, projectiles, delayed hits, deaths. |
| `UnitView.cs`, `UnitBars.cs`, `UnitDisplayState.cs` | One unit's look and body animations; its rank badge (a digit sprite on a gold disc), HP and mana bars (along the top edge of its own cell); the HP, mana and shield it shows (the shield is a cyan segment after the HP fill, pushed back to end at the bar's end when HP is full). `UnitView.ResetToStart()` readies it for a replay; a raging unit is tinted red. |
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

## Battle effects (the VFX hand-off)

Attacks and abilities look different per class, as data. `EffectLibrary` (`Data/Effects/EffectLibrary.asset`) maps an effect name to a flipbook:
its frames (the sprites of one sheet in `Art/VFX/`), frames per second, size (how many cells wide a frame is drawn; the art fills only part
of a frame, so it is bigger than the effect looks), tint, offset, whether it loops (statuses), its facing (none, mirrored to the attacker's
side, or aimed at the target for a stab or a bolt), whether it is drawn under the units (at their feet), where it is drawn (on the target, or for
a melee swing on the attacker moved `reach` cells toward the target, so the swing starts at the unit that makes it) and how far it is tinted toward the acting unit's
team colour (`teamTint`, so both sides' swings can be told apart). The slash sheets sweep clockwise around the middle of the frame, so a swing is centred on the attacker, not on the victim.
Each `UnitAsset` has a
`UnitEffects` block naming the library entries of its attacks; everything else the game asks for has a fixed name in `EffectNames`.

| `UnitEffects` field | Plays |
| --- | --- |
| `attackEffect` | Melee: on the target as the unit swings (a slash or a stab). Ranged: flies from the unit to the target as its shot (empty keeps the arrow of `ProjectileLauncher`). |
| `attackImpact` | On the target when a basic attack lands. |
| `abilityCast` | On the unit when it casts, or at the takeoff of a leap. |
| `abilityProjectile` | The ability's delivery: a ranged caster's shot, or a melee caster's swing on the target. Not used by heals and leaps. |
| `abilityImpact` | Once on the target when the ability lands (an area ability's picture scales with its radius: size x (2r + 1) / 3), or where a leap lands. When it is empty an area ability still shows the old ring (`CastRings`). |

`EffectNames` holds the entries the game plays by itself: `stun` (loops over a stunned unit's head until the stun ends or the unit dies), `root` (loops
at the feet), `death`, `rank_up` (a unit ranks up after a fight, or a training that ranks it up), `train`, `heal` (a heal in a fight, and healing a Wounded unit),
`heart_buff` (the hearts of healing a Wounded unit), `hearts` (hearts gained, a fallen unit brought back), `shield_on` and `shield_off` (a shield given, and one that fades or is used up), `guard` (a Guard steps in), `death_ward` (a Death Ward saves a unit), `thorns` (Thorns hit an attacker) and `rage` (loops over a raging unit). `aura_sanctuary` is the Templar's own look. A new unit only picks names, so a later
roster unit needs no code; a new look needs a sheet in `Art/VFX/` and a library entry.

The world player (`EffectPlayer`, on the `Effects` object of the Battle scene) draws the effects as pooled sprites above the units (sorting order 160) and runs them on the
playback clock (`BattleEffects.Advance(clock)`, called together with the views), so the speed buttons scale them and a pause or a hit-stop freezes them, and
`BattleEffects.Clear` drops them between fights. The prep, Fallen and map screens (UI) play the same entries with `PanelEffects.Play` (a UI Toolkit
element stepping through the frames in real time; one size unit is the width of the slot or icon it is played on). The particle bursts, white flash, shake,
hit-stop, sounds and floating numbers stay as they were and play together with the sprites.

| File (`Scripts/Game/Effects/`) | Job |
| --- | --- |
| `EffectLibrary.cs`, `EffectEntry.cs`, `EffectFacing.cs` | The library asset, one entry, and how an entry faces. |
| `EffectNames.cs`, `UnitEffects.cs` | The fixed entry names the game asks for, and the per-unit looks. |
| `EffectPlayer.cs`, `EffectTiming.cs` | The pooled world-space player (one-shots, projectiles that fly, loops that follow a unit), and the frame and facing arithmetic. |

To add an effect: copy the sheet from ArtSource scaled to a frame of 128 to 256 px (premultiply alpha before scaling so glows keep clean edges; the preview GIF of a sheet gives its frame
count), import it as a Multiple sprite sheet sliced into a grid with pixels per unit equal to the frame size, add an entry to the library listing its sprites, and name it in the unit.

## Prep rules (Phase 3a)

`PrepState` is the one object the prep screen talks to. It owns gold, the party level, the Recruit dice and the roster, and
every action returns a `PrepResult` (`Ok`, or the reason it was refused, with nothing changed). All randomness comes
from one `SeededRandom` made from the run's seed, so the same seed and the same actions always give the same class
rotation and throws. State can only change through `PrepState`: the mutators on the dice, roster and party level are
internal. `Version` goes up (and `OnChanged` fires) on every successful action, so the screen knows when to redraw.
Right after `OnChanged`, more events say what the rules decided, so a screen can show it: `OnUnitJoined` (the bench
slot a claimed or received unit took), `OnTrained` (one `TrainInfo`: the copy's slot, the target's slot, the XP and the ranks before and
after), `OnRankedUp` (the slot and new rank of a board unit that ranked up from a fight), `OnLeveledUp` (the new level) and
the dice's `OnDiceThrown`, `OnFaceClaimed` and `OnRollPassed`. `CheckMove` and `CheckTrain` ask whether a
move or a training would work, without doing it (`CheckTrain` also says the XP and rank the training would give).

| File (`Scripts/Run/`) | Job |
| --- | --- |
| `RunRules.cs` | Every tuning number: the Recruit dice (count, rolls, rethrow price), the XP price, bench size, the rank and XP numbers (XP to the next rank, fight XP, training XP, the recruit and merchant ranks), and the party level table (board size, XP to next, dice odds). |
| `PrepState.cs` | The actions: `ClaimFace`, `Rethrow`, `PassRoll`, `AcquireUnit`, `ReleaseUnit` (the unit leaves, nothing back), `MoveUnit`, `BuyXp`, `TrainUnit` and `CheckTrain`, `CompleteFight(outcome)` (party XP, and 2 XP for every unit on the board, 3 for a win), `AddGold`, `BuildTeam`. |
| `DiceTray.cs`, `DiceRoller.cs`, `RecruitDie.cs` | The 3 Recruit dice and the throw: a face uniformly, then a unit uniformly from the face's class in the Act's pool (`CatalogEntry.IsInPool`). `DiceTray` also keeps each held die's Steady Hand bonus levels. |
| `ClassRotation.cs` | Picks the 6 of 8 classes the run's dice draw from. |
| `Roster.cs` | The 8 bench slots and the player's half of the board (rows 0-2, columns 0-6): placing, swapping, the board limit, and training a unit with a copy of the same kind. |
| `PartyLevel.cs` | Level and XP (leftover XP carries over; level 6 keeps none). |
| `TeamBuilder.cs` | The board as a `TeamSetup` for team A. |
| `UnitCatalog.cs`, `CatalogEntry.cs`, `UnitClass.cs` | What the dice can show (id, first Act 1-9, class; a unit is in an Act's pool from its first Act on) and the 8 classes. |
| `OwnedUnit.cs`, `Slot.cs`, `PrepResult.cs` | A unit the player owns (catalog entry, rank 1 to 9, XP toward the next rank), a bench slot or board cell, and the result of an action. |
| `UnitXp.cs`, `TrainInfo.cs` | The rank and XP arithmetic (XP to the next rank 4 + 3 x (rank - 1), overflow carries, nothing kept at rank 9), and what a training did or would do (the copy, the target, the XP, the ranks before and after). |

Ranks and training: every owned unit is its own individual with a rank and XP. Claiming a unit you already own puts the
copy on the bench (it needs a free bench slot). Training a unit with a copy of the same kind gives it the training XP (4)
plus everything the copy stood for (the XP it took to reach the copy's rank, plus its own XP) and uses the copy up.
Every unit on the board at a fight earns 2 XP, 3 for a win; units on the bench earn nothing. Party XP (the XP button, camps)
is separate. Releasing a unit gives nothing back.

## Practice loop and prep screen (Phase 3b)

When the Battle scene is opened without a run it plays this placeholder loop; with a run active it plays that run's fight instead (see "Run screens"). The practice loop is a placeholder run on the Battle scene: prep, fight the round's enemy team, look at the result, Continue to the next
round (+5 gold, +2 XP, a free shop refresh, the next enemy). There are no hearts, wounds or deaths, no map, no synergies and no gear yet, and the gold numbers are placeholders until Phase 4. On Play the `BattleFlow` object builds one `PrepState`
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
| `BattleFlow.cs`, `BattlePhase.cs`, `PracticeBattleMode.cs` | The phase (Prep, Fight, Result) and the fight; the practice loop owns the `PrepState` and the round, and on Continue pays the round's gold, completes the fight and moves on. The practice tuning (seed, starting gold, gold per round) is on the `BattleFlow` component. |
| `UnitCatalogAsset.cs` | The dice's units in a fixed order: builds the `UnitCatalog` and looks a unit up by catalog id (its name text key). `DefinitionOf` is what `BuildTeam` takes. |
| `GearCatalogAsset.cs` | The normal gear pieces (one stat each, a normal and a Masterwork amount) and the ability pieces (one trigger and one effect each), looked up by id (the name text key); `ToPiece` builds the fight's `GearPiece`. |
| `PracticeEnemies.cs`, `EnemyTeam.cs` | The enemy team of each round (`TeamForRound`; the last team repeats). |
| `PrepScreen.cs` | Wires the prep UI together, shows it during prep and redraws all of it when the state, the phase or the selection changes. |
| `TopBarView.cs`, `ShopView.cs`, `BenchView.cs`, `UnitInspector.cs` | The top bar (round, gold, level with its XP bar, units placed, FIGHT), the prep row: Buy XP and the release cover (the row also holds the dice tray), the 8 bench slots, and the inspector panel (it shows whatever the inspection controller hands it, with the ability line and the class rule block; the card is a header and XP bar, a `ScrollView` of stats (two columns), gear lines, ability, rule and hint, and the Promote, Retrain and Release buttons: the middle scrolls only when the card reaches the room it has, and a hovered card moves left of the unit list when it needs more). |
| `DiceTrayView.cs`, `DiceFeedback.cs`, `DiceRestPattern.cs`, `DiceThrowPath.cs`, `UI/Battle/Dice.uss` | The Recruit dice in the wooden tray on the left of prep: 3 dice (click one to claim its unit for free, hover one to inspect it) resting at the spots of a hand-placed pattern picked at random per throw (held dice keep theirs), Hold tags in the dice's class colours, pips for the rolls left, Rethrow and Pass, with each die thrown in (a flight off the felt's walls, `DiceThrowPath`), a pip going out and a nudge when Fight would waste rolls; the dice's juice (a claimed unit flies to the bench, a pass drops the units); the tray's look (die frames, pips). |
| `UnitDragger.cs`, `BoardPicker.cs`, `UnitSelection.cs` | Mouse control: press selects, dragging moves a copy of the unit's shape with the pointer, dropping moves, swaps or (on the prep row) releases; which cell or slot is under a point; the selected slot. |
| `GearShopView.cs`, `ArmoryStrip.cs`, `GearTooltip.cs`, `InspectorGear.cs`, `GearPips.cs` | Gear on the prep screen (hand-off 5.6 A; a run only, the practice loop has no gear): the gear shop's 4 cards (click to buy into the Armory), Reroll and Freeze; the Armory strip beside the bench (a chip per unworn piece, wrapping and scrolling); the gear card shown on hover (name, tag, lines, sell price); the unit card's gear row (its 1-3 slots) and gear lines; the slot pips of bench units (board units draw theirs in `UnitBars`, in prep only). |
| `GearDragger.cs`, `DropCursor.cs` | Dragging gear: any element whose user data is a `GearLocation` (an Armory chip, a filled slot on the unit card or a unit list row) drags onto a unit (put on or moved), onto the Armory (taken off) or onto the sell area where there is one (the prep row: sold, a worn piece in one drop), with a "No effect" warning over a unit the piece would do nothing on (`Run/GearUse.cs`); the board cell frame both draggers use. |
| `PartyContext.cs`, `IUnitTargets.cs`, `PrepUnitTargets.cs`, `UnitListView.cs` | Party views shared by prep and the map (hand-off 5.7 A): what a party view needs (the prep state, unit art, player colour, whether the player may act now); the player's units as gear drop targets (prep: list rows, then bench, then board); the unit list on the right (a row per board unit in board order with portrait, rank, name, gear slots and the promotion star; hover shows the card beside the row, click selects, rows take dropped gear and training copies). |
| `GearText.cs`, `GearLine.cs`, `GearLineList.cs`, `GearPictures.cs` | A piece's words (name, tag, one line per buff or its ability, `gear.stat.*` and `gear.<name>.desc`, greyed with a `gear.no_effect.*` reason on a wearer it does nothing for) and its picture in a frame tinted by kind. |
| `PrepCommands.cs`, `PrepMessages.cs`, `Toast.cs` | The party actions the controls call on prep and on the map (they tell the feedback what happened; on the map each change that went through is also saved with the run through a callback) and the short message shown for a refused one (text keys `prep.error.*`). |
| `IPartyFeedback.cs`, `IUnitViews.cs`, `SlotViews.cs`, `GearFeedback.cs`, `GearShopFeedback.cs` | Feedback shared by prep and the map (hand-off 5.7 B): the juice of a release, gear on and off and a refusal (`PrepFeedback` on prep, `MapPartyFeedback` on the map); where a unit is drawn and its small motions (prep: bench and board in `SlotViews`; map: bench and unit list rows); the juice of gear on a party (equip, move, take off, sell) and of the gear shop (buy, Reroll, Freeze). |
| `PrepBoardView.cs` | Draws the player's board units and the enemy preview as `UnitView`s, and redraws when the prep state changes; it also hides, pops and squashes a board unit for the feedback. |
| `UnitIcons.cs`, `ClassText.cs`, `ClassRuleText.cs` | Draws a unit's shape and rank badge on UI elements; the class names (`class.*` keys); the class rule block on the unit card (`class_rule.*` keys, numbers from `TraitRules`) and its two questions: whether a unit has a rule (not a Monster, not a unit grown in the fight) and whether its level-11 upgrade is on (also the Ranger's shown range). |

## Prep feedback and inspecting (the polish pass after Phase 3b)

Every prep action answers with at least three kinds of feedback (motion, sound, a number that ticks, particles), and the
inspector can show Recruit dice faces and enemy units before the player commits. Juice only shows the state: it listens to the
`PrepState` events and is told about the rest by `PrepCommands`, and it never changes the game. Every length, strength
and colour is a `[Tooltip]` field in `PrepFeedbackSettings`, which sits on the `PrepScreen` component in the scene. All of
it runs on real time, in UI Toolkit (the bench, prep row and top bar are UI; the effects layer in `Prep.uxml` draws the
particles, rings, flashes and ghost copies of units over them).

| Action | Feedback |
| --- | --- |
| A unit joins | the unit pops into its bench slot |
| Release | the unit shrinks away where it stood, the coin sell sound (no gold) |
| Train | the copy flies into the unit it trains (0.3 s) and the unit pulses, a flash, a ring and particles, a chime, a rising "+4 XP" |
| Rank up (from training) | the same, bigger, and the rank badge pops, its own sound, a small shake of the camera and the UI, a rising "Rank 2!" |
| Rank up (from a fight) | when the fight ends, each unit that ranked up gets sparkles and the rank-up sound where it stands or fell, and a unit still standing shows the new rank on its badge, which pops |
| Level up | the XP bar fills, flashes and starts again, "Level up!" pops, a chime, the units counter and level chip pulse. If it happens after a fight, it plays when prep appears |
| Move or place | the cell or slot under the dragged unit is green when the drop is allowed and red when not (also over the enemy half); the landing squashes the unit, a thud |
| Buy XP | the bar fills and flashes, a sound, the gold counts down |
| A refused action | an error buzz, a shake of the gold counter, bench, units counter or level chip (by what was refused) and the toast |

| File (`Scripts/Game/`) | Job |
| --- | --- |
| `PrepFeedback.cs`, `PrepFeedbackSettings.cs` | Routes each action or event to its effects; the settings group every tuning value by action (each group is a small `[Serializable]` class next to the code that uses it). |
| `TrainEffect.cs`, `ReleaseEffect.cs`, `LevelUpEffect.cs` | The three bigger effects, each with its settings. |
| `GoldCounter.cs`, `XpBar.cs` | The gold number (counts and flashes) and the XP bar (fills, flashes, plays a level-up). |
| `PanelEffects.cs`, `PanelMotion.cs`, `PanelTween.cs`, `Easing.cs` | The toolkit: particles, flying coins, rings, flashes and ghost copies in the effects layer; pop, squash, pulse and shake of one element; a real-time tween; easing curves. |
| `SlotViews.cs`, `PlacementSettings.cs` | A bench slot and a board cell treated alike (rectangle, hide, pop, squash, rank badge), and how arrivals and drop highlights look. |
| `InspectorSubject.cs`, `InspectionController.cs`, `ClickInspector.cs` | What the inspector shows (an owned unit, a Recruit dice face, an enemy unit, a unit of the fight), which one wins (the die under the pointer, then the board unit under the pointer, yours or the enemy's, then a clicked enemy, then the selection; during a fight only the clicked unit), and the click handling for enemies and fight units. |
| `AbilitySummary.cs` | The one-line ability text ("At 60 mana: 90 magic damage to an area around the target"), built from the ability's effects with `Text.csv` templates, amounts scaled by the unit's rank. |
| `FightUnitInfo.cs` | A unit of the fight as the inspector needs it; `BattlePlayback.TryPickUnit` finds one near a world point. |

New sounds are in `SoundCue` (the new cues were appended; the scene's `SoundPlayer` holds their clips).

## Training and target previews (after the prep polish)

Four additions the first play-through asked for (GDD v2.5).

**Class counter wheel.** Removed in GDD v4.4 (build step 4e): a class's identity comes from its class rule, and the damage
chain is crit, then armor or magic resist. The counter glow and the inspector's "Strong vs / Weak vs" rows went with it.

**Training.** Dragging a bench or board unit onto another unit of the same kind trains that unit (`UnitDragger`): while the
pointer is over it a label shows "+N XP → Rank R" (`PrepState.CheckTrain`), and releasing calls `PrepState.TrainUnit`.
Dropping on anything else moves or swaps as before. Hovering a Recruit die (or an offer) of a unit you own adds "You own this:
train it for +4 XP" to the inspector; the card of an owned unit shows its rank and an XP bar.

**First-target preview.** `FirstTargets.Of(teamA, teamB)` (simulation) gives each unit's first target using the engine's own
`Targeting`. During prep, hovering any unit draws a team-coloured line (dot, line, arrowhead) from it to that target; while
dragging one of your units the line is drawn as if it stood on the cell under the pointer (a move the rules would refuse
draws nothing new); the "Show targets" button (left of the board) draws every unit's line. Nothing is drawn during a
fight. Only first targets are shown, never the rest of the fight. Every line is shifted sideways, to the left of the way it
points (`TargetLineSpread`), so your lines (pointing up the screen) and the enemy's (down) in one column run side by side;
lines of one direction that would lie exactly on top of each other take a further step each.

**Hover on the board.** During prep, pointing at any board unit, yours or the enemy's, shows it on the card like a Recruit
die does (`InspectionController`: the die under the pointer, then the board unit under the pointer, then a clicked
unit, then the selection). Fights stay click-to-pin.

| File | Job |
| --- | --- |
| `Scripts/Simulation/FirstTargets.cs` | Each unit's first target for a pair of teams. |
| `Scripts/Game/TargetPreview.cs`, `HypotheticalPlacement.cs` | Plain code: the lines of a board (unit cell to target cell, by team), and "what if" copies of the player's team with a unit moved or placed from the bench. |
| `Scripts/Game/BoardFocus.cs`, `BoardHover.cs` | What the pointer is on (hovered unit, dragged unit and the cell it is held over, the toggle), and the pointer tracking that fills it in. |
| `Scripts/Game/TargetLinesView.cs`, `TargetLineLayer.cs`, `TargetsToggle.cs` | Chooses which lines to draw, draws them (a see-through layer, `Painter2D`), and the "Show targets" button. |
| `Scripts/Game/TargetLineSpread.cs` | Plain maths: how far each line is shifted sideways so lines in a shared column do not overlap. |
| `Scripts/Game/BoardPreviewSettings.cs` | The `[Tooltip]` values of the lines (width, alpha, arrowhead, gaps); on the `PrepScreen` component. |

## Act run rules (Phase 4a)

The rules of one Act 1 run, as plain C# in `Scripts/Run/` (GDD v2.6, section 1: "The Act map", "Saving"). Nothing is on
screen yet: Phase 4b builds the start screen, map screen, stop panels, end screens and the save files on this API.
`RunState` is the one object the run screens talk to, next to the `PrepState` it owns (`run.Prep`, used for every prep
action as before). Every action returns a `RunResult` (`Ok`, or the reason it was refused, with nothing changed).
`Phase` says which screen to show; `Version` and `OnChanged` tell a screen to redraw.

| `RunPhase` | The player is | The screen calls |
| --- | --- | --- |
| `ChooseStop` | on the map: `Choices` are the stops to move to (all of floor 1 at the start, else the current stop's `Links`) | `MoveTo(stop)` |
| `Prep` | at a fight, elite or boss, preparing; `CurrentGroup` is the enemy, `FightSeed` the simulation seed | `Prep` actions, `CheckHeal(slot)` / `HealUnit(slot)` (1 heart heals a Wounded unit), then `ResolveFight(outcome, fallenSlots)` |
| `Fallen` | after a loss (or a draw at the boss) that killed units: `Fallen` lists them (`Slot`, `Unit`, `Cost` in hearts, `Choice`) | `CheckBringBack(i)`, `BringBack(i)` or `LetGo(i)` (changeable until confirmed; each choice is a save point), then `ConfirmFallen()` once none is `Undecided` |
| `EliteReward` | picking 1 of 3 free units after an elite win (`Offers`) | `TakeOffer(i)` or `SkipReward()` |
| `Merchant` | at the merchant (`Offers`: 3 rank 3 units at 3x price; a bought one becomes null) | `TakeOffer(i)` as often as gold allows, `LeaveMerchant()` |
| `Event` | at an event (`CurrentEvent`) | `CheckEventChoice(i)` (Ok, or why it is unavailable), `ChooseEvent(i)` |
| `Camp` | at a camp | `CampRest()` (+3 hearts, no cap) or `CampTrain()` (+4 XP); a Dice run also has `CampCarve(class, faceA, faceB)`: two different faces of the tray (0 to 17), neither that class already, become one of the run's classes for good (`CanCarve(class)` says whether a class can take a carve) |
| `Over` | done: `Status` is `Won` or `Lost` | end screen: `FloorReached`, `FightsWon`, `FightsLost`, `FightsDrawn` |

`RunState.Start(content, seed)` makes a run (10 hearts, 10 gold); `RunState.Load(content, data)` and `Save()` round-trip it.
`RunContent` bundles what a run draws from: the `UnitCatalog`, an `EnemyGroupCatalog` and an `EventCatalog` (plain data;
the game layer builds them from assets, the tests in code). The fight itself stays in the simulation: the screen builds
`run.Prep.BuildTeam(...)` and `run.CurrentGroup.BuildTeam(...)`, simulates with `run.FightSeed`,
and reports `FightOutcomes.Of(result)` and `FightFallen.SlotsOf(run.Prep.Roster, result)` (the board slots of the player's units that fell, found by unit id because units move) to `ResolveFight`.

**Wounds, deaths and hearts.** Every unit on the board fought, so `ResolveFight` first clears the wound of each (`OwnedUnit.IsWounded`), then, after a win or a draw, wounds the fallen; they keep their place and start the next fight at half HP (`UnitPlacement.IsWounded`, `SimulationRules.WoundedStartHp`). After a loss the fallen leave the roster for the Fallen step; bringing one back costs `RunRules.BringBackCost(rank)` hearts (1 for ranks 1 to 3, 2 for 4 to 6, 3 for 7 to 9), and on `ConfirmFallen` it returns Wounded to its slot with the fight's unit XP, while units let go are gone. Only units alive after the step get unit XP. When the step leaves no unit on the board or the bench the run is Lost; running out of hearts never ends it. Online and practice fights never wound or kill.

**Results.** After every fight, whatever the result: `4 + floor` gold (at most 12), +2 for a win (`RunRules.FightGold`), then
`PrepState.CompleteFight()` (+2 XP, a shop refresh). A loss costs no hearts by itself: the units that fell die and the Fallen phase lets the player bring each back for hearts or let it go (a win or a draw only Wounds them). A win at the boss ends it
Won; a loss or a draw at the boss pays no gold (a draw counts as a loss, so the boss cannot be retried for income) and keeps the player on the boss for another prep and fight. After an elite win the player gets the
reward; every other result returns to the map.

**The map** (`ActMap`, 13 floors of 3 or 4 stops plus the boss on floor 14) is made once from the seed by `ActMapGenerator`.
Each stop links to 1 or 2 stops of the next floor, drawn as one non-crossing staircase per floor pair (`MapLinker`), so every
stop is reachable from floor 1 and leads to the boss. A link may climb or drop at most a third of the floor's height (a stop's
place on its floor is `(index + 0.5) / stops`; `RunRules.LINK_SHIFT_PARTS`, `MapLinker.IsWithinOneRow`), so the curved roads
on screen stay clear of the stops they pass; links into the boss are free. `StopTypePlanner` sets floors 1-3 to fights and floor 13 to camps.
`ElitePlacer` puts elites on single stops of floors 4 to 12 (never a whole floor) so that the player picks how many to meet:
the safest path from floor 1 to the boss meets exactly 1 elite and the riskiest meets 3 or 4. It first adds elites on random
stops of paths that have none until every path has one (so the safest path ends with exactly 1), then adds more on random stops
while the riskiest path is under its target (3 or 4, drawn), keeping an addition only if the safest path stays at 1 and the
riskiest stays at most 4. Other stops are fight, event, camp or merchant (from floor 5) by weight. `StopContentAssigner` gives
fights, elites and the boss an enemy group (normal groups by stage: floors 1-4, 5-9, 10-13; elite groups by pool: Early for floors 4-8, Late for floors 9-12; avoiding the groups of the stops that
link into it where the pool allows) and event stops an event from a shuffled deck. `MapChecker` then checks what the draw can
still break (the fewest and most elites over all paths, counted by `ElitePaths` with a pass over the floors; a merchant reachable
from every floor-4 stop; 40-60 percent fights); a map that fails is thrown away and the next one is drawn from the same sequence
(at most 200 tries; the worst of 100,000 seeds needed 20).

**Determinism.** All randomness is `SeededRandom` from the run seed: the prep state uses the seed itself, and the map, the reward
rolls (elite offers, merchant offers, an event's random unit) and each fight get streams derived from it (`RunSeeds`). The same
seed and the same actions give the same run, across a save and load (`SeededRandom.State` / `FromState` carry a generator over).

**Saving.** `RunState.Save()` returns a `RunSaveData` (plain data: `PrepSaveData`, `MapSaveData`, offers, the seed, position, the walked path (`RunState.Path`, one stop per floor, saved as `pathFloors` and `pathIndices` and checked by `RunSaveCodec`), hearts, the fallen units of a pending Fallen step,
stats, `version` = `RunRules.SAVE_VERSION`, and the state of both random generators). The game layer writes it with
`JsonUtility.ToJson` and reads it back with `JsonUtility.FromJson<RunSaveData>`; the fields are public because that is what it
reads. Unity's JSON writes a null string as an empty one, so an empty id in a save means none. `Load` throws `RunSaveException` for
a save of another version, with missing parts, or with values the rules or the content cannot produce (catch it and offer New Run).
`OnSavePoint` fires when the game should save: on arriving at a stop (for a fight that is the start of its prep, the shop already
rolled) and after each fight that did not end the run. Quitting mid-prep reloads the last save point, so the shop cannot be
rerolled; when the run ends the game deletes its save.

| File (`Scripts/Run/`) | Job |
| --- | --- |
| `RunState.cs` | The run: phase, position, hearts, the Fallen step, stats, and every stop action listed above; `Start`, `Load`, `Save`. |
| `RunRules.cs` | Also the run's numbers (hearts, bring-back costs, income, map shape, elite and merchant floors, weights, offers, camps, save version), `FightGold`, `StageOfFloor`, `EliteStageOfFloor` and `MerchantPrice`. |
| `RunPhase.cs`, `RunStatus.cs`, `RunResult.cs`, `FightOutcome.cs`, `FightOutcomes.cs` | The enums the screens switch on, and the mapping from a simulated fight (team A is the player) to the run's outcome. |
| `StopId.cs`, `StopType.cs`, `MapStop.cs`, `ActMap.cs` | The map: a stop's floor and position, its type (Fight, Elite, Merchant, Event, Camp, Boss), its enemy group id or event id and links; the 14 floors, with `Stop`, `Floor`, `Boss`, `Contains`. |
| `ActMapGenerator.cs`, `MapBlueprint.cs`, `MapLinker.cs`, `StopTypePlanner.cs`, `ElitePlacer.cs`, `ElitePaths.cs`, `StopContentAssigner.cs`, `EventDeck.cs`, `MapChecker.cs` | The generator and its steps (see above). |
| `EnemyGroup.cs`, `EnemyPlacement.cs`, `EnemyGroupCatalog.cs`, `GroupKind.cs`, `GroupStage.cs` | Enemy groups as plain data (id, kind, stage, placements of catalog id, starting rank, rise-every floors, rise-step ranks and cell in rows 3-5; `BuildTeam(definitionOf, floor)` puts each unit at the rank it has on that floor: the starting rank plus the rise step for every rise-every floors since the first floor of the group's stage, at most 9) and the catalog that pools them. |
| `EventDefinition.cs`, `EventChoice.cs`, `EventEffect.cs`, `EventEffectKind.cs`, `EventCatalog.cs` | Events as plain data: id, title and text keys, 2 or 3 choices, each with effects (gold, hearts, XP, a random unit at a rank). |
| `RunContent.cs` | The units, groups and events a run draws from (refuses content with an empty pool). |
| `OfferRoller.cs`, `UnitOffer.cs` | The elite and merchant offers, the Captain's offer (one unit of each of the run's classes from the Act's pool) and an event's random unit from the Act's pool. |
| `RunSeeds.cs` | The derived random streams. |
| `RunSaveData.cs`, `MapSaveData.cs`, `PrepSaveData.cs`, `RunSaveCodec.cs`, `PrepSaveWriter.cs`, `PrepSaveReader.cs`, `RunSaveException.cs` | The save data and its checks. |

`PrepState` gained `AcquireUnit(entry, rank, price)` (a unit that is not a shop card: free, or paid for; the same events as a buy),
`SpendGold`, `AddXp`, `Save` and `Restore`.

Rule choices the plan did not spell out: a free unit (elite reward, event) sells for its catalog price scaled by rank like any unit; an event choice that gives a unit is unavailable while the bench has no free slot; an event choice is judged
on the total of its gold and hearts changes; hearts have no cap and a choice may spend them down to 0; a camp's XP at the top party level is allowed and does nothing.

## Run screens (Phase 4b)

The Act 1 run is playable from the start screen to the end screen, on top of the Phase 4a run rules. Two scenes: `Map` (first
in Build Settings) holds the start screen, the map, the panels of the stops that are not fights and the end screens; `Battle`
plays prep and fights. The run's phase says where the player is: the Map scene shows the screen for it every time the run
changes and loads Battle when the phase is `Prep`; Battle goes back to Map after a result, except after a boss that was not
beaten, which stays in prep. `RunSession` (a static `Current` with the active `RunState`) carries the run
across the two scenes. The screens never decide anything: each action is a call to `RunState`, and what the player sees is a
picture of the answer.

**Content.** The enemy groups, the events and the units are assets that convert to the 4a plain data:
`RunContentAsset.BuildContent()` makes the `RunContent`. `EnemyGroupAsset` holds a group's id, kind, stage and team (the same
`EnemyTeam` the practice loop uses, so the unit sprites come with it); `EventAsset` holds an event's text keys and its choices
(each with effects: gold, hearts, XP, a random unit at a rank). Everything under `Data/Run/` is a `Temp_` placeholder; the
elites are drawn from an early pool (floors 4 to 8) and a late pool (floors 9 to 12), so a late elite can't show up at the first elite floor.

**Saving.** `RunSession` writes `run.json` (`RunSaveStore`, `JsonUtility`) in `Application.persistentDataPath/saves` at every
save point, and at once when a new run starts, and deletes it when the run ends. The folder is a constructor argument: tests
install their own session on a scratch folder (`RunSession.Install`) and never touch the real one. The start screen shows
Continue when `CheckSave()` says the file loads, and a message (and no Continue) when it is there but `RunState.Load` refuses it, or when it is from an older version of the game (`SaveStatus.OldVersion`: the ranks and XP of v2 saves make a v1 run unusable, so starting a new run replaces the file).
A New Run over a valid save asks first.

**The battle flow.** `BattleFlow` (the practice loop's component, renamed) is what the prep screen reads: the prep state, the
enemy, the phase. It plays a run's fight when a run is active at a fight stop and the practice loop when the scene is opened by
itself; the two are `RunBattleMode` and `PracticeBattleMode` behind `IBattleMode`. In a run the result goes to
`RunState.ResolveFight` the moment the fight ends, so the result card can show the gold it paid and the units Wounded or fallen; Continue then
loads the Map, stays in prep for the boss, or opens the Fallen screen after a loss that killed units (the Battle scene resumes there from a save). The top bar shows "Floor N" and the hearts instead of the round.

**Feedback** (every length, number and colour is a `[Tooltip]` field on the `MapScene` or `ResultScreen` component):

| Moment | Feedback |
| --- | --- |
| Spending hearts | the counter dips and a few shards fly from the heart; a bring back plays a warm chord, a heal a rising chime, an event a crack |
| Gaining hearts | the counter swells with a ring and sparkles, a rising sound |
| Arriving at a stop | the link fills in from the last stop, a sound, the stop pulses with a ring and particles; the stops you can pick pulse all the time |
| Buying at the merchant, taking a reward | particles from the card, a coin (or chime) sound, the unit pops into your army, the gold counts down; a refused unit buzzes, wobbles and shows its reason |
| An event choice, training | sounds and particles by what it did, "+4 XP" rising from the button; unavailable choices are greyed with their reason |
| Winning or losing the run | the banner pops, a fanfare or a sad sound, waves of confetti or ash |

| File (`Scripts/Game/`) | Job |
| --- | --- |
| `BattleFlow.cs`, `BattlePhase.cs`, `IBattleMode.cs`, `PracticeBattleMode.cs`, `RunBattleMode.cs`, `RunFightSummary.cs`, `SceneNames.cs` | The flow of the Battle scene and its two modes (see above); the phase (Prep, Fight, Result); what a fight of a run did (gold, hearts, the units Wounded or fallen); the scene names. |
| `Run/RunSession.cs`, `Run/RunSaveStore.cs` | The active run across scenes and its save file. |
| `Run/RunContentAsset.cs`, `Run/EnemyGroupAsset.cs`, `Run/EnemyGroupCatalogAsset.cs`, `Run/EventAsset.cs`, `Run/EventChoiceEntry.cs`, `Run/EventEffectEntry.cs`, `Run/EventCatalogAsset.cs` | The content assets and their conversion to the 4a plain data; `RunContentAsset` also names the fight and big-fight backdrops. |
| `BattleBackdrop.cs` | On the Battle scene's `Backdrop` object: when the scene starts, puts the run content's backdrop for the current stop behind the board (`fightBackdrop` for a fight, `bigFightBackdrop` for an elite or the boss); the practice loop keeps the camera's plain colour. |
| `Run/MapScene.cs` | The Map scene's controller: builds the screens, shows the one the run's phase asks for, plays the arrival at a stop, and holds the screen for a moment after an action so its feedback can be seen. |
| `Run/MapPartyPanel.cs`, `Run/MapPartySettings.cs`, `Run/MapUnitCard.cs`, `Run/MapUnitViews.cs`, `Run/MapUnitTargets.cs`, `Run/MapUnitDragger.cs`, `Run/MapPartyFeedback.cs` | The party on the map while the next stop is picked (hand-off 5.7 B): the unit list, bench and Armory beside the map, hidden while a stop's panel is open and inert during the walk to a stop. Gear drags on, between and off units (list rows and bench units), a bench copy drags onto a unit of its kind to train it, and the selected unit's card offers Release (no Promote, no moving units, no selling); every change is saved with the run (`RunState.CommitPartyChanges`). The map's own card logic, the views and drop targets without a board, the train drag, and the feedback (as on prep). |
| `Run/StartScreen.cs`, `Run/ConfirmDialog.cs`, `Run/EndScreen.cs` | The start screen, the "are you sure" card (a new run over a save), and the end screens. |
| `Run/MapView.cs`, `Run/MapLayout.cs`, `Run/MapLayoutSettings.cs`, `Run/MapFitter.cs`, `Run/MapRoads.cs`, `Run/MapRoad.cs`, `Run/MapRoadsLayer.cs`, `Run/RoadStroke.cs`, `Run/RoadDots.cs`, `Run/StopKinds.cs`, `Run/EnemyPreview.cs`, `Run/EnemyTeamCard.cs` | The map: one realm on a fixed 1920x1080 canvas, crossed left to right (plain maths from `MapLayoutSettings`: the start point on the left, the 13 floors as evenly spaced columns, a floor's stops spread top to bottom in order with a fixed nudge each, the boss alone on the right), shown on one screen with no scrolling (`MapFitter` scales the canvas to fit the screen and centres it). The roads are curves (`MapRoads` builds them, `MapRoadsLayer` draws them with `Painter2D`): the walked path in gold, the roads you can take now dashed, the roads ahead dotted and the ones left behind faded; the stops show visited and passed states. Also the stop kinds' names and style classes, and the boss card and the hover card with an enemy team (shape, name, class, stars). |
| `Run/RunTopBar.cs`, `Run/StopsToBoss.cs`, `Run/HeartsView.cs`, `Run/RunPicksBar.cs`, `Run/RunPickText.cs` | The stops to the boss ("14 stops to the boss", also in the prep top bar, which says "Boss fight" at the boss), the hearts and the gold of the Map; the hearts counter, a heart icon with the number (also used in the prep top bar and on the result and Fallen screens); the leader portrait and the boon icons with their hover box (in both top bars); the leaders' and boons' names, lines (with the rule numbers) and picture classes. |
| `Run/LeaderPanel.cs`, `Run/BoonPanel.cs`, `Run/PickCard.cs`, `Run/CaptainCard.cs`, `Run/ICarveRule.cs`, `Run/CampCarveRule.cs`, `Run/BannerCarveRule.cs` | The leader pick after New Run (the run's classes and 3 leaders; then the Captain's 3 units, or the Banner-Bearer's carve, one face on each die) and the boon pick on the map (3 boons and one free Reroll); a leader or boon card and a Captain unit card; the two carves the `CarvePicker` runs (a camp's two faces, the Banner-Bearer's one per die). |
| `FallenScreen.cs`, `HealEffect.cs`, `BattleNext.cs` | The Fallen screen of the Battle scene (a row per fallen unit with Bring back and Let go, the hearts left, Confirm); the green flash of a heal; where the Battle scene goes after a result. |
| `Run/EventPanel.cs`, `Run/CampPanel.cs`, `Run/CarvePicker.cs`, `Run/ForgePicker.cs`, `Run/OfferPanel.cs`, `Run/OfferCard.cs`, `Run/BlacksmithPanel.cs`, `Run/ArmyStrip.cs`, `Run/RunMessages.cs` | The stop panels: an event (greyed-out choices with their reason), a camp (Rest, Train, Carve or Forge: the carve view picks a class and two faces of the dice, the forge view a unit to get a gear slot; with Long Rest it stays for a second choice, shows the taken one and offers Leave), the merchant and the elite reward (gear cards to buy or take, your army under them), the blacksmith (every owned piece, in the Armory or worn, to pick two of; Combine or Sacrifice, greyed when it would be refused), and the messages for refused actions. |
| `Run/StopFeedback.cs`, `Run/PanelFloatText.cs` | What the stop panels play when the player acts (and the leader, Captain unit, Banner carve, boon and reroll picks: a glow and particles, a sound, and the pick flying to its top-bar slot); the rising text. |
| `GearPieceGrid.cs`, `FieldForgePopup.cs` | The grid of owned pieces to pick two of, shared by the blacksmith and Field Forge; Field Forge during prep (the boon): the Forge button in the prep row and its popup to combine two normal pieces. Retrain (the boon) is a button on the unit card under Promote (`UnitInspector`, `InspectorSubject.RetrainCheck`, `PrepCommands.Retrain`). |

The inspector (`UnitInspector`) also has a constructor without the Release button, and `InspectorSubject.Offer` describes a unit on
offer (price or "A free reward", its rank, and what training with it would give when you own the unit). The Battle scene's prep screen releases everything it hooked on
the run's prep state or on the shared panel when the scene unloads (`PrepScreen.OnDestroy`), because both outlive the scene.

| Folder | What is in it |
| --- | --- |
| `UI/Run/` | `Map.uxml` and `Run.uss` (the Map scene's UI: start screen, the map (a `map-view` left of the unit list and above the bench, the Armory and the legend, holding the scaled `map-canvas`), the party templates from `UI/Party`, panels, end screen, the confirm card; it builds on `Prep.uss` for chips, cards, rank badges and the toast) and `Hearts.uss` (the hearts counter, shared with the prep top bar and the result and Fallen screens), and `RunPicks.uss` (the leader portraits, boon icons, their top-bar slots and hover box, shared with the prep top bar). `Faces.uss` draws the special die faces (pictures, the Gilded frame), the face placer, the face cards and the prep's Gear pick, shared with `Prep.uxml`. The leader and boon pick panels are in `Map.uxml`. |
| `Scenes/Map.unity` | The Map scene: a camera, the event system, the sounds and `MapUI` (the UI document and `MapScene`). |

## Balance report (the fix pass after the design review)

Balance passes wait for QA (GDD v4.5, item 72): the tests that check the real content (`UnitBalanceTests`, `EnemyGroupBalanceTests`, `RandomBoardBalanceTests`) are `[Explicit]`, so a normal test run skips them. Run them by name, or click the menu button, for a snapshot.

The `Autobattler/Balance Report` menu button (`Scripts/Editor/BalanceReportMenu.cs`) loads the run content assets, runs `BalanceReport.Build` and prints the result to the Console and to `Temp/BalanceReport.txt` (not committed). The measuring is plain C# in `Scripts/Run/Balance/` (no `float` or `double`), so the tests call it too. The simulation has no random rule yet, so a matchup's 5 "trials" are 5 formations of the first team (centred, shifted a column either way, spread, spread and mirrored), and a matchup is won with 3 or more of them. Fights use the game's class counters.

- **Duel matrix:** every unit against every other, alone, at equal ranks (1 and 4).
- **Enemy groups:** for each group, on the first and the last floor of its stage (a boss has one floor), the claims of the cheapest *reference board* that beats it, divided by the *expected claims* on that floor. Both floors must be inside the band. The group's units have the ranks they have on that floor (`EnemyGroup.BuildTeam(definitionOf, floor)`). Expected claims are the mean claims (1 per unit + 1 per training copy) of the 16 simulated Dice boards of that floor (`DiceBoards`): a random rotation and uncarved dice thrown on every prep so far, with `RECRUIT_SPEND_PERCENT` (35%, a placeholder until gear exists) of the income spent on XP and rethrows. A reference board is built by an archetype (`ReferenceArchetype`: six class lists such as "Front line + damage" or "Damage trio"; the first catalog unit of each class), bought in order: one more unit at a time until the board is full (each at the rank that the fight XP of a unit fielded and winning since floor 1 gives, 3 XP per earlier floor), then one training copy per unit, round after round (each copy is one more claim and adds 4 XP, so ranks rise as `UnitXp` says). The board size is the one a player who buys no XP has on that floor (3, 4, 5 or 6). The boards are placed by range (melee in front, range 2 to 3 behind, longer range at the back, `BoardFormation`). The cheapest winning claims over all archetypes are the group's required claims. The report also prints the rank of a unit fielded and winning since floor 1 on every floor (rank 5 at the Act 1 boss if every floor is a fight, rank 4 on a typical path of 9 fights; the GDD aims at about 4).
- **Target bands** (required claims over expected claims): Early 40 to 70%, Mid 55 to 80%, Late 65 to 90%, Elites 85 to 110%, Boss 95 to 115% (`BalanceTargets`).
- **Enemy limits** (`EnemyLimits`): on every floor of a group's stage no enemy is more than 2 ranks above the expected rank (the report's rank line), and a normal group has at most a typical board's size in units (elites and the boss 2 more). The report lists every broken limit.
- **Formation check** (`FormationCheck`): for each stage and each of its two measured floors, the best board of any reference archetype, worth up to the expected claims and stood in one of four formations (front-heavy, back-heavy, spread, edge stack; `ReferenceFormation`) and its mirror image, must lose to at least one group of the stage. The report prints which groups each formation loses to.

## Pause menu and options (the second fix-pass hand-off)

Esc (or the gamepad's Start) opens the pause menu on the Map scene's map and its stop panels, and on the Battle scene at every phase. It does nothing on the start screen and the end screens. Esc always closes the newest open layer first: the "are you sure" card, then the options, then the pause menu. The input action is `Game/Pause` in `Settings/InputSystem_Actions.inputactions` (Esc, gamepad Start).

| Button | What it does |
| --- | --- |
| Resume | Closes the menu. In a fight the clock carries on from where it stopped. |
| Options | Opens the options over the pause menu (the pause card steps aside; the game stays paused). |
| Abandon run | Asks first. Yes ends the run as a defeat (`RunState.Abandon`), deletes its save as every run's end does, and goes to the start screen (no end screen). Only shown while a run is active. |
| Quit to start screen | Leaves the run saved: Continue on the start screen picks it up at the last save point (a fight resumes at the start of its prep). |
| Quit game | `Application.Quit`; in the editor it stops Play mode. Hidden on the web. |

Pausing stops only the fight's clock (`BattlePlayback.SetPaused`: the clock, the start delay and the hit-stop). Feedback already in the air (floating numbers, particles) finishes on its own, because it runs on real time. While a menu layer is open a full-screen backdrop catches the pointer, so nothing behind it gets clicks, drags or hover; the one handler on the panel root (`ClickInspector`) is told to ignore clicks (`GameMenus.IsOpen`). Buttons take keyboard and gamepad focus when a card opens.

**Options.** Master and sound effect volume (0 to 100, converted to decibels by `VolumeCurve`, 0 is the mute floor at -80 dB), and, on a desktop only, the window mode (fullscreen, borderless, windowed) and the window size (the screen's modes, one entry per size). Each change applies at once and is saved when the card closes (the window settings at once). Settings live in PlayerPrefs (`SettingsStore`, keys `settings_*`): the window is set before the first scene loads (`GameOptions`), the volumes when a scene's menus start. The window settings do nothing in the editor. Clicking a slider's track moves it by 5 (Unity's slider behaviour); dragging the knob is exact.

| File (`Scripts/Game/Menu/`) | Job |
| --- | --- |
| `GameMenus.cs`, `IGameMenuHost.cs` | The scene component (Esc handling, builds the cards) and what a scene tells it: whether it can pause, whether there is a run, and what leaving does. `MapScene` and `BattleMenuHost` implement it. |
| `PauseMenu.cs`, `OptionsMenu.cs`, `MenuContext.cs` | The two cards and what they share (layers, backdrop, sounds, button wiring). The pause card says which button was pressed; `GameMenus` decides what happens. |
| `MenuFade.cs`, `MenuBackdrop.cs`, `MenuFeedbackSettings.cs` | The 0.15 s fade and soft grow of a card (real time, so it plays while paused), the shared dimmed backdrop (it fades with the first card and out with the last) and the tuning fields. |
| `MenuLayers.cs`, `IMenuLayer.cs` | The Esc stack. `ConfirmDialog` is a layer too. |
| `GameSettings.cs`, `SettingsStore.cs`, `ISettingsStorage.cs`, `PlayerPrefsStorage.cs`, `GameOptions.cs` | The settings, their saving and loading, and the shared current settings. |
| `VolumeCurve.cs`, `AudioSettingsApplier.cs`, `ResolutionList.cs`, `ScreenSize.cs`, `WindowMode.cs`, `DisplaySettingsApplier.cs`, `PlatformFeatures.cs`, `GameQuit.cs` | Decibels, the mixer parameters, the size list, the window and the platform checks. |
| `BattleMenuHost.cs` | The Battle scene's side: pausing stops the playback; leaving loads the Map scene. |
