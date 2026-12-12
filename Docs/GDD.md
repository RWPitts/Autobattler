# Game Design Document: Shattered Realms (v6.0)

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

**v5.0** (decided 2026-12-07: a 9-Act run built on one set of dice, levels and three promotion picks; section 1
rewritten)

121. **9 Acts:** the run is 9 Acts, each a map of 10 floors plus its boss (a path visits 10 stops, about 6 of them
     fights). An Act takes about 25 minutes, so a run is about 4 hours, played over several sittings; the autosave
     already allows it. Act 1 is built; Acts 2–9 are future maps.
122. **Small boards that grow:** both sides field 3 units in Act 1, growing with the Act to 7 in Act 9 (3, 4, 4, 5, 5,
     6, 6, 7, 7). Elites and bosses field 1 more than the player (was up to 2). Full boards from Act 1 would make every
     later Act play the same; boards that grow, with one new thing each Act, keep the Acts apart (TFT and Battlegrounds
     also start at 1–2 units).
123. **Party level goes:** the Act sets the board size and the dice odds, so party level, party XP and the XP button
     go.
124. **Levels replace ranks:** levels 1–27 with no cap. The next level costs 5 × the current level (a shape; the
     numbers come in QA), and each level adds 10% of the level-1 HP, damage and move amounts (level 27 = 3.6×).
125. **XP is scarce, not capped:** XP comes from the dice (training by a matching class face, Training faces), a little
     from each won fight for units on the board, camps and events, never from gold. Training gives a flat amount plus
     the XP the copy earned in fights, not the XP behind its level: copies that carried their rank's XP let every unit
     reach rank 9 in Act 1. XP gains grow with a per-Act scale, so a team that spreads its XP averages about level
     3 × Act at each boss.
126. **Focusing costs the team:** a player may raise one unit far above the rest. Enemies follow a spread team's level,
     so the others fall behind, and a high-level unit costs more hearts when it falls. A level cap per Act was turned
     down because it limits choice.
127. **Recruits keep up:** claims, Echo copies and event units join at the Act's starting level (3 × Act − 2: 1, 4,
     7 … 25), and a pair or triple claim 1 level higher, so each Act's new units can be fielded.
128. **Three promotion picks:** level 5 picks branch A or B (the 48 branches as they are); level 14 picks 1 of 2
     upgrades for that branch (its mastery or a new one: 48 new); level 20 picks 1 of 2 capstones of its class (16 in
     all). Each changes how the unit plays, never only its numbers. Class capstones are shared by every unit of the
     class, so later Acts' units get theirs with nothing new.
129. **Gear slots open by level:** the 2nd at level 8 and the 3rd at level 17; a camp's Forge opens a unit's next slot
     early.
130. **Unlocks sit in the middle of an Act** for a spread team: level 5 (Act 2), 8 (Act 3), 14 (Act 5), 17 (Act 6) and
     20 (Act 7). A focused unit gets there sooner, which is its reward.
131. **3 dice with a random, weak start:** each die starts with 5 different class faces drawn at random from the run's
     6 classes, and 1 basic face (Gold, Gear or Training). Gilded, Wild and Echo are earned, never on the starting
     dice. The dice count stays one number, as it may change.
132. **Rethrow costs more each time:** 2 gold, then 3, 4 … in the same prep, back to 2 in the next. Chasing a triple
     with held dice stays possible but costs more each try.
133. **Prep keeps one claim per roll** (7 rolls in the first prep, 3 later). Other roll models may be tried later.
134. **The Training face:** a basic face; claimed, it trains a unit the player owns (the player picks which) for the
     Training XP. Big Training is its earned version.
135. **Earned faces and spare faces:** earned faces (a class face of the player's choice, Gilded, Wild, Echo, Big
     Training) go to the spare faces. Camps give a class face of the player's choice (replacing Carve), elites one face
     card, the merchant sells faces, events may give one, and each Act boss win offers a pick of 1 of 3 strong faces.
     About 1–2 come per Act, so by Act 9 most of the 18 faces are the player's own.
136. **Faces move freely, like gear:** on the map, placing a face sends the face it replaces to the spares, so nothing
     is lost and the dice can be retuned before a known enemy. Only earned faces exist, so supply is the only limit.
137. **The party menu on the map:** one menu with two tabs, Units & Gear (equip, train and release, as on the map
     today) and Dice (the 3 dice laid flat and the spare faces).
138. **The Dice Tray:** the dice are thrown into a wooden tray on the left of the prep screen, bounce off its walls,
     tumble and settle; the traits panel moves to a strip above the grid. The seed still decides the result first.
139. **The gear shop stays, to make up for bad rolls:** 3 cards (was 4), a normal piece 5 gold (was 3), a reroll 3
     (was 2), Freeze kept.
140. **Fight-bonus faces come later:** earned faces such as Bulwark, Focus and Haste give a bonus for the next fight
     when claimed, so the Battle dice return inside the one set of dice. They are built after the core works (step
     5f), with the team-wide fight bonuses.
141. **Enemies grow with the Act:** normal groups field the player's board size at a spread team's level (never more
     than 2 above). Acts 1–3: one threat, base moves. Acts 4–6: some groups carry two threats, and elites and bosses
     have their level-5 branch. Acts 7–9: elites and bosses also have their level-14 upgrade, and bosses a capstone. No
     enemy gear for now.
142. **Groups grow from threat cores:** each threat has hand-made cores of 2–3 monsters; rules fill each group to its
     size and set its levels for the Act. Elites and bosses stay fully hand-made. That is about 30–40 cores and 18–27
     bosses instead of about 180 groups; the Balance Report checks generated groups like hand-made ones.
143. **New units join in Acts 4 and 7:** 8 each, 1 per class (24 → 32 → 40). Origin (4) comes into reach in Act 4,
     when boards hold 5.
144. **Hearts by level:** a fall costs 1 heart (levels 1–9), 2 (10–18) or 3 (19–27). Each Act boss win refills the
     hearts.
145. **Camps:** restore 10 hearts, XP for one unit, a class face of the player's choice, or Forge a unit's next gear
     slot early.
146. **Leaders for levels:** the Drillmaster's picks come 2 levels early (3, 12, 18); the Captain's unit starts at
     level 3; the Banner-Bearer starts with 3 spare class faces of a class the player picks; the Twinbinder's pair
     claims are 2 levels above the starting level; the Quartermaster's shop shows 4; the Treasurer is unchanged.
147. **One boon pick per Act:** 9 a run, halfway through each Act (after floor 5), so it doesn't land with the boss's
     face pick. Quick Study goes; Veteran Recruits, Old Guard, Mentor, Retrain and Gilded Path are reworded for levels
     and spare faces. About 9 new boons bring the pool to about 27, so runs still differ.
148. **First, a small-board test:** before the rest is built, Act 1 plays 3 units per side (elites and the boss 4) on
     today's 7-lane grid, to feel whether a small board is open and tactical or empty. If it feels empty, the next
     option is a field that widens with the Act.

**v5.1** (2026-12-10: the opening tutorial, built ahead of step 7)

149. **The opening tutorial:** a new player's first run opens with two scripted fights that teach recruiting, placing
     and positioning through the normal prep controls, with a Skip button. It runs once per player. Details in
     section 1, "Teaching and unlocks".

**v5.2** (2026-12-10: the 16 class capstones and the 48 second upgrades, designed for steps 5j.3 and 5j.2)

150. **The class capstones:** each class has 2 level-20 capstones that pull different ways, each working for every
     unit of the class, passives included: Paladin Last Stand and Challenge, Cleric Hallowed Ground and Martyrdom,
     Druid Wild Growth and Regrowth, Wizard Twin Cast and Blink, Ranger Eagle Eye and Snares, Warlock Dominate and
     Curse Link, Barbarian Bloodlust and Rampage, Rogue Shadow Step and Assassin's Edge. Lines and engine pieces in
     section 1, "Promotions".
151. **The second upgrades:** each of the 48 branches gets a second level-14 upgrade beside its mastery, taking the
     branch another way (a new effect, never a number). Mostly existing effects; the new engine pieces are immunity to
     stuns and roots (shared with Hallowed Ground), cleanse, pull, execute, a mana block, overhealing as damage and a
     short "can't drop below 1 HP" window. The second upgrades table is in section 1, "Promotions".

**v5.3** (2026-12-11: the dice rework's open details, settled for step 5k)

152. **Dice rework details:** a Training face is claimed by dragging its die onto a unit the player owns (with none
     owned it can only be passed); a Training pair or triple's half-again XP rounds down; Mentor doubles Training faces
     too; random earned faces (elite cards, the merchant) are Gilded, Wild, Echo or Big Training, equally likely, so
     Gold and Gear are starting faces only and the plain class face stays the camp's; the Act boss's face pick is built
     with Act 2 (step 6b), since today the Act 1 boss ends the run; an event's face is Wild, Echo or Big Training,
     since an event has no class pick.

**v5.4** (2026-12-11: the party menu's details, settled for step 5l)

153. **Party menu details:** the menu is a tab bar on the map (Units & Gear, Dice), Units & Gear open by default and
     unchanged from today's map party; the Dice tab dims the map (no stop can be picked while it is open; clicking the
     dimmed map or Esc returns to Units & Gear) and shows the 3 dice as unfolded die nets with the spare faces below;
     faces are dragged between spares and dice and between any two die faces (within a die or across dice), every move
     a swap, within the Gold and Gear limit of each die; the Dice tab shows a badge with the spare faces earned since
     it was last opened (not saved).

**v5.5** (2026-12-11: the Dice Tray's layout, settled for step 5m)

154. **Dice Tray details:** the wooden tray fills the empty left of prep (x 24-612, y 160-620 on 1920x1080); the dice
     shrink to 140 px and rest at spread-out spots (one of about 4 hand-placed patterns with a little random offset and
     tilt, never overlapping); under the tray sit the 3 Hold tags in a row (each in its die's class colour; a held die
     also shows a lock badge), the rolls-left pips, Rethrow and Pass; the leader and boons move to the top of the left
     column. The traits strip is one row of chips above the grid (x 640-1510, y 94-148): swatch, name, count and next
     breakpoint; names shorten with "..." when the chips don't fit, and hovering a chip shows the full popup under it.
     To make room the threat box drops 56 px, "Your team" and "Enemy team" go under the grid, "Show targets" goes
     right of the grid under the threat box, and the bottom row keeps only the gear shop with Reroll and Freeze,
     centred. In the throw, each free die flies in high from the tray's top-right edge (drawn bigger, its shadow further
     away), bounces off the walls 1-3 times as it slows, and settles on its rest spot; each bounce clacks and puffs
     dust.

**v5.6** (2026-12-11: the fight camera)

155. **Fight camera:** the fight no longer leaves most of the screen empty: the camera eases in on the board when the
     fight starts and back out when prep returns (see 4.1).

**v6.0** (2026-12-11: the roster pivot)

156. **One unit per class, three waves, no tiers:** tiers are removed. Each class has 1 unit in Acts 1–3, and Acts 4 and
     7 each add 1 more per class, so the roster is 8 → 16 → 24 units (6 → 12 → 18 in a 6-class rotation). The 16 new
     units planned for Acts 4 and 7 are dropped: the 16 existing units fill those waves. Act 1 ("Set X") is the
     Shieldbearer (Frostborn), Pyromancer (Emberborn), Rootcaller (Frostborn), Marauder (Emberborn), Priest (Feyborn),
     Hexer (Feyborn), Cutpurse (Stormborn) and Sharpshooter (Stormborn): four clean origin pairs. Act 4 adds the Crusader
     (Emberborn), Acolyte (Radiant), Bramblekin (Hollow), Frostcaller (Frostborn), Berserker (Frostborn), Cultist
     (Emberborn), Backstabber (Feyborn) and Trapper (Feyborn), so Frostborn, Emberborn and Feyborn reach all 4 units as the
     board reaches 5. Act 7 adds the Templar (Radiant), High Priest (Hollow), Grove Keeper (Radiant), Stormcaller
     (Stormborn), Raider (Stormborn), Plaguebringer (Hollow), Nightblade (Hollow) and Longbow (Radiant), completing
     Stormborn, Radiant and Hollow. The units table's Tier column becomes First Act. Base stats sit in one power band
     and later units are sidegrades, never bigger numbers; the tier rule is rewritten (at the same level no unit is
     stronger overall, and none wins all its duels at level 1), checked by the Balance Report in QA (item 72). The class
     rotation stays fully random (6 of 8); dropping 2 classes breaks at most 2 of Act 1's 4 origin pairs, so every run
     keeps at least 2 intact, enough for boards of 3 and 4. More units later (between-run unlocks or a further unit per
     class) is open, not decided.
157. **Class traits become class rules:** each class's former (2) effect is now an always-on rule on every unit of the
     class, shown on its card; enemies of that class have it too. The former (3) effect becomes the rule's level-11
     upgrade. Origins are the only combo layer: their table and breakpoints (2) and (4) are unchanged and still count each
     different unit once. The class breakpoints go, and so do "Two traits per unit" and the class count on the traits
     strip, which shows origins only. The Traits section is rewritten, with "Small boards first" speaking of origins
     (origin (2) pairs in Act 1; (4) from Act 4 for Frostborn, Emberborn and Feyborn, and in Act 7 for Stormborn, Radiant
     and Hollow). The Wizard's former (3) is reworded to work alone: each cast gives the nearest ally with a mana bar
     (any class) 15 mana. The numbers stay placeholders in `Simulation/TraitRules.cs` and are retuned in QA, since they were set for two units.
158. **The dice without tiers:** the Act table's dice odds column and its sentence go. A class face shows its class's unit
     from the current Act's pool (Acts 1–3: the one unit; from Act 4 a random unit of the class, which Hold and Rethrow
     let the player chase), so most later claims are copies used for training. Every bonus has two forms: bonus levels
     when the claim is fielded, or a training bonus when it is used to train (its starting level still adds nothing).
     A pair is +1 level or +50% training; a triple is +2 levels or +100% training and still doesn't use up the roll;
     Gilded [class] is +2 levels or +100% training XP and shows its class's unit (no "one tier higher"). Gilded stacks
     with a pair or triple, levels adding and training bonuses adding (a Gilded triple: +4 levels, or ×3 training XP).
     Training and Big Training, Wild, Echo, Gold and Gear faces are unchanged. "Tier 3 stays 3" and "Gilded and a
     triple stack: +1 tier" go.
