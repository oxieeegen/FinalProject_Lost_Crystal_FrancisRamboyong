using Godot;
using System.Collections.Generic;

public static class Routes
{
    private record Route(string Name, int Terrain, string Story);
    private record Terrain(int[] Widths, int[] Gaps, int[] Heights, int[] Ledges);

    // Each row describes the route between six landings. Heights are relative to the stage entrance.
    private static readonly Terrain[] TerrainLayouts =
    {
        new(new[] { 414, 368, 432, 348, 394, 486 }, new[] { 82, 103, 96, 118, 88 },
            new[] { 0, -18, 2, -31, -9, 0 }, new[] { 52, 62, 50, 68, 53, 62 }),
        new(new[] { 394, 343, 411, 382, 404, 509 }, new[] { 101, 96, 114, 86, 107 },
            new[] { 0, -34, -59, -21, 9, 0 }, new[] { 61, 54, 69, 52, 60, 57 }),
        new(new[] { 410, 414, 372, 429, 350, 502 }, new[] { 94, 121, 87, 112, 109 },
            new[] { 0, 19, -19, -48, -68, -24 }, new[] { 49, 65, 61, 55, 54, 65 }),
        new(new[] { 432, 343, 390, 389, 425, 511 }, new[] { 117, 110, 106, 124, 99 },
            new[] { 0, -26, 11, -29, -54, 0 }, new[] { 64, 54, 73, 48, 65, 58 }),
        new(new[] { 399, 359, 432, 342, 399, 548 }, new[] { 132, 145, 115, 146, 140 },
            new[] { 0, -39, -9, -45, -21, 0 }, new[] { 54, 70, 58, 75, 58, 62 }),
        new(new[] { 422, 375, 356, 426, 372, 540 }, new[] { 142, 151, 150, 119, 147 },
            new[] { 0, 14, -25, -41, -65, -20 }, new[] { 58, 62, 72, 62, 70, 62 }),
        new(new[] { 430, 381, 414, 362, 429, 568 }, new[] { 160, 168, 175, 151, 178 },
            new[] { 0, -45, -12, -54, -27, 0 }, new[] { 68, 78, 56, 83, 63, 68 }),
        new(new[] { 427, 363, 375, 421, 384, 555 }, new[] { 174, 151, 168, 176, 158 },
            new[] { 0, 12, -34, -13, -57, -28 }, new[] { 63, 67, 74, 58, 82, 76 }),
        new(new[] { 442, 409, 370, 434, 391, 582 }, new[] { 170, 175, 153, 182, 169 },
            new[] { 0, -33, -65, -20, -49, 0 }, new[] { 61, 78, 69, 73, 83, 67 }),
        new(new[] { 459, 381, 416, 382, 415, 602 }, new[] { 183, 168, 173, 154, 181 },
            new[] { 0, -41, -15, -60, -37, -8 }, new[] { 73, 66, 84, 58, 76, 67 })
    };

    private static readonly Route[][] Designs =
    {
        new Route[] { new("Mossbank Path", 0, "The road east from Lantern Rest disappears beneath the moss. A shard glimmers under the ferns."),
            new("Fern Crossing", 1, "Small lights lead across the ferns. A fresh trail of slime cuts through the path."),
            new("Rootbridge", 2, "Roots weave over the ravine where an old wooden bridge once stood."),
            new("Watchfire Hill", 3, "A watchfire burns on an empty hill. Someone left the road markers facing home.") },
        new Route[] { new("The Green Road", 1, "Roots have split the old road. Your first shard pulls you across the broken stones."),
            new("Lantern Thicket", 3, "Something stirs above the lanterns. The growth below hides the road's old milestones."),
            new("Twin Canopies", 4, "The branches thin over a long drop. A ribbon of light traces the far bank."),
            new("The Last Milepost", 5, "The final rider's milepost points toward a door half-buried in roots.") },
        new Route[] { new("Outer Reliquary", 2, "The threshold responds to your hand. Warded sentinels rise from their plinths."),
            new("Hall of Lamps", 4, "The shrine's lamps ignite one at a time as you pass."),
            new("The Broken Gallery", 5, "A frieze shows the king carrying a crystal into the earth."),
            new("Antechamber", 3, "The guardian's shadow fills the last arch. Light gathers behind its broken seal.") },
        new Route[] { new("Lamplighter Descent", 6, "The shrine stair collapses behind you. Mining lamps flicker across the first chasm."),
            new("Glass Ravine", 7, "Blue crystal walls throw back your reflection with a crown you do not remember wearing."),
            new("The Echo Shafts", 8, "Bats stir in the old lift shafts. A deep vibration travels up the cables."),
            new("Vault of Roots", 9, "Roots have reached farther than the miners ever dug. Something moves beneath them.") },
        new Route[] { new("Gate of Elarion", 7, "The gates open toward you. The watch never left its posts."),
            new("Silent Courtyards", 6, "You recognise the courtyards from your dreams. The fountains are dry."),
            new("Crown Causeway", 9, "A road over the abyss leads to the palace. The shadows move against the light."),
            new("The King's Stair", 8, "You remember taking these steps on the day the seal broke.") }
    };

