using Godot;

public record RouteSecret(string Name, string Note, Vector2 Feet, int Chapter, Vector2 Trailhead, string Hint)
{
    public int Flag => 1 << Chapter;
}

public static class Discoveries
{
    public const int All = 31;
    public const int RiderLamp = 1 << 1;
    public const int DummyX = 740;
    public static readonly int[] Sections = { 2, 1, 2, 0, 0 };

    public static RouteSecret At(int chapter, int section, Vector2 feet, Vector2 trailhead)
    {
        if (section != Sections[chapter]) return null;
        return chapter switch
        {
            0 => new("The watch's lost rations", "A watchman hid supplies here when the road closed.", feet, chapter,
                trailhead, "Watch marks climb the ledges above the road."),
            1 => new("The last rider's lamp", "The lamp bears Sela's mark. Bring it back to her at Lantern Archive.", feet, chapter,
                trailhead, "A gold thread is caught on the branches overhead."),
            2 => new("The reverse inscription", "The shrine's first keepers built two relays so either path could reopen the seal.", feet, chapter,
                trailhead, "Faint shrine markings continue above this ledge."),
            3 => new("The miner's hideout", "A journal tells how the miners got their families past the barricade. Deepglass Edge lies beside it.", feet, chapter,
                trailhead, "A miner's lantern glows below. Drop down to the lower ledge."),
            _ => new("The evacuation ledger", "These names record who left the city through the flooded tunnels.", feet, chapter,
                trailhead, "The evacuation arrows point up to a balcony.")
        };
    }
}

