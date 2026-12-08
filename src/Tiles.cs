namespace WorldGen;

/// Terrain is the ground layer: one byte per tile. Each entry carries two
/// colors; the client dithers between them per-tile so plains don't read as
/// flat paint.
public static class T
{
    public record struct Info(string Name, string C1, string C2, bool Water, string Detail, float DetailChance);
    public static readonly List<Info> All = new();

    private static byte Reg(string name, string c1, string c2, bool water = false, string detail = "", float dc = 0f)
    {
        All.Add(new Info(name, c1, c2, water, detail, dc));
        return (byte)(All.Count - 1);
    }

    public static readonly byte DeepOcean   = Reg("deep ocean", "#0a2740", "#0c2f4c", true, "≈", 0.06f);
    public static readonly byte Ocean       = Reg("ocean", "#11446b", "#0f3f64", true, "≈", 0.1f);
    public static readonly byte Shallows    = Reg("shallows", "#1d6f9e", "#2379a8", true, "≈", 0.14f);
    public static readonly byte River       = Reg("river", "#2677a6", "#2d81b0", true, "≈", 0.18f);
    public static readonly byte Lake        = Reg("lake", "#1e6391", "#246b99", true, "≈", 0.12f);
    public static readonly byte Beach       = Reg("beach", "#d9c58a", "#d1bb7e");
    public static readonly byte GravelShore = Reg("gravel shore", "#8d8d85", "#83837b");
    public static readonly byte Grass       = Reg("grassland", "#55923f", "#4e8a3a", detail: "\"", dc: 0.22f);
    public static readonly byte Meadow      = Reg("meadow", "#67a84b", "#5fa046", detail: "\"", dc: 0.28f);
    public static readonly byte Savanna     = Reg("savanna", "#a9a254", "#b0a95b", detail: "\"", dc: 0.3f);
    public static readonly byte Shrubland   = Reg("shrubland", "#7d9448", "#748c42", detail: ",", dc: 0.2f);
    public static readonly byte Forest      = Reg("forest floor", "#3f7733", "#38702e", detail: ",", dc: 0.18f);
    public static readonly byte DenseForest = Reg("deep forest floor", "#2f6029", "#295a25", detail: ",", dc: 0.18f);
    public static readonly byte Jungle      = Reg("jungle floor", "#21703a", "#1c6834", detail: "\"", dc: 0.3f);
    public static readonly byte Taiga       = Reg("taiga floor", "#41705a", "#3a6852", detail: ",", dc: 0.15f);
    public static readonly byte Swamp       = Reg("swamp", "#45603c", "#3e5836", detail: "~", dc: 0.22f);
    public static readonly byte Marsh       = Reg("marsh", "#4f7352", "#577b5a", detail: "~", dc: 0.25f);
    public static readonly byte Tundra      = Reg("tundra", "#8d9c88", "#849378", detail: ".", dc: 0.12f);
    public static readonly byte Snow        = Reg("snowfield", "#e6edf2", "#dde6ee", detail: ".", dc: 0.06f);
    public static readonly byte Ice         = Reg("ice", "#b8d6e8", "#c2dcec");
    public static readonly byte Sand        = Reg("desert sand", "#dbc27e", "#d4ba74", detail: "∙", dc: 0.07f);
    public static readonly byte RockyDesert = Reg("rocky desert", "#b08d5e", "#a88556", detail: "∙", dc: 0.1f);
    public static readonly byte Badlands    = Reg("badlands", "#a06b4a", "#986343", detail: "∙", dc: 0.1f);
    public static readonly byte Hills       = Reg("rocky hills", "#8c8c7e", "#838375", detail: "∙", dc: 0.14f);
    public static readonly byte Mountain    = Reg("mountain", "#9aa0a8", "#9096a0", detail: "^", dc: 0.3f);
    public static readonly byte Alpine      = Reg("alpine", "#b9bfc6", "#aeb6be", detail: "^", dc: 0.2f);
    public static readonly byte Scree       = Reg("scree", "#73736b", "#6a6a62", detail: "∙", dc: 0.2f);
    public static readonly byte Ash         = Reg("ash field", "#5c5750", "#544f48", detail: ".", dc: 0.15f);
    public static readonly byte LavaRock    = Reg("basalt", "#3c3330", "#443a36");
    public static readonly byte Lava        = Reg("lava", "#e8601e", "#f07828", detail: "≈", dc: 0.25f);
    public static readonly byte Tar         = Reg("tar pit", "#17150f", "#1d1a12", true);
    public static readonly byte Scorched    = Reg("scorched earth", "#4c3c30", "#44352a");
    public static readonly byte Blight      = Reg("blighted ground", "#5e4a6e", "#564264");
    public static readonly byte FeyGrass    = Reg("feywild grass", "#3fae8c", "#38a684", detail: "\"", dc: 0.25f);
    public static readonly byte CrystalFld  = Reg("crystal field", "#8fb6c6", "#9dc2d0");
    public static readonly byte MushSoil    = Reg("fungal loam", "#6e5a72", "#665268", detail: ".", dc: 0.2f);
    public static readonly byte Farmland    = Reg("farmland", "#8a6b3f", "#7f6239", detail: "=", dc: 0.3f);
    public static readonly byte Pasture     = Reg("pasture", "#6fa455", "#679c4e", detail: "\"", dc: 0.2f);
    public static readonly byte DirtRoad    = Reg("dirt road", "#9b7e53", "#93764c");
    public static readonly byte StoneRoad   = Reg("cobbled road", "#9a9a92", "#90908a");
    public static readonly byte Trail       = Reg("goat trail", "#8d7f63", "#857758", detail: "∙", dc: 0.12f);
    public static readonly byte BridgeWood  = Reg("wooden bridge", "#8a6a3a", "#815f34");
    public static readonly byte BridgeStone = Reg("stone bridge", "#8f8f88", "#86867f");
    public static readonly byte FloorWood   = Reg("wooden floor", "#a3763f", "#9a6e3a");
    public static readonly byte FloorStone  = Reg("stone floor", "#aaa296", "#a19a8e");
    public static readonly byte CaveFloor   = Reg("cave floor", "#5a554d", "#524e46");
    public static readonly byte Courtyard   = Reg("packed earth", "#95805c", "#8c7754");
    public static readonly byte Adobe       = Reg("sun-baked clay", "#b5854a", "#ac7c42");
}