159. **Run rules without tiers:** Steady Hand: a locked die gains +1 level per Rethrow it sits through, up to +2 (as a
     training copy, +50% training XP per level). Captain: the run starts with a unit at level 3, picked from 6 offered, one
     unit of each of the run's 6 classes from the Act's pool. Twinbinder follows the pair's two forms. The Balance Report's reference boards use levels
     only, with no unit tier points: the difficulty bands, the imperfect board check (boards are claimed from the Act's
     pool) and the formation check. Team Power Value never used tiers: its per-unit power stays level, gear and the
     unit's base. The first prep's 7 rolls are kept for now and checked in a play test.
160. **Four Act 1 moves get a second effect:** the Pyromancer's **Fireball** also burns the target's cell for 3 s, and
     enemies standing on it Burn (burning cells are a new engine piece, shared with the Snares capstone's cell traps). The
     Marauder's **Cleave** also makes it attack 10% faster for 3 s for each enemy hit. The Priest's **Mend** also removes
     one stun, root, freeze or poison from the healed ally (Cleanse is the engine piece already planned for Cleansing
     Halo). The Cutpurse's **Pickpocket** also makes the targets it hits gain mana at half speed for 3 s; it answers
     Sustains in Act 1 and stays clear of its Snatch branch. The Hexer, Rootcaller, Sharpshooter and Shieldbearer are
     unchanged. The Cultist's Shadow Bolt and the Acolyte's Blessing get the same pass when the Act 4 wave is designed.
     Settled in 5p.3 A (built):
     - **Every branch and upgrade keeps the second effect:** the base move and all 6 branch moves of the Pyromancer,
       Marauder and Priest carry it, and all 7 Pickpocket passives (Snatch, Light Fingers, Gang Up, Den of Thieves,
       Distract, Cut and Run too) slow mana. A Circle of Mending, Lifeline and the like cleanse one effect from each
       ally they heal; a Whirlwind, Reaping Line and the like count every enemy they hit.
     - **Fireball, the burning cell:** the target's cell burns for 3 s (60 ticks). An enemy of the caster's side standing
       on it that isn't Burning starts Burning: the usual burn (20 a pulse at level 1, scaled by the caster's level, at the
       cast's power, so half for Twin Cast's second firing). The caster's own side is safe, and the fire outlives its
       Pyromancer. The cell is where the target stands once the tick's swaps and pushes have landed (a Flush Out burns the
       cell it pulled the target to), even if the hit killed it. Flame Ward, Inferno and Searing Ward, which target
       the caster, burn the cell of the nearest enemy their burst reaches (the lowest unit on a tie), chosen at the cast
       and read where that enemy stands when the move lands. A unit that steps on the fire later (or is pushed, swapped or
       grown there) catches fire too; a unit that stands on it the whole time takes exactly 3 pulses. Lighting a cell
       already burning for the same side refreshes it; the two sides' fires can share a cell.
     - **Cleave, attack speed:** the caster attacks 10% faster for 3 s for each enemy the move's damage reached. A new
       Cleave replaces the old bonus (it never adds to it), there is no cap, and it combines with Haste, chill, a speed
       burst and rage like the other attack-speed changes.
     - **Mend, cleanse one:** each ally the move heals loses ONE effect, the first it has of stun, freeze, root, poison, and
       it happens before the tick's healing lands, so a poisoned ally gets the full heal. Burning is not cleansed. Cleansing
       Halo still removes everything.
     - **Pickpocket, mana slow:** every hit by a Pickpocket unit halves the enemy target's mana gain for 3 s (refreshed by
       each hit), rounded down (10 gives 5, 5 gives 2). A target with no mana bar is skipped. It halves the gains from
       attacking, being hit, gear and a Wizard's gifts, but a full-bar fill (a cast trigger, a recast, Twin Cast, Last
       Rites) still fills the bar. A mana block still blocks both.
161. **The milestone ladder to level 26:** the unlocks become 5 branch pick (Act 2), 8 2nd gear slot (Act 3), 11 class rule
     upgrade (Act 4), 14 upgrade pick (Act 5), 17 3rd gear slot (Act 6), 20 class capstone (Act 7), **23 Ascension** (the
     unit picks one other class's always-on rule, its base rule, from the run's classes; only a rule that works on the unit
     is offered, 1 to 5 of them, and the Cleric rule fits no other unit for now; Act 8) and **26 Legend** (the class's other
     capstone too, with no pick; Act 9). Only a focused unit reaches 26 before the final boss, and it costs 3 hearts when
     it falls. Levels in between get a feel beat, not a reward: the level badge pops with the stat gain shown. The Act
     table's "New in this Act" column and the "Full build depth" bullet follow. The Drillmaster stays as written (its
     three picks only).
162. **The road on the card:** the unit inspector shows the whole ladder from level 1 as locked nodes with their levels;
     on the selected unit's card, hovering a node shows what that level offers (see 4.1).
163. **Rejected from the outside "persistent squad" proposal:** splitting XP among survivors with kill and survive bonuses
     (flat XP for every unit on the board stays), a level-10 cap, gear that reshapes moves, and dropping the dice or the
     traits for gear-driven builds.
164. **Held:** moving the rule-breakers (capstone-level effects) earlier, until Acts 1–3 are played; move-to-move hooks
     (Tailwind-style), with the Act 4 and 7 wave design; the first prep's roll count, for a play test.
165. **Build step 5p** (the roster pivot): tiers out of the code, the class rules, the four second effects, levels 11, 23
     and 26 and the road on the card, in 4 hand-offs: 5p.1, 5p.2 and 5p.3 come first, then 5p.4, then 5n, then 5o (5o's
     leaders and boons are built without tiers; 5p.4 also builds the slot levels, taken out of 5n).

## 1. Core design pillars and modes

### Mode 1: Roguelike campaign (default / core path)

- **Self-paced single-player:** progress through 9 Acts, each a branching dungeon map of 10 floors plus an Act boss,
  with no forced PvP and no turn timers. A run takes about 4 hours, played over several sittings.
- **One set of rules for the whole run:** Acts add new units, enemies, bosses and events, and each Act opens one new
  thing from the table below, never a new system.
- **Full build depth:** recruit D&D-style classes, raise each unit's level by fighting and training, make three
  promotion picks per unit (levels 5, 14 and 20), climb a milestone ladder to level 26 (the class rule upgrade at 11,
  Ascension at 23, Legend at 26), and equip gear in 1–3 slots per unit that boosts stats or adds triggered effects (see
  "Gear"). The board grows with the Act.
- **Fights** end with a win or a loss, never a draw. From 30 seconds in, sudden death takes a growing share of every
  unit's HP each second, so no fight stalls (see "Hearts and retries").
- **Hearts:** the run starts with 30 hearts. Every unit of the player's that falls, in a win or a loss, costs hearts by
  its level (see "Hearts and retries"). When the hearts fall short, the player chooses whom to bring back and lets the
  rest go. Running out of hearts doesn't end the run.
- **A lost fight is retried:** the party goes back to prep at the same stop. A lost try gives nothing.
- **The run ends** when a lost fight leaves the player with no units on the board or the bench. Bench units don't
  fight, so a reserve on the bench is real insurance: the backup team always gets its chance.
- **Online battles** never cost hearts and never kill units.
- **Economy:** the run starts with 10 gold. After every won fight: 4 + floor number gold (capped at 12), plus 2. A lost
  try pays nothing.
  The floor number is run-wide: floors count across the Acts (Act 2's floor 1 is run floor 12), so from Act 2 on
  every win pays the cap.
  Non-fight stops give no gold. Gold buys gear, rerolls, Rethrows, faces at the merchant, Gild and the blacksmith's
  combines; never XP and never units. No interest in v1. These are first numbers, tuned with the real content.

**The run across 9 Acts.** Both sides start small and the board grows with the Act. Each Act brings one new thing,
board growth and unit unlocks taking turns, so later Acts don't play like Act 1. Unlocks come by level (see "Levels");
the table shows when a team that spreads its XP evenly reaches them, and a focused unit gets there sooner.

| Act | Units per side | New in this Act |
|---|---|---|
| 1 | 3 | Units, dice, moves, 1 gear slot |
| 2 | 4 | Level 5: the first promotion pick |
| 3 | 4 | Level 8: the 2nd gear slot |
| 4 | 5 | Level 11: the class rule upgrade; 8 more units join; Origin (4) in reach; some enemy groups carry two threats |
| 5 | 5 | Level 14: the second promotion pick |
| 6 | 6 | Level 17: the 3rd gear slot |
| 7 | 6 | Level 20: the class capstone; 8 more units join |
| 8 | 7 | Level 23: Ascension; harder enemies |
| 9 | 7 | Level 26: Legend; the final boss |

Elites and bosses field 1 more unit than the player; Wider Ranks adds 1 to the player's board. Board sizes are first
numbers in the run rules. A small-board test on today's Act 1 comes first (item 148).

**Recruiting by dice.** Most of prep comes from 3 dice (the count is one number in the run rules, as it may change).
Units are recruited only by the dice; events may still give a unit. A class face shows a unit of its class from the
current Act's pool: in Acts 1–3 the class's one unit, and from Act 4 on a random unit of the class from the pool, which
Hold and Rethrow let the player chase. Claiming it is free, and the unit joins at the Act's starting level (see
"Levels"). With one unit per class, most later claims are copies, used for training. The first prep has 7 rolls, every
later prep 3, and the prep after a lost try none (the first prep's 7 are kept for now and checked in a play test). A
roll is one claim or one Pass, and the dice are thrown again after each while rolls are left. Rethrow is a new throw of
the same roll, so it keeps the rolls, and throws only the dice that aren't locked (Hold: a lock under each die, free,
at least one die unlocked, cleared on every new throw). Rethrow costs 2 gold, and each further Rethrow in the same prep
1 more (2, 3, 4 …); the price is back to 2 in the next prep. Matching faces pay out, and every bonus has two forms:
**bonus levels** when the claim is fielded, or a **training bonus** when it is used to train, which raises the flat training XP only, not the XP the copy earned in fights (its starting level still
adds nothing). A **pair** gives +1 level, or trains for half as much again (+50%); a **triple** gives +2 levels, or
trains for twice as much (+100%), and doesn't use up the roll. Claims at level 5 or higher arrive without their picks,
with the badge, like any recruit. Faces are classes, so the new class-mates of later Acts join the dice by themselves.
Every unit releases for 0 gold, since claims are free.

**Starting dice.** Each die starts with 5 class faces, drawn at random from the run's 6 classes with no class twice on
one die, and 1 basic face (Gold, Gear or Training, at random). Each die misses a different class, every run's dice
differ, and a natural triple stays rare (about 3% of throws or less). Nothing strong starts on the dice: Gilded, Wild
and Echo are earned.

**Faces.**

