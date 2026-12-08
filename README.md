# WorldGen

A 2D tilemap world generator with a browser viewer. Pure generator — a static
moment in time, no simulation. The design goal is *density of interest*: a
Caves-of-Qud-style world where you never have to walk far to find something —
enforced, not hoped for.

## Run

```sh
mise run run          # or: ASPNETCORE_URLS=http://localhost:5080 dotnet run
```

Open http://localhost:5080. Optional CLI arg = seed (`dotnet run -- 42`).

## The world

20×20 regions × 128×128 tiles = 2560×2560. Generation (~5 s, deterministic
per seed) runs in stages:

1. **Heightmap** — two-level domain-warped fBm (crinkly coasts, archipelagos),
   ridged-noise mountain belts, island arcs. Sea level set by quantile so every
   seed gets ~half land.
2. **Climate** — latitude + altitude + noise → temperature/moisture fields.
3. **Rivers** — droplet tracing with carving and ponds; narrow on purpose.
4. **Biomes** — Whittaker-style lookup over broad moisture/temperature belts
   (big forests, big deserts), dithered borders, beaches/shores. Wetlands are
   a moisture quantile over the bottomlands — every seed gets real swamps.
   Two **volcanic belts** — one sub-arctic, one at the desert's edge — where
   low-frequency noise gates big irregular provinces of basalt, ash and open
   lava (fumaroles, obsidian diggers, magma elementals), with the actual
   volcano cones preferring to rise inside them. The far north stays pure
   snow, the far south pure desert; the transition latitudes burn.
5. **Mosaic** — open grassland is broken into copses, woods and pocket ponds;
   plains are a patchwork, never a void.
6. **Special biomes** — volcanoes drawn like the real thing (lobed ash fan
   skewed downwind, radiating lava-flow fingers, fumaroles), blighted land,
   feywoods, crystal fields, fungal forests — organic patches with enforced
   spacing, never overlapping circles.
7. **Settlements** — walled cities (keep, temple, market, smithy, housing),
   towns, villages, fishing villages with docks; all with furnished interiors,
   farms and pasture outside.
8. **Wilderness POIs** — goblin camps, orc forts, bandit camps, caves (bear/
   goblin/spider/crystal/bat), mines, ruined keeps/towers/temples, barrows,
   stone circles, druid groves, pixie rings, witch huts, wizard towers,
   hermitages, battlefields, wolf dens, spider nests, dragon lairs, oases,
   shipwrecks, lighthouses, graveyards, obelisks, beast dens, trapper camps,
   charcoal burners, watchtowers, flower fields, ponds, ruined villages,
   ruined cities (with squatters), necromancer towers with grave-territories,
   cultist circles, harpy roosts, wyvern eyries, basilisk galleries (statues
   mid-scream), tar pits, colossal skeletons, starfall craters, petrified
   forests, drowned causeways — and the worked world: ore veins (iron/copper/
   gold), quarries, logging camps, monasteries, apiaries, herb patches,
   windmills, watermills, toll gates, slaver caravans, mercenary companies…
   Plus **mini-ruins**: real multi-room BSP floorplans (keeps with courtyards
   and corner turrets, cloistered abbeys, colonnaded temples, long mead-halls)
   crossed with a fate — abandoned, overgrown, beast-denned, bandit-held, or
   flooded — so the same floorplan machinery yields very different walks.
