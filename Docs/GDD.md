# Game Design Document: Shattered Realms (v4.6)

- **Genre:** Single-player roguelike tactical auto battler, with optional on-demand online battles
- **Visual style:** 2D animated sprites seen from the side; the teams face each other across the board, yours on the left. The art direction is in `Docs/ArtDirection.md`.
- **Platform:** PC (Windows) on Steam first, mouse and keyboard. Mobile can follow later.
- **Pricing:** one-time price with a free demo. Online rewards stay cosmetic-only.
- **Engine:** Unity 6000.6 (URP 2D), C#, with a deterministic seeded simulation (mulberry32) and a team snapshot layer
  for online battles

## Changes since v2.1

Decided on 2026-11-21 after reviewing v2.1 against autobattler genre research.

**v2.2**

1. **Engine:** Unity instead of TypeScript + Vite + Phaser 3. Section 5 maps the architecture to C#.
2. **Online queue matching:** by run progress (Act, floor and wins) instead of a TPV band. A power score cancels out
   good drafting and can't price synergies, positioning or ability gear. TPV stays only for AI rivals and the friend
   imbalance warning, and is off the main HUD.
3. **Online rewards:** cosmetic and profile stats only. Nothing from online battles feeds the run.
4. **Unit upgrades:** stars only (merge duplicates into 2★ / 3★). "Level" is now the party level, which sets board
   size and shop odds and is raised with the shop's XP button. Unit XP, training and unit levels are removed.
5. **Crits:** deterministic (on a fixed attack cadence, or guaranteed by an ability), never a random roll.
6. **Grid:** 7×6 with 3 rows per side, so any player's team fits on either side.
7. **Losing:** the campaign uses lives (start with 4). Each lost fight costs a life; the run ends at 0.
8. **Economy:** gold income rises each floor, with no interest in v1.
9. **First milestone:** an Act 1 vertical slice, playable start to finish.

**v2.3**

10. **Roster:** each unit has a class and an origin. About 16 units in the Act 1 slice, costing 1–3 gold, with no
    limited copy pool.
11. **Run variety:** each run's shop uses 6 of the 8 classes, and each Act boss has a twist that punishes one kind of
    build.
12. **Lore counters:** each class has exactly one strength and one weakness, at about 1.2× / 0.8× (removed in v4.4).
13. **Between runs:** players unlock content (units, items, starting options), never permanent power.
14. **Map stops:** fights, elites, merchant, events, camp and the Act boss.
15. **Enemies:** hand-made enemy groups per Act, drawn at random, plus designed bosses.
16. **Teaching:** the first run reveals systems one at a time; later runs show everything from floor 1.
17. **Unit display:** gear pips show in prep and on hover only, not during fights.
18. **Platform and pricing:** PC on Steam first; paid with a free demo.
19. **Names:** Blink Dagger → Veilstep Dagger, Sunfire Aegis → Emberheart Aegis, Feywild → Feyborn, Wildshape Bear →
    Bear Shift (the old names belong to Dota 2, League of Legends and D&D).

**v2.4**

20. **8th class:** Barbarian, a melee bruiser.
21. **Party levels:** a table of board size, XP to the next level and shop odds per level (section 4.1). The XP button
    gives 4 XP for 4 gold, and every fight gives 2 XP.
22. **Selling** refunds all the gold spent on the unit.
23. **Prep and combat share one screen:** units fight where they were placed, then return to their prep spots.

**v2.5**

24. **Lore counters now, as a class wheel** (moved forward from build step 5; removed in v4.4): each class beats the
    next one. The inspector shows each unit's strength and weakness, and hover colours mark them on the board.
25. **Merges stay automatic.** Shop cards that would complete a merge show a ★★ / ★★★ badge, so buying the third copy
    is the player's choice. Copies from free rewards (events, merchant) will ask before merging.
26. **First-target preview:** hovering or dragging a unit shows a line to the unit it will attack first, and a "Show
    targets" toggle shows every unit's line. Only the first target is shown, never the rest of the fight.

**v2.6** (the Act 1 run; section 1, "The Act map" and "Saving")

27. **Map shape:** 13 floors plus the boss, branching. Floors 1–3 are fights only, elites start at floor 4, every
    path can reach a merchant in floors 5–10, and floor 13 is all camps.
28. **Enemy preview on the map:** hovering a fight or elite shows its enemy team; the boss is always shown.
29. **Results:** a win earns a gold bonus, a draw costs nothing, a loss costs a life. The run continues until 0 lives.
    The boss must be beaten; losing to it costs a life and the fight is retried.
30. **Income:** after every fight, 4 + floor number gold (cap 12), +2 for a win. The run starts with 10 gold.
31. **Rewards until gear exists:** elites give a pick of 1 of 3 free units; the merchant sells 2★ units at 3× price.
32. **Camp in Act 1:** regain a life, or +4 XP.
33. **Events:** 4 placeholder events with trade-offs until the real ones (build step 6).
34. **Enemies:** placeholder groups by stage (9 normal, 3 elite, 1 boss); the boss's build-punishing twist comes with
    the real content.
35. **Saving:** automatic at every stop and after every fight; quitting mid-prep resumes at the start of that prep
    with the same shop.

**v2.7**

36. **Elites are a path choice:** elites sit on single stops in floors 4–12, never a whole floor. The safest path meets
    1 elite and the riskiest 3–4, so fighting elites (and later earning their gear) is a risk the player picks.

**v2.8** (run variety; section 1, "Leaders and boons")

37. **Leaders:** each run starts with a pick of 1 of 3 leaders, each with a passive that bends the run's strategy.
38. **Boons:** three times per run the player picks 1 of 3 run-wide boons, with one reroll per pick.
39. **More content variety** in build step 6: 2–3 possible bosses per Act, elite affixes, about 20 enemy groups and 12+
    events.
40. **Run omens** (one random rule per run) stay out for now; they may return later as an unlockable variant mode.

**v2.9** (side view; section 4)

41. **Side view:** the board is turned so the teams face each other left and right (yours on the left), with the 7
    lanes stacked top to bottom. In 2D, a top-bottom board needs every unit drawn from the front and from behind,
    because any unit can stand on either side; a side view needs one drawing, mirrored for the enemy.

**v3.0** (balance fix pass after a design review; the numbers are measured by the Balance Report editor tool)

42. **A draw at the boss costs a life**, exactly like a loss, so the boss can't be farmed for income and XP. Income is
    unchanged and the fight still counts as a draw. Normal and elite draws still cost nothing.
43. **Unit price shows in strength (the cost rule):** at the same team size and star, a team of 3-gold units beats a team
    of 1-gold units, and a team of 2-gold units beats a team of 1-gold units. At equal gold, a 3-gold unit at 1★ beats a
    1-gold unit at 2★ in at least a third of the matchups. No unit wins all its duels at 1★. The placeholder units were
    retuned to this, and the Balance Report checks it.
44. **Elite pools:** elites draw from an early pool on floors 4–8 and a late pool on floors 9–12 (two placeholder groups
    each), so a late elite is a different, harder fight than an early one.