| Face | Start or earned | When it lands | When claimed |
|---|---|---|---|
| Class | Start; earned at camps (the player picks the class) | A unit of its class from the current Act's pool | The unit |
| Gold | Start (basic) | A coin pile | 4 gold |
| Gear | Start (basic) | A crate | 1 random normal piece to the Armory |
| Training | Start (basic) | A scroll | Dragged onto a unit the player owns, trains it for the Training XP |
| Big Training | Earned | A golden scroll | Trains a unit for twice the Training XP |
| Gilded [class] | Earned (the player picks the class) | A unit of its class from the current Act's pool | The unit, +2 levels or +100% training XP |
| Wild | Earned | Matches any class for pairs and triples; shows a unit of the class it matches, alone a random run class | The unit |
| Echo | Earned | A copy of a random unit the player owns | That copy, at the Act's starting level |

Claiming any face uses up the roll. Faces of one kind pair too; any triple keeps the roll.

- **Wild** takes its class when it lands, after the other dice: the class both other dice show (a triple), else the
  class of the one other die showing a unit class (a pair), else one of the two others' classes at random (a pair). Two
  Wilds with a class die make a triple of that class; two Wilds without one are a pair of one random run class; a Wild
  alone shows a random run class. A held Wild keeps its class. Wild never matches Gold, Gear, Training or Echo.
- **Gilded stacks with a pair or a triple:** levels add and training bonuses add, so a Gilded triple is +4 levels, or
  ×3 training XP.
- **Gold, Gear, Training and Echo pair only with their own kind** (Big Training counts as Training). Their triple is the
  pair bonus plus keeping the roll, like a unit triple. A Gold pair or triple claim pays 6; a Gear pair or triple claim
  offers a pick of 1 of 2 normal pieces, which waits in prep and is saved; a Training pair or triple trains for half as
  much again (rounded down); an Echo pair or triple claim is +1 level, or +50% training XP.
- **Echo** shows the unit type of a random unit the player owns (board or bench) at the Act's starting level, without
  the original's level, picks or gear.
- **Gold and Gear together:** a die holds at most 2 of them; the rest wait in the spare faces.

**Spare faces and the Dice tab.** Every earned face goes to the player's spare faces. On the map, the party menu's Dice
tab (see "The Act map") shows the 3 dice laid flat, each as an unfolded die net (a cross of its 6 faces), and below
them the spare faces in a wrapping row (with none, a line says where faces come from). Hovering a face shows its name
and what it does when it lands. Every move is a swap, by drag: a spare dropped on a die face takes its place and the
replaced face goes to the spares (a die face dropped on a spare does the same), and a die face dropped on another die
face, on the same die or another, swaps the two. A move that would put more than 2 Gold and Gear faces on a die is
refused. Faces move freely, like gear, at no cost, so the dice can be retuned before a known enemy; only earned faces
exist, so supply is the only limit. The dice change only on the map, never during prep.

- **Feel (3 channels):** a picked-up face lifts and a ghost follows the pointer, the faces it can go on glow and the one
  under the pointer lights; a drop lands with a squash-pop and a small burst in the face's colour (the lock click),
  and the face it replaced flies in an arc to the spares (or the other die face) and pops in (the gear-off clink); a
  refused drop shakes the die, the ghost glides back, the error sound plays and a toast says why.
- **New faces:** the Dice tab's badge counts the spare faces earned since the tab was last opened; it is not saved.

- **Where earned faces come from:** camps (a class face of the player's choice), elites (one card of the reward pick
  is a random earned face), the merchant (2 at 6 gold each), the blacksmith's Gild (a plain class face on a die
  becomes its Gilded face for 5 gold), events (Wild, Echo or Big Training, since an event has no class pick), the
  Banner-Bearer, and each Act boss win (a pick of 1 of 3 strong faces:
  Wild, Gilded or Echo). About 1–2 come per Act, so by Act 9 most of the 18 faces are the player's own.
- **Random faces** (elite cards, the merchant) are Gilded, Wild, Echo or Big Training, equally likely; Gold and Gear
  are starting faces only, and the plain class face stays the camp's.
- **Saved:** each die's faces, the spare faces and an open Gear pick.

**Fight-bonus faces (later).** Earned faces such as **Bulwark** (the front row starts with a shield), **Focus** (units
start with extra mana) and **Haste** (units attack faster): claimed, each gives its bonus for the next fight only, so
the player chooses between building the team and a stronger next fight. They bring the held-back Battle dice (items
94–95) back inside the one set of dice, and are built after the core works (step 5f), with the team-wide fight
bonuses in the simulation.

### Units and roster

- **Classes:** 8 classes: Paladin, Rogue, Druid, Wizard, Cleric, Ranger, Warlock and Barbarian.
- **Units** combine a class and an origin (e.g. Radiant Templar, Feyborn Backstabber), like TFT. The origin is the
  combo layer and the class is a rule that is always on, shown on the unit's card (see "Traits"), so a unit has two
  identities and pivots stay easy. The 6 origins and the 8 class rules are in "Traits" below.
- **One unit per class, three waves (v6.0, item 156):** there are no tiers. Each class has 1 unit in Acts 1–3, and Acts
  4 and 7 each add 1 more per class, so the roster grows 8 → 16 → 24 units (6 → 12 → 18 in a 6-class rotation).
  Nothing leaves the pool. Each unit has a first Act (1, 4 or 7), and every recruit channel draws from the current
  Act's pool (see "Acts" below). More units later (between-run unlocks or a further unit per class) is open, not
  decided.
- **One clear move per unit,** readable from its card. Moves are abilities cast at full mana or passives with no mana.
  Numbers are first numbers, tuned with the Balance Report, and scale with level. Four Act 1 moves have a second
  effect (item 160).

  | First Act | Class | Unit | Origin | Move |
  |---|---|---|---|---|
  | 1 | Paladin | Shieldbearer | Frostborn | **Guard** (passive): takes half the damage aimed at the ally behind it in its lane |
  | 1 | Cleric | Priest | Feyborn | **Mend**: heals the most-hurt ally and removes one stun, root, freeze or poison from it |
  | 1 | Druid | Rootcaller | Frostborn | **Entangle**: magic damage, then roots the target for 3 s |
  | 1 | Wizard | Pyromancer | Emberborn | **Fireball**: magic damage to an area around its target; the target's cell then burns for 3 s, and enemies standing on it Burn |
  | 1 | Ranger | Sharpshooter | Stormborn | **Deadeye** (passive): shoots the lowest-HP enemy in range; double damage below 30% HP |
  | 1 | Warlock | Hexer | Feyborn | **Hex**: the target loses half its armor and magic resist for 5 s |
  | 1 | Barbarian | Marauder | Emberborn | **Cleave**: physical damage around its target; it attacks 10% faster for 3 s for each enemy hit |
  | 1 | Rogue | Cutpurse | Stormborn | **Pickpocket** (passive): steals 1 gold when it lands a killing blow; its hits make the target gain mana at half speed for 3 s |
  | 4 | Paladin | Crusader | Emberborn | **Bash**: hits its target and stuns it for 1.5 s |
  | 4 | Cleric | Acolyte | Radiant | **Blessing**: shields the most-hurt ally |
  | 4 | Druid | Bramblekin | Hollow | **Thorns** (passive): melee attackers take damage every time they hit it |
  | 4 | Wizard | Frostcaller | Frostborn | **Rime Burst** (passive): when an enemy first reaches it, freezes adjacent foes 1.5 s |
  | 4 | Ranger | Trapper | Feyborn | **Pinning Shot**: damage, then roots the target for 2 s |
  | 4 | Warlock | Cultist | Emberborn | **Shadow Bolt**: magic damage to its target |
  | 4 | Barbarian | Berserker | Frostborn | **Rage** (passive): below half HP, attacks twice as fast and heals 25% of its damage |
  | 4 | Rogue | Backstabber | Feyborn | **Backstab** (passive): double damage on a target that is attacking someone else |
  | 7 | Paladin | Templar | Radiant | **Sanctuary**: shields itself and every ally next to it |
  | 7 | Cleric | High Priest | Hollow | **Death Ward** (passive): once a fight, the first ally that would fall lives, healed |
  | 7 | Druid | Grove Keeper | Radiant | **Summon Treant**: grows a treant blocker in the empty cell in front of it |
  | 7 | Wizard | Stormcaller | Stormborn | **Lightning Bolt**: hits every enemy in its target's lane |
  | 7 | Ranger | Longbow | Radiant | **Volley**: hits every enemy in its target's row (front, middle or back) |
  | 7 | Warlock | Plaguebringer | Hollow | **Blight**: poisons enemies around its target for 4 s; they receive half healing |
  | 7 | Barbarian | Raider | Stormborn | **Flank** (passive): at the start of the fight, charges down the nearest edge lane |
  | 7 | Rogue | Nightblade | Hollow | **Backline Leap**: leaps to the enemy back line and strikes |

  The Cultist's Shadow Bolt and the Acolyte's Blessing get the same second-effect pass when the Act 4 wave is
  designed; it is held until then.
- **Moves pull against each other,** so the best formation changes with the enemy: Guard wants a stacked lane and
  Lightning Bolt punishes one; Sanctuary wants a tight group and Fireball and Cleave punish one; Volley punishes a wide
  wall, the Raider an exposed edge, and divers the back line. Every enemy threat has units that create it and units
  that answer it (dives: Guard, then Rime Burst and Thorns; Armored and Warded: Hex; Sustains: the Cutpurse's mana
  slowing in Act 1 and Blight from Act 7; hurt units hunted by the Sharpshooter: Death Ward from Act 7).
- **The class is the shared identity** (its always-on rule, shown on the card, and the class strip). Units of a class
  may share one drawing; the card carries the difference. No variants that only change stats.
- **Sidegrades, not tiers:** base stats sit in one power band, and later units are sidegrades: new moves that create or
  answer later Acts' threats, never bigger numbers than older units. At the same level no unit is stronger overall, and
  no unit wins all its duels at level 1, so roles and formations decide. The Balance Report editor tool checks this in
  the QA pass (item 72).
- **No limited copy pool:** in single-player there's no one to share a pool with, so the dice faces alone control how
  easy copies are to find. With one unit per class, most claims after a class's first are copies, used for training.
- **Class rotation:** each run's dice draw from 6 of the 8 classes, picked once for the whole run and fully random, so
  runs push different builds (Hearthstone Battlegrounds rotates tribes per lobby the same way). Act 1's four origin
  pairs are Paladin and Druid (Frostborn), Wizard and Barbarian (Emberborn), Cleric and Warlock (Feyborn), and Rogue and
  Ranger (Stormborn). Dropping 2 classes breaks at most 2 of the 4 pairs, so every run keeps at least 2 intact, enough
  for boards of 3 and 4.
- **Acts:** the run goes on past the Act 1 boss through 9 Acts, wider, not higher.
  - Acts 4 and 7 each add 1 unit per class (8 units). The 16 new units once planned for them are dropped: the 16 existing
    units fill the waves. Act 4 adds the Crusader, Acolyte, Bramblekin, Frostcaller, Berserker, Cultist, Backstabber and
    Trapper, so Frostborn, Emberborn and Feyborn reach all 4 of their units as the board reaches 5, and origin (4) opens
    on schedule. Act 7 adds the Templar, High Priest, Grove Keeper, Stormcaller, Raider, Plaguebringer, Nightblade and
    Longbow, which completes Stormborn, Radiant and Hollow. Nothing leaves: the pool grows 8 → 16 → 24 (6 → 12 → 18 in a
    6-class rotation).
  - Each unit carries the first Act it joins in. Every recruit channel (the dice and event offers) draws from the
    current Act's pool.
  - New units join only the rotated classes.
  - Owned units keep their levels and picks through every Act, and class-mate training lets each newcomer be fielded
    or fed to a veteran. The sidegrade rule holds within and across Acts.
  - There is no party level: the unit pool and the board size rise with the Act (see "The run across 9 Acts").

### Levels

All numbers in this section and the next are first numbers, tuned in the QA pass.

- Every owned unit has a **level (1–27)** and its own XP. The level shows as a number badge on the unit and on its
  card, with an XP bar on the card. There is no party level: the Act sets the board size and the unit pool.
- **No cap:** a player may raise one unit far above the rest. The brakes are that each level costs more than the last,
  XP comes only from a few sources, and enemies grow with a team that spreads its XP, so the rest of a focused team
  falls behind, and a high-level unit costs more hearts when it falls.
- **XP to the next level:** 5 × the current level (5, 10, 15 …). Reaching level 3 takes 15 XP in all, level 6 75,
  level 10 225 and level 12 330: the same 300 XP makes four level-6 units, or one level-10 unit with three around
  level 3–4.
- **Where XP comes from:**
  - **Dice:** a claimed class face trains a unit of that class (see Training), and Training faces train a unit
    directly.
  - **Fighting:** each won fight gives every unit on the board a small amount; the bench gets none, and a lost try
    none.
  - **Camps** (XP for one unit) and **events**.
  - **Gold never buys XP.**
  - Every XP gain is multiplied by the Act's XP scale (a table in the run rules), so later levels stay reachable. The
    target: a team that spreads its XP evenly averages about level 3 × Act at each Act boss (3 at the Act 1 boss, 15 at
    Act 5's, 27 at Act 9's); a focused unit runs ahead of that.