/// Features are the object layer: one ushort per tile (0 = none). Trees,
/// walls, furniture, creatures — anything drawn on top of terrain.
public static class F
{
    public record struct Info(string Name, string Glyph, string Color, bool Big);
    public static readonly List<Info> All = new();

    // big: tints the zoomed-out pixel view (trees, walls — things with mass).
    private static ushort Reg(string name, string glyph, string color, bool big = false)
    {
        All.Add(new Info(name, glyph, color, big));
        return (ushort)(All.Count - 1);
    }

    public static readonly ushort None = Reg("", "", "#000");

    // ---- flora ----
    public static readonly ushort Oak        = Reg("oak tree", "♣", "#2f7d32", big: true);
    public static readonly ushort Birch      = Reg("birch tree", "♣", "#8fbf6a", big: true);
    public static readonly ushort Pine       = Reg("pine tree", "♠", "#1f5e38", big: true);
    public static readonly ushort SnowPine   = Reg("snowy pine", "♠", "#7ea88e", big: true);
    public static readonly ushort JungleTree = Reg("kapok tree", "♣", "#1d8c46", big: true);
    public static readonly ushort Palm       = Reg("palm tree", "Ψ", "#3f9950", big: true);
    public static readonly ushort Mangrove   = Reg("mangrove", "Ψ", "#4a7a4a", big: true);
    public static readonly ushort DeadTree   = Reg("dead tree", "†", "#7a6a55", big: true);
    public static readonly ushort BurntTree  = Reg("charred tree", "†", "#3a3430", big: true);
    public static readonly ushort FeyTree    = Reg("silverbough tree", "♣", "#7df0c8", big: true);
    public static readonly ushort GlowShroom = Reg("towercap mushroom", "Ω", "#b96ad8", big: true);
    public static readonly ushort Cactus     = Reg("saguaro cactus", "¥", "#4e8f4a", big: true);
    public static readonly ushort Shrub      = Reg("shrub", "τ", "#4e7a3a");
    public static readonly ushort BerryBush  = Reg("berry bush", "•", "#a33050");
    public static readonly ushort Fern       = Reg("fern", "ψ", "#3c8a46");
    public static readonly ushort Flowers    = Reg("wildflowers", "❀", "#d87ab0");
    public static readonly ushort Reeds      = Reg("reeds", "¦", "#6fa050");
    public static readonly ushort Mushroom   = Reg("mushrooms", "µ", "#b08aa8");
    public static readonly ushort Crystal    = Reg("crystal growth", "♦", "#6fd8e8", big: true);
    public static readonly ushort Crops      = Reg("crops", "∥", "#8fb040", big: true);
    public static readonly ushort FruitTree  = Reg("fruit tree", "♣", "#7fb040", big: true);
    public static readonly ushort Lilypad    = Reg("lilypads", "○", "#4a9a5a");
    public static readonly ushort Stump      = Reg("tree stump", "∙", "#8a6a44");
    public static readonly ushort Beehive    = Reg("beehive", "⌂", "#c8a040");
    public static readonly ushort Herbs      = Reg("healing herbs", "\"", "#58d858");
    public static readonly ushort StoneTree  = Reg("petrified tree", "†", "#9a9a94", big: true);
    public static readonly ushort VeinIron   = Reg("iron vein", "≡", "#b06040", big: true);
    public static readonly ushort VeinCopper = Reg("copper vein", "≡", "#3fae9c", big: true);
    public static readonly ushort VeinGold   = Reg("gold vein", "≡", "#e8c030", big: true);
    public static readonly ushort VeinSilver = Reg("silver vein", "≡", "#ccd6de", big: true);
    public static readonly ushort Windmill   = Reg("windmill", "✳", "#d8cfc0", big: true);
    public static readonly ushort Waterwheel = Reg("waterwheel", "O", "#7a5a30", big: true);
    public static readonly ushort Cage       = Reg("iron cage", "#", "#9aa2ac");
    public static readonly ushort Embers     = Reg("smouldering embers", "·", "#f08030");

