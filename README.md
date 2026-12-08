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
4. **Biomes** — Whittaker-style lookup with dithered borders, beaches/shores.
5. **Special biomes** — volcanoes with lava flows, blighted land, feywoods,
   crystal fields, fungal forests.
6. **Settlements** — walled cities (keep, temple, market, smithy, housing),
   towns, villages, fishing villages with docks; all with furnished interiors,
   farms and pasture outside.
7. **Wilderness POIs** — goblin camps, orc forts, bandit camps, caves (bear/
   goblin/spider/crystal/bat), mines, ruined keeps/towers/temples, barrows,
   stone circles, druid groves, pixie rings, witch huts, wizard towers,
   hermitages, battlefields, wolf dens, spider nests, dragon lairs, oases,
   shipwrecks, lighthouses, graveyards, obelisks…
8. **Roads** — A* network between settlements, with bridges (and the odd
   troll), inns, shrines, signposts.
9. **Decor** — biome flora/fauna scatter with noise-carved clearings, plus
   8 uniquely-named plant species per world, each growing in exactly one grove.
10. **Density audit** — every land region is topped up to ≥2 POIs, every ocean
    region to ≥1 (islets, wrecks, leviathan sightings). ~750 POIs per world.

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
