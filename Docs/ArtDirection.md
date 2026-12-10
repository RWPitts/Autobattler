# Art Direction: Storybook Shards

**Status:** Look chosen from mockup A (9b07251); map layout from A2. The world premise is still a proposal.

## Statement and tone

Cute, ink-outlined heroes adventuring across the floating shards of a broken world. Cozy places, real danger.

## World premise (proposal)

The world broke into floating shards. Each Act is one realm.

- **Act 1, Wildwood:** wolf, spider, bat, beetle, snake, fairy, plant, mantis, bee.
- **Act 2, Drowned Coast:** crab, jellyfish, turtle, octopus, blowfish, snail, slime.
- **Act 3, Ashen Wastes:** scorpion, cactus, lizard, golem, skeleton, ghost.

## The four pillars

1. **Ink and chunk.** A 3px ink outline `#1A1426`. A 4px sticker shadow straight down, with no blur. Corners of
   12-16px.
2. **Warm light in a cool world.** The void is `#1E2140`. Gold `#F2B33D` marks anything interactive. Cards are cream
   `#FFF1D6`.
3. **Places, not symbols.** Stops are drawn as small places.
4. **Everything breathes.** Things bob, shards drift, embers float. Hover lifts and glows.

## Colour per realm

Each realm has one key colour pair:

- Wildwood: moss and amber.
- Drowned Coast: teal and coral.
- Ashen Wastes: rust and violet.

## Fonts

- **Lilita One** for titles, names and numbers.
- **Nunito** for body text.
- The runner-up is Baloo 2 800. Fredoka was rejected as too soft.

## What each screen becomes

- **Map:** one continuous realm, crossed left to right toward the boss's lair. The boss card sits at the lair. The
  hover preview sits beside the stop. The top bar shows "N stops to the boss".
- **Battle:** the board stands on a shard platform before a realm background, with stone-tile cells.
- **Prep:** unit cards are outlined trading cards with cream faces.
- **Menus:** the same frames, plus a key-art title screen.

The title screen uses `Assets/Art/Title/TitleWide.png` as a full-bleed scene, with the wordmark centered above the floating battlefield and the main actions centered below it.

Built-in ImageGen prompt, with `TitleKeyArt.png` as the illustration reference:

> Make a single full-bleed 16:9 main-menu background for the same indie fantasy autobattler shown in the reference. Recompose the supplied square key art into a widescreen cinematic tableau. Preserve the chunky ink-outlined storybook characters, palette, Wildwood trees, bat, mossy beetle, floating violet shards and amber fractures. This is ONE continuous illustration from edge to edge. The left middle has the same recognizable adventuring party, the right middle has the beetle and bat, facing inward across a split stone platform. Keep the center of the top 24% largely calm deep indigo sky to accept a game logo added separately. Let the characters and lit platform occupy y=30 to 69%. The bottom 31% falls naturally into subdued indigo distance, low contrast with few details behind the menu buttons that will be placed at bottom center. The sides can have waterfall spray and fragments in the void. Draw no title, text, controls, frames, interface, or letters. Use atmospheric lighting that connects the entire canvas, with warm light on the character silhouettes and a cool indigo void anchoring the composition.

## What to buy

- A cartoon fantasy GUI kit. Check Layer Lab's own GUI kits first, since they match the heroes' line.
- A background set per realm.
- Stop prop art.

## The biggest risk

Check the monster packs' style against the heroes before buying them on 2026-12-02. Pixel art would clash.

## Mockups

- `Docs/Mockups/ArtDir_A_StorybookShards.png`: the look.
- `Docs/Mockups/ArtDir_A2_FlatRealm.png`: the map.

## Wildwood arena art pass

Normal fights use `Assets/Art/Map/WildwoodArena.png`. The title screen uses the Steam key art and wordmark.

Built-in ImageGen prompt for the arena:

> Create a 16:9 2D game background for Shattered Realms, Wildwood floating forest shard arena, flat ink-outlined storybook cartoon, moss and amber in a deep indigo void. Slight elevated game camera. Center x=25–75%, y=13–72% is a broad flat muted dark moss clearing with very little detail for a tactical grid rendered by the game. The bottom around y=82% shows a clear jagged cliff silhouette, exposed violet rock and a few restrained amber fissures. Frame subtly with small trees at left/right. Low value contrast, soft distant silhouettes. Full bleed, no characters, text, icons, interface, or grid. Pure image asset.

## Wildwood route art pass

The campaign map uses `Assets/Art/Map/WildwoodRoute.png`. The game draws the routes, stop art, and party token over the painted clearing.

### Elite and boss arenas

Elites fight in the watchtower courtyard. The boss fight takes place beyond the fractured gate. Both use the same board framing as the normal Wildwood arena.

Built-in ImageGen prompts, using the normal arena and the corresponding landmark as references:

- **Watchtower**: Paint a 16:9 empty tactical battle arena outside a Wildwood elite watchtower on a floating forest shard. Match the regular arena reference's framing and perspective: the flat quiet ground fills x=25 to 75%, y=22 to 77% for the live grid, and show fractured violet rock along the lower edge. Put the landmark's moss-roofed watchtower at the far left, weathered palisade and amber lanterns along the edges, olive forest, cool indigo beyond. Ground is quiet muted olive and stone with gentle value variation. Hand-painted ink-edged storybook fantasy, no figures, signs, letters, UI, or tactical grid.
- **Boss gate**: Paint a 16:9 empty tactical battle arena viewed three-quarters overhead from inside the Wildwood boss's ancient basalt gate. Match the arena reference's exact visual framing, vanishing angle, broad quiet ground in the central x=25 to 75%, y=22 to 77%, low value-contrast center for a live grid, and visible fractured cliff edge along the lower 20%. Use the portal reference for violet columns and a narrow luminous amber fissure. Put broken pillars and dim amber channels near the upper and side perimeter, distant indigo void behind, quiet desaturated purplish flagstone and moss in the entire center. Painted ink-edged storybook fantasy, restrained highlights outside the board. No characters, signs, letters, UI, or tactical grid.

Built-in ImageGen prompt, with `WildwoodArena.png` as the style reference:

> Shattered Realms Wildwood route-map background game asset, 16:9, based on the supplied Wildwood battle illustration as STYLE reference only. A single broad floating forest shard, viewed from a high three-quarter overhead angle like a tabletop campaign map. Show the full silhouette, stretching left to right and nearly filling the frame. It must have one extremely broad, visually quiet, contiguous low contrast muted moss-green ground across x 2–95% and y 24–79% for dynamically drawn branching paths and stop icons. Keep all trees and rocks out of that entire zone. Border the rear edge and the two sides with ink-outlined gnarled trees and mossy rocks. Below y 82%, show an irregular violet stone cliff lip with warm amber fissures, and dark indigo void and distant shard silhouettes around the perimeter. Add only a subtle dark rocky rise near the far right behind the final destination, outside the clear play space. Cozy storybook fantasy, restrained highlights and broad painted forms. No roads, lines, buildings, markers, text, characters, symbols or UI.

### Wildwood landmarks

The seven stop landmarks in `Assets/Art/Map/Landmark_*.png` share the Wildwood route's palette and replace the earlier stop illustrations in the map, legend, and boss progress chip.

Built-in ImageGen prompt for the source atlas, with `WildwoodRoute.png` as the style reference:

> A production sprite atlas for Shattered Realms' Wildwood campaign map, 4 columns by 2 rows of equal cells, landscape 2:1 canvas, genuine transparent background. Exactly seven isolated miniature LANDMARKS, with cell 8 empty. Use the supplied Wildwood route as style reference only. Chunky silhouettes, dark ink edges, simple hand-painted shading, violet basalt, olive moss, warm amber light. Colors are vivid enough to read when scaled to 40 px. Each icon centered in its cell with ample clear transparent padding, no objects touch or cross the cell boundaries. Each has flat compact feet and a very small terrain base, no giant ground disk. Fixed three-quarter front view, same soft upper-left light. Reading order from left to right: (1) FIGHT: little palisade arena with two crossed steel swords and a red pennant, (2) ELITE: tall rough violet watchtower with orange pennant and a narrow glowing slit, (3) EVENT: single pale blue rune monolith with a large cyan spiral on the face and two stones, (4) MERCHANT: teal-and-cream striped covered wooden wagon and one wheel, (5) BLACKSMITH: open charcoal forge with a large dark anvil and orange fire, (6) CAMP: leafy green triangular tent next to a warm fire, (7) BOSS: imposing ancient purple portal between two jagged basalt pillars, a bright vertical amber fissure at center, (8) completely empty transparent. No captions, frames, dividing lines, figures, words, or letters. Keep them legible and different from each other.

## Placement tile art

The battle board tints `Assets/Art/UI/PlacementStone.png` blue-gray and clay-red to mark the two teams.

Built-in ImageGen prompt:

> Create a single game-ready placement tile sprite on a genuinely transparent background. Center one broad rectangular hand-painted basalt paving slab, axis-aligned, straight-on top-down view, with only a very shallow visible bottom bevel. The slab fills almost all of the square canvas, with tight even transparent margins of about 2 percent and barely clipped corners. Use only neutral grayscale for tinting in the game. Soft mid-light gray broad face, very subtle stone grain and one tiny chipped edge, restrained pale rim on top and dark graphite rim on bottom. Chunky readable shape at around 100 pixels wide, in a painted storybook fantasy style. The entire middle must stay plain and quiet for character sprites. Even silhouette and minimal corner clipping so 42 adjoining copies read as a coherent paved grid. No moss, no text, no symbols, no lighting outside the stone, no floor or drop shadow beyond its silhouette. Single sprite, square canvas; it will be mildly squashed vertically in game.

Ten cells alternate with `Assets/Art/UI/PlacementStoneChipped.png`, made with built-in ImageGen using the original tile as the edit reference:

> Edit the reference into one alternate game tile sprite. Keep the exact square canvas, transparent background, rectangular tile bounds (about x=1%–99%, y=10%–92%), grayscale brightness, upper bevel, lower bevel, and nearly all of the quiet gray face. The sole notable change is a small angular chip in the stone's lower-left edge, spanning about 10% of the tile width and 5% of its height, with a dark chipped facet. Add a subtle shallow hairline scratch next to that chip. One neutral grayscale paving slab on transparent background, no shadow outside the silhouette, for alternating with the original on a tactical board.

## Leader portraits

The six transparent 256 px portraits live in `Assets/Art/UI/Leaders/Leader_<Name>.png` and appear on the leader selection cards and in the map and battle preparation bars. The source atlas reads left to right across each row.

> Create one transparent sprite atlas for six Shattered Realms leader UI icons, exactly 3 columns by 2 rows of equal cells, with a true transparent background. Match the supplied fantasy game key art: chunky ink outlines, hand-painted flat color blocks and warm highlights, like recognizable chibi adventure characters. Six separate square-compatible shoulder-up portraits, large faces, simplified features, with crisp silhouettes and high contrast readable at 50 pixels. Each isolated in its own cell, with generous transparent margins, no square plates, no round medals, no text or letters. Top row left to right: Drillmaster, a grizzled stern instructor with rust-red scarf, broad gray mustache and whistle; Captain, a bold woman with cobalt cloak, gold-trimmed steel helmet and a broad upright shield at one shoulder; Banner-Bearer, a youthful elf scout with forest-green hood and a small diagonally raised green-and-ivory standard behind one shoulder. Bottom row left to right: Twinbinder, a purple-hooded mystic with pale lavender eyes and two chunky paired lavender dice near one shoulder; Quartermaster, a broad friendly smith with burnt-orange leather apron, dark goggles on forehead and chunky blacksmith hammer at shoulder; Treasurer, a round older merchant with plum hat, gold spectacles and a raised golden coin. Keep the character heads as dominant readable masses. Fixed front-facing three-quarter angle, unified outline weight, distinct palettes and silhouettes.