- **Training:** every unit you claim or get from an event goes on the bench as its own unit. Dragging it onto another
  unit of the same class (any kind) trains that unit: it gains the training XP (a flat amount, times the Act's XP
  scale) plus the XP the copy earned in fights, and the copy is used up. A pair or triple claim adds its training bonus to the flat training XP only (+50% or +100%, see
  "Recruiting by dice"), never to the XP the copy earned in fights. The copy's starting level adds nothing: copies
  that carried all the XP behind their rank let every unit reach rank 9 in Act 1. The trained unit keeps the higher
  slot count of the two, and the copy's gear returns to the Armory. The player chooses which unit gets trained, and
  whether to train at all. A die showing a class you own says so on hover ("You own a Ranger: trains it for +N XP").
  The trained unit keeps its own picks; one with none takes the copy's, but only from a unit of the same kind. A copy's
  picks are lost when the target has its own or is another kind.
- **Power:** each level adds 10% of the unit's level-1 HP, attack damage and move amounts (level 11 = 2×, level
  27 = 3.6×).
- **Unlocks (the milestone ladder):**

  | Level | Unlock | A spread team gets there in |
  |---|---|---|
  | 5 | The first promotion pick: branch A or B | Act 2 |
  | 8 | The 2nd gear slot | Act 3 |
  | 11 | The class rule upgrade (see "Traits") | Act 4 |
  | 14 | The second promotion pick: 1 of 2 upgrades | Act 5 |
  | 17 | The 3rd gear slot | Act 6 |
  | 20 | The third promotion pick: 1 of 2 class capstones | Act 7 |
  | 23 | **Ascension:** pick one other class's always-on rule (its base rule, from the run's classes) | Act 8 |
  | 26 | **Legend:** the class's other capstone too | Act 9 |

  A camp's Forge can open a unit's next gear slot before its level (see "Gear"). Levels in between get a feel beat, not a
  reward: the level badge pops with the stat gain shown. The unit inspector shows the whole ladder from level 1 (the
  road on the card, see 4.1). Only a focused unit reaches 26 before the final boss, and it costs 3 hearts when it falls.
- **Recruits** (dice claims, Echo copies and event units) join at the Act's starting level, 3 × Act − 2 (1 in Act 1,
  10 in Act 4, 19 in Act 7). A pair or triple claim adds bonus levels or a training bonus (see "Recruiting by dice"), so
  each Act's new units can be fielded. Event rewards keep their authored level when it is higher.
- **Releasing** a unit frees its spot and returns no gold, since every recruit is free, but gives back its heart cost
  (1–3 hearts by level, see "Hearts and retries"). Its gear returns to the Armory.

### Promotions

- **Three picks per unit,** each at its level:
  - **Level 5, the branch:** the unit picks 1 of 2 branches. Each branch reshapes the unit's own move: its target,
    shape, trigger or one extra effect, never its stats. Branch A answers a threat (dives, bunching, Armored, Warded,
    Sustains, edge flanks); branch B leans into one of your own formations (a stacked lane, a tight group, a wide wall,
    an edge, the back line). Neither is strictly better, but each is better than the base move: it never plays the
    same as the base move and never worse, even when its threat or formation isn't there. A unit with a second effect
    (item 160) keeps it in every branch and upgrade: the effect is part of the move, not of the shape the branch changes.
  - **Level 14, the upgrade:** the unit picks 1 of 2 upgrades for its branch: the branch's mastery from the table
    below, or the second upgrade that takes the branch another way (the second upgrades table). Both change how the
    move plays, not its numbers.
  - **Level 20, the capstone:** the unit picks 1 of its class's 2 capstones (16 in all, designed in step 5j). A
    capstone is a rule-breaker that makes the unit a late-run star; it changes how the unit plays, never only its
    stats. Being shared by the class, it works for every unit of the class, and later Acts' units get theirs with
    nothing new. The 16 are in the capstones table below.
  - **Beyond the three picks (v6.0, item 161):** at level 11 the unit's class rule gets its upgrade (see "Traits"). At
    level 23, **Ascension**, the unit picks one other class's always-on rule (its base rule, never its upgrade, from the
    run's classes), which then works on this unit too, for good. Only rules that work on the unit are offered, 1 to 5 of
    them: Paladin, Druid, Barbarian and Rogue work on every unit, Wizard needs a mana bar, Ranger an attack range above 1,
    Warlock a mana move cast on an enemy, and Cleric a move that heals (only the Priest has one, a Cleric itself, so for
    now the Cleric rule is never offered). A rule is offered only if it works whichever branch and upgrade the unit has,
    so the Crusader, Pyromancer and Marauder, each with a branch whose move is cast on itself, never get the Warlock rule.
    At level 26, **Legend**, the unit gets the class's other capstone as well, with
    no pick: it is on once the level-20 capstone is picked. Only a focused unit reaches 26 before the final boss, and it
    costs 3 hearts when it falls. Enemies have neither Ascension nor Legend.
- A passive stays a passive and an ability an ability. The card still shows one move: the branch's move name and line
  with its upgrade, a hint tag ("Answers dives", "For a stacked lane") and the capstone's line.
- **Making a pick:** picks are made in order, during prep, whenever a unit has reached a pick's level without making
  it: a pulsing badge marks it and the inspector has a Promote button. Training that crosses a pick's level opens the
  popup at once ("Later" closes it). A level-up from a fight waits for the next prep, where the next enemy is already
  shown. Claims and event units arrive without picks, with the badge only. A unit fights with the picks it has: the
  game never picks for the player and never blocks a fight over a pick. Camps hold no picks.
- A Fallen unit brought back keeps its picks.
- **Enemies:** elites and bosses carry a branch from Act 4, also an upgrade from Act 7, and bosses a capstone (see "The
  Act map"). An online snapshot records each unit as {unitId, level, picks, cell, gear}.
- Leaders and boons bend these rules: the Drillmaster's units make each pick 2 levels early (3, 12, 18), and the
  Retrain boon lets a promoted unit switch branches (see "Leaders and boons").

**Promotions table.** Each unit's 2 branches: the level-5 move, its mastery (the first of its 2 level-14 upgrades;
the second is in the second upgrades table) and the hint tag. Amounts are the base move's until the QA pass.

| Unit (base move) | A: level 5 | A: mastery (level 14) | B: level 5 | B: mastery (level 14) |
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

**Second upgrades table.** Each branch's second level-14 upgrade, the other option beside its mastery (same branch
order as the table above). Numbers are first numbers until the QA pass. New engine pieces: immunity to stuns and roots
(Stand Fast, Steadfast Line, Battle Trance; shared with Hallowed Ground), cleanse (Cleansing Halo), overhealing as
damage (Smite), a "can't drop below 1 HP" window (Hold On), pull (Dragging Roots), execute (Execute) and a mana block
(Choking Fog); the rest use existing effects.

| Unit (base move) | A: second upgrade (level 14) | B: second upgrade (level 14) |
|---|---|---|
| Shieldbearer (Guard) | **Intercept**: when an enemy reaches your back row, it steps into a cell next to that enemy (every 4 s at most) | **Stand Fast**: while it guards an ally, it can't be stunned, rooted, frozen or pushed |
| Stormcaller (Lightning Bolt) | **Static Field**: the bolt also pushes every enemy next to it 1 cell back | **Chain Lance**: the bolt arcs from the last enemy hit to the nearest enemy in the next lane |
| Nightblade (Backline Leap) | **Crippling Leap**: the target is also rooted for 2 s | **Expose**: the swapped enemy is hexed for 5 s, inside your formation |
| Crusader (Bash) | **Shield Bash**: the bashed enemy is also pushed 1 cell back | **Rallying Strike**: each cast also shields every ally next to it |
| Templar (Sanctuary) | **Steadfast Line**: shielded allies can't be stunned or rooted while the shield holds | **Spear Wall**: while shielded, allies in its lane have Thorns |
| Acolyte (Blessing) | **Blinding Light**: the enemy attacking a shielded ally is Charmed for 1.5 s | **Cleansing Halo**: shielded allies also lose any stun, root, freeze or poison |
| Priest (Mend) | **Smite**: the overhealing also hits the nearest enemy as magic damage | **Hold On**: allies it heals can't drop below 1 HP for 1.5 s |
| Rootcaller (Entangle) | **Silencing Vines**: rooted enemies' mana empties | **Dragging Roots**: rooted enemies are first pulled 1 cell forward |
| Grove Keeper (Summon Treant) | **Snaring Saplings**: its treants root the first enemy that comes next to them for 2 s | **Heartwood**: when its treant falls, every ally in its lane heals 20% of max HP |
| Cultist (Shadow Bolt) | **Draining Bolt**: it heals for the bolt's damage | **Blood Price**: also casts at once the first time it drops below half HP |
| Hexer (Hex) | **Enfeeble**: hexed enemies are also Chilled | **Hex Snare**: the hexed target is also rooted for 1.5 s |
| Longbow (Volley) | **Disrupting Volley**: every enemy hit loses its mana | **Poison Arrows**: enemies hit are poisoned: half healing for 4 s |
| Marauder (Cleave) | **Bloodletting**: it heals 25% of the damage its cleave deals | **Shove**: every enemy hit is pushed 1 cell back |
| Plaguebringer (Blight) | **Rot**: poisoned enemies are also hexed | **Choking Fog**: poisoned enemies gain no mana while poisoned |
| Pyromancer (Fireball) | **Searing Ward**: every enemy hit by the burst is set Burning | **Flush Out**: enemies hit are pushed 1 cell forward, out of their back line |
| Trapper (Pinning Shot) | **Hamstring**: after the root ends, the target is Chilled for 4 s | **Lane Sweep**: every enemy in the lane is also pushed 1 cell back |
| Backstabber (Backstab) | **Mana Cut**: a backstab also empties the target's mana | **Edge Ambush**: every enemy in the edge lane it charges down is Chilled for 3 s |
| Berserker (Rage) | **Reckless Leap**: when it starts raging, it leaps onto the lowest-HP enemy | **Battle Trance**: raging units it set off can't be stunned or rooted |
| Bramblekin (Thorns) | **Poison Barbs**: its Thorns also poison: half healing for 3 s | **Snaring Thicket**: an enemy that sets off Thicket's Thorns 3 times is rooted for 1.5 s |
| Cutpurse (Pickpocket) | **Distract**: its first hit each fight also Charms the target for 1.5 s | **Cut and Run**: after each steal, it is in Stealth for 1.5 s |
| Frostcaller (Rime Burst) | **Ice Armor**: each burst also shields it | **Cold Snap**: the burst fires again when an ally in its row falls |
| High Priest (Death Ward) | **Spirit Rebuke**: the enemy whose killing blow was stopped is Charmed for 2 s and pushed 1 cell back | **Last Rites**: a saved ally's mana fills, so it casts at once |
| Raider (Flank) | **Silent Raid**: it is in Stealth during the charge and for 2 s after | **Battle Charge**: when it charges, allies in its lane attack 30% faster for 4 s |
| Sharpshooter (Deadeye) | **Knockback Shot**: its hits on an enemy in your back row push it 1 cell back | **Execute**: an enemy in its lane below 15% HP falls at once when it shoots |

**Capstones table.** Each class's 2 level-20 capstones. Numbers are first numbers until the QA pass. Each needs a
clear tell in the fight, since bosses carry capstones in Acts 7–9.