45. **Enemy groups are tuned by a ratio:** the gold of the cheapest board that beats a group, over the unit gold a typical
    player has on that floor (starting gold plus the income of every earlier floor as a won fight, 70% spent on units).
    Target bands: early fights 40–70%, mid 55–80%, late 65–90%, elites 85–110%, the boss 95–115%. Normal fights are
    meant to leave the player gold to spare, while elites and the boss ask for nearly everything. The Balance Report
    measures it, and the placeholder groups were retuned to their bands.

**v4.0** (decided 2026-11-23 after play-testing Act 1: units were interchangeable and nothing on the board was ever at
risk, so the board was maxed by the Act 1 boss, no single unit mattered and a good formation never had to move)

46. **One set of rules for the whole run.** Acts add new units, enemies, bosses and events, never new systems. Forging
    and gear upgrades at camps start as soon as gear exists instead of in Act 2.
47. **Ranks replace stars** (replaces items 4 and 25). Every unit is an individual with a rank from 1 to 9, raised by
    fighting and by training copies into it. Automatic merging, the ★★ / ★★★ badges and 3★ are removed. Selling
    returns the price scaled by rank.
48. **About 3 units per class,** each with one clear move (e.g. a Rogue that leaps to the back line and one that
    backstabs). Units of a class may share a drawing; the card tells them apart.
49. **Hearts replace lives** (replaces items 7, 29, 32 and 42). Hearts heal Wounded units and bring back units that
    died. Running out of hearts doesn't end the run.
50. **Wins wound, losses kill.** Units that fall in a win come back Wounded; units that fall in a loss die unless the
    player pays hearts. The run ends when a fight leaves no living units on the board or bench. Losing to the boss pays
    no gold.
51. **Every enemy group threatens a position,** and the preview names the threat. No single formation may beat every
    group in a stage.