9. **Scenes** — ensembles of 2–4 POIs placed in deliberate relation, with
   worn trails and debris between: a watchtower built to eye a goblin fort
   (arrows and bones in the no-man's-land), a hunter's blind watching a den,
   goblin tribes of linked camps with totem-marked patrol routes, pilgrim
   trails of wayshrines leading to a ruined fane — and, once the roads exist,
   ransacked caravans with the ambushers' lookout still watching from above.
10. **Ecology** — fauna in relation, not confetti: game trails worn from den
    to waterhole, herds with wolves trailing them, bears fishing the plunge
    pools, webs thickening toward the nest.
11. **Roads + mountain passes** — every sizeable range gets a cairn-marked
   goat-trail threaded along its valleys.
   Roads: — A* network between settlements, with bridges (and the odd
   troll), inns, shrines, signposts.
12. **Countryside** — the worked landscape around settlements: hedgerow-
    divided fields, orchards, vineyards on the warm slopes, terraced
    hillsides, shepherds' bothies out on the high pasture.
13. **Decor** — biome flora/fauna scatter with noise-carved clearings, plus
   8 uniquely-named plant species per world, each growing in exactly one grove.
14. **Density audit** — the Caves-of-Qud rule, enforced: every land region is
    topped up to ≥13 POIs (coastal ≥7, open ocean ≥2) from a pool of ~35
    biome-native encounter types, so swamps fill with sunken ruins and marsh
    lights, deserts with buried ruins and nomad camps, tundra with hot springs.
    ~3,400 POIs per world.

## Mountains & caves

Rock bands (hills / mountain / snowcapped peak) are set by **quantile over
land height**, not fixed thresholds — every seed gets real ranges. A late pass
fills the range cores with **sheer rock**: visibly built-up, impassable walls,
leaving river canyons, cairn-marked goat-trails and valley fringes as the ways
through. And tunnels: **12 cave systems** per world, carved as winding
spine-and-branch networks with chambers, underground lakes, bats and the odd
goblin or spider squatting the mid-dark. Each system's deep end holds a
discovery — natural (crystal court, glowing fungal garden, boiling pool,
unfathomed shaft) or lost (a dwarven last-forge, a tomb opened from inside, a
sealed vault, an explorer's final camp, a buried shrine).

Nothing gets sealed in: before the rock fill, every site is checked for a
walking route to open country, and anything cut off gets an access path
carved — a windy goat trail for most, and for dwarven holds a dead-straight,
runestone-lit gallery road bored right through the mountain, because dwarves
do not walk around things.

## Water & coast

Rivers are worth following: **waterfalls** (with bears working the plunge
pools), stepping-stone **fords**, **ferry crossings** with the ferryman's hut,
**heron rookeries** where the water widens around a dead tree, boats
mid-stream. The coast works for a living too: **smuggler coves** with hidden
trails inland, **reef fields** flying the masts of the ships they ate,
**sea stacks** with something nesting on the tallest, **tidal flats** with
clam-diggers, and sails out on the deep water.

## Buried halls

Architecture in the dark: five room-and-corridor complexes bored into the
mountain masses — sleeping vaults, drowned galleries, spore halls, roofed
halls with the tables still set — entered by one carved, brazier-lit doorway,
with something worth the walk in the room farthest from the light.

## Biome kits & anomalies

Each biome gets its own way of being inhabited: desert **qanat** well-lines
marching to a garden, **salt works**; swamp **boardwalks**
and **stilt villages**; tundra **whalebone camps**, **ice
caves**, **aurora stones**. Cities each carry one building no other city has —
arena, baths, college of magi, great library, gallows square, menagerie — and
their quarters trade differently. And scattered magic of place, no backstory
attached: **ley lines** of sighting stones you can genuinely align, a circle
where it is always raining, a **mirage** that promises water, **singing
stones**, a **warm hill** that never learned about winter.

## Cultures

Parts of the map belong to someone, and their home regions take their names:
two **dwarven holds** (gate-terraces carved into mountain faces, runestone
approaches, and a satellite door the dwarves sealed *from the outside*), a
**high-elf garden city** (white avenues, moon-well, sentinel outposts), a
**wood-elf weald** of three linked canopy villages with near-invisible paths,
a **gnome glade** hidden behind a grown belt of deep forest — burrow-mounds
ringing a lily pond, a shared vegetable patch, and one dotted footpath out
(plus a deep-cellar in the trees that is not discussed), and a **lizardfolk city** of sun-baked adobe
courts around a stepped ziggurat, totems, croc pens and baskers at the
waterline. All original-flavour folk; region names follow ("The Delvings of
Kharhammar", "The Sun-Courts of Xilssith").

## Landmarks

A pool of one-off set pieces — fallen colossus (with its hand reaching out of
the turf a field away), great rift with one rope bridge, sunken city in the
shallows, world-tree, crater lake with a stone-crowned island, leviathan
graveyard, giants' ring, obsidian needle, living hedge maze — of which each
world gets a random 3–5, so no two worlds share a silhouette.

## The centerpiece

Every world contains **the Tower of Yanel** exactly once: a yanian-walled
concentric ruin destroyed by the volcano that rose beneath it. Halls radiate
from the vent in a gradient of fates — molten, basalt-choked (treasure visibly
entombed), hollowed into inhabited galleries, or intact with their garrison's
bones — inside a thousand-year ash apron with frozen flow arms, toppled
colonnades, and roosting wyverns. Land or sea; at sea it rises on its own
basalt island. Six named waypoints (gates, molten halls, galleries, archive,
sanctum) appear in the POI list.

## API

- `GET /api/info` — seed, legend (terrain colors, feature glyphs), POI list, region names
- `GET /api/chunk/{cx}/{cy}` — one region, binary: 128×128 × [terrain u8, feature u16le]
- `POST /api/regen?seed=N` — regenerate (random seed if omitted)

## Viewer

Canvas with drag-pan / wheel-zoom. Far out: pre-rendered pixel map with POI
markers and region grid. Close in: DF-style glyph rendering with per-tile
color jitter and ground-texture glyphs. Sidebar lists/filters all POIs (click
to jump); hover for tile + nearest-POI info; legend button bottom-left.
`#x,y,zoom` URL hash jumps the camera.