| Class | Capstone | Line | Engine pieces |
|---|---|---|---|
| Paladin | **Last Stand** | Once a fight, it takes a killing blow aimed at an ally next to it and survives at 1 HP | Redirecting a blow (like Guard) and surviving at 1 HP (like Undying Rage): exist |
| Paladin | **Challenge** | At the start of the fight, and each time a shield on it breaks, enemies within 2 cells must attack it for 3 s | Forced targeting (taunt): new |
| Cleric | **Hallowed Ground** | Allies next to it can't be stunned, rooted, frozen or Charmed | Immunity to those effects as an aura: new |
| Cleric | **Martyrdom** | When it falls, every ally heals to full; overhealing becomes a shield | Death trigger, heal and overheal-to-shield: exist |
| Druid | **Wild Growth** | Every 8 s it grows a treant in an empty cell next to it (at most 2 alive); a Grove Keeper grows its own move's treant; other Druids grow the plain treant | Summoning a treant: exists; a timer trigger: small, new |
| Druid | **Regrowth** | The thornbush it leaves when it falls (its class rule) is where it grows back from: if the bush still stands after 5 s, the Druid grows back from it at half HP. Once a fight: a regrown Druid that falls again leaves a bush again, but does not grow back twice. It comes back on the bush's cell with no mana, statuses or shield. Killing the bush first stops it, and with its cell taken there is no bush and no Regrowth; an Assassin's Edge kill doesn't stop it (coming back is not a save) | Thornbush: exists; coming back to life: new |
| Wizard | **Twin Cast** | Its move fires a second time at half power (Rime Burst: a second freeze at half the duration) | Casting once more: exists; half power: small, new |
| Wizard | **Blink** | When an enemy comes next to it, it teleports to the empty cell farthest from the enemies (every 4 s at most) | The "enemy comes next to it" trigger and moving to a cell: exist |
| Ranger | **Eagle Eye** | Its range covers the whole board; its move keeps its own targeting rule | Unlimited range (like Storm Lance): exists |
| Ranger | **Snares** | At the start of the fight it sets a trap on 2 empty cells in front of your line; the first enemy to step on one is rooted for 2 s. The cells: in the row just ahead of its team's frontmost unit, its own lane and the lane next to it nearer the centre (the lower column from the centre lane); a cell that is taken or off the board gives way to the nearest empty cell in that row (the lower column on ties), and two Snares Rangers never share a cell. Any arrival springs it: a step, a charge, a leap, a push or a teleport (not a swap). An immune enemy still springs it, unrooted. A trap outlives its Ranger | Traps on cells: new |
| Warlock | **Dominate** | Each time its move fires, its target fights for your side for 2 s (bosses 1 s). Every ally and enemy rule reads its new side, and it picks a new target at the start and the end; its statuses, shield and buffs stay, and dominated again, the time starts over. Its origin bonuses switch to the side it fights for, while its class rule and upgrade stay its own, and a unit it grows or summons joins its home team. It still counts for its home team: a fight never ends because a team's last unit is dominated. Which units count as bosses is settled with the enemy capstones in step 6b | Switching sides for a while: new, the largest piece |
| Warlock | **Curse Link** | Its attacks always Curse their target (its move already does, by the Warlock class rule); half the damage any Cursed enemy takes also hits every other Cursed enemy, while it stands. The shared damage isn't a hit (like a splash: no Guard, Thorns, mana or on-hit passives), keeps its damage type, is cut by each receiver's armor or magic resist and is never shared again; with 2 Curse Link Warlocks a hit is shared once | Curse: exists; sharing damage: new |
| Barbarian | **Bloodlust** | Each enemy that falls next to it makes its hits deal 10% more for the rest of the fight | "An enemy falls next to it" trigger and a stacking buff: small, new |
| Barbarian | **Rampage** | Its basic attacks hit every enemy next to it | Hitting all adjacent enemies (like Whirlwind) on basic attacks: small, new |
| Rogue | **Shadow Step** | After a killing blow, it leaps behind the lowest-HP enemy and attacks at once (a new target, so the Rogue rule makes it crit) | Kill trigger and leap: exist |
| Rogue | **Assassin's Edge** | Its hits ignore shields and Guard, and an enemy it brings to 0 HP can't be saved (Hold On, Death Ward, Undying Rage, Last Stand). Its hits are its basic attacks and its move; its poisons and burns are not and follow the normal rules | Ignoring those protections: new |

- **How each pair pulls:** Paladin saves one ally or draws fire; Cleric keeps allies acting or becomes a front-line
  bomb; Druid builds walls over time or comes back; Wizard doubles its damage or escapes dives; Ranger reaches any enemy
  or controls the approach; Warlock turns enemies or spreads damage across the Cursed; Barbarian grows from kills or
  punishes crowds; Rogue chains kills or cuts through protection.
- **The tells** (agreed 2026-12-10, step 5j.3 F2): each time a capstone does something, its unit shows the capstone's
  name as a callout over it (the title font, gold, held a little longer than a number).
  - **Big capstones** (rare: Last Stand, Challenge, Martyrdom, Wild Growth, Regrowth, Twin Cast, Blink, Snares,
    Dominate, Shadow Step): every time, the callout, a gold burst, the `Capstone` library effect, the capstone sound
    and a small shake. Last Stand and Martyrdom also get a hit-stop.
  - **Frequent capstones** (Eagle Eye, Bloodlust, Rampage, Curse Link, Assassin's Edge, Hallowed Ground): a small gold
    glint on the unit every time; the callout and the sound at most once per unit every 4 s of playback.
  - A tell shows on its tick; Last Stand's and Assassin's Edge's wait for the hit they explain to land.
  - **The pictures:** Blink teleports (it fades out with a puff and fades in with a puff on its new cell, no leap arc);
    a Dominated unit wears the Warlock's team colour and a purple hex loop until it ends; a Snares trap shows as a
    marker on its cell in its Ranger's team colour, for both teams, and snaps with a thud when sprung; a taunted enemy
    wears a red ring; a Cursed unit is tinted purple.
  - **The second effects' looks (5p.3 B):** secondary to hits, casts and deaths, so none of them shakes the screen or stops time.
    A **burning cell** shows looping flames on the cell, under the units standing there and their bars, inside a ring in the colour of the team
    whose fire it is (so on a cell both sides burn, two rings show); it pops in as the fireball's picture lands, not at the cast, and
    fades when the fire ends. A **Burning unit** (a fire, an Emberborn hit or a gear burn alike) is tinted amber and a small flame
    loops beside it, above the bars so both stay readable; the start burst and its sound play only when it wasn't Burning already,
    never on a refresh, and the red tint and the drifting embers of Rage stay Rage's. A **burn pulse** has its own look, apart from
    poison's: a small orange number (paler than the Deadeye execute's orange, and never merged with poison's green one), a small ember
    puff and a quiet whoosh, with no green cloud and no poison sound; absorbed damage shows as for any pulse, and a poison pulse stays
    exactly as it was. **Mend's cleanse** (and Cleansing Halo's) plays a bright star flash with sparkles and a
    chime on the freed unit. **Cleave's speed** is a wind streak that follows the Marauder while it lasts, with no burst or sound.
    **Pickpocket's mana slow** turns the target's mana bar grey-violet while it lasts, with no burst or sound (every Cutpurse hit
    refreshes it).

### Gear

All numbers are placeholders until the QA pass (item 72).

- **Slots:** every unit has 1–3 untyped slots and starts with 1. The 2nd opens at level 8 and the 3rd at level 17,
  and a camp's Forge opens a unit's next slot early.
  Slots belong to the unit: they survive its death and revival, and when a unit is trained into a class-mate, the
  trained unit keeps the higher slot count of the two.
- **Every piece fits every unit.** A piece that does nothing on its unit stays allowed, but its line on the card is
  greyed ("No effect: passive move"): Runestone on a move with no amount (Guard, Flank), and Mana Vial, Bloodhorn or
  Mirror of Last Light on a passive.
- **Moving gear:** in prep and on the map, pieces move freely between units, the bench and the Armory, at no cost. A
  piece sells for part of its price. Gear returns to the Armory when its unit dies, is released or is trained away.
  The Armory has no size limit in v1.
- **Where gear comes from:** the shop shows 3 normal pieces each prep (section 4.1); an elite win offers a free pick of 1 of
  3 different higher-end pieces, at least one Masterwork and one ability piece; the merchant sells 2 Masterwork and 2
  ability pieces at their prices; events may give a random normal piece; a Gear face on the dice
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
  | Runestone | move power: a percentage on its move's damage, heal and shield amounts (the numbers level scales) |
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

- Each unit has a class and an origin. Origins are the only combo layer, and an origin counts each different unit on
  the board once: two Crusaders count as one Emberborn. Bench units don't count. No gear grants a trait.
- **Class rules:** each class has one always-on rule, which every unit of the class carries and its card shows. Enemies
  of that class have it too. A rule has no breakpoints and counts nothing. At level 11 it gets its upgrade (see
  "Levels"). Level 23 (Ascension) lets a unit carry one other class's base rule as well (see "Promotions").
- **Small boards first:** with 3 units in Act 1 only the origin (2) breakpoints are in reach, and Act 1's four origin
  pairs (Frostborn, Emberborn, Feyborn and Stormborn) hold them. Origin (4) comes with 5 units in Act 4 for Frostborn,
  Emberborn and Feyborn, and in Act 7 for Stormborn, Radiant and Hollow, so traits deepen as the board and the pool
  grow. Radiant and Hollow (2) open in Act 7 as well, since each has only 1 unit before it.
- **Origins:** 6 origins of 4 units, each spanning 4 classes, break at 2 and 4. A 6-class run keeps 2–4 units of each
  origin, so the traits panel greys a breakpoint the run's rotation can't reach.

  | Origin | Units | (2) | (4) |
  |---|---|---|---|
  | Radiant | Templar, Acolyte, Longbow, Grove Keeper | each second, allies next to a Radiant unit heal 2% of max HP (never from their own aura) | 4%, and reaches 2 cells |
  | Frostborn | Shieldbearer, Frostcaller, Rootcaller, Berserker | enemies that hit one are Chilled for 3 s (attacks 30% slower) | an enemy Chilled 3 times in a row is frozen for 1.5 s |
  | Emberborn | Crusader, Marauder, Cultist, Pyromancer | attacks and moves set targets Burning (20 a pulse at level 1; a new burn on a Burning enemy takes over its source and damage and lasts 3 s from then, but the pulses keep their rhythm) | a Burning enemy that falls bursts, setting its neighbours Burning |
  | Stormborn | Raider, Cutpurse, Stormcaller, Sharpshooter | a 3 s speed burst (attacks and steps 50% faster) at the start of the fight | every 3rd attack, lightning arcs to a second enemy for half its damage (magic) |
  | Feyborn | Backstabber, Trapper, Hexer, Priest | the first hit each would take is ignored | that attacker is Charmed (can't attack or cast) for 2 s |
  | Hollow | Nightblade, Bramblekin, Plaguebringer, High Priest | they heal 5% of max HP whenever any unit falls | below half HP, Hollow units take 25% less damage (a dark veil shows it) |

  Origin numbers are placeholders until the QA balance pass (`Simulation/TraitRules.cs`). Both teams get traits.

- **Class rules and their level-11 upgrades:**

  | Class | Always-on rule | Level-11 upgrade |
  |---|---|---|
  | Paladin | starts the fight with a shield of 15% of its max HP | the ally on the cell directly behind it in its lane also gets a shield of 15% of its own max HP |
  | Cleric | its move's overhealing becomes a shield on the healed ally | the overhealing also heals the next most-hurt ally |
  | Druid | when it falls it leaves a thornbush blocker on its cell (40% of its max HP; it never acts, can be hit and keeps the team in the fight) | the thornbush has Thorns (20 at level 1) |
  | Wizard | starts the fight with 30 mana | each cast gives the nearest ally with a mana bar (any class) 15 mana |
  | Ranger | hits deal 10% more per cell of distance beyond 1 | +1 range |
  | Warlock | its move Curses its enemy target for 4 s (hits on it deal 20% more) | a Cursed unit that falls passes a fresh Curse to its nearest ally |
  | Barbarian | hits deal 10% more per adjacent enemy (up to 3) | hits on it deal 10% less per adjacent enemy (up to 3) |
  | Rogue | its first basic attack on each new target crits | after a killing blow, Stealth for 1.5 s: no enemy targets it (area damage still hits) |

  Class numbers are placeholders until the QA balance pass (`Simulation/TraitRules.cs`); they were first set for two
  units per class and are retuned for one. "Hits" are basic attacks and move damage, not poison, burns or Thorns. Units
  grown in a fight (treants, thornbushes) never carry a class rule.

### Hearts and retries

- **Every fall costs hearts:** each of the player's units that falls in a fight, won or lost, costs hearts by its
  level: 1 heart (levels 1–9), 2 (levels 10–18), 3 (levels 19–27), so a star unit is a bigger risk. Summons cost
  nothing. When the hearts cover every unit that fell, they are paid at once and every unit stays, at full HP for the
  next fight.
- **Hearts short:** the Fallen screen lists the units that fell with their levels and costs, and the player chooses
  whom to bring back. The rest are let go for good. The screen can't be confirmed while the hearts left could still pay
  for a unit being let go, so hearts are never left unspent. A unit let go returns its gear to the Armory.
- **A loss is a retry:** the party goes back to prep at the same stop and fights it again, at every kind of stop, the
  Act boss included. A lost try gives nothing: no gold, no XP, no dice rolls and no free gear-shop refresh. So no stop
  can be farmed by losing.
- **The run ends** when a loss leaves no units on the board or the bench.
- **No draws:** a fight nobody wins counts as a loss.
- **Sudden death:** from 30 seconds, once a second, every living unit on both sides loses 2% of its max HP, then 4%,
  6% and so on (at least 1 HP). It skips armor, magic resist and shields, and nothing reacts to it as a hit. A
  60-second cap stays as a safety net.
- **Getting hearts back:** camps (+10 hearts), events, releasing a unit (its heart cost), and each Act boss win, which
  refills the hearts to full.

### The Act map

- **Shape:** 10 floors plus the Act boss, branching like Slay the Spire, generated from the run seed and the Act. A
  floor is one step across the map: it has 3–4 stops, each linked to 1–2 stops on the next floor, and a path visits
  one stop per floor, so 10 stops before the boss.
  - Floors 1–2 are fights only, so the player can build a board first.
  - Elites sit on single stops in floors 3–9, never filling a whole floor. The safest path meets 1 elite and the
    riskiest 3, so taking on elites is a risk the player chooses. Floors 3–5 draw their elite from the Act's early
    elite pool and floors 6–9 from its late one.
  - Every path can reach at least one merchant in floors 4–8.
  - 0–2 blacksmiths sit on random stops in floors 3–9, so finding one is a lucky break, not a plan.
  - Floor 10 is all camps, right before the boss.
  - About half the stops are fights.
- **On screen:** the map is drawn as one continuous realm that the party crosses left to right toward the boss's lair.
  Stops sit loosely along winding roads, so floors never show as rows; the player never sees floor numbers or the word
  "floor" (the top bar shows the stops left to the boss). Floors stay the rules' unit: gold, elite pools and enemy
  levels still follow them.
- **The party menu:** between stops a tab bar at the top right of the map, above the unit list, switches the party
  menu between two tabs:
  - **Units & Gear** (open by default): change gear (equip, unequip and move pieces between units, the bench and the
    Armory), and train and release units, without waiting for the next prep. It shows the unit list (section 4.1),
    the bench and the Armory over the map, where stops are picked as usual.
  - **Dice:** dims the map and hides the party's strips for the 3 dice laid flat and the spare faces; faces move
    freely (see "Spare faces and the Dice tab"). No stop can be picked while it is open; clicking the dimmed map or
    Esc returns to Units & Gear.
  Promotions still wait for prep, where the next enemy is shown, and bringing units back stays on the Fallen screen
  right after a fight.
- **Stop types:**
  - **Fight:** a normal campaign fight, with prep first.
  - **Elite:** a harder fight; a win offers a pick of 1 of 3: higher-end pieces (Masterwork or ability pieces, see
    "Gear"), the main source of higher-end gear, with one card a random earned face.
  - **Merchant:** sells higher-end pieces for gold, and 2 random earned faces at 6 gold each.
  - **Event:** a short story choice with a trade-off (e.g. spend 2 hearts for a unit 2 levels above the Act's
    starting level).
  - **Camp:** a safe stop with 4 choices: restore 10 hearts, XP for one unit, a class face of the player's choice (to
    the spare faces), or Forge a unit's next gear slot early (up to 3).
  - **Blacksmith:** combine two normal pieces for gold, or sacrifice any 2 pieces for a random normal piece, free (see
    "Gear"); Gild a plain class face on a die for 5 gold.
  - **Act boss:** ends each Act. It must be beaten: like every fight, a loss sends the party back to prep for another
    try. A win refills the hearts and offers a pick of 1 of 3 strong faces (Wild, Gilded or Echo).