    // ---- rocks & remains ----
    public static readonly ushort Boulder    = Reg("boulder", "●", "#8a8a82", big: true);
    public static readonly ushort RockPile   = Reg("loose rocks", "∙", "#90908a");
    public static readonly ushort Bones      = Reg("scattered bones", "%", "#ddd6c0");
    public static readonly ushort Rubble     = Reg("rubble", "▒", "#8f8a80");
    public static readonly ushort Driftwood  = Reg("driftwood", "─", "#9a8468");

    // ---- structure parts ----
    public static readonly ushort AncientWall = Reg("cyclopean wall", "█", "#5a5666", big: true);
    public static readonly ushort WallStone  = Reg("stone wall", "█", "#7f7f84", big: true);
    public static readonly ushort WallWood   = Reg("timber wall", "█", "#6e5633", big: true);
    public static readonly ushort WallRuin   = Reg("crumbling wall", "▓", "#767068", big: true);
    public static readonly ushort Door       = Reg("door", "+", "#b08848", big: true);
    public static readonly ushort Gate       = Reg("gate", "╦", "#8a6a3a", big: true);
    public static readonly ushort Palisade   = Reg("palisade", "#", "#7a5a30", big: true);
    public static readonly ushort Fence      = Reg("fence", "┼", "#8a6a44", big: true);
    public static readonly ushort Tent       = Reg("tent", "∆", "#a08858", big: true);
    public static readonly ushort Campfire   = Reg("campfire", "♨", "#f08020");
    public static readonly ushort Bed        = Reg("bed", "Ξ", "#b89060");
    public static readonly ushort Table      = Reg("table", "┬", "#a07840");
    public static readonly ushort Chair      = Reg("chair", "h", "#a07840");
    public static readonly ushort Barrel     = Reg("barrel", "0", "#8f6a3a");
    public static readonly ushort Crate      = Reg("crate", "■", "#96713e");
    public static readonly ushort Well       = Reg("well", "○", "#5f8fb8");
    public static readonly ushort Altar      = Reg("altar", "Π", "#d8d0b8");
    public static readonly ushort DarkAltar  = Reg("dark altar", "Π", "#7a3a8a");
    public static readonly ushort Statue     = Reg("statue", "Ω", "#b8b8b0", big: true);
    public static readonly ushort StandingStone = Reg("standing stone", "∩", "#9a9a94", big: true);
    public static readonly ushort Obelisk    = Reg("obelisk", "↑", "#50505a", big: true);
    public static readonly ushort Gravestone = Reg("gravestone", "┼", "#a8a8a0");
    public static readonly ushort Column     = Reg("fallen column", "│", "#c0b8a8", big: true);
    public static readonly ushort Anvil      = Reg("anvil", "Ŧ", "#606068");
    public static readonly ushort Forge      = Reg("forge", "♨", "#e06818");
    public static readonly ushort Stall      = Reg("market stall", "π", "#c8503c", big: true);
    public static readonly ushort Fountain   = Reg("fountain", "¶", "#6fb8d8");
    public static readonly ushort Bookshelf  = Reg("bookshelf", "≡", "#8a6a3a");
    public static readonly ushort Throne     = Reg("throne", "♚", "#d8b028");
    public static readonly ushort Cauldron   = Reg("cauldron", "U", "#3a4a3a");
    public static readonly ushort Signpost   = Reg("signpost", "‡", "#9a7a4a");
    public static readonly ushort Shrine     = Reg("wayside shrine", "Φ", "#d8c060");
    public static readonly ushort Gallows    = Reg("gallows", "Γ", "#6a5538");
    public static readonly ushort CaveMouth  = Reg("cave entrance", "◙", "#201c18");
    public static readonly ushort MineMouth  = Reg("mine entrance", "◘", "#4a4038");
    public static readonly ushort Cart       = Reg("abandoned cart", "◊", "#8a6a44");
    public static readonly ushort Dock       = Reg("mooring post", "╡", "#7a5f36", big: true);
    public static readonly ushort Ship       = Reg("sailing ship", "∆", "#e8e0cc", big: true);
    public static readonly ushort Boat       = Reg("fishing boat", "∪", "#8a6a44", big: true);
    public static readonly ushort Shipwreck  = Reg("shipwreck", "Ж", "#6a5540", big: true);
    public static readonly ushort Lighthouse = Reg("lighthouse", "♖", "#e8e4d8", big: true);
    public static readonly ushort Webs       = Reg("thick webs", "*", "#cfcfd8", big: true);
    public static readonly ushort Treasure   = Reg("treasure", "$", "#e8c030");
    public static readonly ushort Gem        = Reg("cut gems", "♦", "#d84a6a");
    public static readonly ushort Sword      = Reg("broken sword", "⁄", "#a8b0b8");
    public static readonly ushort Banner     = Reg("war banner", "¶", "#a02828");
    public static readonly ushort Brazier    = Reg("brazier", "♨", "#e8a030");
    public static readonly ushort Lantern    = Reg("glow-lantern", "☼", "#ffd870");

