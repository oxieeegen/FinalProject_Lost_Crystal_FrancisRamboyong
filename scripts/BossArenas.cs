using Godot;
using System;

public static class BossArenas
{
    public const int MiniStage = 4;
    public const int BossStage = 5;
    public const int ChestMask = (1 << 10) - 1;
    public const int ChapterChestMask = 0b10_10_10_10_10;
    public const int MaxPotions = 20;

    private record Arena(string Place, string Boss, Foe Pattern, string Opening, string Memory);
    private static readonly Arena[] Designs =
    {
        new("The Briar Throne", "Briar Sovereign", Foe.Brambleback,
            "The brambles knit themselves into a throne. Something inside it still remembers the royal crest.",
            "The shape in the hall was your father. He shielded you with his own body as the windows broke."),
        new("The Canopy Sanctum", "Nightwing Matriarch", Foe.Canopy,
            "The last rider's lamp hangs beneath the canopy. Its light wakes a creature that has nested here for years.",
            "The rider took your message to the outposts. You had asked him to warn them that the seal was weakening."),
        new("The Inner Reliquary", "The Gilded Custodian", Foe.Warden,
            "The doors behind the shrine open to a second guardian, its ward woven into the stone beneath its feet.",
            "Your father gave the custodians a final command. They were to protect anyone who came to mend the pillar."),
        new("The Silent Reservoir", "Deepglass Colossus", Foe.Keeper,
            "The old reservoir trembles. A figure of glass rises where the crystal fragments have pooled.",
            "The bell you heard was the warning to leave the lower city. Some of Elarion's people escaped."),
        new("Heart of the Abyss", "The Hollow Crown", Foe.Regent,
            "The crown falls from the Regent's shadow. Beneath the throne, the broken seal gives the darkness another shape.",
            "You remember choosing to save the people who were still below. You can finish what you started.")
    };

    public static string Number(int chapter, int section) =>
        section == BossStage ? $"{chapter + 1}-B" : $"{chapter + 1}-{section + 1}";

    public static bool IsBossStage(int section) => section is MiniStage or BossStage;

    public static int ChestFlag(int chapter, int section) =>
        IsBossStage(section) ? 1 << (chapter * 2 + section - MiniStage) : 0;

    public static Level Build(Level previous, int chapter)
    {
        Arena arena = Designs[chapter];
        return previous with
        {
            Name = arena.Place,
            Region = "BOSS ARENA",
            Opening = arena.Opening,
            Memory = arena.Memory,
            Ground = new[] { new Rect2(0, 360, 1120, 32), new(350, 294, 106, 16),
                new(574, 276, 100, 16), new(800, 294, 100, 16) },
            Enemies = new[] { new EnemySpawn(arena.Pattern, 610, 360, 265, arena.Boss, true) },
            Shards = Array.Empty<ShardSpawn>(),
            Checkpoint = new Vector2(148, 360),
            Exit = new Vector2(1045, 360)
        };
    }
}