- **The boon pick** comes halfway through each Act, after floor 5 (see "Leaders and boons").
- **Results:** a win pays the floor income plus the +2 bonus and the run moves on; a loss returns to prep at the same
  stop and pays nothing. In both, every unit that fell costs hearts (see "Hearts and retries").
- **Enemy preview:** hovering a fight or elite on the map shows its enemy team (classes and levels) and its threat. The
  boss is always shown. Path choice can plan around threats.
- **Enemies:** each Act has hand-made threat cores, elites and bosses; each stage of an Act (early floors 1–3, mid
  4–6, late 7–9) draws its groups at random per stop, and elites have their early (floors 3–5) and late (floors 6–9)
  pools. Enemy units use the same unit moves as the player's roster.
- **Every group threatens a position:** each group is built around a threat that a generic formation handles badly,
  carried by its core. The map preview and the prep screen name it with a short label and a line, and each stage's pool
  mixes threats:
  - *Dives your back line* (leapers and the Backstabber)
  - *Punishes bunched units* (area damage)
  - *Armored* (high armor: needs magic damage) or *Warded* (high magic resist: needs physical damage)
  - *Sustains* (healers to burst first)
  - *Flanks an edge lane* (Raiders charge down an edge lane and hit what stands there or behind it)
- **Groups grow from cores:** each threat has hand-made cores of 2–3 monsters that create it. A group is a core filled
  to the Act's board size by rules (filler that doesn't blunt the threat), with its levels set for its floor. Elites
  and bosses are fully hand-made. The Balance Report checks generated groups like hand-made ones.
- **Enemies grow with the Act:**

  | Acts | Group size | What's new |
  |---|---|---|
  | 1–3 | The player's board (3–4) | One threat per group, base moves; elites roll an affix |
  | 4–6 | 5–6 | Some groups carry two threats; elites and bosses have their level-5 branch |
  | 7–9 | 6–7 | Elites and bosses also have their level-14 upgrade, and bosses a capstone |

  No enemy gear for now: promotions and affixes carry the growth, and fights stay readable.
