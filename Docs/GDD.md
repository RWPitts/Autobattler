# Game Design Document: Shattered Realms (v4.14)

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

**v4.7** (decided 2026-11-28: gear, recruiting by dice and traits)

78. **Units are recruited only by dice** (replaces the Shop mode, item 31's elite and merchant units, the sell prices
    of items 22 and 47, and the Dice run's 35% gold rule). The 3 Recruit dice are the only recruit channel besides
    events. Unit tiers 1–3 replace gold prices in the tier rule, the odds and the class rotation, and the odds table is
    the dice odds with the play-tested Dice rule folded in. Income is the full table again, since gold now buys gear.
    Every unit releases for 0, so a free claim never turns into gold.
79. **The shop sells gear:** 4 normal pieces each prep, with Reroll, Freeze and XP as before. An elite win offers a pick
    of 1 of 3 higher-end pieces and the merchant sells them. Higher-end means Masterwork copies of the normal pieces
    (bigger numbers) or the 12 ability pieces, which come only from elites and the merchant.
80. **Untyped slots, forged at camps** (replaces the Weapon, Armor and Trinket slots and item 46's camp gear upgrade;
    item 17's pips now show 1–3 slots): each unit starts with 1 slot, and a camp's Forge adds 1 to one unit, up to 3.
    Slots survive death and revival, and training keeps the higher slot count. Camp choices: 3 hearts, +4 party XP,
    Carve or Forge.
81. **The Blacksmith stop:** 1–2 per Act 1 map at random. Combine two normal pieces into one that carries both buffs
    (45 named recipes) for gold; Sacrifice any 2 pieces for 1 random normal piece, free.
82. **Item rules:** every piece fits every unit, and one that does nothing on its unit is greyed on the card. Gear moves
    freely in prep and on the map, sells for part of its price, and returns to the Armory when its unit dies, is
    released or is trained away. No trait-granting gear (TFT's emblems).
83. **9 normal pieces and 12 ability pieces:** the normal pieces follow TFT's 9 components, with lifesteal in place of
    the emblem piece, and add move power. Each ability piece adds one trigger and one effect on top of the move. The
    v2.1 examples are retired (the Veilstep leap, the Necromancer's summon and Polymorph overlapped roster moves or
    needed a new engine), and the `UnitPlacement.AbilityOverride` hook is removed: placements carry their gear.
84. **Traits:** 6 origins of 4 units (breakpoints 2/4) and 8 class traits (2/3 for the whole run, item 76); each unit
    counts once. With the counter wheel gone, traits carry a class's identity.
85. **Managing the party on the map:** gear, healing, training and releasing also work on the map; promotions wait for
    prep and reviving stays on the Fallen screen. A unit list on the right of prep and the map shows the board's units
    with their rank, a Healthy or Wounded mark and their gear.

**v4.8** (decided 2026-12-04: hearts and retries)

86. **Every fall costs hearts, and a lost fight is retried** (replaces items 49 and 50, item 42's boss draw rule and the
    Wounded parts of items 80 and 85): each of the player's units that falls, in a win or a loss, costs hearts by rank,
    paid at once while the hearts cover it. When they fall short, the Fallen screen is where the player chooses whom to
    bring back. A loss sends the party back to prep at the same stop and gives nothing. Wounded and healing are gone.
    The run starts with 30 hearts, a camp gives 10, and releasing a unit gives back its heart cost.
87. **No draws:** a fight nobody wins counts as a loss. Sudden death from 30 seconds ends fights that would stall.

**v4.9** (decided 2026-12-04: dice that pay)

88. **Hold:** each die has a lock under it. Rethrow (still 2 gold) throws only the unlocked dice; a locked die keeps
    its face, tier and unit. At least one die stays unlocked, locking is free, and the locks clear on every new throw
    (a claim, a Pass or a Carve).
89. **Pairs and triples:** matching class faces in a throw pay out. A **pair:** claiming either matching die gives its
    unit 1 rank above the recruit rank. A **triple** (the jackpot): the three dice show their class one tier higher
    (tier 3 stays 3), the claim is 1 rank higher, and it doesn't use up the roll. On the starting dice a throw is a
    pair 41.7% of the time, a triple 2.8% and all different 55.6%. Carving 2 faces into one class raises its chance to
    match, and with a pair locked each Rethrow has a 1 in 6 chance of a triple, so gold goes to gear or to chasing
    jackpots. Combos add power on top of free claims; QA watches this (item 72).
90. **The throw is a show:** the dice land one after another; the last die tumbles longer when it can complete a combo
    (a triple after a pair, or a match for a locked die); a combo lights and links the matching dice with a "Pair!" or
    "Triple!" callout and a rising chime, and a triple flips its units to the higher tier with a burst, a hit-stop and a
    small shake. A click settles the dice at once. "All different pays gold" was considered and left out: it would pay
    on most throws and partly refund rethrows.

**v4.10** (decided 2026-12-04: dice beyond units)

91. **Special faces:** a special face takes the place of one of the 18 class faces. **Gilded [class]** shows its class
    one tier higher (tier 3 stays 3). **Wild** matches any class for pairs and triples and shows a unit of the class it
    matches (alone, a random run class). **Gold** pays 4 gold when claimed. **Gear** gives 1 random normal piece to the
    Armory. **Echo** shows a copy of a random unit the player owns. Claiming any face uses up the roll, so Gold and Gear
    compete with a unit. Special faces of one kind pair too: an Echo pair is +1 rank like any unit, a Gold pair pays
    +2 gold, a Gear pair offers a pick of 1 of 2 pieces; any triple keeps the roll. A die holds at most 2 Gold or Gear
    faces, so recruiting can't be cut off.
92. **Where faces come from:** an elite win's pick of 1 of 3 has a random special face as one of its cards; the
    merchant sells 2 random special faces at 6 gold each; the blacksmith can **Gild** a class face for 5 gold; events
    may give a face with a trade-off (e.g. 3 hearts for a Wild face); leaders may start with one. A new face is placed
    at once: the player picks the face it replaces in the Carve picker. Carve itself is unchanged.
93. **Dice boons** join the boon pool (item 38): **Loaded Dice** (the first Rethrow each prep is free), **Lucky Pairs**
    (a pair also pays 2 gold), **Steady Hand** (a locked die rises one tier each Rethrow it sits through, up to 3),
    **Extra Roll** (each prep after the first has 4 rolls), **Gilded Path** (2 class faces of the player's choice become
    Gilded) and **Fortune** (Gold faces pay 7). A free Rethrow is a boon, not a base rule.
94. **Battle dice:** 2 Battle dice are thrown at the start of every prep; each face is a bonus for the next fight only,
    shown before placement, so fights stay deterministic. They have locks and a 2-gold Rethrow like the Recruit dice,
    and a Battle pair doubles its bonus. After a lost try they keep their result (a rethrow still costs gold), so a loss
    never buys a free reroll. Enemies have no Battle dice, and online battles don't use them.
95. **Battle faces:** both dice start with **Swift** (+15% attack speed), **Fury** (+15% damage), **Bulwark** (the
    front column starts with a shield of 15% max HP), **Focus** (units start with 30% mana), **Leech** (10% lifesteal)
    and **Calm** (blank, so locks and rethrows matter). **Banner [class]** faces make that class count one higher
    toward its class trait for the fight. Battle faces come from the same places as item 92: an elite pick, the
    merchant or an event may offer a Battle face instead of a Recruit face.

**v4.11** (decided 2026-12-04: the first leaders and boons; section 1, "Leaders and boons")

96. **Leaders and boons change the run, never the fight:** every effect works on gold, dice, ranks, hearts, gear or the
    map. Online snapshots already carry what they produce (ranks, branches, gear), so online stays fair. Leaders and
    boons that change fights (e.g. "your Rogues leap twice") wait until step 5f has built team-wide fight bonuses.
97. **6 leaders:** Drillmaster, Captain, Banner-Bearer, Twinbinder, Quartermaster and Treasurer. The run offers 3 of
    them after New Run, once the run's 6 classes are known, with no reroll (one reroll would show all 6).
98. **12 boons:** 8 for any pick and 4, which add more raw power, for picks 2 and 3 only. Each boon appears at most
    once per run; the 6 dice boons (item 93) join the pool in step 5e.
99. **Boon timing:** pick 1 after floor 3; pick 2 after the first elite win or the end of floor 7, whichever comes first;
    pick 3 after floor 10. This replaces "around floor 9" and covers a run that never wins an elite.
100. **Saved:** the leader, the boons taken, and an open pick with its cards and whether its reroll was used, so a reload
     can't re-roll a pick.

**v4.12** (decided 2026-12-05: the special face rules in full; section 1, "Special faces")

101. **Wild** takes its class when it lands, after the other dice: the class both other dice show (a triple), else the
     class of the one other die showing a unit class (a pair), else one of the two others' classes at random (a pair).
     Two Wilds with a class die make a triple of that class; two Wilds without one are a pair of one random run class;
     a Wild alone shows a random run class. A held Wild keeps its class. Wild never matches Gold, Gear or Echo.
102. **Gilded and a triple stack:** Gilded is +1 tier and a triple +1 more, up to tier 3.
103. **Gold, Gear and Echo pair only with their own kind,** and a triple of them is the pair bonus plus keeping the
     roll, like a unit triple: Gold pays 4 (a pair or triple 6), Gear gives 1 random normal piece (a pair or triple a
     pick of 1 of 2, which waits in prep and is saved), Echo is +1 rank in a pair or triple.
104. **Echo** shows the unit type of a random unit the player owns (board or bench), joining at the recruit rank like
     any claim, without the original's rank or gear; with no units owned it shows a random run class.
105. **The limit counts Gold and Gear together:** at most 2 of them on a die. When no die has room, sources don't offer
     them.
106. **Placing a face:** a new face may replace any face, a special one too. A Gilded face goes only on a class face and
     keeps its class, so a Gilded card is a free Gild; the blacksmith's Gild (5 gold) works on a plain class face.
     Backing out of the picker returns to the cards with nothing taken.
107. **Random faces** are one of the 5 kinds, equally likely (Gold and Gear left out when no die has room). An elite
     reward shows 1 face card and 2 gear cards (3 with Bounty Hunter); the merchant adds 2 face cards at 6 gold beside
     its 4 pieces. Events get a face effect, with one placeholder event (3 hearts for a Wild face) until step 6. No
     leader starts with a face yet.
108. **Saved:** each face's kind and class, an open face placement and an open Gear pick (save version 13).

**v4.13** (decided 2026-12-05: the dice boon rules in full; section 1, "Leaders and boons")

109. **Loaded Dice:** the first Rethrow of each prep costs nothing; the free one returns after each fight or lost try,
     like Retrain. Whether it was used is saved, so a reload can't give a second one.
110. **Lucky Pairs:** claiming a die of a pair (any face) pays 2 more gold, on top of a Gold pair's own +2. A triple
     doesn't pay it.
111. **Steady Hand:** at each Rethrow, every held die showing a unit from a Class, Gilded or Wild face is drawn again one
     tier higher in its class, up to tier 3, before the other dice are thrown, so a triple's +1 can stack on top (still
     up to 3). Echo, Gold and Gear dice stay as they are, as in a triple.
112. **Extra Roll** gives 4 rolls to every prep after the first; **Fortune** makes Gold faces pay 7, with a pair's +2 on
     top.
113. **Gilded Path:** right after the pick, the player places 2 Gilded faces on plain class faces (as many as there are
     when fewer are left), through the same placing step as face cards; the run moves on once they are placed.
114. **Dice boons in the pool:** all 6 may appear in any pick; Fortune is offered only when a die holds a Gold face.

**v4.14** (decided 2026-12-06: the QA review of gear, traits and moves)

115. **Quickening replaces Overflow (Priest, rank 7 B):** every ally a Lifeline heals also attacks 30% faster for 3 s.
     Overflow did what Cleric (2) already does, so with 2 Clerics the mastery added nothing; Cleric (2) loses its
     exception.
116. **Hollow (4) no longer saves a unit:** Hollow units below half HP take 25% less damage. The High Priest's Death
     Ward is the only cheat-death, so the two no longer overlap, and the origin's (4) pays off without anyone falling.
117. **Passives set off "its move fires" pieces less often:** after a passive sets a piece off, it waits 5 s; after a
     cast, 2 s. On a unit whose passive fires once a fight, the piece's line carries a "Once a fight" tag. Guard,
     Thorns, Backstab and Deadeye units no longer fire Warden's Sigil or Stormglass Prism about 2.5 times as often as
     casters.
118. **Mirrorblade, a 13th ability piece, with a 7th trigger, "It lands a crit":** the enemy nearest its target (within
     1 cell of it) takes 75% of that hit's damage, of the same type. Crits (Whetstone, Rogue (2)) get a piece to build
     around.
119. **Move preview:** hovering or dragging a unit also tints the cells its move covers from that cell, for both teams,
     so formations built on lanes, rows and guards read before the fight.
120. **Battle dice are held back** (items 94–95 stay as their design, like the run omens). Prep already carries the
     Recruit dice, special faces, the gear shop, party XP, leaders and boons; a second 2-gold Rethrow right before each
     fight split gold and attention for small +15% bonuses. Banner faces go with them. The team-wide fight bonuses step
     5f would have built come later, with the first leader or boon that changes fights.

## 1. Core design pillars and modes

### Mode 1: Roguelike campaign (default / core path)

- **Self-paced single-player:** progress through a branching 3-Act dungeon map (12–15 floors per Act plus an Act
  boss) with no forced PvP and no turn timers.
- **One set of rules for the whole run:** Acts add new units, enemies, bosses and events, never new systems.
- **Full build depth:** recruit D&D-style classes, raise each unit's rank by fighting and training, raise the party
  level to field more units, and equip gear in 1–3 slots per unit that boosts stats or adds triggered effects (see
  "Gear").
- **Fights** end with a win or a loss, never a draw. From 30 seconds in, sudden death takes a growing share of every
  unit's HP each second, so no fight stalls (see "Hearts and retries").
- **Hearts:** the run starts with 30 hearts. Every unit of the player's that falls, in a win or a loss, costs hearts by
  its rank (see "Hearts and retries"). When the hearts fall short, the player chooses whom to bring back and lets the
  rest go. Running out of hearts doesn't end the run.
- **A lost fight is retried:** the party goes back to prep at the same stop. A lost try gives nothing.
- **The run ends** when a lost fight leaves the player with no units on the board or the bench. Bench units don't
  fight, so a reserve on the bench is real insurance: the backup team always gets its chance.
- **Online battles** never cost hearts and never kill units.
- **Economy:** the run starts with 10 gold. After every won fight: 4 + floor number gold (capped at 12), plus 2. A lost
  try pays nothing.
  The floor number is run-wide: floors count across the Acts (Act 2's floor 1 is run floor 15), so Acts 2 and 3 pay
  the cap.
  Non-fight stops give no gold. Gold buys gear, party XP, rerolls, rethrows and the blacksmith's combines; units are
  never bought. No interest in v1. These are first numbers, tuned with the real content.

**Recruiting by dice.** Units are recruited only by the 3 Recruit dice; events may still give a unit. Each face of a
die is a class: the die rolls a tier at the dice odds for the party level (section 4.1) and shows a unit of that class
at that tier. Claiming it is free, at the party level's recruit rank. The first prep has 7 rolls, every later prep 3, and the prep after a lost try none. A
roll is one claim or one Pass, and the dice are thrown again after each while rolls are left; Rethrow pays 2 gold for a
new throw of the same roll, so it keeps the rolls, and throws only the dice that aren't locked (Hold: a lock under each
die, free, at least one die unlocked, cleared on every new throw). Matching faces pay out: claiming a die of a **pair**
gives its unit 1 rank above the recruit rank; a **triple** shows all three units one tier higher (tier 3 stays 3), and
its claim is 1 rank higher and doesn't use up the roll. A camp can Carve: 2 faces of the dice, neither one already that
class, become one of the run's classes for good, which also raises that class's chance to match. Claims at rank 4 or
higher arrive unpromoted, with the badge, like any recruit (free copies reach mastery sooner; QA watches this). Faces
are classes, so the new class-mates of later Acts join the dice by themselves. Every unit releases for 0 gold, since
claims are free.

**Special faces.** A special face takes the place of a class face; the player picks which one when it's earned, in the
Carve picker.

| Face | When it lands | When claimed |
|---|---|---|
| Gilded [class] | Shows its class one tier higher (tier 3 stays 3) | The unit |
| Wild | Matches any class for pairs and triples; shows a unit of the class it matches, alone a random run class | The unit |
| Gold | A coin pile | 4 gold |
| Gear | A crate | 1 random normal piece to the Armory |
| Echo | A copy of a random unit the player owns | That copy, to train or field |

Claiming any face uses up the roll. Special faces of one kind pair too: an Echo pair is +1 rank, a Gold pair pays
+2 gold and a Gear pair offers a pick of 1 of 2 pieces; any triple keeps the roll. A die holds at most 2 Gold or Gear
faces. Faces come from elite picks (one card of the three), the merchant (2 at 6 gold each), the blacksmith's Gild
(5 gold), events and leaders.

- **Wild** takes its class when it lands, after the other dice: the class both other dice show (a triple), else the
  class of the one other die showing a unit class (a pair), else one of the two others' classes at random (a pair). Two
  Wilds with a class die make a triple of that class; two Wilds without one are a pair of one random run class; a Wild
  alone shows a random run class. A held Wild keeps its class. Wild never matches Gold, Gear or Echo.
- **Gilded and a triple stack:** Gilded is +1 tier and a triple +1 more, up to tier 3.
- **Gold, Gear and Echo pair only with their own kind.** Their triple is the pair bonus plus keeping the roll, like a
  unit triple. A Gold pair or triple claim pays 6; a Gear pair or triple claim offers a pick of 1 of 2 normal pieces,
  which waits in prep and is saved; an Echo pair or triple claim is +1 rank.
- **Echo** shows the unit type of a random unit the player owns (board or bench) at the recruit rank, without the
  original's rank or gear; with no units owned it shows a random run class.
- **The limit counts Gold and Gear together:** at most 2 of them on a die. When no die has room, sources don't offer
  them.
- **Placing:** a new face may replace any face, a special one too. A Gilded face goes only on a class face and keeps its
  class (a free Gild); the blacksmith's Gild works on a plain class face. Backing out of the picker returns to the cards
  with nothing taken.
- **Random faces** are one of the 5 kinds, equally likely (Gold and Gear left out when no die has room). An elite reward
  shows 1 face card and 2 gear cards (3 with Bounty Hunter); the merchant adds 2 face cards at 6 gold beside its 4
  pieces. Events may give a face (a placeholder: 3 hearts for a Wild face). No leader starts with a face yet.
- **Saved:** each face's kind and class, an open face placement and an open Gear pick.

**Battle dice (held back).** A pair of dice thrown each prep for a one-fight bonus (items 94–95) is held back: prep
already carries the Recruit dice, special faces, the gear shop, party XP, leaders and boons. Items 94–95 keep the
design if it returns, for example as an unlock.

### Units and roster

- **Classes:** 8 classes: Paladin, Rogue, Druid, Wizard, Cleric, Ranger, Warlock and Barbarian.
- **Units** combine a class and an origin trait (e.g. Radiant Templar, Feyborn Backstabber), like TFT. Two traits per
  unit make pivots easier. The 6 origins and the 8 class traits are in "Traits" below.
- **Act 1 slice:** about 24 units, 3 per class, at tiers 1–3. Acts 2 and 3 each add 8 units, 1 per class, at
  tiers 1–3, as sidegrades; nothing leaves the pool. Each unit has a first Act, and every recruit channel draws from
  the current Act's pool (see "Acts" below).
- **One clear move per unit,** readable from its card. Moves are abilities cast at full mana or passives with no mana.
  Numbers are first numbers, tuned with the Balance Report, and scale with rank.

  | Class | Tier | Unit | Origin | Move |
  |---|---|---|---|---|
  | Paladin | 1 | Shieldbearer | Frostborn | **Guard** (passive): takes half the damage aimed at the ally behind it in its lane |
  | Paladin | 2 | Crusader | Emberborn | **Bash**: hits its target and stuns it for 1.5 s |
  | Paladin | 3 | Templar | Radiant | **Sanctuary**: shields itself and every ally next to it |
  | Cleric | 1 | Acolyte | Radiant | **Blessing**: shields the most-hurt ally |
  | Cleric | 2 | Priest | Feyborn | **Mend**: heals the most-hurt ally |
  | Cleric | 3 | High Priest | Hollow | **Death Ward** (passive): once a fight, the first ally that would fall lives, healed |
  | Druid | 1 | Bramblekin | Hollow | **Thorns** (passive): melee attackers take damage every time they hit it |
  | Druid | 2 | Rootcaller | Frostborn | **Entangle**: magic damage, then roots the target for 3 s |
  | Druid | 3 | Grove Keeper | Radiant | **Summon Treant**: grows a treant blocker in the empty cell in front of it |
  | Wizard | 1 | Frostcaller | Frostborn | **Rime Burst** (passive): when an enemy first reaches it, freezes adjacent foes 1.5 s |
  | Wizard | 2 | Stormcaller | Stormborn | **Lightning Bolt**: hits every enemy in its target's lane |
  | Wizard | 3 | Pyromancer | Emberborn | **Fireball**: magic damage to an area around its target |
  | Ranger | 1 | Trapper | Feyborn | **Pinning Shot**: damage, then roots the target for 2 s |
  | Ranger | 2 | Longbow | Radiant | **Volley**: hits every enemy in its target's row (front, middle or back) |
  | Ranger | 3 | Sharpshooter | Stormborn | **Deadeye** (passive): shoots the lowest-HP enemy in range; double damage below 30% HP |
  | Warlock | 1 | Cultist | Emberborn | **Shadow Bolt**: magic damage to its target |
  | Warlock | 2 | Hexer | Feyborn | **Hex**: the target loses half its armor and magic resist for 5 s |
  | Warlock | 3 | Plaguebringer | Hollow | **Blight**: poisons enemies around its target for 4 s; they receive half healing |
  | Barbarian | 1 | Marauder | Emberborn | **Cleave**: physical damage around its target |
  | Barbarian | 2 | Raider | Stormborn | **Flank** (passive): at the start of the fight, charges down the nearest edge lane |
  | Barbarian | 3 | Berserker | Frostborn | **Rage** (passive): below half HP, attacks twice as fast and heals 25% of its damage |
  | Rogue | 1 | Cutpurse | Stormborn | **Pickpocket** (passive): steals 1 gold when it lands a killing blow |
  | Rogue | 2 | Nightblade | Hollow | **Backline Leap**: leaps to the enemy back line and strikes |
  | Rogue | 3 | Backstabber | Feyborn | **Backstab** (passive): double damage on a target that is attacking someone else |

- **Moves pull against each other,** so the best formation changes with the enemy: Guard wants a stacked lane and
  Lightning Bolt punishes one; Sanctuary wants a tight group and Fireball and Cleave punish one; Volley punishes a wide
  wall, the Raider an exposed edge, and divers the back line. Every enemy threat has units that create it and units
  that answer it (dives: Guard, Rime Burst and Thorns; Armored and Warded: Hex; Sustains: Blight; hurt units
  hunted by the Sharpshooter: Death Ward).
- **The class is the shared identity** (traits, the class strip). Units of a class may share one drawing; the card
  carries the difference. No variants that only change stats.
- **Tier rule:** a unit's tier shows in its strength. At the same team size and rank, a team of tier 3 units beats a
  team of tier 1 units, and so does a team of tier 2 units. A tier 3 unit at rank 1 beats a tier 1 unit
  trained with two copies in at least a third of the matchups. No unit wins all its duels at rank 1, so roles and
  formations still decide close fights. The Balance Report editor tool checks these rules in the QA pass (item 72).
- **No limited copy pool:** in single-player there's no one to share a pool with, so the dice odds alone control how
  easy copies are to find.
- **Class rotation:** each run's dice draw from 6 of the 8 classes, picked once for the whole run, so runs push
  different builds (Hearthstone Battlegrounds rotates tribes per lobby the same way). If the rotation leaves a tier
  with no units, that tier's odds move to the next lower tier.
- **Acts:** the run goes on past the Act 1 boss into Acts 2 and 3, wider, not higher.
  - Each later Act adds 8 units, 1 per class, at tiers 1–3 (about 2/3/3, set by each unit's job). New units are
    sidegrades: new moves that create or answer that Act's new threats, never bigger numbers than older units of
    their tier. Nothing leaves: the pool grows 24 → 32 → 40 (18 → 24 → 30 in a 6-class rotation).
  - Each unit carries the first Act it joins in. Every recruit channel (the dice and event offers) draws from the
    current Act's pool.
  - New units join only the rotated classes, and every class keeps all 3 tiers, so the empty-tier rule stays a guard.
  - Owned units keep their ranks through every Act, and class-mate training lets each Act's newcomer be fielded or fed
    to a veteran. The tier rule holds within and across Acts.
  - Party levels and dice odds don't change: level 6 lands around the Act 2 boss, and in Act 3 gold goes to rerolls
    and gear.

### Ranks

All numbers in this section and the next are first numbers, tuned with the Balance Report.

- Every owned unit has a **rank (1–9)** and its own XP, separate from the party XP that raises the party level. The rank
  shows as a number badge on the unit and on its card, with an XP bar on the card.
- **Party progress:** the party needs 2, 4, 6, 8, then 10 XP for each level from 1 to 6. Each won fight grants 2 party
  XP, so a player reaches level 6 after 15 wins without buying XP; buying XP or taking it at an event or camp speeds that up.
- **Fighting:** each won fight a unit is on the board for gives it 3 XP; a lost try gives none.
- **Training:** every unit you claim or get from an event goes on the bench as its own unit. Dragging it onto another
  unit of the same class (any kind) trains that unit: it gains 4 XP plus all the XP the copy has (the XP behind its
  rank and what it earned in fights; a rank 3 copy trains for 15 XP), and the copy is used up. The trained unit keeps
  the higher slot count of the two, and the copy's gear returns to the Armory. The player chooses which unit gets
  trained, and whether to train at all. A die showing a class you own says so on hover ("You own a Ranger: trains it
  for +4 XP"). The trained unit keeps its own promotion branch; one with none takes the copy's branch, but only from a
  unit of the same kind. A copy's branch is lost when the target has one or is another kind.
- **XP to the next rank:** 4 + 3 × (rank − 1), i.e. 4, 7, 10, 13, 16, 19, 22, 25 (116 XP from rank 1 to 9).
- **Power:** each rank adds 25% of the unit's rank-1 HP, attack damage and ability amounts (rank 9 = 3×).
- **Promotions:** rank 4 is a fork and rank 7 a mastery; rank 9 stays a stat-only chase.
  - At rank 4 the unit picks 1 of 2 branches. Each branch reshapes the unit's own move: its target, shape, trigger or
    one extra effect, never its stats. Branch A answers a threat (dives, bunching, Armored, Warded, Sustains, edge
    flanks); branch B leans into one of your own formations (a stacked lane, a tight group, a wide wall, an edge, the
    back line). Neither is strictly better, but each is better than the base move: it never plays the same as the base
    move and never worse, even when its threat or formation isn't there.
  - At rank 7 the chosen branch's move deepens: it still changes how the move plays, not its numbers. There is no
    second pick.
  - A passive stays a passive and an ability an ability. The card still shows one move: the branch's move name and
    line, with a hint tag ("Answers dives", "For a stacked lane").
  - The pick happens during prep, whenever a unit is rank 4 or higher with no branch: a pulsing badge marks it and the
    inspector has a Promote button. Training that crosses rank 4 opens the popup at once ("Later" closes it). A rank-up
    from a fight waits for the next prep, where the next enemy is already shown. Claims and event
    units at rank 4 or higher arrive unpromoted, with the badge only. A unit with no branch fights with its base move:
    the game never picks for the player and never blocks a fight over a pick. Camps hold no picks.
  - A Fallen unit brought back keeps its branch.
  - Enemies don't promote (step 6 may author a branch on an elite or boss placement later). An online snapshot records
    each unit as {unitId, rank, branch, cell, gear}.
  - Leaders and boons bend these rules: the Drillmaster's units promote at rank 3 with their mastery at rank 6, and
    the Retrain boon lets a promoted unit switch branches (see "Leaders and boons").
- **Targets the numbers are tuned to:** a unit fielded and winning from floor 1 is about rank 4 at the Act 1 boss, rank
  6 at the Act 2 boss and rank 7–8 at the end. Rank 9 is a chase: a favourite unit fed several copies.
- **Recruits** (dice claims and event units) start at rank 2 through party level 2, then join one rank above the
  party. This gives a run headroom to replace fallen units without losing its rank progress. Event rewards keep their
  authored rank when it is higher than the catch-up rank. Existing units keep their earned XP and rank.
- **Releasing** a unit frees its spot and returns no gold, since every recruit is free, but gives back its heart cost
  (1–3 hearts by rank, see "Hearts and retries"). Its gear returns to the Armory.

**Promotions table.** Each unit's 2 branches: the rank-4 move, the rank-7 mastery and the hint tag. Amounts are the
base move's until the QA pass.

| Unit (base move) | A: rank 4 | A: rank 7 | B: rank 4 | B: rank 7 |
|---|---|---|---|---|
| Shieldbearer (Guard) | **Sentinel**: takes half the damage aimed at any ally in its back row, wherever it stands. *Answers dives* | **Warden**: the attacker takes the guarded damage back as magic damage | **Bulwark**: guards every ally behind it in its lane, not only the nearest. *For a stacked lane* | **Rampart**: also guards the 2 cells diagonally behind it |
| Stormcaller (Lightning Bolt) | **Lightning Rod**: the first time an enemy comes next to it, its mana fills and it casts at its next action. *Answers dives* | **Overcharge**: this happens for each new enemy that comes next to it, not once a fight | **Storm Lance**: fires down its own lane at any range; you aim it by where you place it. With no enemy in its lane, it fires down its target's lane like the base bolt. *For a set lane* | **Storm Front**: every enemy the bolt hits is also rooted for 1 s |
| Nightblade (Backline Leap) | **Hunt**: leaps onto the enemy healer (a unit whose move heals or shields), else the back line, and poisons it so it receives half healing. *Answers healers* | **Death Mark**: if the target falls, it leaps once more at once | **Shadow Swap**: swaps cells with the back-most enemy, so it lands inside your formation. *For a tight group* | **Ambush**: the swapped enemy is stunned for 1.5 s |
| Crusader (Bash) | **Hold the Line**: the first time an enemy comes next to it, it bashes that enemy at once. *Answers flanks* | **Iron Gate**: this happens for each new enemy that comes next to it, not once a fight | **Earthshaker**: stuns every enemy next to it for 1.5 s instead of one; it still deals no damage. *For a tight group* | **Quake**: stuns every enemy within 2 cells of it |
| Templar (Sanctuary) | **Bastion Line**: shields itself and every ally in its row. *Answers area damage* | **Rally**: also casts at once when an ally falls | **Phalanx**: shields itself and every ally in its lane. *For a stacked lane* | **Retribution**: when a shield it gave breaks, the enemy that broke it is stunned for 1 s |
| Acolyte (Blessing) | **Watchful**: shields 2 allies: the most-hurt ally in your back row and the most-hurt ally anywhere. *Answers dives* | **Guardian Angel**: also casts at once when an enemy first reaches your back row | **Halo**: shields the most-hurt ally and every ally next to it. *For a tight group* | **Vigil**: also casts at once when an ally next to it falls |
| Priest (Mend) | **Circle of Mending**: heals the most-hurt ally and every ally next to it. *Answers area damage* | **Second Wind**: also casts at once when an ally falls | **Lifeline**: heals itself and every ally in its lane. *For a stacked lane* | **Quickening**: every ally it heals also attacks 30% faster for 3 s |
| Rootcaller (Entangle) | **Choke**: goes for the enemy whose move hits an area, at any range, so rooted casters can't walk into range, and roots every enemy next to it too. *Answers area damage* | **Deep Roots**: also casts when the fight starts | **Root Wall**: still damages only its target, but roots every enemy in the target's row. *For a back line* | **Strangleweed**: its damage hits the whole row too |
| Grove Keeper (Summon Treant) | **Sapling Watch**: also grows a treant when the fight starts; stand it in the edge lane. *Answers flanks* | **Briar Treant**: its treants have Thorns | **Guardian Oak**: its treant has Guard, so it guards the ally behind it in its lane. *For a stacked lane* | **Elder Oak**: its treant has Bulwark, so it guards every ally behind it in its lane |
| Cultist (Shadow Bolt) | **Withering Bolt**: also poisons the target; it receives half healing. *Answers healers* | **Soul Harvest**: if the target falls, it casts once more at once | **Blood Rite**: also casts at once when an ally next to it falls. *For a tight group* | **Dark Pact**: the bolt also hits every enemy around the target |
| Hexer (Hex) | **Unravel**: hexes every enemy in the target's lane. *Answers armor* | **Doom**: also casts when the fight starts | **Hex Ward**: also casts at once when an enemy first reaches your back row. *For a back line* | **Witch's Circle**: also hexes every enemy around the target |
| Longbow (Volley) | **Suppressing Fire**: every enemy hit is also rooted for 1 s. *Answers dives* | **Opening Volley**: also casts when the fight starts | **Plunging Fire**: volleys the enemy back row at any range. *For a back line* | **Arrow Storm**: if the target falls, it volleys once more at once |
| Marauder (Cleave) | **Whirlwind**: cleaves every enemy next to itself instead of around its target. *Answers flanks* | **Reaver's Circle**: cleaves every enemy within 2 cells of it | **Reaping Line**: cleaves every enemy in the target's row. *For a wide wall* | **Sunder**: every enemy hit is also hexed |
| Plaguebringer (Blight) | **Pestilence**: blights around the enemy healer, at any range (else the back line). *Answers healers* | **Epidemic**: also casts when the fight starts | **Plague Wind**: poisons every enemy in the target's row. *For a wide wall* | **Contagion**: if the target falls, it casts once more at once |
| Pyromancer (Fireball) | **Flame Ward**: the first time an enemy comes next to it, the fireball bursts around itself. *Answers dives* | **Inferno**: this happens for each new enemy that comes next to it, not once a fight | **Meteor**: fireballs the enemy back line at any range. *For a back line* | **Cinders**: if the target falls, it casts once more at once |
| Trapper (Pinning Shot) | **Tripwire**: also casts at once when an enemy first reaches your back row. *Answers dives* | **Bear Trap**: the target is also stunned for 1 s | **Kill Zone**: shoots down its own lane at any range and roots every enemy in that lane (else its target's lane). *For a set lane* | **Snare Chain**: if the target falls, it casts once more at once |
| Backstabber (Backstab) | **Gutting Strike**: a backstab halves the target's healing for 3 s. *Answers healers* | **Festering Wound**: the healing cut also reaches every enemy next to the target | **Shadow Flank**: Backstab, and at the start of the fight it charges down the nearest edge lane. *For an edge lane* | **Ambush Strike**: its first backstab each fight also stuns the target for 1 s |
| Berserker (Rage) | **Blood Frenzy**: while raging, its attacks ignore half the target's armor. *Answers armor* | **Undying Rage**: once a fight, a blow that would kill it while raging leaves it at 1 HP | **War Cry**: when it starts raging, every ally next to it rages too. *For a tight group* | **Blood Bond**: it also rages for 4 s when an ally next to it falls |
| Bramblekin (Thorns) | **Bramble Hide**: Thorns hit every attacker, ranged attacks and moves included. *Answers area damage* | **Entwine**: the first enemy that hits it each fight is rooted for 1.5 s | **Thicket**: every ally next to it has its Thorns too. *For a tight group* | **Briar Wall**: so does every ally in its row |
| Cutpurse (Pickpocket) | **Snatch**: its first hit each fight empties the target's mana. *Answers healers* | **Light Fingers**: every 3rd hit empties the target's mana | **Gang Up**: also steals 1 gold when an ally next to it lands a killing blow. *For a tight group* | **Den of Thieves**: allies in its row count too |
| Frostcaller (Rime Burst) | **Permafrost**: Rime Burst fires for each new enemy that comes next to it, not once a fight. *Answers dives* | **Shatter**: a frozen enemy takes double damage from the next hit it takes | **Glacial Wall**: the burst freezes every enemy next to any ally in its row. *For a wide wall* | **Hoarfrost**: frozen enemies are rooted for 2 s after the freeze ends |
| High Priest (Death Ward) | **Guardian Spirit**: the ward is kept for the first ally in your back row that would fall. *Answers dives* | **Sanctify**: the saved ally is also shielded | **Martyr's Grace**: every ally next to it is warded once. *For a tight group* | **Retribution Ward**: when a ward saves an ally, every enemy next to that ally is stunned for 1 s |
| Raider (Flank) | **Raid the Camp**: after the charge, it goes for the enemy healer (else the back line). *Answers healers* | **Sack**: the unit it reaches is stunned for 1 s | **Spearhead**: charges down its own lane instead of the nearest edge lane. *For a set lane* | **Trample**: every enemy it passes is stunned for 1 s |
| Sharpshooter (Deadeye) | **Overwatch**: shoots enemies in your back row first, then the lowest-HP enemy in range. *Answers dives* | **Suppress**: its hits on an enemy in your back row also root it for 1 s | **Spotter**: shoots the lowest-HP enemy in its own lane at any range, else the lowest-HP enemy in range. *For a set lane* | **Piercing Shot**: each shot also hits the enemy behind its target in that lane |

### Gear

All numbers are placeholders until the QA pass (item 72).

- **Slots:** every unit has 1–3 untyped slots and starts with 1. A camp's Forge adds 1 slot to one unit, up to 3.
  Slots belong to the unit: they survive its death and revival, and when a unit is trained into a class-mate, the
  trained unit keeps the higher slot count of the two.
- **Every piece fits every unit.** A piece that does nothing on its unit stays allowed, but its line on the card is
  greyed ("No effect: passive move"): Runestone on a move with no amount (Guard, Flank), and Mana Vial, Bloodhorn or
  Mirror of Last Light on a passive.
- **Moving gear:** in prep and on the map, pieces move freely between units, the bench and the Armory, at no cost. A
  piece sells for part of its price. Gear returns to the Armory when its unit dies, is released or is trained away.
  The Armory has no size limit in v1.
- **Where gear comes from:** the shop shows 4 normal pieces each prep (section 4.1); an elite win offers a free pick of 1 of
  3 different higher-end pieces, at least one Masterwork and one ability piece; the merchant sells 2 Masterwork and 2
  ability pieces at their prices; events may give a random normal piece; a Gear face on the Recruit dice
  gives a random normal piece. Higher-end pieces are **Masterwork** copies of the normal pieces (gold frame, bigger
  numbers) or **ability pieces**, which come only from elites and the merchant.
- **Normal pieces (9):** general buffs, following TFT's 9 components with lifesteal in place of the emblem piece.

  | Piece | Buff |
  |---|---|
  | Iron Sword | attack damage |
  | Swift Bow | attack speed |
  | Whetstone | crits come sooner (crits stay every Nth basic attack; a unit that never crits starts to) |
  | Stout Belt | max HP |
  | Iron Mail | armor |
  | Warding Cloak | magic resist |
  | Runestone | move power: a percentage on its move's damage, heal and shield amounts (the numbers rank scales) |
  | Mana Vial | starting mana |
  | Leech Charm | heals for part of all the damage it deals, attacks and moves |

- **Ability pieces (13)** add one trigger and one effect on top of the unit's move and never reshape it (promotions do
  that, item 74). "Its move fires" counts casts and passives alike. After firing, a piece waits 2 s when a cast set it
  off and 5 s when a passive did, so a passive that fires often (Guard, Thorns, Backstab, Deadeye) can't set it off on
  every hit. On a unit whose passive fires once a fight (Rage, Death Ward, Rime Burst, Flank), a "move fires" piece's
  line carries a "Once a fight" tag; it still works.

  | Trigger | Piece | Effect |
  |---|---|---|
  | Its move fires | Stormglass Prism | lightning arcs from its target to the nearest other enemy |
  | Its move fires | Hexbound Tome | its target loses mana |
  | Its move fires | Warden's Sigil | it shields itself |
  | Its move fires | Kinship Band | the nearest ally gains mana |
  | Its move fires | Gale Charm | its target is pushed 1 cell back |
  | Its move fires | Withering Thorn | its target receives half healing for a few seconds (Blight's piece); answers *Sustains* |
  | Its move fires | Sundering Spike | its target loses part of its armor and magic resist for a few seconds (Hex's piece); answers *Armored* and *Warded* |
  | It gains a shield | Emberheart Aegis | adjacent enemies Burn |
  | It lands a kill | Bloodhorn | it gains half its mana |
  | An adjacent ally falls | Gravewarden's Lantern | it gains a shield and mana |
  | First time below half HP | Mirror of Last Light | its mana fills |
  | Start of the fight | War Banner | allies in its lane attack faster for a few seconds |
  | It lands a crit | Mirrorblade | the enemy nearest its target (within 1 cell) also takes 75% of that hit's damage |

- **Mirrorblade:** any crit sets it off, a Rogue's first-attack crit and a Backstab crit included. The extra hit is not
  an attack: it can't crit, gives no mana and sets off no Thorns, Guard or gear. It uses the 2 s gear cooldown.

- **The blacksmith** (a map stop) allows any number of actions per visit:
  - **Combine** two normal pieces (two of the same piece too) into one piece that carries both buffs, for gold. The 9
    normal pieces give 45 named recipes. Masterwork, combined and ability pieces can't be combined.
  - **Sacrifice** any 2 pieces for 1 random normal piece (never a combined one), free.
- **Not in v1:** trait-granting gear (TFT's emblems), and gear that replaces or reshapes a move (the
  `UnitPlacement.AbilityOverride` hook is removed; a placement carries its gear).
- **Saved:** each unit's slots and gear, and the Armory.

### Traits

- Each unit has a class and an origin. A trait counts each different unit on the board once: two Crusaders count as
  one Paladin and one Emberborn. Bench units don't count. No gear grants a trait.
- **Class traits** break at 2 and 3 for the whole run; later Acts' class-mates widen the choice instead (item 76).
- **Origins:** 6 origins of 4 units, each spanning 4 classes, break at 2 and 4. A 6-class run keeps 2–4 units of each
  origin, so the traits panel greys a breakpoint the run's rotation can't reach.

  | Origin | Units | (2) | (4) |
  |---|---|---|---|
  | Radiant | Templar, Acolyte, Longbow, Grove Keeper | each second, allies next to a Radiant unit heal 2% of max HP (never from their own aura) | 4%, and reaches 2 cells |
  | Frostborn | Shieldbearer, Frostcaller, Rootcaller, Berserker | enemies that hit one are Chilled for 3 s (attacks 30% slower) | an enemy Chilled 3 times in a row is frozen for 1.5 s |
  | Emberborn | Crusader, Marauder, Cultist, Pyromancer | attacks and moves set targets Burning (20 a pulse at rank 1) | a Burning enemy that falls bursts, setting its neighbours Burning |
  | Stormborn | Raider, Cutpurse, Stormcaller, Sharpshooter | a 3 s speed burst (attacks and steps 50% faster) at the start of the fight | every 3rd attack, lightning arcs to a second enemy for half its damage (magic) |
  | Feyborn | Backstabber, Trapper, Hexer, Priest | the first hit each would take is ignored | that attacker is Charmed (can't attack or cast) for 2 s |
  | Hollow | Nightblade, Bramblekin, Plaguebringer, High Priest | they heal 5% of max HP whenever any unit falls | below half HP, Hollow units take 25% less damage (a dark veil shows it) |

  Origin numbers are placeholders until the QA balance pass (`Simulation/TraitRules.cs`). Both teams get traits.

  | Class | (2) | (3) |
  |---|---|---|
  | Paladin | Paladins start the fight with a shield of 15% of max HP | the ally on the cell directly behind each Paladin in its lane gets one of 15% of its own max HP |
  | Cleric | a Cleric move's overhealing becomes a shield on the healed ally | the overhealing also heals the next most-hurt ally |
  | Druid | a fallen Druid leaves a thornbush blocker on its cell (40% of the Druid's max HP; it never acts, can be hit and keeps the team in the fight) | the thornbush has Thorns (20 at rank 1) |
  | Wizard | Wizards start the fight with 30 mana | each Wizard cast gives the other Wizards 15 mana |
  | Ranger | hits deal 10% more per cell of distance beyond 1 | +1 range |
  | Warlock | a Warlock's move Curses its enemy target for 4 s (hits on it deal 20% more) | a Cursed unit that falls passes a fresh Curse to its nearest ally |
  | Barbarian | hits deal 10% more per adjacent enemy (up to 3) | hits on them deal 10% less per adjacent enemy (up to 3) |
  | Rogue | the first basic attack on each new target crits | after a killing blow, Stealth for 1.5 s: no enemy targets it (area damage still hits) |

  Class numbers are placeholders until the QA balance pass (`Simulation/TraitRules.cs`). "Hits" are basic attacks and move
  damage, not poison, burns or Thorns. Units grown in a fight (treants, thornbushes) never count toward or get a class.

### Hearts and retries

- **Every fall costs hearts:** each of the player's units that falls in a fight, won or lost, costs hearts by its rank:
  1 heart (ranks 1–3), 2 (ranks 4–6), 3 (ranks 7–9). Summons cost nothing. When the hearts cover every unit that fell,
  they are paid at once and every unit stays, at full HP for the next fight.
- **Hearts short:** the Fallen screen lists the units that fell with their ranks and costs, and the player chooses whom
  to bring back. The rest are let go for good. The screen can't be confirmed while the hearts left could still pay for
  a unit being let go, so hearts are never left unspent. A unit let go returns its gear to the Armory.
- **A loss is a retry:** the party goes back to prep at the same stop and fights it again, at every kind of stop, the
  Act boss included. A lost try gives nothing: no gold, no party or unit XP, no dice rolls and no free gear-shop
  refresh. So no stop can be farmed by losing.
- **The run ends** when a loss leaves no units on the board or the bench.
- **No draws:** a fight nobody wins counts as a loss.
- **Sudden death:** from 30 seconds, once a second, every living unit on both sides loses 2% of its max HP, then 4%,
  6% and so on (at least 1 HP). It skips armor, magic resist and shields, and nothing reacts to it as a hit. A
  60-second cap stays as a safety net.
- **Getting hearts back:** camps (+10 hearts), events, and releasing a unit (its heart cost).
- **Later Acts (not built):** once Acts 2 and 3 exist, beating an Act boss refills the hearts to full.

### The Act map

- **Shape:** 13 floors plus the Act boss, branching like Slay the Spire, generated from the run seed. Each floor has 3–4
  stops, each linked to 1–2 stops on the next floor.
  - Floors 1–3 are fights only, so the player can build a board first.
  - Elites sit on single stops in floors 4–12, never filling a whole floor. The safest path meets 1 elite and the
    riskiest 3–4, so taking on elites is a risk the player chooses. Floors 4–8 draw their elite from the early elite
    pool and floors 9–12 from the late one.
  - Every path can reach at least one merchant in floors 5–10.
  - 1–2 blacksmiths sit on random stops in floors 4–12 (0–2 per map once Acts 2 and 3 exist), so finding one is a
    lucky break, not a plan.
  - Floor 13 is all camps, right before the boss.
  - About half the stops are fights.
- **On screen:** the map is drawn as one continuous realm that the party crosses left to right toward the boss's lair.
  Stops sit loosely along winding roads, so floors never show as rows; the player never sees floor numbers or the word
  "floor" (the top bar shows the stops left to the boss). Floors stay the rules' unit: gold, elite pools and enemy ranks
  still follow them.
- **Managing the party on the map:** between stops the player can change gear (equip, unequip and move pieces between
  units, the bench and the Armory), and train and release units, without waiting for the next prep. The map shows the
  unit list (section 4.1), the bench and the Armory for this. Promotions still wait for prep, where the next enemy is
  shown, and bringing units back stays on the Fallen screen right after a fight.
- **Stop types:**
  - **Fight:** a normal campaign fight, with prep first.
  - **Elite:** a harder fight; a win offers a pick of 1 of 3: higher-end pieces (Masterwork or ability pieces, see
    "Gear"), the main source of higher-end gear, with one card a random special face.
  - **Merchant:** sells higher-end pieces for gold, and 2 random special faces at 6 gold each.
  - **Event:** a short story choice with a trade-off (e.g. spend 2 hearts for a rank 3 unit).
  - **Camp:** a safe stop: restore 10 hearts, take +4 party XP, Carve 2 dice faces into one class, or Forge a new slot
    onto one unit (up to 3).
  - **Blacksmith:** combine two normal pieces for gold, or sacrifice any 2 pieces for a random normal piece, free (see
    "Gear"); Gild a class face of the Recruit dice for 5 gold.
  - **Act boss:** ends each Act. It must be beaten: like every fight, a loss sends the party back to prep for another
    try.
- **Results:** a win pays the floor income plus the +2 bonus and the run moves on; a loss returns to prep at the same
  stop and pays nothing. In both, every unit that fell costs hearts (see "Hearts and retries").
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
  stage. The Balance Report's reference boards use the ranks a typical player has on that floor as well as the unit
  tier points (the sum of a board's unit tiers, where gold prices used to be; the QA pass sets their expected curve,
  item 72).
- **Imperfect board check:** the Balance Report builds 16 seeded random boards per measured floor, claimed at the dice
  odds for the party level, melee in front, at the expected unit tier points and ranks, and fights each in the 5 trial
  formations. On both measured floors they must win at least: early 75%, mid 50%, late 35%, early elites 25%, late
  elites 20%, the boss 20%, with at most 10% draws (the boss 15%).
- **Formation check:** the Balance Report tries each reference board in several formations (front-heavy, back-heavy,
  spread, stacked on one edge). From the mid stage on (mid and late groups, early and late elites), on both measured
  floors, each formation must lose to at least one group at the expected tier points and ranks: the best board of any
  reference archetype, built up to the expected unit tier points, must fail to win in that formation (or in its mirror
  image).
- **Bosses:** designed by hand. Each Act has 2–3 possible bosses, and the run's boss is shown on the map from the
  start. Each boss has a twist that punishes one kind of build.
- **Elite affixes:** elites roll a random affix (e.g. Enraged, Shielded) on top of their group, shown in the preview.
- **Run length:** about 8–9 fights per path, roughly 20–25 minutes for Act 1.

### Saving

- The run saves automatically at every stop and after every fight. The start screen offers New Run and Continue.
- Quitting mid-prep resumes at the start of that prep with the same shop and dice, so reloading can't re-roll them.
  Dice locks aren't saved: the throw comes back unlocked.
- The save records the Act (a save without one is in Act 1). Each Act's map comes from the run's seed and the Act.
- The save records each unit's slots and gear, and the Armory.

### Teaching and unlocks

- **First run:** systems appear one at a time. Units, the dice (with their locks) and training come first; each
  dice combo explains itself with a one-line tip the first time it lands; the gear shop after the first
  fights; each special face kind is explained when the first one is earned; the party level after a couple of floors; promotions at the first rank 4 (the first unit that can promote
  opens the popup by itself); hearts at the first unit that falls, and the Fallen screen the first time the hearts fall short; higher-end gear at the first elite; Forge
  at the first camp; the blacksmith on the first visit; then traits and threats.
- **Later runs:** everything is shown from floor 1.
- **Between runs:** playing and winning unlock new units, items and starting options, like Slay the Spire. Unlocks
  never add permanent power, so online stays fair: nobody's team is stronger just from playing longer.

### Leaders and boons (run variety)

Every random layer gives the player a choice (pick 1 of 3, with a reroll), and fights stay deterministic: randomness
comes before decisions, never inside combat.

- **The run, never the fight:** every leader and boon works on gold, dice, ranks, hearts, gear or the map, never
  inside the simulation. Online snapshots already carry what they produce (ranks, branches, gear), so online battles
  stay fair with nothing extra. Fight-changing ones (e.g. "your Rogues leap twice") wait for team-wide fight
  bonuses, built with the first of them (item 120).
- **Leaders:** after New Run, once the run's 6 classes are known (the pick screen shows them), pick 1 of 3 leaders, with
  no reroll. Each has a passive that bends the run's strategy, and may later get its own gear pool. New leaders are
  unlocked between runs (step 7); until then all 6 are in the pool. (Hearthstone Battlegrounds' heroes and The Bazaar's
  hero item pools are the models.)

  | Leader | Passive | The run it pushes |
  |---|---|---|
  | **Drillmaster** | Units promote at rank 3, and the mastery comes at rank 6 instead of 7 | Early promotions |
  | **Captain** | The run starts with a tier 2 unit at rank 3, picked from 3 offered in the run's classes | Building around one unit from floor 1 |
  | **Banner-Bearer** | The run starts with a free Carve of 3 faces, one on each die, into a class the player picks | Committing to a class |
  | **Twinbinder** | A pair's claim is 2 ranks above the recruit rank instead of 1 | Locking dice and chasing pairs |
  | **Quartermaster** | The gear shop shows 5 pieces, and normal and combined pieces sell for their full price (Masterwork and ability pieces still sell for half, so a shop Masterwork from Masterwork Stock can't be sold for profit) | Swapping gear freely |
  | **Treasurer** | After each won fight, +1 gold for every 10 gold held, up to +3 (the one exception to "no interest in v1") | Saving gold and spending late |

  A spare, for a later swap or unlock: **Hearthkeeper** (the run starts with 40 hearts, and each elite win restores 5).
- **Boons:** three times per run, pick 1 of 3 run-wide boons, with one free reroll per pick. Pick 1 comes after floor 3;
  pick 2 after the first elite win or the end of floor 7, whichever comes first; pick 3 after floor 10. The pick opens
  in a panel on the map. A boon appears at most once per run. Boons change how the run plays rather than only adding
  power; early boons that just snowball a strong start are avoided (lesson from TFT's augments), so pick 1 offers only
  the "any pick" boons.

  | Boon | When | Effect |
  |---|---|---|
  | **Reserves Drill** | Any pick | Bench units gain 2 XP after each won fight |
  | **Mentor** | Any pick | Training gives 8 XP instead of 4, plus the copy's XP as usual |
  | **Field Medic** | Any pick | The first unit to fall in each fight costs no hearts |
  | **Bounty Hunter** | Any pick | Elite wins pay 4 more gold, and their pick shows 4 cards |
  | **Long Rest** | Any pick | Each camp gives 2 of its 4 choices |
  | **Field Forge** | Any pick | Combine two normal pieces during any prep, at the usual price |
  | **Retrain** | Any pick | During prep, a promoted unit may switch to its other branch, free, once per prep |
  | **Quick Study** | Any pick | Party XP costs 3 gold instead of 4 |
  | **Wider Ranks** | Picks 2–3 | +1 unit on the board |
  | **Veteran Recruits** | Picks 2–3 | Recruits join 1 rank higher |
  | **Old Guard** | Picks 2–3 | Units of rank 4 and up cost 1 heart less when they fall |
  | **Masterwork Stock** | Picks 2–3 | Each gear-shop piece has a 1 in 5 chance to be Masterwork, at the normal price |

  All leader and boon numbers are first numbers in the run rules (`Run/RunRules.cs`, like every run number), tuned in
  the QA pass.
- **Dice boons** join the pool in step 5e: Loaded Dice (the first Rethrow each prep is free), Lucky Pairs (a pair also
  pays 2 gold), Steady Hand (a locked die rises one tier each Rethrow it sits through, up to 3), Extra Roll (each prep
  after the first has 4 rolls), Gilded Path (2 class faces of the player's choice become Gilded) and Fortune (Gold
  faces pay 7). The full rules are items 109–114 (v4.13).
- **Saved:** the leader, the boons taken, and an open pick with its cards and whether its reroll was used, so a reload
  can't re-roll a pick.
- **Power budget:** gear and slots, boons, elite rewards, promotions, dice combos and special faces are
  counted together when tuning enemy
  difficulty, so stacked power sources don't outgrow the enemies (lesson from TFT's Inkborn set).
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
  The scenario and dialog texts below still mention stars and the old gear tiers; they are reworded when online
  battles are built.
- $\text{GearPower}_u$: sum of the scores of its 1–3 equipped pieces (normal, Masterwork, combined and ability pieces)
- $\text{SynergyMod}_u$: 1.00 to 1.20 based on active class / origin traits on the board
- Promotions add no term in v1. AI rivals (step 8) pick branches by a fixed rule.

### Team TPV

$$\text{TeamTPV} = \sum_{u \in \text{ActiveBoard}} \text{UnitPower}(u) + (\text{ActiveUnitCount} \times 15)$$

Bench units and gear in the Armory don't count.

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

### Scenario C: gear in a run

Gear adds a trigger-plus-effect on top of a unit's move; it never replaces or reshapes the move (promotions do that,
v4.6, item 74). The pieces are in "Gear" (section 1).

- **Forge:** at the first camp the player forges a second slot onto their Templar.
- **Elite pick:** an elite win on floor 6 offers a Masterwork Stout Belt, Emberheart Aegis and Hexbound Tome. The
  player takes the Aegis for the Templar: whenever it gains a shield, adjacent enemies Burn. Sanctuary shields it, and
  with two Paladins on the board (Paladin (2): start the fight with a shield) the first enemies to reach it burn from
  the opening second.
- **Blacksmith:** the Templar holds the Aegis and an Iron Mail, and the shop offers a second Iron Mail. At a blacksmith
  two floors later the player combines the two Iron Mails into one piece with both buffs, so both slots keep working.
- **On the map:** after the floor 8 fight the player releases a spare bench unit for a heart back and moves a spare
  Leech Charm onto the Berserker before picking the path to the next elite.

## 4. UI and screen designs

### 4.1 Prep and combat screen (Prep / Battle)

```
+-----------------------------------------------------------------------------+
| TOP BAR: [Act 1 • Floor 5] [Gold: 28g] [Hearts: 30] [Party Lv.3: 4/5]       |
|          [Online Battle v] (Anytime: Progress Match | Friend Invite)        |
|          [Speed: 1x | 2x | 4x]  BATTLE: [Swift][Calm] [Rethrow 2g][FIGHT]   |
+------------------+---------------------------------------+------------------+
| LEFT: TRAITS     | CENTER: 7x6 GRID (LANE 0 AT THE TOP)  | RIGHT: UNIT LIST |
| Paladin    2/3   |    YOUR TEAM       |    ENEMY TEAM    | (board units)    |
| Radiant    2/4   | Back  Mid  Front   |  Front  Mid Back | R3 Templar       |
| Frostborn  1/2   | [  ]  [  ]  [  ]   |  [  ]  [  ] [  ] |  [*][*]          |
|                  | [  ]  [  ]  [  ]   |  [  ]  [  ] [  ] | R2 Priest        |
| Hover a trait:   | [  ]  [  ]  [  ]   |  [  ]  [  ] [  ] |  [*]             |
| who counts and   | [  ]  [  ]  [  ]   |  [  ]  [  ] [  ] |                  |
| what each        | [  ]  [  ]  [  ]   |  [  ]  [  ] [  ] |                  |
| breakpoint does  | [  ]  [  ]  [  ]   |  [  ]  [  ] [  ] | Hover a row: the |
|                  | [  ]  [  ]  [  ]   |  [  ]  [  ] [  ] | unit card shows  |
|                  |            Clash / Midline            | over the list    |
+------------------+---------------------------------------+------------------+
| BENCH (8 slots)                    | ARMORY (unequipped gear)               |
+------------------------------------+----------------------------------------+
| DICE: [3 dice] [Rethrow 2g] [Pass] | SHOP: [4 gear cards] [Reroll 2g]       |
|       [lock][lock][lock]           |       [Freeze] [XP 4g]                 |
+------------------------------------+----------------------------------------+
```

- **One screen:** prep and combat share this screen. During prep, the enemy half shows the team you'll fight next.
  On FIGHT, units fight where they were placed; afterwards they return to their prep spots.
- **Party level** sets the board size (Party Lv.3: 4/5 means 4 units placed out of 5) and the dice odds. The XP
  button gives 4 XP for 4 gold, and every won fight gives 2 XP.

  | Party level | Board size | XP to next level | Dice odds: tier 1 / 2 / 3 |
  |---|---|---|---|
  | 1 | 3 | 2 | 100 / 0 / 0 % |
  | 2 | 4 | 4 | 75 / 25 / 0 % |
  | 3 | 5 | 6 | 55 / 35 / 10 % |
  | 4 | 6 | 8 | 55 / 35 / 10 % |
  | 5 | 7 | 10 | 55 / 35 / 10 % |
  | 6 | 8 | max | 40 / 40 / 20 % |

- **First-target preview:** hovering any unit (yours or the enemy's) draws a line to the unit it will attack first.
  While dragging, the line updates for the cell under the cursor. A "Show targets" toggle draws every unit's line.
  Only the first target is shown, never the rest of the fight, so placement stays a decision rather than trial and
  error.
- **Move preview (item 119):** hovering or dragging a unit (yours or the enemy's) also tints the cells its move covers
  from where it stands: a Guard's guarded cells, a lane or row move's line, an area move's cells around its first
  target, a back-row trigger's back row, a charge's path. While dragging, the tint follows the cell under the cursor.
  Enemy shapes use the enemy's colour, so the player sees which of their cells an enemy Lightning Bolt, Volley or
  Raider charge reaches. Like the target line, it shows only the shape from the current positions, never how the
  fight moves. The tint follows the unit's promotion branch (Storm Lance shows its own lane, Bulwark every cell behind
  it).
- **Gear shop:** 4 normal pieces, Reroll (2g), Freeze (keeps this shop through the next refresh) and XP (4g). The shop
  refreshes for free after each won fight unless frozen; rerolling clears the freeze. A piece costs its price and sells
  for part of it.
- **Dice:** the 3 Recruit dice, a lock under each, with Rethrow (2g) and Pass (see "Recruiting by dice"). The bench
  holds 8 units; the Armory holds unequipped gear.
- **The throw (item 90):** the dice land one after another (about 0.15s apart), and the last one tumbles about 0.35s
  longer when it can complete a combo. A combo makes the matching dice glow, links them with a line, and shows a
  "Pair!" or "Triple!" callout with a chime (one note for a pair, two rising notes for a triple). A triple flips the
  units to their higher tier with a burst, an 0.08s hit-stop and a small shake, and a claimed combo unit shows
  "+1 rank" as it flies to the bench. A click during the tumble settles every die; a throw takes about 0.7s at most
  plus the teaser. New sounds: the lock click, the pair chime and the triple jingle (`Temp_` until real ones). All
  timings sit on `DiceFeedbackSettings`.
- **Special faces** look different from class faces at a glance: Gilded faces have a gold frame, Wild a star, Gold a
  coin pile, Gear a crate and Echo the owned unit's portrait in a ring.
- **Unit list:** on the right of prep and the map, one row per board unit: its rank and its 1–3 gear slots. Hovering
  a row shows the unit card over the list. Rows take dropped gear and training copies, so on the map the list is where
  gear and training happen.
- **Traits panel:** each active trait with its count and next breakpoint; hovering one shows which units count and
  what each breakpoint does. A breakpoint this run's class rotation can't reach is greyed.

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
  hit-stop on heavy hits. The attack and cast animations start a short lead ahead of the moment and peak on it: the
  bow is released as the shot leaves, the blow lands as the hit lands, then the clip follows through. Bow units shoot
  their own arrows, which leave from the hand and point at their target. A fast attacker's swings run back to back without flashing
  idle in between. A character dies by its own death clip: it falls, then its ghost rises and fades.
- **Facing:** units are drawn facing right; the enemy side shows them mirrored.
- **Above-unit cluster in fights:** segmented HP bar (every 250 HP), mana bar and a rank number badge.
- **Unit card:** rank, an XP bar, its class and origin, the unit's move in one line, and a line per gear piece
  (greyed when the piece does nothing on that unit).
- **Fallen screen:** after a fight whose fallen units cost more hearts than are left, lists them with their ranks and
  the hearts each costs. Here the player chooses whom to bring back; the rest are let go.
- **Gear pips:** 1–3 tiny slot pips, filled when a piece sits in the slot, show in prep, on the map and on hover only,
  so fights stay readable.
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
      BattleEngine.cs        # fixed-timestep (20 ticks/s) combat loop, targeting, movement, abilities, sudden death, events
      DamageCalculator.cs    # armor / magic resist mitigation, deterministic crits
      AbilitySystem.cs       # base abilities, promotion forms and gear effects
      PowerCalculator.cs     # UnitPower and TeamTPV (AI rivals and friend warning only)
      SnapshotService.cs     # serialize / deserialize team snapshots and friend invite codes
      Matchmaker.cs          # progress-based queue matching + friend imbalance check
    Run/                     # plain C#, no UnityEngine (own asmdef): recruit dice, the gear shop, gold, party level,
                             # ranks and training, gear slots and the Armory, bench and board, the dungeon map and the
                             # blacksmith, hearts and retries
    Data/                    # ScriptableObject definitions: classes, origins, units, items, traits, enemy groups
    Game/                    # map, prep and battle playback components, VFX
    UI/                      # unit inspector, online battle modal, imbalance warning
  Scenes/                    # Map, and Battle (prep and combat share one screen)
  Tests/EditMode/            # determinism, ranks, TPV, matchmaking
```

## 6. Build order

Steps 1 to 5.9, 5b, 5c, 5d.1, 5d.2 A and 5e are built; 5d.2 B is in progress. 5f is held back.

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
5. **Gear and traits** (v4.7, items 78–85), built in 10 hand-offs on Sonnet 5.5 high, in this order, each started with
   its own yes. Each adds its player-facing text to `Text.csv`; numbers are placeholders on settings assets with
   tooltips, and balance tests stay `[Explicit]` (item 72). The files are where each starts; its brief names the lines.
   Then a play-check with the user.
   - **5.1 Recruit by dice only:** the Shop mode, the mode pick and unit cards go; the 35% gold rule ends
     (`RunRules.DICE_GOLD_PERCENT`); units release for 0; tiers replace gold costs; the odds table becomes the dice
     odds; the Balance Report switches to dice odds and tier points. Elite and merchant units stay until 5.4. Files:
     `Run/RunRules.cs`, `RunMode.cs`, `Shop.cs`, `ShopRoller.cs`, `PrepState.cs`, `CatalogEntry.cs`, `ClassRotation.cs`,
     `Run/Balance/`, `Game/ShopView.cs`, `DiceTrayView.cs`, `Game/Run/StartScreen.cs`. Tests: the shop, buying,
     selling, dice and economy tests updated.
   - **5.2 Gear engine:** gear data (normal, Masterwork, combined, ability), the 9 stats with the new move power,
     lifesteal and starting mana, `UnitPlacement` carrying its gear, the `AbilityOverride` hook removed. Files:
     `Simulation/TeamSetup.cs`, `UnitDefinition.cs`, `BattleUnit.cs`, `BattleEngine.cs`, `DamageCalculator.cs`,
     `AbilitySystem.cs`, `Game/HypotheticalPlacement.cs`, a gear asset in `Data/`. Tests: one per stat.
   - **5.3 Ability pieces:** the 6 triggers, the gear cooldown and the 12 pieces, with new engine pieces (mana drain,
     push, arc, Burning, a lane attack-speed buff) and Blight's and Hex's pieces reused. Files: `AbilityTrigger.cs`,
     `CastTriggers.cs`, `AbilityRider.cs`, `StatusEffects.cs`, `StatusKind.cs`, `PendingEffects.cs`. Tests: one per
     piece and trigger.
   - **5.4 Gear in the run:** slots 1–3, the Armory, the 4-card gear shop, elite picks and merchant stock of higher-end
     gear, the camp Forge (the camp gear upgrade dropped), the death, release and training rules, selling, the save.
     Files: `Run/OwnedUnit.cs`, `PrepState.cs`, `Shop.cs`, `OfferRoller.cs`, `RunState.cs`, `RunSaveData.cs`,
     `PrepSaveData.cs`, `PrepSaveReader.cs`, `PrepSaveWriter.cs`, `Game/Run/CampPanel.cs`, `OfferPanel.cs`. Tests:
     Run tests for each rule and the save.
   - **5.5 Blacksmith stop:** 1–2 per map on floors 4–12, Combine (gold) by the 45 recipes, Sacrifice (free), its stop
     screen; it drafts the 45 names for the user to rename at the play-check. Files: `StopType.cs`,
     `StopTypePlanner.cs`, `MapChecker.cs`, `StopContentAssigner.cs`, a panel beside `Game/Run/OfferPanel.cs`. Tests:
     placement, recipes and sacrifice.
   - **5.6 Prep gear UI:** the Armory strip, dragging pieces onto units and the bench, 1–3 pips, the card's gear lines
     (greyed when useless), gear shop cards, and 3-channel juice (sight, sound, motion) for buying, equipping and
     combining. Files: `Game/ShopView.cs`, `SlotViews.cs`, `UnitInspector.cs`, `UnitDragger.cs`, `PrepScreen.cs`,
     `PrepFeedback.cs`, the Battle scene.
   - **5.7 Unit list and the map:** the right-side unit list on prep and the map; on the map, gear, training
     and releasing with the bench and Armory strips. Files: `Game/Run/MapScene.cs`, `MapView.cs`, `ArmyStrip.cs`,
     `HeartsView.cs`, `PrepScreen.cs`, the Map and Battle scenes. Tests: Run tests for the map-side actions.
   - **5.8 A Traits engine, origins:** origins on the 24 units, counting each unit once, and the 6 origins with
     new engine pieces (Chill, Charm, ignore-a-hit, speed burst; Burning and arc from 5.3). Files: `Simulation/TraitRules.cs`,
     `TraitCounts.cs`, one small class per origin, `UnitDefinition.cs`, `Game/UnitAsset.cs`, the 24 unit assets. Tests:
     one per origin and breakpoint, and counting.
   - **5.8 B Traits engine, classes:** the 8 class traits with Curse, the thornbush (with a `Temp_Thornbush` look) and
     untargetable. Files: class rules beside the origin classes, `TraitCounts.cs` (class counts are there already). Tests:
     one per class and breakpoint.
   - **5.9 Traits UI:** the traits panel (counts, breakpoints, hover detail, greyed unreachable breakpoints) and the
     card's class and origin. Files: `Game/ClassBand.cs`, `ClassText.cs`, `UnitInspector.cs`, the Battle scene.
5b. **Leaders and boons** (v4.11, items 96–100), in 2 hand-offs on Sonnet 5.5 high, each started with its own yes:
   - **5b.1 Rules:** leader and boon data, the 6 leader and 12 boon effects, the seeded offers and the pick timing, the
     save, and the names and lines in `Text.csv`. Tests: one per effect, the timing (with and without an elite win),
     picks 2–3 only, no repeats, and the save.
   - **5b.2 Screens and feel:** the leader pick screen after New Run, the boon panel on the map, the leader and boon
     icons with hover detail in the top bar, `Temp_` portraits and icons, and 3-channel feedback (sight, sound,
     motion) for picking. It also gives the 3 boons whose rules have no screen their UI: a Forge button in prep
     (Field Forge: pick two pieces, then Combine at the usual price), a Retrain button on the unit card in prep
     (Retrain), and the camp's second choice (Long Rest: the taken choice greyed, the choices left, and Leave). Then a
     play-check with the user.
5c. **Dice that pay** (v4.9, items 88–90), in 2 hand-offs on Sonnet 5.5 high, each started with its own yes:
   - **5c.1 Rules:** Hold, pairs and triples (a triple's tier is set after all three faces are rolled, so seeded dice
     tests may change), the locks in the tray and the one-line combo tips in `Text.csv`. Files: `Run/DiceTray.cs`,
     `DiceRoller.cs`, `RunRules.cs`, `PrepState.cs`, `Game/DiceTrayView.cs`. Tests: locks, Rethrow with locks, pair
     and triple claims, a triple keeping the roll.
   - **5c.2 Feel:** the throw of item 90 on `Game/DiceFeedback.cs` and its settings, with the three new sounds. Then a
     play-check with the user.
5d. **Special faces** (v4.10 and v4.12, items 91–92 and 101–108), in 3 hand-offs on Sonnet 5.5 high, each started
    with its own yes:
   - **5d.1 Rules:** the 5 face kinds, their claims, pairs and triples, the 2-per-die limit, the sources (elite card,
     merchant, Gild, an event effect), placing a face and the open Gear pick as run rules, faces in the save, and the
     names and lines in `Text.csv`. Face cards sit in their own list beside the gear offers, so the screens don't change
     yet. Files: `Run/RecruitDie.cs`, `DiceTray.cs`, `DiceRoller.cs`, `PrepState.cs`, `RunState.cs`, `OfferRoller.cs`,
     `BlacksmithRules.cs`, `EventEffect.cs`, the prep save. Tests: each kind, pairs and triples, Wild matching, the
     limit, each source and the save.
   - **5d.2 Screens and feel**, in 2 hand-offs:
     - **5d.2 A Screens:** the tray showing faces, the face placer (a view of its own that shares the carve grid) for
       face cards, events, Gilded Path and Gild, face cards at the elite and the merchant, the Gild button, the
       Gear-pair pick popup in prep, `Temp_` face art and the text.
     - **5d.2 B Feel:** the claim effects (coins to the gold counter, the crate and its piece to the Armory, the Echo
       ring, the Wild star flash), the placing stamp and the popup's entrance, with existing sounds only. Then a
       play-check with the user.
5e. **Dice boons** (v4.10 and v4.13, items 93 and 109–114), in 1 hand-off after 5b: the 6 dice boons in the boon pool,
    with tests. Gilded Path's placing uses the face placer of 5d.2 A.
5f. **Battle dice:** held back (v4.14, item 120). The team-wide fight bonuses in the simulation (`TeamSetup`,
    `BattleEngine`) get built with the first leader or boon that changes fights.
5g. **QA review changes** (v4.14, items 115–119), in 2 hand-offs on Sonnet 5.5 high, each started with its own yes:
   - **5g.1 Rules:** Quickening replaces Overflow (Priest rank 7 B) and Cleric (2) loses its exception; Hollow (4)
     becomes 25% less damage below half HP; the 5 s (passive) and 2 s (cast) wait on "its move fires" pieces, with the
     "Once a fight" tag; Mirrorblade, the 13th piece, with the 7th trigger "It lands a crit". Names and lines in
     `Text.csv`. Tests: Quickening, Hollow (4), both waits, the trigger and Mirrorblade's splash.
   - **5g.2 Move preview:** hovering or dragging a unit tints the cells its move covers from that cell, for both
     teams, with the existing cell tints.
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
