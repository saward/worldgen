using System.Text.Json;
using WorldGen;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.SetMinimumLevel(LogLevel.Warning);
var app = builder.Build();

ulong seed = (ulong)Random.Shared.NextInt64();
if (args.Length > 0 && ulong.TryParse(args[0], out var s)) seed = s;

var worldLock = new object();
World world = Gen.Generate(seed);

var json = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

app.MapGet("/", () => Results.File(Path.Combine(app.Environment.ContentRootPath, "wwwroot", "index.html"), "text/html"));

app.MapGet("/api/info", () =>
{
    World w;
    lock (worldLock) w = world;
    return Results.Json(new
    {
        w.Seed,
        width = World.W,
        height = World.H,
        regionSize = World.RegionSize,
        regionsX = World.RegionsX,
        regionsY = World.RegionsY,
        terrain = T.All.Select(t => new { t.Name, t.C1, t.C2, t.Water, t.Detail, t.DetailChance }),
        features = F.All.Select(f => new { f.Name, f.Glyph, f.Color, f.Big }),
        pois = w.Pois.Select(p => new { p.Type, p.Name, p.X, p.Y, p.Desc }),
        regionNames = w.RegionNames,
    }, json);
});

// One region of tiles: 128*128 * [terrain:u8, feature:u16le] = 48 KiB.
app.MapGet("/api/chunk/{cx:int}/{cy:int}", (int cx, int cy) =>
{
    if (cx < 0 || cy < 0 || cx >= World.RegionsX || cy >= World.RegionsY)
        return Results.NotFound();
    World w;
    lock (worldLock) w = world;
    const int S = World.RegionSize;
    var buf = new byte[S * S * 3];
    int o = 0;
    for (int y = 0; y < S; y++)
    {
        int row = (cy * S + y) * World.W + cx * S;
        for (int x = 0; x < S; x++)
        {
            buf[o++] = w.Terrain[row + x];
            ushort f = w.Feature[row + x];
            buf[o++] = (byte)f;
            buf[o++] = (byte)(f >> 8);
        }
    }
    return Results.Bytes(buf, "application/octet-stream");
});

app.MapPost("/api/regen", (HttpRequest req) =>
{
    ulong ns = req.Query.TryGetValue("seed", out var sv) && ulong.TryParse(sv, out var p)
        ? p : (ulong)Random.Shared.NextInt64();
    var w = Gen.Generate(ns);
    lock (worldLock) world = w;
    return Results.Json(new { w.Seed }, json);
});

Console.WriteLine($"WorldGen viewer: {app.Urls.FirstOrDefault() ?? "http://localhost:5080"}");
app.Run();
