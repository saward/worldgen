namespace WorldGen;

/// Syllable-mash name generator with per-culture flavour. Names are the cheap
/// trick that makes a random map feel authored: "Barrow of the Pale King"
/// beats "crypt #7".
public static class Names
{
    private static readonly string[] TownA = { "Oak", "Ash", "Elm", "Thorn", "Bryn", "Mill", "Stone", "Salt", "Winter", "Summer", "Raven", "Fox", "Wolf", "Hart", "Marsh", "Fen", "Harrow", "Gold", "Silver", "Iron", "Copper", "Grey", "White", "Black", "Red", "High", "Low", "Old", "New", "Glen", "Aber", "Dun", "Kings", "Queens", "Bishops", "Candle", "Ember", "Frost", "Rain", "Gale", "Haven", "Hollow", "Briar", "Rose", "Ivy", "Alder", "Rowan", "Hazel", "Wyn", "Cael" };
    private static readonly string[] TownB = { "ford", "bridge", "mere", "shade", "stead", "wick", "thorpe", "by", "ton", "ham", "bury", "field", "brook", "water", "fall", "cliff", "haven", "gate", "market", "cross", "well", "combe", "dale", "moor", "march", "reach", "rest", "watch", "hold", "port", "mouth", "strand", "quay", "hithe", "worth", "den", "ley", "shaw", "garth", "fell" };
    private static readonly string[] GobA = { "Grak", "Zug", "Mork", "Snag", "Urk", "Gob", "Krag", "Thrak", "Bol", "Skab", "Rukh", "Gnar", "Zog", "Brak", "Durg", "Shak" };
    private static readonly string[] GobB = { "'tuz", "mash", "gut", "snik", "dreg", "'gor", "lug", "rot", "fang", "skar", "'zak", "grub", "nak", "bash" };
    private static readonly string[] ElfA = { "Aer", "Syl", "Elu", "Thal", "Lor", "Cael", "Ith", "Nim", "Fae", "Il", "Ara", "Vel", "Myr", "Eri" };
    private static readonly string[] ElfB = { "ithil", "anor", "wyn", "andel", "lorien", "ivriel", "emar", "essia", "avel", "orin", "ael", "ivorn" };
    private static readonly string[] Adj = { "Weeping", "Silent", "Howling", "Gilded", "Sunken", "Shattered", "Pale", "Crimson", "Verdant", "Ashen", "Whispering", "Forgotten", "Drowned", "Burning", "Frozen", "Thorned", "Shrouded", "Wandering", "Sleeping", "Broken", "Hidden", "Starlit", "Mourning", "Singing", "Blistered", "Hollow", "Endless", "Bleak", "Radiant", "Withered" };
    private static readonly string[] Person = { "the Pale King", "the Drowned Queen", "Old Maren", "the Nameless Saint", "King Oswic", "the Three Sisters", "Saint Elwyn", "the Last Warden", "the Grey Prophet", "Queen Islay", "the Forgotten Emperor", "Baldric the Red", "the First Druid", "Mother Hollow", "the Wandering Knight" };
    private static readonly string[] PlantAdj = { "Azure", "Weeping", "Crimson", "Moonlit", "Ember", "Whispering", "Glass", "Pale", "Thorned", "Gilded", "Midnight", "Dawnlit", "Smoking", "Singing" };
    private static readonly string[] PlantNoun = { "Fern", "Lotus", "Bellflower", "Thistle", "Orchid", "Nightshade", "Reed", "Rose", "Lichen", "Bramble", "Poppy", "Yarrow", "Sage", "Mallow" };
    private static readonly string[] BiomeNoun = { "Reach", "Expanse", "Wilds", "Waste", "March", "Veldt", "Barrens", "Weald", "Fells", "Downs", "Flats", "Heath", "Mire", "Steppe", "Verge" };

    private static readonly string[] DwA = { "Khar", "Dur", "Bal", "Thrum", "Grim", "Bor", "Dval", "Mor", "Thar", "Hjal", "Brun", "Stein", "Orm", "Vond" };
    private static readonly string[] DwB = { "dun", "gar", "heim", "fast", "delve", "berg", "hold", "deep", "hammar", "grim", "stad", "forge" };
    private static readonly string[] LizA = { "Ssa", "Zal", "Xil", "Hssi", "Ska", "Ith", "Sla", "Zex", "Ssu", "Kess" };
    private static readonly string[] LizB = { "thss", "xa", "ssith", "zal", "kesh", "ssa", "xul", "zisk", "shex" };
    private static readonly string[] GnA = { "Bimble", "Tock", "Fizz", "Wobble", "Nim", "Pip", "Dap", "Trink", "Snug", "Bobbin" };
    private static readonly string[] GnB = { "wick", "bottom", "burrow", "dell", "thimble", "pocket", "warren", "nook" };

    public static string Town(Rng r) => r.Pick(TownA) + r.Pick(TownB);
    public static string Dwarven(Rng r) => r.Pick(DwA) + r.Pick(DwB);
    public static string Lizard(Rng r) => r.Pick(LizA) + r.Pick(LizB);
    public static string Gnomish(Rng r) => r.Pick(GnA) + r.Pick(GnB);
    public static string PassName(Rng r) => r.Chance(0.5f) ? $"{r.Pick(TownA)} Pass" : $"The {r.Pick(Adj)} Pass";
    public static string Goblin(Rng r) => r.Pick(GobA) + r.Pick(GobB);
    public static string Elvish(Rng r) => r.Pick(ElfA) + r.Pick(ElfB);
    public static string Adjective(Rng r) => r.Pick(Adj);
    public static string Figure(Rng r) => r.Pick(Person);
    public static string Plant(Rng r) => r.Pick(PlantAdj) + " " + r.Pick(PlantNoun);
    public static string Region(Rng r, string flavor) => $"The {r.Pick(Adj)} {flavor switch
    {
        "ocean" => r.Pick(new[] { "Sea", "Deep", "Expanse", "Gulf", "Waters" }),
        "mountain" => r.Pick(new[] { "Peaks", "Crags", "Spires", "Fells", "Heights" }),
        "forest" => r.Pick(new[] { "Wood", "Weald", "Thicket", "Forest", "Glades" }),
        "desert" => r.Pick(new[] { "Sands", "Waste", "Barrens", "Dunes", "Scour" }),
        "swamp" => r.Pick(new[] { "Mire", "Fen", "Sump", "Morass", "Bog" }),
        "snow" => r.Pick(new[] { "White", "Frost", "Tundra", "Vast", "Stillness" }),
        "volcanic" => r.Pick(new[] { "Cinders", "Ashlands", "Furnace", "Smokes" }),
        _ => r.Pick(BiomeNoun),
    }}";
}