52. **Enemy ranks rise within a stage,** so a group is as hard on the last floor of its stage as on the first (a fixed
    group needed about 100% of a player's unit gold on floor 1 but only 30–35% by floor 4).
53. **The cost rule and the Balance Report use ranks** instead of stars (replaces item 43), and every group must sit in
    its band on both the first and the last floor of its stage (extends item 45).

**v4.1** (decided 2026-11-23 while building the threats: the first enemy ranks kept groups in band by running far ahead
of the player's own ranks, which left no room for Acts 2 and 3 and made enemy ranks unreadable; the player grows mostly
in width, so enemies must too)

54. **Enemy units can join on a later floor of their stage.** Each unit of a group lists the floor it joins on, as an
    offset from the first floor of the stage (0 = there from the start), the rank it joins with and how fast its rank
    rises after that. A group is as hard on the last floor of its stage as on the first because it gets wider and higher
    ranked, the way the player's board does. The previews show the team as it is on that stop's floor.
55. **The rank rule:** no enemy unit is more than 2 ranks above the rank a unit fielded and winning since floor 1 has on
    that floor (the expected-rank line of the Balance Report). Enemy ranks stay readable and leave room for Acts 2 and 3.
56. **The unit-count limits:** a normal group never fields more units than a typical player's board holds on that floor;
    elites and the boss may field up to 2 more. The Balance Report and the tests check both limits on every floor of a
    group's stage. Bands are unchanged and still checked on the first and last floor.
57. **Training hands over all the XP a copy has,** the XP behind its rank plus what it earned in fights, plus the 4 XP
    for the training itself (a rank 3 copy trains for 15 XP: 11 for the rank, 4 for the training).
58. **The backstab passive:** the Backstabber's basic attacks deal double damage when its target's current target is
    another unit. It is a passive with no mana and no cast, and a backstab hit has its own flash, sound and number colour.
59. **Flanking waits for build step 6:** an enemy group that flanks an edge lane needs new movement in the simulation,
    so the five threats of this version are Dives your back line, Punishes bunched units, Armored, Warded and Sustains.
    (Item 64 supersedes this: the Raider's charge is that movement, so the sixth threat is back.)

**v4.2** (decided 2026-11-23: the Act 1 roster, so every class has more than one way to play)

60. **The Act 1 roster:** 24 units, one per class at each cost from 1 to 3, each with one move (see "Units and
    roster"). The 9 placeholder units keep their moves under roster names; the leaper is the Nightblade (not
    Shadowstep), and Entangle moves from 3 gold to 2.
61. **Moves pull against each other,** so the best formation changes with the enemy, and every threat has units that
    create it and units that answer it. Flanking (item 59) arrives with the Raider.
62. **New fight-engine pieces,** reused later by gear and enemies: shields, Guard, Death Ward, Thorns, summons, a
    trigger when an enemy steps next to a unit, lane and row attacks, lowest-HP targeting with bonus damage on low HP,
    armor and magic resist reduction, poison that halves healing, Rage, edge-lane movement and gold from kills.
63. **The roster is built before gear and traits** (build step 4d), because traits are designed over the roster, and the
    variety the roster brings arrives sooner.
64. **The last three roster pieces:** the *Flanks an edge lane* threat is back, the treant is a battle-only unit, and
    Pickpocket gold is the player's alone.
    - A Raider charges down the nearer edge lane at the start of the fight, at three times its walking pace. With both
      edges as near, it takes the edge with fewer enemy units in it, then column 0 for both teams. It stops in the cell
      before the first enemy unit in that lane, or in the enemy's back row when the lane is empty, then fights as normal.
      A blocked path ends the charge where it stands. The answer is a unit in your edge lanes.
    - A Grove Keeper's treant grows in the empty cell in front of it (the nearest empty cell of its side when that one is
      taken). It counts as a unit for ending the fight and scales with the Keeper's rank. It never reaches the bench, a
      save, XP, wounds, the unit limits or the shop, and its damage and damage taken count for the Keeper in the recap.
    - A Cutpurse steals 1 gold with each killing blow. Only the player's Cutpurses pay: the gold comes with the fight's
      income after a win, a loss or a draw, and the Act boss pays no gold, stolen gold included, unless it is beaten.

**v4.3** (decided 2026-11-24 after reviewing the build order against the finished roster, the monster-enemy test and
play-testing, where most fights ended in a loss or a draw)

65. **Two steps come before gear and traits:** the verdict on the monster-enemy test (build step 4e) and a difficulty
    pass (4f). Traits, gear and the Act 1 content all depend on what the enemies are and how hard fights are, and the
    power from gear and boons would hide an early game that is too hard.
66. **Gear and traits are designed over the roster before they are built** (build step 5): the ability items date from
    v2.1 and now overlap roster moves, and class breakpoints must fit 3 units per class.

**v4.4** (decided 2026-11-24 after the monster-enemy test and the difficulty review)

67. **The counter wheel is removed for good:** no class deals more or less damage to another. A class's identity comes
    from its traits (build step 5).
68. **Every enemy is a monster:** normal groups, elites and the boss. The enemy preview shows the monsters. In Act 1,
    monsters copy roster moves; build step 6 decides whether they get moves of their own.
69. **The threat-core rule:** a group's threat comes from a core of about half its units, never every unit.
70. **The difficulty fix (build step 4f) is the imperfect board check:** the Balance Report builds 16 seeded random
    boards per measured floor, bought at the shop's odds for the party level, melee in front, at the expected unit gold
    and ranks, and fights each in the 5 trial formations (80 fights per group and floor). The minimum won on both
    floors: early 75%, mid 50%, late 35%, early elites 25%, late elites 20%, the boss 20%. Draws are at most 10% (the
    boss 15%).
71. **Lower early and mid bands, and a later formation check:** early 20–55% (was 40–70%), mid 40–75% (was 55–80%);
    late, elite and boss bands are unchanged. The formation check starts at the mid stage.

**v4.5** (decided 2026-11-28: balance waits for QA)
72. **Balance passes happen in QA, not during feature development:** equipment, spells and player abilities will each
    move the numbers, so tuning before they are in gets thrown away. The rules and bands in this document stay the
    targets. The tests that check the real units and groups are switched off (`[Explicit]`) and the Balance Report
    runs only when asked for, so content numbers may sit outside their bands until the QA balance pass.

**v4.6** (decided 2026-11-28: branching promotions, class-mate training and the Acts)

73. **Rank 4 is a fork and rank 7 a mastery:** at rank 4 a unit picks 1 of 2 branches that reshape its own move
    (target, shape, trigger or one extra effect, never stats); at rank 7 the chosen branch's move deepens. Rank 9 stays
    a stat-only chase. The pick happens in prep and never blocks a fight (see "Ranks").
74. **Gear never reshapes a move:** promotions reshape a unit's own move; gear adds a trigger-plus-effect on top. The
    "ability-override gear" wording leaves this document. Promotions join the power budget; enemies don't promote.
75. **Class-mate training:** any unit trains any unit of its class, by the same XP rule, so a veteran's XP is never
    stranded when a stronger or newer class-mate shows up. A copy's branch passes only to a unit of the same kind.
76. **Acts are wider, not higher:** Acts 2 and 3 each add 8 units, 1 per class, at tiers 1–3, as sidegrades. Nothing
    leaves the pool, each unit has a first Act, and every recruit channel draws from the current Act's pool. The 6
    rotated classes hold for the whole run.
77. **One run-wide floor count:** income and the enemy rank rule count floors across the whole run (Act 2's floor 1 is
    run floor 15). The save records the Act.

## 1. Core design pillars and modes

### Mode 1: Roguelike campaign (default / core path)

- **Self-paced single-player:** progress through a branching 3-Act dungeon map (12–15 floors per Act plus an Act
  boss) with no forced PvP and no turn timers.
- **One set of rules for the whole run:** Acts add new units, enemies, bosses and events, never new systems.
- **Full build depth:** recruit D&D-style classes, raise each unit's rank by fighting and training, raise the party
  level to field more units, and equip Weapon, Armor and Trinket slots that boost stats or add triggered effects.
- **Hearts:** the run starts with 10 hearts. Hearts heal Wounded units and bring back units that died (see "Wounds,
  deaths and hearts"). Running out of hearts doesn't end the run; it means every death is final.
- **The run ends** when a fight leaves the player with no living units on the board or the bench. Bench units don't
  fight, so a reserve on the bench is real insurance: the backup team always gets its chance.
- **Online battles** never cost hearts and never wound or kill units.
- **Economy:** the run starts with 10 gold. After every fight: 4 + floor number gold (capped at 12), plus 2 for a win.
  The floor number is run-wide: floors count across the Acts (Act 2's floor 1 is run floor 15), so Acts 2 and 3 pay
  the cap.
  Non-fight stops give no gold. No interest in v1. These are first numbers, tuned with the real content.

**Dice mode (play-test).** A second way to recruit, picked when a run starts. 3 Recruit dice replace the shop. Claiming
the unit a die shows is free, at the party level's recruit rank, and that unit sells for 0. The first prep has 7 rolls,
every later prep 3. A roll is one claim or one Pass, and the dice are thrown again after each while rolls are left;
Rethrow pays 2 gold for a new throw of the same roll, so it keeps the rolls. A Dice run gets 35% of a Shop run's gold,
since units cost nothing. Since claims are free, from level 4 the dice roll at lower odds than the shop: levels 4 and
5 at the shop's level 3 odds, level 6 at its level 4 odds. A Dice run's camps add a third choice, Carve: 2 faces of
the dice, neither one already that class, become one of the run's classes for good. Claims at rank 4 or higher arrive
unpromoted, with the badge, like any recruit (free copies reach mastery sooner; QA watches this). Faces are classes, so
the new class-mates of later Acts join the dice by themselves.

### Units and roster

- **Classes:** 8 classes: Paladin, Rogue, Druid, Wizard, Cleric, Ranger, Warlock and Barbarian.
- **Units** combine a class and an origin trait (e.g. Radiant Paladin, Feyborn Rogue), like TFT. Two traits per unit
  make pivots easier. Origins include Feyborn and Radiant; the rest are still to be designed.
- **Act 1 slice:** about 24 units, 3 per class, costing 1–3 gold. Acts 2 and 3 each add 8 units, 1 per class, at
  tiers 1–3, as sidegrades; nothing leaves the pool. Each unit has a first Act, and every recruit channel draws from
  the current Act's pool (see "Acts" below).
- **One clear move per unit,** readable from its card. Moves are abilities cast at full mana or passives with no mana.
  Numbers are first numbers, tuned with the Balance Report, and scale with rank.

  | Class | Cost | Unit | Move |
  |---|---|---|---|
  | Paladin | 1 | Shieldbearer | **Guard** (passive): takes half the damage aimed at the ally behind it in its lane |
  | Paladin | 2 | Crusader | **Bash**: hits its target and stuns it for 1.5 s |
  | Paladin | 3 | Templar | **Sanctuary**: shields itself and every ally next to it |
  | Cleric | 1 | Acolyte | **Blessing**: shields the most-hurt ally |
  | Cleric | 2 | Priest | **Mend**: heals the most-hurt ally |
  | Cleric | 3 | High Priest | **Death Ward** (passive): once a fight, the first ally that would fall lives, healed |
  | Druid | 1 | Bramblekin | **Thorns** (passive): melee attackers take damage every time they hit it |
  | Druid | 2 | Rootcaller | **Entangle**: magic damage, then roots the target for 3 s |
  | Druid | 3 | Grove Keeper | **Summon Treant**: grows a treant blocker in the empty cell in front of it |
  | Wizard | 1 | Frostcaller | **Rime Burst** (passive): when an enemy first reaches it, freezes adjacent foes 1.5 s |
  | Wizard | 2 | Stormcaller | **Lightning Bolt**: hits every enemy in its target's lane |
  | Wizard | 3 | Pyromancer | **Fireball**: magic damage to an area around its target |
  | Ranger | 1 | Trapper | **Pinning Shot**: damage, then roots the target for 2 s |
  | Ranger | 2 | Longbow | **Volley**: hits every enemy in its target's row (front, middle or back) |
  | Ranger | 3 | Sharpshooter | **Deadeye** (passive): shoots the lowest-HP enemy in range; double damage below 30% HP |
  | Warlock | 1 | Cultist | **Shadow Bolt**: magic damage to its target |
  | Warlock | 2 | Hexer | **Hex**: the target loses half its armor and magic resist for 5 s |
  | Warlock | 3 | Plaguebringer | **Blight**: poisons enemies around its target for 4 s; they receive half healing |
  | Barbarian | 1 | Marauder | **Cleave**: physical damage around its target |
  | Barbarian | 2 | Raider | **Flank** (passive): at the start of the fight, charges down the nearest edge lane |
  | Barbarian | 3 | Berserker | **Rage** (passive): below half HP, attacks twice as fast and heals 25% of its damage |
  | Rogue | 1 | Cutpurse | **Pickpocket** (passive): steals 1 gold when it lands a killing blow |
  | Rogue | 2 | Nightblade | **Backline Leap**: leaps to the enemy back line and strikes |
  | Rogue | 3 | Backstabber | **Backstab** (passive): double damage on a target that is attacking someone else |

- **Moves pull against each other,** so the best formation changes with the enemy: Guard wants a stacked lane and
  Lightning Bolt punishes one; Sanctuary wants a tight group and Fireball and Cleave punish one; Volley punishes a wide
  wall, the Raider an exposed edge, and divers the back line. Every enemy threat has units that create it and units
  that answer it (dives: Guard, Rime Burst and Thorns; Armored and Warded: Hex; Sustains: Blight; wounded veterans
  hunted by the Sharpshooter: Death Ward).
- **The class is the shared identity** (traits, the class strip). Units of a class may share one drawing; the card
  carries the difference. No variants that only change stats.
- **Cost rule:** a unit's price shows in its strength. At the same team size and rank, a team of 3-gold units beats a
  team of 1-gold units, and so does a team of 2-gold units. At equal gold, a 3-gold unit at rank 1 beats a 1-gold unit
  trained with two copies in at least a third of the matchups. No unit wins all its duels at rank 1, so roles and
  formations still decide close fights. The Balance Report editor tool checks these rules in the QA pass (item 72).
- **No limited copy pool:** in single-player there's no one to share a pool with, so the shop odds alone control how
  easy copies are to find.
- **Class rotation:** each run's shop draws from 6 of the 8 classes, picked once for the whole run, so runs push
  different builds (Hearthstone Battlegrounds rotates tribes per lobby the same way). If the rotation leaves a price
  tier with no units, that tier's shop odds move to the next cheaper tier.
- **Acts:** the run goes on past the Act 1 boss into Acts 2 and 3, wider, not higher.
  - Each later Act adds 8 units, 1 per class, at tiers 1–3 (about 2/3/3, set by each unit's job). New units are
    sidegrades: new moves that create or answer that Act's new threats, never bigger numbers than older units of
    their tier. Nothing leaves: the pool grows 24 → 32 → 40 (18 → 24 → 30 in a 6-class rotation).
  - Each unit carries the first Act it joins in. Every recruit channel (the shop, the dice, elite, merchant and event
    offers) draws from the current Act's pool.
  - New units join only the rotated classes, and every class keeps all 3 tiers, so the empty-tier rule stays a guard.
  - Owned units keep their ranks through every Act, and class-mate training lets each Act's newcomer be fielded or fed
    to a veteran. The cost rule holds within and across Acts.
  - Party levels and shop odds don't change: level 6 lands around the Act 2 boss, and in Act 3 gold goes to rerolls
    and gear.

### Ranks

All numbers in this section and the next are first numbers, tuned with the Balance Report.

- Every owned unit has a **rank (1–9)** and its own XP, separate from the party XP that raises the party level. The rank
  shows as a number badge on the unit and on its card, with an XP bar on the card.
- **Party progress:** the party needs 2, 4, 6, 8, then 10 XP for each level from 1 to 6. Each fight grants 2 party XP,
  so a player reaches level 6 after 15 fights without buying XP; buying XP or taking it at an event or camp speeds that up.
- **Fighting:** each fight a unit is on the board for gives it 2 XP, +1 on a win.
- **Training:** every unit you buy or claim goes on the bench as its own unit. Dragging it onto another unit of the same
  class (any kind) trains that unit: it gains 4 XP plus all the XP the copy has (the XP behind its rank and what it
  earned in fights; a rank 3 copy trains for 15 XP), and the copy is used up. The player chooses which unit gets
  trained, and whether to train at all. A shop card of a class you own says so on hover ("You own a Ranger: trains it
  for +4 XP"). The trained unit keeps its own promotion branch; one with none takes the copy's branch, but only from a
  unit of the same kind. A copy's branch is lost when the target has one or is another kind.
- **XP to the next rank:** 4 + 3 × (rank − 1), i.e. 4, 7, 10, 13, 16, 19, 22, 25 (116 XP from rank 1 to 9).
- **Power:** each rank adds 25% of the unit's rank-1 HP, attack damage and ability amounts (rank 9 = 3×).
- **Promotions:** rank 4 is a fork and rank 7 a mastery; rank 9 stays a stat-only chase.
  - At rank 4 the unit picks 1 of 2 branches. Each branch reshapes the unit's own move: its target, shape, trigger or
    one extra effect, never its stats. Branch A answers a threat (dives, bunching, Armored, Warded, Sustains, edge
    flanks); branch B leans into one of your own formations (a stacked lane, a tight group, a wide wall, an edge, the
    back line). Neither is strictly better.
  - At rank 7 the chosen branch's move deepens: it still changes how the move plays, not its numbers. There is no
    second pick.
  - A passive stays a passive and an ability an ability. The card still shows one move: the branch's move name and
    line, with a hint tag ("Answers dives", "For a stacked lane").
  - The pick happens during prep, whenever a unit is rank 4 or higher with no branch: a pulsing badge marks it and the
    inspector has a Promote button. Training that crosses rank 4 opens the popup at once ("Later" closes it). A rank-up
    from a fight waits for the next prep, where the next enemy is already shown. Recruits, claims, merchant and event
    units at rank 4 or higher arrive unpromoted, with the badge only. A unit with no branch fights with its base move:
    the game never picks for the player and never blocks a fight over a pick. Camps hold no picks.
  - Selling doesn't change, and the branch goes with the unit. A Fallen unit brought back keeps its branch.
  - Enemies don't promote (step 6 may author a branch on an elite or boss placement later). An online snapshot records
    each unit as {unitId, rank, branch, cell, gear}.
  - Hooks for leaders and boons (step 5b, not built): a leader "your units promote at rank 3"; a boon or camp
    "Retrain: change one unit's branch".
- **Targets the numbers are tuned to:** a unit fielded and winning from floor 1 is about rank 4 at the Act 1 boss, rank
  6 at the Act 2 boss and rank 7–8 at the end. Rank 9 is a chase: a favourite unit fed several copies.
- **Recruits** from the shop and free rewards start at rank 2 through party level 2, then join one rank above the party.
  This gives a run headroom to replace fallen units without losing its rank progress. Caught-up recruits cannot be sold
  for more than their purchase price, or their base price when they were free. Merchant recruits are at least rank 3; event rewards keep their authored
  rank when it is higher than the catch-up rank. Existing units keep their earned XP and rank.
- **Selling** a unit returns its price scaled by rank, on the same curve as its power: price × (rank + 3) / 4, rounded
  down (rank 1 = its price, rank 5 = 2×, rank 9 = 3×). A rank 3 unit bought from the merchant at 3× sells for 1.5×, so
  buying and selling never makes gold.

**Promotions table.** Each unit's 2 branches: the rank-4 move, the rank-7 mastery and the hint tag. The other units'
rows arrive with their content passes.

| Unit (base move) | A: rank 4 | A: rank 7 | B: rank 4 | B: rank 7 |
|---|---|---|---|---|
| Shieldbearer (Guard) | **Sentinel**: takes half the damage aimed at any ally in its back row, wherever it stands. *Answers dives* | **Warden**: the attacker takes the guarded damage back as magic damage | **Bulwark**: guards every ally behind it in its lane, not only the nearest. *For a stacked lane* | **Rampart**: also guards the 2 cells diagonally behind it |
| Stormcaller (Lightning Bolt) | **Lightning Rod**: the first time an enemy comes next to it, its mana fills and it casts at its next action. *Answers dives* | **Overcharge**: this happens for each new enemy that comes next to it, not once a fight | **Storm Lance**: fires down its own lane at any range; you aim it by where you place it. *For a set lane* | **Storm Front**: every enemy the bolt hits is also rooted for 1 s |
| Nightblade (Backline Leap) | **Hunt**: leaps onto the enemy healer (a unit whose move heals or shields), else the back line. *Answers healers* | **Death Mark**: if the target falls, it leaps once more at once | **Shadow Swap**: swaps cells with the back-most enemy, so it lands inside your formation. *For a tight group* | **Ambush**: the swapped enemy is stunned for 1.5 s |
| Crusader (Bash) | **Hold the Line**: the first time an enemy comes next to it, it bashes that enemy at once. *Answers flanks* | **Iron Gate**: this happens for each new enemy that comes next to it, not once a fight | **Earthshaker**: stuns every enemy next to it for 1.5 s instead of one; it still deals no damage. *For a tight group* | **Quake**: stuns every enemy within 2 cells of it |
| Templar (Sanctuary) | **Bastion Line**: shields itself and every ally in its row. *Answers area damage* | **Rally**: also casts at once when an ally falls | **Phalanx**: shields itself and every ally in its lane. *For a stacked lane* | **Retribution**: when a shield it gave breaks, the enemy that broke it is stunned for 1 s |
| Acolyte (Blessing) | **Watchful**: shields the most-hurt ally in your back row first. *Answers dives* | **Guardian Angel**: also casts at once when an enemy first reaches your back row | **Halo**: shields the most-hurt ally and every ally next to it. *For a tight group* | **Vigil**: also casts at once when an ally next to it falls |
| Priest (Mend) | **Circle of Mending**: heals the most-hurt ally and every ally next to it. *Answers area damage* | **Second Wind**: also casts at once when an ally falls | **Lifeline**: heals itself and every ally in its lane. *For a stacked lane* | **Overflow**: healing past full HP becomes a shield |
| Rootcaller (Entangle) | **Choke**: goes for the enemy whose move hits an area, at any range, so rooted casters can't walk into range. *Answers area damage* | **Deep Roots**: also casts when the fight starts | **Root Wall**: still damages only its target, but roots every enemy in the target's row. *For a back line* | **Strangleweed**: its damage hits the whole row too |
| Grove Keeper (Summon Treant) | **Sapling Watch**: also grows a treant when the fight starts; stand it in the edge lane. *Answers flanks* | **Briar Treant**: its treants have Thorns | **Guardian Oak**: its treant has Guard, so it guards the ally behind it in its lane. *For a stacked lane* | **Elder Oak**: its treant has Bulwark, so it guards every ally behind it in its lane |

### Wounds, deaths and hearts

- **Win or draw:** units that fell are **Wounded**. A Wounded unit starts its next fight at half HP, then recovers.
  Healing it before that fight costs 1 heart.
- **Loss:** units that fell **die**. A Fallen screen lists them with their ranks; for each one the player pays hearts to
  bring it back (healthy after the first loss, Wounded after later losses) or lets it go. Cost by rank: 1 heart
  (ranks 1–3), 2 (ranks 4–6), 3 (ranks 7–9).
- **The Act boss:** a draw counts as a loss. A loss or draw at the boss pays no gold, and the fight is retried after
  another prep, so the boss can't be retried for income forever.
- **Getting hearts back:** camps (+3 hearts) and events. Gear on a unit that dies returns to the inventory.
- **No reward for losing:** losing never pays better than winning. A loss pays the floor income without the win bonus,
  and costs units.

### The Act map

- **Shape:** 13 floors plus the Act boss, branching like Slay the Spire, generated from the run seed. Each floor has 3–4
  stops, each linked to 1–2 stops on the next floor.
  - Floors 1–3 are fights only, so the player can build a board first.
  - Elites sit on single stops in floors 4–12, never filling a whole floor. The safest path meets 1 elite and the
    riskiest 3–4, so taking on elites is a risk the player chooses. Floors 4–8 draw their elite from the early elite
    pool and floors 9–12 from the late one.
  - Every path can reach at least one merchant in floors 5–10.
  - Floor 13 is all camps, right before the boss.
  - About half the stops are fights.
- **On screen:** the map is drawn as one continuous realm that the party crosses left to right toward the boss's lair.
  Stops sit loosely along winding roads, so floors never show as rows; the player never sees floor numbers or the word
  "floor" (the top bar shows the stops left to the boss). Floors stay the rules' unit: gold, elite pools and enemy ranks
  still follow them.
- **Stop types:**
  - **Fight:** a normal campaign fight, with prep first.
  - **Elite:** a harder fight that drops gear; the main source of gear in a run. Until gear exists (build step 5), an
    elite win offers a pick of 1 of 3 free units, one of them a higher-cost unit.
  - **Merchant:** buy gear or rare units with gold. Until gear exists, it sells 3 units at the current catch-up rank,
    at least rank 3, for 3× their price.
  - **Event:** a short story choice with a trade-off (e.g. spend 2 hearts for a rank 3 unit).
  - **Camp:** a safe stop: restore 3 hearts, or take +4 party XP. A Dice run can carve 2 dice faces into one class
    instead. Once gear exists, upgrading one piece of gear is added.
  - **Act boss:** ends each Act. It must be beaten: a draw counts as a loss, a loss pays no gold, and the fight is
    retried after another prep.
- **Results:** a win earns the +2 gold bonus and the units that fell are Wounded; a draw earns no bonus and the fallen
  are Wounded; in a loss the fallen die unless the player brings them back with hearts. At the Act boss a draw counts
  as a loss, though it is still recorded as a draw.
- **Enemy preview:** hovering a fight or elite on the map shows its enemy team (classes and ranks) and its threat. The
  boss is always shown. Path choice can plan around threats.
- **Enemies:** each Act has a pool of hand-made enemy groups by stage (early, mid, late), drawn at random per stop;
  elites have their own early (floors 4–8) and late (floors 9–12) pools. Enemy units use the same unit moves as the
  player's roster.
- **Every group threatens a position:** each group is built around exactly one threat that a generic formation handles
  badly. The map preview and the prep screen name it with a short label and a line, and each stage's pool mixes
  threats:
  - *Dives your back line* (leapers and the Backstabber)
  - *Punishes bunched units* (area damage)
  - *Armored* (high armor: needs magic damage) or *Warded* (high magic resist: needs physical damage)
  - *Sustains* (healers to burst first)
  - *Flanks an edge lane* (Raiders charge down an edge lane and hit what stands there or behind it)
- **Enemy units grow in rank and in width within a stage:** each unit of a group lists the floor of the stage it joins
  on (an offset from the first floor, 0 = from the start), the rank it joins with and how its rank rises after that.
  The preview shows the team as it is on that stop's floor, ranks included.
- **The rank rule and the unit-count limits:** no enemy unit is more than 2 ranks above the rank a unit fielded and
  winning since floor 1 has on that floor (the Balance Report's expected-rank line), counting floors run-wide (Act 2's
  floor 1 is run floor 15). A normal group never fields more units than a typical player's board holds on that floor;
  elites and the boss may field up to 2 more. Both limits hold on every floor of a group's stage.
- **Difficulty bands:** a group's difficulty is its ratio (see v3.0, item 45): early 20–55%, mid 40–75%, late 65–90%,
  elites 85–110%, the boss 95–115%. Every group must sit in its band on both the first and the last floor of its
  stage. The Balance Report's reference boards use the ranks a typical player has on that floor as well as the gold.
- **Imperfect board check:** the Balance Report builds 16 seeded random boards per measured floor, bought at the shop's
  odds for the party level, melee in front, at the expected unit gold and ranks, and fights each in the 5 trial
  formations. On both measured floors they must win at least: early 75%, mid 50%, late 35%, early elites 25%, late
  elites 20%, the boss 20%, with at most 10% draws (the boss 15%).
- **Formation check:** the Balance Report tries each reference board in several formations (front-heavy, back-heavy,
  spread, stacked on one edge). From the mid stage on (mid and late groups, early and late elites), on both measured
  floors, each formation must lose to at least one group at the expected gold and ranks: the best board of any reference
  archetype, spent up to the expected unit gold, must fail to win in that formation (or in its mirror image).
- **Bosses:** designed by hand. Each Act has 2–3 possible bosses, and the run's boss is shown on the map from the
  start. Each boss has a twist that punishes one kind of build.
- **Elite affixes:** elites roll a random affix (e.g. Enraged, Shielded) on top of their group, shown in the preview.
- **Run length:** about 8–9 fights per path, roughly 20–25 minutes for Act 1.

### Saving

- The run saves automatically at every stop and after every fight. The start screen offers New Run and Continue.
- Quitting mid-prep resumes at the start of that prep with the same shop, so reloading can't re-roll a shop.
- The save records the Act (a save without one is in Act 1). Each Act's map comes from the run's seed and the Act.

### Teaching and unlocks

- **First run:** systems appear one at a time. Units, the shop and training come first; the party level after a couple
  of floors; promotions at the first rank 4 (the first unit that can promote opens the popup by itself); hearts and
  the Fallen screen at the first loss; gear at the first elite, with forging taught when gear first appears; then
  traits and threats.
- **Later runs:** everything is shown from floor 1.
- **Between runs:** playing and winning unlock new units, items and starting options, like Slay the Spire. Unlocks
  never add permanent power, so online stays fair: nobody's team is stronger just from playing longer.

### Leaders and boons (run variety)

Every random layer gives the player a choice (pick 1 of 3, with a reroll), and fights stay deterministic: randomness
comes before decisions, never inside combat.

- **Leaders:** at the start of each run, pick 1 of 3 leaders. Each has a passive that bends the run's strategy (e.g.
  "your Rogues leap twice", "the shop shows 4 cards", "start with a rank 3 unit"), and may later get its own gear
  pool. New leaders are unlocked between runs. (Hearthstone Battlegrounds' heroes and The Bazaar's hero item pools are
  the models.)
- **Boons:** three times per run (after floor 3, after the first elite win, and around floor 9), pick 1 of 3 run-wide
  boons, with one reroll per pick. Boons change how the run plays rather than only adding power; early boons that
  just snowball a strong start are avoided (lesson from TFT's augments).
- **Power budget:** gear, boons, elite rewards and promotions are counted together when tuning enemy difficulty, so stacked
  power sources don't outgrow the enemies (lesson from TFT's Inkborn set).
- **Teaching:** leaders and boons are introduced by the first-run teaching (build step 7).
- **Run omens** (one random rule per run, like Battlegrounds' Anomalies) are held back: they risk taking control away
  from the player. They may return later as an unlockable variant mode.

### Mode 2: Optional online battles ("Rival Sanctum", anytime access)

Players can open the Online Battle / Rival Sanctum drawer at any time during a run (between encounters on the map or
during prep) without disrupting their single-player run. Winning or losing an online match never affects the run.
Online rewards are cosmetic and profile stats only.

There are two online battle paths:

- **Progress-matched queue (public matchmaking):** pairs the player against a rival team at the same point in a run:
  the same Act and floor, with a similar win record. Rivals are async snapshots of real players' teams, or an AI rival
  built for that Act and floor when the pool is empty. Everyone matched this way had the same opportunities, so a
  stronger board is earned, and a new squad never meets a late-game build.
- **Direct friend invite (unrestricted, with an imbalance warning):** players share a challenge code or invite link
  (or pick a friend from a friends list) to battle any friend's team regardless of progress or power. A 1★ starter
  party can fight a friend's 3★ Mythic-geared party if both agree. When the TPV gap is large (rival TPV ≥ 1.5× or
  ≤ 0.65× the player's), show a clear imbalance warning first, e.g. "Heavy Power Mismatch: Rival TPV is 1,180 vs. Your
  TPV 410. Higher star tiers and gear may easily overpower your squad. Proceed anyway?"

## 2. Team Power Value (TPV) and matchmaking

TPV is a rough strength estimate. It is used only to build AI rivals at the right strength for an Act and floor, and
to drive the friend-invite imbalance warning. It does not decide public matchmaking, and it is not shown on the main
HUD (only in the Online Battle modal).

### Per-unit power

$$\text{UnitPower}(u) = \Big(\text{BaseClassPower}_u \times \text{RankMult}_{r_u} + \text{GearPower}_u\Big) \times \text{SynergyMod}_u$$

- $\text{RankMult}_{r_u}$: 1 + 0.25 × (rank − 1), so rank 1 = 1.00 and rank 9 = 3.00 (the same curve as a unit's power).
  The scenario and dialog texts below still mention stars; they are reworded when online battles are built.
- $\text{GearPower}_u$: sum of equipped Weapon, Armor and Trinket scores (Tier 1 stat gear, Tier 2 forged gear,
  ability-granting gear)
- $\text{SynergyMod}_u$: 1.00 to 1.20 based on active class / origin traits on the board
- Promotions add no term in v1. AI rivals (step 8) pick branches by a fixed rule.

### Team TPV

$$\text{TeamTPV} = \sum_{u \in \text{ActiveBoard}} \text{UnitPower}(u) + (\text{ActiveUnitCount} \times 15)$$

Bench units and unequipped items don't count.

### Matchmaking matrix

| Path | Matching | Imbalance warning? | Fallback if pool empty |
|---|---|---|---|
| Roguelike PvE | Hand-made, Act-scaled encounters | No | n/a |
| Online: progress match | Same Act and floor (widen to ±1 floor if the pool is thin), closest win record | No | AI rival built for that Act and floor (at its typical TPV) |
| Online: direct friend invite | None (unrestricted) | Yes, if $\text{TPV}_{\text{rival}} / \text{TPV}_{\text{player}} \ge 1.5$ or $\le 0.65$ | Direct snapshot / code lookup |

## 3. Gameplay scenarios

### Scenario A: anytime online check-in (progress match)

- **Flow:** Act 1, floor 5, 4 wins and 1 loss so far. Party of 4: 2★ Paladin, 2★ Rogue, 1★ Wizard, 1★ Cleric, plus 2
  Tier 1 items. You click "Online Battle" in the top bar.
- **Matchmaking:** the system looks for rival snapshots taken at Act 1, floor 5 (±1 floor) with a similar record, not
  a late-game roster.
- **Outcome:** you test your positioning and army against a real build, watch the 2D battle at 1x/2x/4x,
  collect profile stats or cosmetics, and click "Return to Run" right where you left off.

### Scenario B: direct friend challenge with a heavy imbalance warning

- **Flow:** you send a direct invite code to a friend near the end of Act 3 (TPV 1,290, several 2★ / 3★ units,
  ability-granting gear) while your run is at TPV 440.
- **Warning modal:** before combat begins, the UI shows:
  - Your TPV: 440 vs. Friend TPV: 1,290 (Severe Imbalance, ~2.9× power)
  - Breakdown note: "Friend has higher star tiers, a bigger party and ability-granting gear."
  - Buttons: [Fight Anyway (Unranked Friendly)] or [Cancel]
- **Gameplay:** if you proceed, the battle still runs with full traits and gear abilities, allowing "David vs.
  Goliath" experiments, like testing whether a clever Veilstep Dagger + Polymorph combo can punch above its weight.

### Scenario C: ability-granting gear

Gear adds a trigger-plus-effect on top of a unit's move; it never replaces or reshapes the move (promotions do that,
v4.6, item 74).

**Ability ideas from v2.1** (designed with the real units in build step 6):

- **Paladin:** radiant damage.
- **Rogue:** leaps to the backline.
- **Druid:** roots in an area, plus Bear Shift.
- **Wizard:** magic damage that bypasses physical armor.
- **Cleric / Ranger / Warlock:** healing and cleansing damage over time; armor shred and single-target damage against
  the mid / backline; %HP curses and imp summons.

**Ability gear examples:**

- **Staff of the Necromancer:** raises a skeleton on the first enemy death.
- **Veilstep Dagger:** start-of-combat backline teleport; its first hit is a guaranteed crit.
- **Emberheart Aegis:** adjacent radiant burn.
- **Tome of Polymorph:** turns the top-DPS enemy into a sheep on the first full-mana cast.

## 4. UI and screen designs

### 4.1 Prep and combat screen (Prep / Battle)

```
+-----------------------------------------------------------------------------+
| TOP BAR: [Act 1 • Floor 5] [Gold: 28g] [Hearts: 10] [Party Lv.3: 4/5]       |
|          [Online Battle v] (Anytime: Progress Match | Friend Invite)        |
|          [Speed: 1x | 2x | 4x]                                    [FIGHT]  |
+-----------------------------------+-----------------------------------------+
| LEFT: SYNERGIES                   | CENTER: 7x6 GRID (LANE 0 AT THE TOP)    |
| • Active Traits:                  |     YOUR TEAM      |      ENEMY TEAM    |
|   Feyborn (2/3) • Radiant (2/2)   | Back   Mid  Front  |  Front  Mid   Back |
| • Hovering Enemy shows:           | [   ] [   ] [   ]  |  [   ] [   ] [   ] |
|   Green = Advantage (1.2x)        | [   ] [   ] [   ]  |  [   ] [   ] [   ] |
|   Grey  = Resisted (0.8x)         | [   ] [   ] [   ]  |  [   ] [   ] [   ] |
|                                   | [   ] [   ] [   ]  |  [   ] [   ] [   ] |
|                                   | [   ] [   ] [   ]  |  [   ] [   ] [   ] |
|                                   | [   ] [   ] [   ]  |  [   ] [   ] [   ] |
|                                   | [   ] [   ] [   ]  |  [   ] [   ] [   ] |
| RIGHT: UNIT & GEAR INSPECTOR      |             Clash / Midline             |
| • [R3 Radiant Paladin]            +-----------------------------------------+
| • [Wpn] [Arm] [Trinket] slots     | BENCH (8 slots) | ARMORY (Wpn/Arm/Trk)  |
| • Move + Gear Effects             +-----------------------------------------+
|                                   | SHOP: [Reroll 2g] [XP 4g] [3 Unit Cards]|
+-----------------------------------+-----------------------------------------+
```

- **One screen:** prep and combat share this screen. During prep, the enemy half shows the team you'll fight next.
  On FIGHT, units fight where they were placed; afterwards they return to their prep spots.
- **Party level** sets the board size (Party Lv.3: 4/5 means 4 units placed out of 5) and the shop odds. The XP
  button gives 4 XP for 4 gold, and every fight gives 2 XP.

  | Party level | Board size | XP to next level | Shop odds: 1 / 2 / 3-gold units |
  |---|---|---|---|
  | 1 | 3 | 2 | 100 / 0 / 0 % |
  | 2 | 4 | 4 | 75 / 25 / 0 % |
  | 3 | 5 | 6 | 55 / 35 / 10 % |
  | 4 | 6 | 8 | 40 / 40 / 20 % |
  | 5 | 7 | 10 | 30 / 40 / 30 % |
  | 6 | 8 | max | 25 / 40 / 35 % |

- **First-target preview:** hovering any unit (yours or the enemy's) draws a line to the unit it will attack first.
  While dragging, the line updates for the cell under the cursor. A "Show targets" toggle draws every unit's line.
  Only the first target is shown, never the rest of the fight, so placement stays a decision rather than trial and
  error.
- **Shop:** 3 unit cards, Reroll (2g), Freeze (keeps this shop through the next refresh) and XP (4g). The shop
  refreshes for free after each fight unless frozen; rerolling clears the freeze. Buying costs the unit's price, and
  selling refunds all the gold spent on it. The bench holds 8 units.

### 4.2 Online battle modal / hub (OnlineBattleModal)

```
+-------------------------------------------------------+
| ONLINE BATTLES (Optional • Anytime)        [X Close] |
| Your run: Act 1 • Floor 5 • Record 4-1                |
| Your Team Power (TPV): 680                            |
|                                                       |
| [1] PROGRESS MATCHED QUEUE                            |
|     Matches you against rivals at the same Act and    |
|     floor with a similar record.                      |
|     [ Find Rival ]                                    |
|                                                       |
| [2] DIRECT FRIEND INVITE                              |
|     No limit: play any friend at any stage.           |
|     Your Code: [SR-749A] [Copy]  Enter Code: [____]   |
|     [ Challenge Friend ]                              |
+-------------------------------------------------------+
```

### 4.3 Imbalance warning dialog (direct invite only, when the TPV gap is large)

```
+-------------------------------------------------------+
| ! HEAVY POWER IMBALANCE DETECTED                      |
|                                                       |
| Your TPV: 440   --->   Friend TPV: 1,290 (2.9x)       |
|                                                       |
| Your friend's squad has significantly higher star     |
| tiers, party size or gear power. This match is        |
| unrestricted.                                         |
|                                                       |
| [ Battle Anyway ]                      [ Go Back ]    |
+-------------------------------------------------------+
```

### 4.4 2D sprite and HUD visual rules

- **Animation states:** IDLE, WALK, ATTACK, CAST, HIT, DIE, with smooth tweening, a white hit-flash and a brief
  hit-stop on heavy hits.
- **Facing:** units are drawn facing right; the enemy side shows them mirrored.
- **Above-unit cluster in fights:** segmented HP bar (every 250 HP), mana bar, a rank number badge, and a Wounded mark
  on a unit that starts the fight wounded.
- **Unit card:** rank, an XP bar, and the unit's move in one line.
- **Fallen screen:** after a loss, lists the units that fell with their ranks and the hearts each costs to bring back.
- **Gear pips:** 3 tiny slot pips (W / A / T) show in prep and on hover only, so fights stay readable.
- **Fight recap:** after each fight, show each unit's damage dealt and taken and when each unit died, so a loss can be
  understood.

## 5. Technical architecture (Unity)

A starting layout; the simulation-core build may refine it.

- **Simulation** is plain C# in its own assembly with no Unity engine references, so it is deterministic and testable
  in EditMode tests. All combat math uses integers (fixed-point), never floats, so a snapshot fight plays out the same
  on every machine. A battle is a pure function of (seed, team A, team B) and produces a list of events.
- **Game and UI** are Unity scenes and components that read the simulation's state and play back its events.
- Game code is in the `Autobattler` namespace; editor-only code is in `Autobattler.EditorTools` (see `CLAUDE.md`).

```
Assets/
  Scripts/
    Simulation/              # plain C#, no UnityEngine (own asmdef)
      SeededRandom.cs        # mulberry32
      BattleEngine.cs        # fixed-timestep (20 ticks/s) combat loop, targeting, movement, abilities, events
      DamageCalculator.cs    # armor / magic resist mitigation, deterministic crits
      AbilitySystem.cs       # base abilities, promotion forms and gear effects
      PowerCalculator.cs     # UnitPower and TeamTPV (AI rivals and friend warning only)
      SnapshotService.cs     # serialize / deserialize team snapshots and friend invite codes
      Matchmaker.cs          # progress-based queue matching + friend imbalance check
    Run/                     # plain C#, no UnityEngine (own asmdef): shop rolls, gold, party level, ranks and
                             # training, bench and board, the dungeon map, hearts, wounds and deaths
    Data/                    # ScriptableObject definitions: classes, origins, units, items, traits, enemy groups
    Game/                    # map, prep and battle playback components, VFX
    UI/                      # unit inspector, online battle modal, imbalance warning
  Scenes/                    # Map, and Battle (prep and combat share one screen)
  Tests/EditMode/            # determinism, ranks, TPV, matchmaking
```

## 6. Build order

Steps 1 to 4e are built.

1. **Simulation core:** unit data, seeded randomness, fixed 20-tick battle, grid movement and targeting, mana and
   abilities, damage, the event list; tests that the same fight always plays out the same.
2. **Battle screen, feel first:** `Temp_` placeholder sprites play a fight at 1x/2x/4x with hit-flash, hit-stop, sound
   and a fight recap; `GameText` for all player-facing text.
3. **Prep:** grid placement, bench, shop with reroll and freeze, class rotation, buying and selling, star merges, party
   level.
4. **Act 1 run:** the branching map with all stop types, hand-made enemy groups, gold income, lives, save and resume.
4c. **Ranks, hearts and death:** replace stars and automatic merging with ranks and training; replace lives with
    hearts, wounds, the Fallen screen and the new run end; enemy ranks rising within a stage; the Balance Report
    updated for ranks, both-floor bands and the formation check; a few placeholder units with new moves (a leaper and a
    backstabber) and placeholder enemy groups with threats, so the formation check has something to measure.
4d. **Act 1 roster:** the 24 Act 1 units from the roster table and the fight-engine pieces they need, in three
    hand-offs: protection (shields, Guard, Death Ward, Thorns, Rage); shapes and debuffs; movement, summons and gold.
4e. **Monster-enemy verdict (done):** the `test/monster-enemies` play-test was kept. Every enemy is a monster, the
    counter wheel is removed, and a threat comes from a core of about half the group (v4.4, items 67–69).
4f. **Difficulty pass:** the early game should be won most of the time, even with semi-bad choices. The fix is the
    imperfect board check with lower early and mid bands and a formation check from the mid stage (v4.4, items 70–71),
    built in hand-offs B, C1 and C2. Done once, before gear and boons add player power and before step 6 tunes the full
    set of groups.
5. **Gear and traits:** designed over the roster first, then built: 3 gear slots, the ability items, and class and
   origin traits with breakpoints. The design gives the 24 units their origins, sets breakpoints that fit 3 units per
   class, and makes items that change how a unit's move plays rather than repeat one. The v2.1 items overlap the
   roster: the Veilstep Dagger is the Nightblade's leap, the Necromancer's skeleton is a summon, and Polymorph needs a
   new engine piece. With the counter wheel gone, traits alone carry a class's identity. Promotions reshape a unit's
   own move; gear adds a trigger-plus-effect on top and never replaces or reshapes a move. This step decides whether
   to keep the `UnitPlacement.AbilityOverride` hook; promotions don't use it.
5b. **Leaders and boons:** the leader pick at the start of a run, boon picks three times per run, and a first set of
    each.
6. **Act 1 content and balance:** about 20 threat-built enemy groups, elites with random affixes, 12+ events, and 2–3
   possible Act 1 bosses, each with a twist. Enemies are monsters, so the groups draw on the two monster packs (about
   34 types), and this step decides whether monsters get moves of their own or keep copying roster moves.
6b. **Acts 2-3:** the run continues past the Act 1 boss. Each Act gets its own map, enemy groups, events, boss and 8
    new units; units get a first-Act field; income and the enemy rank rule use the run-wide floor; the save records
    `act`. Designed in its own planning session after step 6.
7. **First-run teaching and unlocks between runs.** The teaching covers threats, in the order of section 1 ("Teaching
   and unlocks").
8. **Online (after the Act 1 slice):** friend codes or links that carry the whole team snapshot (no server needed), then
   the progress-matched queue on a backend.