    public static Level[][] Expand(Level[] finales)
    {
        var chapters = new Level[finales.Length][];
        for (int chapter = 0; chapter < chapters.Length; chapter++)
        {
            chapters[chapter] = new Level[BossArenas.BossStage + 1];
            for (int section = 0; section < 4; section++)
                chapters[chapter][section] = Build(finales[chapter], chapter, section, Designs[chapter][section]);
            chapters[chapter][BossArenas.MiniStage] = ExtendFinale(finales[chapter], chapter);
            chapters[chapter][BossArenas.BossStage] = BossArenas.Build(finales[chapter], chapter);
        }
        return chapters;
    }

    private static Level ExtendFinale(Level finale, int chapter)
    {
        float end = 0;
        foreach (Rect2 ground in finale.Ground)
            end = Mathf.Max(end, ground.End.X);
        float start = end + 98 + chapter * 12;
        float groundY = finale.Exit.Y - 24;
        var platforms = new List<Rect2>(finale.Ground)
        {
            new(start, groundY, 490 + chapter * 24, 32),
            new(start + 125, groundY - 55, 137, 16)
        };
        var encounters = new List<EnemySpawn>(finale.Enemies);
        if (chapter < 2)
            encounters.Add(new EnemySpawn(chapter == 0 ? Foe.Brambleback : Foe.Canopy, start + 247, groundY, 155));
        return finale with
        {
            Ground = platforms.ToArray(),
            Enemies = encounters.ToArray(),
            Exit = new Vector2(platforms[^2].End.X - 68, groundY)
        };
    }

