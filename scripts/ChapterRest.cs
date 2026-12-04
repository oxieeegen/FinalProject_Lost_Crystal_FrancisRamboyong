using Godot;
using System.Linq;

public record Refuge(Level Level, Villager[] People, string[] Buildings, int Biome);

public static class ChapterRest
{
    public static readonly Villager Smith = new("Riven", "BLACKSMITH", 626, "efaf77",
        "Forge shards pay for crafting. To upgrade a bow, bring me fletching shards.",
        "Where do I find shards?", "Monsters carry forge shards. Chapter boss chests carry fletching shards, and some elite caches hold one.");

    public static readonly Villager[] StartingPeople = Story.Villagers.Append(Smith with { X = 1061 }).ToArray();
    public static readonly Refuge[] Stops =
    {
        Build("Ember Watch", "BORDER POST", "ffc68f", 0, "The watch has relit the fires on the old forest road.",
            "Nera", "SCOUT", "Keep to the marked branches. The thicket shifted after the Sovereign fell.", "WATCH FIRES", "FORGE", "TRAIL GATE"),
        Build("Lantern Archive", "FOREST SHRINE", "d7f1a0", 1, "An empty lamp hook stands amid the lanterns of a quiet grove.",
            "Sela", "LAMPKEEPER", "The old shrine doors respond to Crystal Pulse.", "LAMPLIGHT", "FORGE", "WAYSTONE"),
        Build("Pilgrim's Shelter", "LOWER SHRINE", "c5b7ff", 2, "The pilgrims left beds and tools for the descent.",
            "Orin", "PILGRIM", "The old mine lifts lead to tunnels beneath the road.", "PILGRIM HALL", "FORGE", "LOWER STAIR"),
        Build("Deepwater Refuge", "CAVE OUTPOST", "86dfed", 3, "A fire still burns beside the underground reservoir.",
            "Vessa", "MINER", "Beyond the gate, the road to Elarion splits. The upper ledges skirt the old lift. The flooded cut below hides a cache.", "PUMP HOUSE", "FORGE", "CITY ROAD"),
        Build("First Light", "RESTORED ELARION", "ffd2a1", 4, "People emerge from the shelters into the restored courtyards.",
            "Mara", "KEEPER OF THE GATES", "The warning bells brought us to safety. Now they can welcome everyone home.", "GATE HOUSE", "FORGE", "THE SEAL")
    };

    private static Refuge Build(string name, string region, string color, int biome, string opening,
        string resident, string role, string dialogue, params string[] buildings)
    {
        var level = Story.Lobby with { Name = name, Region = region, Color = color, Opening = opening };
        return new Refuge(level, new[] { new Villager(resident, role, 360, color, dialogue, "", ""), Smith }, buildings, biome);
    }
}

public static class Smithing
{
    public const int MaxRank = 3;
    public const int MaxShards = 999;
    public static int Rank(int ranks, Sword sword) => (ranks >> (2 * (int)sword)) & 3;
    public static int Cost(int rank) => 4 + 3 * rank;
    public static int Advance(int ranks, Sword sword) => ranks + (1 << (2 * (int)sword));
}

