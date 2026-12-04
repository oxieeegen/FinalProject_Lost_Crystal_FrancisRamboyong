using Godot;

public enum PortalLock { Shards, Open, Relay, Pulse }
public enum TerrainFeature { None, Crumbling, Lift }

public record RouteFeature(PortalLock Lock, Vector2 Relay, Vector2 Cache, Vector2 Lore, string LoreText,
    TerrainFeature Terrain = TerrainFeature.None, Rect2 Platform = default, Vector2 LinkedShaft = default,
    RouteSecret Secret = null, EliteSite Elite = null);

public record EliteSite(EnemySpawn Spawn, Vector2 Chest, Vector2 Marker, int Flag)
{
    public const int ClaimMask = (1 << 10) - 1;

    public static EliteSite Build(int chapter, int section, Rect2 arena, Vector2 marker)
    {
        int index = chapter * 2 + (section == 3 ? 1 : 0);
        var (kind, elite, name) = (index % 3) switch
        {
            0 => (Foe.Burrower, EliteKind.BurrowHunter, "Burrow Hunter"),
            1 => (Foe.Sentinel, EliteKind.ShieldCaptain, "Shield Captain"),
            _ => (Foe.Bat, EliteKind.LanternSentinel, "Lantern Sentinel")
        };
        var spawn = new EnemySpawn(kind, arena.Position.X + 121, arena.Position.Y, 68, name, Elite: elite);
        return new EliteSite(spawn, new Vector2(arena.End.X - 25, arena.Position.Y), marker, 1 << index);
    }
}

public static class Exploration
{
    public static readonly string[] FieldNotes =
    {
        "A trail marker names Lantern Rest. The arrow pointing toward Elarion has been scratched away.",
        "The last rider tied green cloth to safe branches. Several ribbons still hang above the ravine.",
        "The lamps can guide a pulse of light through stone. Someone reversed them when the seal cracked.",
        "The miners left their tools beside a barricade facing inward. Whatever they feared was already below them.",
        "This waystone lists shelters, food stores, and a route out of the city. The seal was meant to buy people time."
    };

    public static string VillagerMemory(string name, int memories) => name switch
    {
        "Mara" => memories >= 3 ? "Travellers from the lower city say the warning bell gave them just enough time to escape." :
            "People keep asking who lit the trail again. I tell them a stranger with a familiar crest.",
        "Tovin" => memories >= 3 ? "The barricades faced inward. Our watch was trying to keep the road above the city open." :
            "The watch has recovered a lamp from the last rider. We leave it burning at the gate.",
        _ => memories >= 3 ? "The king's seal and the warning bell were meant to work together. Your memories explain why." :
            "The crown in your memory matches the mark you brought here. Tell me what the next guardian shows you."
    };
}