    private static Level Build(Level finale, int chapter, int section, Route route)
    {
        Terrain terrain = TerrainLayouts[route.Terrain];
        var platforms = new List<Rect2>();
        var enemies = new List<EnemySpawn>();
        var shards = new List<ShardSpawn>();
        Vector2 checkpoint = default;
        Vector2 exit = default;
        Vector2 relay = default, cache = default, lore = default, linkedShaft = default;
        Rect2 featurePlatform = default;
        RouteSecret secret = null;
        EliteSite elite = null;
        float x = 0;
        for (int landing = 0; landing < terrain.Widths.Length; landing++)
        {
            float y = 360 + terrain.Heights[landing];
            float width = terrain.Widths[landing] + section * 14;
            float ledgeX = x + 78 + ((landing + section) % 3) * 44;
            float ledgeY = y - terrain.Ledges[(landing + section) % terrain.Ledges.Length];
            platforms.Add(new Rect2(x, y, width, 32));
            platforms.Add(new Rect2(ledgeX, ledgeY, 115, 16));
            if (landing == 4 && chapter != 3 && section == Discoveries.Sections[chapter])
            {
                Rect2 alcove = new(ledgeX + 91, ledgeY - 49, 91, 16);
                platforms.Add(alcove);
                secret = Discoveries.At(chapter, section, new Vector2(alcove.End.X - 23, alcove.Position.Y),
                    new Vector2(ledgeX + 20, y));
            }

            if (landing is 1 or 3 or 4)
                shards.Add(new ShardSpawn(ledgeX + 57, ledgeY - 24));

            if (landing == 3)
            {
                checkpoint = new Vector2(x + 42, y);
                relay = new Vector2(x + 245, y);
            }
            if (landing == 1)
            {
                lore = new Vector2(x + 43, y);
                if (chapter == 3 && section == 0)
                {
                    exit = new Vector2(ledgeX + 57, ledgeY);
                    linkedShaft = new Vector2(x + 40, y);
                }
            }
            if (landing == 2)
            {
                cache = new Vector2(ledgeX + 57, ledgeY);
                if (section is 1 or 3)
                {
                    var step = new Rect2(ledgeX + 87, ledgeY - 40, 94, 16);
                    var arena = new Rect2(ledgeX + 103, ledgeY - 80, 208, 16);
                    platforms.Add(step);
                    platforms.Add(arena);
                    elite = EliteSite.Build(chapter, section, arena, new Vector2(ledgeX + 79, ledgeY));
                }
                if (chapter == 1) featurePlatform = new Rect2(x + width + 5, y - 24, 72, 16);
                if (chapter >= 3)
                {
                    float lowerY = Mathf.Max(y, 360 + terrain.Heights[landing + 1]) + 74;
                    float lowerX = x + width;
                    float gap = terrain.Gaps[landing];
                    platforms.Add(new Rect2(lowerX, lowerY, gap, 24));
                    cache = new Vector2(lowerX + gap / 2, lowerY);
                    featurePlatform = new Rect2(lowerX + gap * 0.69f, lowerY - 18, 40, 12);
                    enemies.Add(new EnemySpawn(Foe.Burrower, lowerX + gap * 0.24f, lowerY, 15));
                    if (chapter == 3 && section == Discoveries.Sections[chapter])
                    {
                        Rect2 hideout = new(lowerX + gap - 52, lowerY - 43, 48, 16);
                        platforms.Add(hideout);
                        secret = Discoveries.At(chapter, section, new Vector2(hideout.End.X - 15, hideout.Position.Y),
                            new Vector2(lowerX - 28, y));
                        enemies.Add(new EnemySpawn(Foe.Miner, lowerX + gap * 0.58f, lowerY, 12));
                    }
                }
            }

            if (landing > 0)
            {
                Foe kind = chapter switch
                {
                    0 => section >= 2 && landing == 4 ? Foe.Burrower : Foe.Slime,
                    1 => (landing + section) % 2 == 0 ? Foe.Moth : Foe.Slime,
                    2 => (landing + section) % 2 == 0 ? Foe.Sentinel : Foe.Moth,
                    _ => (landing + section + chapter) % 2 == 0 ? Foe.Miner : Foe.Moth
                };
                enemies.Add(new EnemySpawn(kind, x + width - 95, y, 55));
                if (chapter >= 1 && section >= 1 && landing is 2 or 5)
                    enemies.Add(new EnemySpawn(chapter >= 2 ? Foe.Bat : Foe.Slime, x + 91, y, 41));
                if (chapter >= 3 && section >= 2 && landing == 4)
                    enemies.Add(new EnemySpawn(Foe.Sentinel, x + 135, y, 47));
            }

            if (landing < terrain.Gaps.Length) x += width + terrain.Gaps[landing];
            else if (linkedShaft == Vector2.Zero) exit = new Vector2(x + width - 65, y);
        }

        return finale with
        {
            Name = route.Name,
            Opening = route.Story,
            Memory = "",
            Ground = platforms.ToArray(),
            Enemies = enemies.ToArray(),
            Shards = shards.ToArray(),
            Checkpoint = checkpoint,
            Exit = exit,
            Feature = new RouteFeature(
                chapter == 3 && section == 0 ? PortalLock.Relay :
                section == 0 ? PortalLock.Open :
                chapter == 2 && section is 1 or 3 ? PortalLock.Pulse :
                section == 2 ? PortalLock.Shards : PortalLock.Relay,
                relay, cache, lore, Exploration.FieldNotes[chapter],
                chapter == 1 ? TerrainFeature.Crumbling : chapter >= 3 ? TerrainFeature.Lift : TerrainFeature.None,
                featurePlatform, linkedShaft, secret, elite)
        };
    }
}

