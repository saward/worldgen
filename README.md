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
   (big forests, big deserts), dithered borders, beaches/shores.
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
9. **Roads + mountain passes** — every sizeable range gets a cairn-marked
   goat-trail threaded along its valleys.
   Roads: — A* network between settlements, with bridges (and the odd
   troll), inns, shrines, signposts.
10. **Decor** — biome flora/fauna scatter with noise-carved clearings, plus
   8 uniquely-named plant species per world, each growing in exactly one grove.
11. **Density audit** — the Caves-of-Qud rule, enforced: every land region is
    topped up to ≥13 POIs (coastal ≥7, open ocean ≥2) from a pool of ~35
    biome-native encounter types, so swamps fill with sunken ruins and marsh
    lights, deserts with buried ruins and nomad camps, tundra with hot springs.
    ~3,400 POIs per world.

## The centerpiece

Every world contains **the Tower of Yanel** exactly once: a cyclopean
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
