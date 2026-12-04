using Godot;

public record Villager(string Name, string Role, float X, string Color, string Greeting, string Question, string Reply);

public static class Story
{
    public static readonly Level Lobby = new("Lantern Rest", "THE FOREST OUTPOST", "f4d499",

        "You wake on a cot with rain on the roof. A lantern burns beside your pouch. You remember the flash, and nothing that came before it.",
        "", new[] { new Rect2(0, 360, 1312, 32) }, System.Array.Empty<EnemySpawn>(),
        System.Array.Empty<ShardSpawn>(), Vector2.Zero, new Vector2(1222, 360));

    public static readonly Villager[] Villagers =
    {
        new("Mara", "INNKEEPER", 327, "f3aa79",
            "Easy. The watch found you under the pines. Your pouch was still tied shut when they brought you in.",
            "Did anyone see what happened?",
            "Only a flash over the old road. The light came from the direction of Elarion. You were the only traveller we found."),
        new("Tovin", "OUTPOST GUARD", 610, "84c6bc",
            "If you're going beyond the gate, watch for the orange glow. That's when a creature is about to strike.",
            "How do I get past the bigger ones?",
            "Let them finish their attack, then step in while they recover. When you see a lit beacon, touch it. It can guide you back."),
        new("Ilyra", "CRYSTAL SCHOLAR", 901, "cca4ff",
            "That mark on your pouch is old Elarion script. The shards may remember what you've forgotten.",
            "Where should I look?",
            "Follow the road into Mossbank Path. Bring three shards to the next seal. If a guardian holds the seal, you'll have to face it first.")
    };

    public static readonly string[] MemoryTitles =
    {
        "A flash in the hall", "The last rider", "Your father's warning", "The fracture", "The crown and the seal"
    };

    public static readonly string[] MemoryFirst =
    {
        "You are barefoot on cold tile. Across the hall, someone lifts a crown. Then every window goes white.",
        "A rider stops beside the palace steps. You fasten an Elarion lamp to the saddle and ask him to light the road home.",
        "You stand with your father below the shrine. He lays his palm on the pillar and asks you to listen.",
        "A hairline crack crosses the floor beneath your feet. When the pillar breaks, you hear the city bells ring once.",
        "You see the coronation hall again. This time you recognise the hands reaching for the crown. They are yours."
    };
}