    // ---- creatures (static; this world is a moment in time) ----
    public static readonly ushort Deer     = Reg("deer", "d", "#c8a06a");
    public static readonly ushort Fox      = Reg("fox", "f", "#e07830");
    public static readonly ushort Rabbit   = Reg("rabbit", "r", "#d8cfc0");
    public static readonly ushort Wolf     = Reg("wolf", "w", "#aab2bc");
    public static readonly ushort Bear     = Reg("bear", "B", "#8a5a2a");
    public static readonly ushort Boar     = Reg("boar", "b", "#6a4a30");
    public static readonly ushort Moose    = Reg("moose", "M", "#7a5a3a");
    public static readonly ushort Eagle    = Reg("eagle", "e", "#d8d0c0");
    public static readonly ushort MtnGoat  = Reg("mountain goat", "g", "#d0d0c8");
    public static readonly ushort Sheep    = Reg("sheep", "s", "#e8e4da");
    public static readonly ushort Cow      = Reg("cow", "C", "#c8b49a");
    public static readonly ushort Chicken  = Reg("chicken", "c", "#e8d060");
    public static readonly ushort Horse    = Reg("horse", "H", "#9a6a3a");
    public static readonly ushort Camel    = Reg("camel", "U", "#c8a868");
    public static readonly ushort Snake    = Reg("snake", "§", "#5a9a3a");
    public static readonly ushort Scorpion = Reg("giant scorpion", "ε", "#a84a2a");
    public static readonly ushort Croc     = Reg("crocodile", "A", "#4a7a3a");
    public static readonly ushort Frog     = Reg("marsh frog", "f", "#4aa050");
    public static readonly ushort Crab     = Reg("shore crab", "c", "#d85a3a");
    public static readonly ushort Seal     = Reg("seal", "σ", "#8a92a0");
    public static readonly ushort Penguin  = Reg("penguin", "p", "#2a2f38");
    public static readonly ushort Fish     = Reg("shoal of fish", "α", "#b8c8d8");
    public static readonly ushort Whale    = Reg("whale", "W", "#3a5a7a");
    public static readonly ushort Serpent  = Reg("sea serpent", "N", "#3aa08a");
    public static readonly ushort Bat      = Reg("cave bat", "ν", "#5a5560");
    public static readonly ushort Raven    = Reg("raven", "v", "#2a2a30");
    public static readonly ushort Spider   = Reg("giant spider", "S", "#3a3a44");
    public static readonly ushort Vulture  = Reg("vulture", "v", "#7a6a5a");