- **The level rule and the unit-count limits:** enemy levels follow a team that spreads its XP evenly (the Balance
  Report's expected-level line) and rise across the Act; no enemy unit is more than 2 levels above that line on its
  floor, counting floors run-wide (Act 2's floor 1 is run floor 12). A normal group fields the player's board size for
  the Act; elites and the boss field 1 more.
- **Difficulty bands:** a group's difficulty is its ratio (see v3.0, item 45): early 20–55%, mid 40–75%, late 65–90%,
  elites 85–110%, the boss 95–115%. Every group must sit in its band on both the first and the last floor of its
  stage. The Balance Report's reference boards use the levels a spread team has on that floor (levels only; the QA pass
  sets their expected curve, item 72).
- **Imperfect board check:** the Balance Report builds 16 seeded random boards per measured floor, claimed from the
  Act's pool, melee in front, at the expected levels, and fights each in the 5 trial
  formations. On both measured floors they must win at least: early 75%, mid 50%, late 35%, early elites 25%, late
  elites 20%, the boss 20%, with at most 10% draws (the boss 15%).
- **Formation check:** the Balance Report tries each reference board in several formations (front-heavy, back-heavy,
  spread, stacked on one edge). From the mid stage on (mid and late groups, early and late elites), on both measured
  floors, each formation must lose to at least one group at the expected levels: the best board of any
  reference archetype, built up to the expected levels, must fail to win in that formation (or in its mirror
  image).
- **Bosses:** designed by hand. Each Act has 2–3 possible bosses, and the run's boss is shown on the map from the
  start. Each boss has a twist that punishes one kind of build.
- **Elite affixes:** elites roll a random affix (e.g. Enraged, Shielded) on top of their group, shown in the preview.
- **Run length:** about 6 fights per path and about 25 minutes per Act; about 4 hours for the 9 Acts.

### Saving

- The run saves automatically at every stop and after every fight. The start screen offers New Run and Continue.
- Quitting mid-prep resumes at the start of that prep with the same shop and dice, so reloading can't re-roll them.
  Dice locks aren't saved: the throw comes back unlocked.
- The save records the Act (a save without one is in Act 1). Each Act's map comes from the run's seed and the Act.
- The save records each unit's level, picks, slots and gear, the Armory, each die's faces and the spare faces.

### Teaching and unlocks

- **First run:** systems appear one at a time, as the Acts open them. Units, the dice (with their locks) and training
  come first; each dice combo explains itself with a one-line tip the first time it lands; the gear shop after the
  first fights; each earned face kind when the first one is earned, with the party menu's Dice tab; promotions at the
  first level 5 (the first unit that can promote opens the popup by itself), and each later pick and gear slot when
  first reached; hearts at the first unit that falls, and the Fallen screen the first time the hearts fall short;
  higher-end gear at the first elite; Forge at the first camp; the blacksmith on the first visit; then traits and
  threats.
- **Opening tutorial (built):** while the player hasn't finished or skipped it, a new run opens with it. One prompt
  sits above the prep screen at a time, with a Skip button; the controls are the normal ones, nothing is locked.
  - **Setup:** the run starts with a Shieldbearer already on the board, and the class rotation always includes the
    Wizards. Floors 1 and 2's fights use two hand-made tutorial groups, kept apart from the normal group pools. The
    rest of the map is drawn as usual. Tutorial fights show no threat line.
  - **Fight 1, recruiting:** the dice are set so one die shows a Pyromancer (an opening triple is broken, so it joins
    at the normal level), and the prompts walk through it: claim the highlighted Pyromancer die, drag it to a back
    square so it can attack from range, then press Fight (the button is highlighted). The group is weak enough that
    this setup wins.
  - **Fight 2, positioning:** every unit's target line is shown during this prep. The prompts ask the player to move
    a unit and watch the lines change. With the Pyromancer in the back, the enemy goes for it first. Moving the
    Shieldbearer in front of it turns that line onto the Shieldbearer, and the prompt says so. The tutorial counts as done when this fight starts.
  - **Around it:** the first time a unit falls, the fight result shows a one-time line on what hearts do. The dice's
    Hold and Rethrow buttons and the gear cards carry short tooltips.
  - **Not covered yet:** the rest of the first-run teaching above (step 7).

- **Later runs:** everything is shown from floor 1.
- **Between runs:** playing and winning unlock new units, items and starting options, like Slay the Spire. Unlocks
  never add permanent power, so online stays fair: nobody's team is stronger just from playing longer.

### Leaders and boons (run variety)

Every random layer gives the player a choice (pick 1 of 3, with a reroll), and fights stay deterministic: randomness
comes before decisions, never inside combat.

- **The run, never the fight:** every leader and boon works on gold, dice, levels, hearts, gear or the map, never
  inside the simulation. Online snapshots already carry what they produce (levels, picks, gear), so online battles
  stay fair with nothing extra. Fight-changing ones (e.g. "your Rogues leap twice") wait for the team-wide fight
  bonuses, built with the fight-bonus faces (step 5f).
- **Leaders:** after New Run, once the run's 6 classes are known (the pick screen shows them), pick 1 of 3 leaders, with
  no reroll. Each has a passive that bends the run's strategy, and may later get its own gear pool. New leaders are
  unlocked between runs (step 7); until then all 6 are in the pool. (Hearthstone Battlegrounds' heroes and The Bazaar's
  hero item pools are the models.)

  | Leader | Passive | The run it pushes |
  |---|---|---|
  | **Drillmaster** | Each promotion pick comes 2 levels early: at levels 3, 12 and 18 | Early promotions |
  | **Captain** | The run starts with a unit at level 3, picked from one unit of each of the run's 6 classes | Building around one unit from the start |
  | **Banner-Bearer** | The run starts with 3 spare class faces of a class the player picks | Committing to a class |
  | **Twinbinder** | A pair's claim is +2 levels instead of +1, or +100% training XP instead of +50% | Locking dice and chasing pairs |
  | **Quartermaster** | The gear shop shows 4 pieces instead of 3, and normal and combined pieces sell for their full price (Masterwork and ability pieces still sell for half, so a shop Masterwork from Masterwork Stock can't be sold for profit) | Swapping gear freely |
  | **Treasurer** | After each won fight, +1 gold for every 10 gold held, up to +3 (the one exception to "no interest in v1") | Saving gold and spending late |

  A spare, for a later swap or unlock: **Hearthkeeper** (the run starts with 40 hearts, and each elite win restores 5).
- **Boons:** once per Act, 9 times a run, pick 1 of 3 run-wide boons, with one free reroll per pick. Each pick comes
  halfway through its Act, after floor 5, so it doesn't land with the boss's face pick. The pick opens in a panel on
  the map. A boon appears at most once per run. Boons change how the run plays rather than only adding power; early
  boons that just snowball a strong start are avoided (lesson from TFT's augments), so the Act 1 pick offers only the
  "any pick" boons. About 9 new boons, designed in step 5o, bring the pool to about 27, so 9 picks still make runs
  differ.

  | Boon | When | Effect |
  |---|---|---|
  | **Reserves Drill** | Any pick | Bench units gain a little XP after each won fight |
  | **Mentor** | Any pick | Training (a copy, a matching class face or a Training face) gives twice the training XP |
  | **Field Medic** | Any pick | The first unit to fall in each fight costs no hearts |
  | **Bounty Hunter** | Any pick | Elite wins pay 4 more gold, and their pick shows 4 cards |
  | **Long Rest** | Any pick | Each camp gives 2 of its 4 choices |
  | **Field Forge** | Any pick | Combine two normal pieces during any prep, at the usual price |
  | **Retrain** | Any pick | During prep, a promoted unit may switch to its other branch, free, once per prep; a unit with a level-14 upgrade picks it again for the new branch |
  | **Wider Ranks** | Act 2 on | +1 unit on the board |
  | **Veteran Recruits** | Act 2 on | Recruits join 2 levels higher |
  | **Old Guard** | Act 2 on | Units of level 10 and up cost 1 heart less when they fall |
  | **Masterwork Stock** | Act 2 on | Each gear-shop piece has a 1 in 5 chance to be Masterwork, at the normal price |

  All leader and boon numbers are first numbers in the run rules (`Run/RunRules.cs`, like every run number), tuned in
  the QA pass.
- **Dice boons** (step 5e) are in the pool: Loaded Dice (the first Rethrow each prep is free; the next costs 2 and
  rises as usual), Lucky Pairs (a pair also pays 2 gold), Steady Hand (a locked die gains +1 level per Rethrow it sits
  through, up to +2; as a training copy, +50% training XP per level), Extra Roll (each prep after the first has 4 rolls), Gilded Path (2 Gilded faces, of classes the
  player picks, go to the spare faces) and Fortune (Gold faces pay 7). The full rules are items 109–114 (v4.13), with
  Gilded Path changed by v5.0 and Steady Hand by v6.0 (item 159).
- **Saved:** the leader, the boons taken, and an open pick with its cards and whether its reroll was used, so a reload
  can't re-roll a pick.
- **Power budget:** gear and slots, boons, elite rewards, promotions, dice combos and earned faces are counted together
  when tuning enemy difficulty, so stacked power sources don't outgrow the enemies (lesson from TFT's Inkborn set).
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
  TPV 410. Higher levels and gear may easily overpower your squad. Proceed anyway?"

## 2. Team Power Value (TPV) and matchmaking

TPV is a rough strength estimate. It is used only to build AI rivals at the right strength for an Act and floor, and
to drive the friend-invite imbalance warning. It does not decide public matchmaking, and it is not shown on the main
HUD (only in the Online Battle modal).

### Per-unit power

$$\text{UnitPower}(u) = \Big(\text{BaseClassPower}_u \times \text{LevelMult}_{l_u} + \text{GearPower}_u\Big) \times \text{SynergyMod}_u$$

- $\text{LevelMult}_{l_u}$: 1 + 0.1 × (level − 1), so level 1 = 1.00 and level 27 = 3.60 (the same curve as a unit's power).
  The scenario and dialog texts below still mention stars; they are reworded when online
  battles are built.
- $\text{GearPower}_u$: sum of the scores of its 1–3 equipped pieces (normal, Masterwork, combined and ability pieces)
- $\text{SynergyMod}_u$: 1.00 to 1.20 based on active origin traits on the board
- Promotions add no term in v1. AI rivals (step 8) make their picks by a fixed rule.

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
  normal gear pieces. You click "Online Battle" in the top bar.
- **Matchmaking:** the system looks for rival snapshots taken at Act 1, floor 5 (±1 floor) with a similar record, not
  a late-game roster.
- **Outcome:** you test your positioning and army against a real build, watch the 2D battle at 1x/2x/4x,
  collect profile stats or cosmetics, and click "Return to Run" right where you left off.

### Scenario B: direct friend challenge with a heavy imbalance warning

- **Flow:** you send a direct invite code to a friend near the end of Act 3 (TPV 1,290, several 2★ / 3★ units,
  ability-granting gear) while your run is at TPV 440.
- **Warning modal:** before combat begins, the UI shows:
  - Your TPV: 440 vs. Friend TPV: 1,290 (Severe Imbalance, ~2.9× power)
  - Breakdown note: "Friend has higher levels, a bigger party and ability-granting gear."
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
| TOP BAR: [Act 1 • 8 stops to the boss] [Gold: 28g] [Hearts: 30] [Board 3/3] |
|          [Online Battle v] (Anytime: Progress Match | Friend Invite)        |
|          [Speed: 1x | 2x | 4x]                                     [FIGHT]  |
+------------------+---------------------------------------+------------------+
| LEFT: DICE TRAY  | TRAITS: Frostborn 2/4  Feyborn 2/4    | RIGHT: UNIT LIST |
| +--------------+ | CENTER: 7x6 GRID (LANE 0 AT THE TOP)  | (board units)    |
| |  [d]         | |    YOUR TEAM       |    ENEMY TEAM    | L3 Templar       |
| |        [d]   | | Back  Mid  Front   |  Front  Mid Back |  [*][ ]          |
| |    [d]       | | [  ]  [  ]  [  ]   |  [  ]  [  ] [  ] | L2 Priest        |
| +--------------+ | [  ]  [  ]  [  ]   |  [  ]  [  ] [  ] |  [*]             |
| [lock][lock]     | [  ]  [  ]  [  ]   |  [  ]  [  ] [  ] |                  |
| [lock]           | [  ]  [  ]  [  ]   |  [  ]  [  ] [  ] |                  |
| [Rethrow 2g]     | [  ]  [  ]  [  ]   |  [  ]  [  ] [  ] | Hover a row: the |
| [Pass]           | [  ]  [  ]  [  ]   |  [  ]  [  ] [  ] | unit card shows  |
|                  | [  ]  [  ]  [  ]   |  [  ]  [  ] [  ] | over the list    |
|                  |            Clash / Midline            |                  |
+------------------+---------------------------------------+------------------+
| BENCH (8 slots)                    | ARMORY (unequipped gear)               |
+------------------------------------+----------------------------------------+
| SHOP: [3 gear cards] [Reroll 3g] [Freeze]                                   |
+-----------------------------------------------------------------------------+
```

- **One screen:** prep and combat share this screen. During prep, the enemy half shows the team you'll fight next.
  On FIGHT, units fight where they were placed; afterwards they return to their prep spots.
- **Fight camera:** prep's panels hide during the fight, so the camera eases in (about 0.5 s) to frame just the board
  with a small margin, fitted to the screen's shape; it stays in through the result and the Fallen step and eases back
  out to the prep framing when prep shows again. Only the speed buttons stay on screen during the fight.
- **Board size and the unit pool** come from the Act (see "The run across 9 Acts"); the top bar shows the units placed
  out of the board size. There is no party level and no XP button.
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
- **Gear shop:** 3 normal pieces (5g each), Reroll (3g) and Freeze (keeps this shop through the next refresh). The
  shop refreshes for free after each won fight unless frozen; rerolling clears the freeze. A piece sells for part of
  its price.
- **Dice Tray (items 138 and 154):** the 3 dice are thrown into a wooden tray on the left of the screen, with a Hold
  tag for each in a row under the tray, Rethrow (2g, then 1 more each time in the same prep) and Pass (see "Recruiting by dice"). The bench holds 8 units;
  the Armory holds unequipped gear.
- **The throw (items 90 and 138):** the dice fly in from the tray's edge, bounce off its walls, tumble and slow down,
  then settle one after another (about 0.15s apart); locked dice stay put while the others are thrown. The last one
  tumbles about 0.35s longer when it can complete a combo. Each bounce makes a wooden clack, pitched a little
  differently each time, with dust puffs and shadows under the dice, and the last die's landing gives a small shake.
  The seed decides the result first; the throw only shows it and lands on that face, so saves and reloads don't change
  it. A combo makes the matching dice glow, links them with a line, and shows a "Pair!" or "Triple!" callout with a
  chime (one note for a pair, two rising notes for a triple). A triple's dice burst, squash
  under an 0.08s hit-stop and pop back up with a small shake, and a claimed unit with bonus levels shows them ("+1 level",
  "+2 levels", "+4 levels"; also a lone Gilded die) as it flies to the bench. Training with such a copy adds a small
  "+100% training" line over the "+N XP". A
  click during the tumble settles every die. New sounds: the clacks, the lock click, the pair chime and the triple
  jingle (`Temp_` until real ones). All timings sit on `DiceFeedbackSettings`; the throw's length is set at the
  play-check.
- **Faces** look different from class faces at a glance: Gilded faces have a gold frame, Wild a star, Gold a coin
  pile, Gear a crate, Training a scroll (Big Training a golden one) and Echo the owned unit's portrait in a ring.
- **Unit list:** on the right of prep and in the map's party menu, one row per board unit: its level and its 1–3 gear
  slots. Hovering a row shows the unit card over the list. Rows take dropped gear and training copies, so on the map
  the list is where gear and training happen.
- **Traits strip (item 154):** above the grid, each active origin with its count and next breakpoint; hovering one shows
  which units count and what each breakpoint does. A breakpoint this run's class rotation can't reach is greyed. Class
  rules are not on the strip: they sit on each unit's card (item 157).
- **The road on the card (item 162):** the unit inspector shows the whole ladder from level 1 as nodes with their
  levels: the ones reached are lit and the rest locked (5, 8, 11, 14, 17, 20, 23 and 26). Nodes can be hovered on the
  selected unit's card only (a hovered card lets the pointer through): 5 and 20 show both options, 14 both upgrades of the
  unit's branch (all four, by branch, before the branch is picked), 23 the rules on offer and 26 the other capstone (both
  before the level-20 pick). The class rule and its level-11 upgrade are on the card from the start: the
  rule's line, then the upgrade's line greyed as "Level 11: ..." until the unit reaches level 11. A level between two
  nodes gives no reward: the level badge pops with the stat gain shown.
- **The card's shape:** one card (372 px wide) for the prep screen, the map and the fight, always fully on the screen.
  The header (portrait, name, class, level, gear slots) and the XP bar stay at the top and Promote, Retrain and Release
  stay at the bottom. The stats are in two columns (Attack on a row of its own); everything between sits in a scrolling
  part that scrolls only when the card has reached the room it has (the screen below its place, 1080 px at most), with a
  thin scrollbar and the wheel; it starts at the top for each unit shown. The note about releasing hides while the
  Release button shows. A hovered card lets the pointer through (so it can't be scrolled): it goes under the row, over
  it in the lower half of the screen, or to the left of the unit list when it needs more room, with the whole screen
  height.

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
| Your friend's squad has significantly higher          |
| levels, party size or gear power. This match is       |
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
- **Above-unit cluster in fights:** segmented HP bar (every 250 HP), mana bar and a level number badge with a dark
  outline, so it stands out on fire.
- **Unit card:** level, an XP bar, its class and origin, the unit's move in one line, and a line per gear piece
  (greyed when the piece does nothing on that unit).
- **Fallen screen:** after a fight whose fallen units cost more hearts than are left, lists them with their levels and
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
    Run/                     # plain C#, no UnityEngine (own asmdef): the dice and faces, the gear shop, gold, levels,
                             # training and promotions, gear slots and the Armory, bench and board, the dungeon map and the
                             # blacksmith, hearts and retries
    Data/                    # ScriptableObject definitions: classes, origins, units, items, traits, enemy groups
    Game/                    # map, prep and battle playback components, VFX
    UI/                      # unit inspector, online battle modal, imbalance warning
  Scenes/                    # Map, and Battle (prep and combat share one screen)
  Tests/EditMode/            # determinism, levels, TPV, matchmaking
```

## 6. Build order

Steps 1 to 5.9, 5b, 5c, 5d.1, 5d.2 and 5e are built, plus step 7's opening tutorial (v5.1). v5.0 (the 9-Act run) adds steps 5h to 5o and changes 5f, 6
and 6b. The order from here: 5p.1, 5p.2, 5p.3, 5p.4, 5n, 5o, 6, 6b, 5f, 7, 8: 5o's leaders and boons should be built without tiers. Each hand-off starts with its
own yes; balance tests stay `[Explicit]` until QA.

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
5f. **Fight-bonus faces** (v5.0, item 140; items 94–95 and 120), after step 6, once the core works: the earned faces
    Bulwark, Focus and Haste, and the team-wide fight bonuses in the simulation (`TeamSetup`, `BattleEngine`) that
    fight-changing leaders and boons will use too.

5g. **QA review changes** (v4.14, items 115–119), in 2 hand-offs on Sonnet 5.5 high, each started with its own yes:
   - **5g.1 Rules:** Quickening replaces Overflow (Priest rank 7 B) and Cleric (2) loses its exception; Hollow (4)
     becomes 25% less damage below half HP; the 5 s (passive) and 2 s (cast) wait on "its move fires" pieces, with the
     "Once a fight" tag; Mirrorblade, the 13th piece, with the 7th trigger "It lands a crit". Names and lines in
     `Text.csv`. Tests: Quickening, Hollow (4), both waits, the trigger and Mirrorblade's splash.
   - **5g.2 Move preview:** hovering or dragging a unit tints the cells its move covers from that cell, for both
     teams, with the existing cell tints.
5h. **Small-board test** (v5.0, item 148), first, in 1 small hand-off: the board size per Act as a run rule (3 in
    Act 1), and Act 1's enemy groups trimmed by a rule to 3 units (elites and the boss 4), so today's Act 1 plays 3
    against 3 on the 7-lane grid. Then a play-check with the user: open and tactical, or empty? If empty, a field that
    widens with the Act is designed before 5i.
5i. **Levels** (v5.0, items 122–127, 130 and 144), in 2 hand-offs, each started with its own yes:
   - **5i.1 Level rules:** ranks become levels 1–27 (the code keeps the name rank) with the 5 × level curve and +10%
     per level; only a won fight gives XP, 1 to every unit on the board; flat training XP plus the XP the copy earned
     since it joined (`JoinRank`); the Act's XP scale (its starting level, 3 × Act − 2) on every XP gain; recruits at
     the Act's starting level; the board size and dice odds by Act; party level, party XP, the XP button, Quick Study
     and the camp's XP choice removed; no event gives XP until steps 5o and 6 design it (the Scholar left the pool, since
     gold never buys XP); hearts by level; promotion at level 5 and mastery at 14 (as data per unit in
     5j.1); enemy levels clamped to the expected level + 2; the save (version 15). Files: `Run/RunRules.cs`,
     `Run/OwnedUnit.cs`, `PrepState.cs`, `RunState.cs`, the prep and run saves, `Run/Balance/` (compiling and reading
     sensibly). Tests: each rule and the save.
   - **5i.2 Level screens:** level badges on units and cards, the XP bar on the card, the top bar without the party
     level, the text in `Text.csv`, the hearts by level in `Game/Run/HeartsView.cs`, and the Balance Report's
     expected-level lines.
5j. **Three promotion picks** (v5.0, item 128), in 3 parts:
   - **5j.1 Rules and screens (done):** picks at levels 5, 14 and 20 as data, the mastery moved to level 14 as one
     of 2 options, the pick popup for upgrades and capstones, the card's lines, the Drillmaster and Retrain changes,
     the save (enemy picks by Act moved to 6b).
   - **5j.2 The 48 second level-14 upgrades (done):** designed (v5.2, item 151, the second upgrades table in
     "Promotions"); then built in hand-offs grouped by the engine pieces they need, like step 4d. H1 (21 ability
     upgrades, the effects kit) done. H2 (9 shield, heal and treant upgrades; immunity, cleanse, mana block) done.
     H3a (10 passive upgrades) done. H3b (8 passive upgrades) done.
   - **5j.3 The 16 class capstones (done):** designed (v5.2, item 150, the capstones table in "Promotions"); then built,
     in hand-offs grouped by the new engine pieces they need (taunt, traps, coming back to life, switching sides,
     ignoring protections). C1 (capstones in the fight; 10 capstones) done. C2a (Challenge, Snares, Assassin's Edge)
     done. C2b (Regrowth, Dominate, Curse Link) done. Then the tells: F1 (capstone events) done; F2 (the looks) in 2
     hand-offs: F2a (callouts, flash, sound and the showcase fight) done; F2b (Blink, Dominate, trap, taunt and curse
     pictures) done; a play-check with the user next.
5k. **Dice rework (done)** (v5.0, items 131–136, details in item 152), in 2 hand-offs on Sonnet 5.5 high, each started with
    its own yes:
   - **5k.1 Starting dice, Training faces and the rising Rethrow (done):** the random starting faces from the run seed; the
     Training and Big Training faces, claimed by dragging the die onto a unit; Rethrow at 2, 3, 4 … per prep; `Temp_`
     face art and `Text.csv` lines; the save (version 17). Tests: the start rules, each Training case, the Rethrow
     prices and the save.
   - **5k.2 Spare faces and earned faces (done):** the spare faces and placing one on a die (the replaced face goes to the
     spares; its screen is step 5l); Carve replaced by a class face of the player's choice; the Banner-Bearer's 3 spare
     faces; Gilded by class (merchant and elite cards, Gilded Path); merchant, elite and event faces to the
     spares; the random face kinds; the face placer and the carve removed for one class picker; the save (version 18).
     Until 5l, spare faces gather but can't be placed. Tests: the spares, each source and the save.
   - The Act boss's face pick moved to step 6b.
5l. **The party menu (done)** (v5.0, item 137, details in item 153), in 2 hand-offs on Sonnet 5.5 high, each started with its
    own yes:
   - **5l.1 Rules and screen (done):** swapping any two die faces (`DiceTray`, `RunState`, saved), the tab bar, the Dice
     tab's die nets and spares, dragging faces with a plain ghost and a refusal toast, Esc and the dimmed map, the
     `Text.csv` lines. Tests: the swaps, the Gold and Gear limit, map only and the save.
   - **5l.2 Feel and play-check (done):** the 3-channel feedback (lift, glow, squash-pop, burst, the replaced face's flight,
     the shake, the sounds) on `DiceTabFeedbackSettings`, the new-faces badge, hover lines; the user's play-check
     passed.
5m. **The Dice Tray** (v5.0, item 138, details in item 154), in 2 hand-offs on Sonnet 5.5 high, each started with its
    own yes:
   - **5m.1 Layout and art:** the tray on the left of prep with the dice at their rest spots, the Hold tags, rolls,
     Rethrow and Pass under it; the traits strip above the grid; the threat box, board labels, "Show targets", leader
     and boons and the gear shop row moved; `Temp_DiceTray` and `Temp_DieShadow` art. The in-place tumble still plays.
   - **5m.2 The physical throw:** `DiceThrowPath` (the flight from the tray's edge, wall bounces, slowing, settling on
     the rest spot), the shadows, one roll sound per throw (`SoundCue.DiceRoll`, `Audio/DiceRoll.mp3`), dust on each bounce, the last landing's
     shake, the timings on `DiceFeedbackSettings`. Tests: the path stays inside the walls, ends on its spot, and is the
     same from the same seed. Then a play-check with the user, which sets the throw's length.
5n. **Gear shop** (v5.0, items 129 and 139): 3 cards and the new prices. It comes after 5p.4, which took over the
    gear slots opening at levels 8 and 17 (with the camp Forge opening the next slot early).
5o. **Leaders, boons and camps** (v5.0, items 145–147): the leader changes, one boon pick per Act after floor 5, the
    reworded boons, Quick Study removed, the camp's 4 choices; about 9 new boons designed with the user first, then
    built.
5p. **The roster pivot** (v6.0, items 156–165), in 4 hand-offs, built in the order 5p.1, 5p.2, 5p.3, 5p.4, 5n, 5o and all before 6, on Sonnet 5.5 high, each started with
    its own yes; balance tests stay `[Explicit]` until QA:
   - **5p.1 No tiers, the new roster and the dice** (2 hand-offs: A, the rules, data, save, report and tests, and B, the screens and feel (the triple pop, the bonus tag, the training line and the six Captain cards), are both built; accepted by the user on 2026-12-12 without a play-check): tiers come out of the roughly 31 scripts that use them (unit data,
     the dice roller and `DiceTray`, `ClassRotation`, the odds in `RunRules`, `Run/Balance/`, the unit assets and the
     inspector); each unit gets a first Act (1, 4 or 7) and the pools by Act (8 → 16 → 24); a class face shows a unit of
     its class from the current Act's pool; pairs, triples and Gilded give bonus levels or a training bonus (item 158);
     Captain, Steady Hand and Twinbinder reworded (item 159); the Balance Report on levels only. Tests: the pools by
     Act, each bonus form and the stacks, the origin pairs a rotation keeps, and the save.
   - **5p.2 Class rules** (2 hand-offs, both built: **A**, the engine; **B**, the card): the 8 class traits
     become always-on class rules on every unit of the class (enemies too), each copy for itself, each with its upgrade
     from level 11. **A (built):** `BattleState.HasClassRule` and `HasClassUpgrade` replace the class breakpoints (the
     upgrade needs `TraitRules.CLASS_UPGRADE_LEVEL`, 11, which is a unit's level, its rank in the simulation); the class
     counts and `CLASS_SMALL`/`CLASS_FULL` leave `TraitCounts.cs` and `TraitRules.cs`; the traits strip shows origins only
     (`Trait.cs` is gone: the strip uses `UnitOrigin` directly) and the 16 class breakpoint lines leave `Text.csv`; the
     Wizard's upgrade gives its mana to the nearest ally with a mana bar. A unit grown in a fight (a treant, a thornbush)
     has no class rule, and a Dominated unit keeps its own. Tests: one per rule and per upgrade (level 10 without it, 11
     with it). **B (built):** the unit card shows the rule's line and the upgrade's line (`ClassRuleText`; the upgrade greyed
     below level 11, lit from it; none for a Monster or a unit grown in the fight; enemy roster units show theirs), the Ranger's
     range number includes the upgrade's cell, the Druid's Thorns number is the one the thornbush gets, and the Shadow Step,
     Regrowth and Curse Link capstone lines name the class rule. A hovered card that would run off the screen moves to the
     left of the unit list. Three later units get nothing from their rule: the Acolyte (its move only shields), the
     High Priest (a passive, never casts a heal) and the Frostcaller (a passive, no mana bar). They join in Acts 4 and 7;
     what to do about them is settled with the Act 4 wave design, and until then their rule does nothing. Ascension (5p.4)
     should offer only rules that work on the unit.
   - **5p.3 The four second effects** (item 160), in two hand-offs:
     - **A (built):** the rules, unit data, card text and tests: burning cells (new events `CellFireLit` and `CellFireEnded`),
       Cleanse one (effect kind `Cleanse`; Cleansing Halo stays as it is), Cleave's attack speed (status `CleaveSpeed`) and
       the Pickpocket's mana slow (status `ManaSlow`), the Fireball, Cleave and Mend moves with all their branches, and
       the burn fix (a new burn on a Burning unit keeps the pulse rhythm, so an Emberborn attacker faster than 20 ticks
       burns again). Tests: one per effect.
     - **B (built, accepted by the user on 2026-12-12 without a play-check):** the fight visuals and sounds, in the bullet "The second effects' looks"
       under the capstone pictures. One new event ends the list, `Cleansed` (the freed unit and who cleansed it), told when a Mend or
       Cleansing Halo cleanse really removes something, so a status that only runs out has no flash. Five new library entries
       (`cell_fire`, `cell_fire_edge`, `burning`, `cleanse`, `cleave_wind`) and five bought sheets in `Art/VFX`. The status events now also
       feed the unit's shown mana, so a Mana block and a Mana slow show on the mana bar as the rules say.
   - **5p.4 Levels 11, 23 and 26 and the road on the card** (items 161–162), in two hand-offs:
     - **A (built):** the rules, save, tests and text. Ascension at 23 (`ClassRuleFit` picks the rules that work on the
       unit), Legend at 26, the gear slots at levels 8 and 17 (taken out of 5n; a forged slot isn't added on top), and the
       ladder's 8 milestones with their state (`UnitLadder`). Save version 20; a version 19 save loads with no Ascension
       and the slots its units' levels give. Levels above about 5 can't be reached in Act 1, so this is proved by tests.
     - **B (built, play-check with the user to come):** the road on the card (in its scrolling part, with the hovers in
       4.1), the Ascension popup's cards (1 to 5, wrapping into rows), the card's lines for the ascended rule and Legend's
       capstone, the level-up pop with the stat gain on every level-up (after training and after a won fight), bigger at a
       milestone with the line naming what it brings (the result card waits 1.5 s after a fight's level-ups, so they are
      not covered), and the capstone callouts' throttle counting each capstone apart. The
       level 11 node's badge pop is that milestone pop (the class rule's upgrade itself is built in 5p.2 A). On the road a
       star is a pick, a square a gear slot and a diamond a class rule (11 and 26).
6. **Act 1 content and balance:** the 10-floor map, the threat cores and the rules that grow groups from them, elites
   with random affixes, 12+ events, and 2–3 possible Act 1 bosses, each with a twist. Enemies are monsters, so the
   cores draw on the two monster packs (about 34 types), and this step decides whether monsters get moves of their own
   or keep copying roster moves.
6b. **Acts 2–9:** the run continues past the Act 1 boss. Each Act gets its own map, cores, elites, events and bosses;
    the existing 16 units join in Acts 4 and 7 (v6.0); the Act boss's face pick (item 135); enemy promotion picks by Act (elites and bosses a branch from Act 4, an upgrade
    from Act 7, bosses a capstone; which units count as bosses for Dominate's 1 s) and two-threat groups by Act; the save records `act`. Designed in its own planning
    session after step 6, probably a few Acts at a time.

7. **First-run teaching and unlocks between runs.** The teaching covers threats, in the order of section 1 ("Teaching
   and unlocks").
8. **Online (after the Act 1 slice):** friend codes or links that carry the whole team snapshot (no server needed), then
   the progress-matched queue on a backend.