    public static readonly ushort Hunter   = Reg("trapper", "☺", "#c8a878");
    public static readonly ushort WoodPile = Reg("stacked timber", "≡", "#8a6a3a", big: true);
    public static readonly ushort Villager = Reg("villager", "☺", "#e8d8b0");
    public static readonly ushort Guard    = Reg("guard", "☻", "#b8c4d0");
    public static readonly ushort Noble    = Reg("noble", "☺", "#c080d8");
    public static readonly ushort Priest   = Reg("priest", "☺", "#f0ead0");
    public static readonly ushort Fisher   = Reg("fisherman", "☺", "#7fb4d8");
    public static readonly ushort Druid    = Reg("druid", "☺", "#5aa050");
    public static readonly ushort Witch    = Reg("witch", "☻", "#9a50a0");
    public static readonly ushort Wizard   = Reg("wizard", "☺", "#5a6ae8");
    public static readonly ushort Hermit   = Reg("hermit", "☺", "#9a9488");
    public static readonly ushort Bandit   = Reg("bandit", "☻", "#a04038");
    public static readonly ushort Goblin   = Reg("goblin", "g", "#4a9a3a");
    public static readonly ushort GoblinChief = Reg("goblin chief", "G", "#3a8a3a");
    public static readonly ushort Orc      = Reg("orc", "o", "#5a7a2a");
    public static readonly ushort OrcBrute = Reg("orc brute", "O", "#4a6a22");
    public static readonly ushort Necromancer = Reg("necromancer", "☻", "#8a4ae8");
    public static readonly ushort Cultist  = Reg("cultist", "☻", "#b03060");
    public static readonly ushort Merc     = Reg("sellsword", "☻", "#d8b040");
    public static readonly ushort Harpy    = Reg("harpy", "Y", "#c8a878");
    public static readonly ushort Wyvern   = Reg("wyvern", "D", "#3a8a4a");
    public static readonly ushort Basilisk = Reg("basilisk", "ß", "#6a8a4a");
    public static readonly ushort Skeleton = Reg("restless skeleton", "z", "#e0dcc8");
    public static readonly ushort Ghoul    = Reg("ghoul", "z", "#7a9a6a");
    public static readonly ushort Steam    = Reg("steam vent", "°", "#d8ecf2");
    public static readonly ushort Wisp     = Reg("will-o-wisp", "°", "#9af0e8");
    public static readonly ushort Pixie    = Reg("pixie", "♪", "#f090d8");
    public static readonly ushort Unicorn  = Reg("unicorn", "U", "#f0ecf8");
    public static readonly ushort Dragon   = Reg("dragon", "D", "#d02020");
    public static readonly ushort Golem    = Reg("crystal golem", "G", "#9ad8e8");
    public static readonly ushort Troll    = Reg("bridge troll", "T", "#6a8a5a");
    public static readonly ushort Elemental= Reg("magma elemental", "E", "#f06018");
    public static readonly ushort Dwarf     = Reg("dwarf", "☻", "#d89050");
    public static readonly ushort HighElf   = Reg("high elf", "☺", "#ead9a0");
    public static readonly ushort WoodElf   = Reg("wood elf", "☺", "#8fc060");
    public static readonly ushort Gnome     = Reg("gnome", "☺", "#d8a868");
    public static readonly ushort Lizardfolk= Reg("lizardfolk", "L", "#aac23a");
    public static readonly ushort Runestone = Reg("runestone", "∩", "#86a8c8", big: true);
    public static readonly ushort TreeHome  = Reg("canopy home", "⌂", "#8fae4a", big: true);
    public static readonly ushort BurrowDoor= Reg("burrow door", "⌂", "#a07848", big: true);
    public static readonly ushort WallAdobe = Reg("adobe wall", "█", "#c08c50", big: true);
    public static readonly ushort Totem     = Reg("carved totem", "‡", "#d8cf9a", big: true);
    public static readonly ushort Hedge     = Reg("ancient hedge", "█", "#3f7a2a", big: true);
    public static readonly ushort RockWall  = Reg("sheer rock", "█", "#4e525c", big: true);
    public static readonly ushort Waterfall = Reg("waterfall", "≈", "#e8f4ff", big: true);
    public static readonly ushort Stepstones= Reg("stepping stones", "∴", "#b8b8b0");
    public static readonly ushort Heron     = Reg("heron", "h", "#dce8ea");
    public static readonly ushort Vines     = Reg("grape vines", "ɣ", "#7a9a40", big: true);
    public static readonly ushort SaltPile  = Reg("salt heap", "≡", "#f0efe8", big: true);
    public static readonly ushort WhaleBone = Reg("whalebone arch", "∩", "#e8e4d6", big: true);
    public static readonly ushort YanianWall = Reg("yanian wall", "█", "#5a5666", big: true);
    public static readonly ushort Obsidian  = Reg("obsidian shards", "♦", "#3a3242", big: true);

    // Unique flora species get their looks assigned at generation time; these
    // eight slots are re-skinned per world via the legend the API serves.
    public static readonly ushort[] UniquePlants = new ushort[8];
    static F()
    {
        for (int i = 0; i < 8; i++) UniquePlants[i] = Reg($"unique plant {i}", "❀", "#ffffff", big: true);
    }

    public static void Rename(ushort id, string name, string glyph, string color) => All[id] = new Info(name, glyph, color, true);
}
