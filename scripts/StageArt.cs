using Godot;
using System.Collections.Generic;

public record Spark(Vector2 Position, Color Color, float Age, float Life, float Size, int Facing, bool Slash);
public sealed class HitLabel(Vector2 position, string text, Color color)
{
    public Vector2 Position { get; } = position;
    public string Text { get; } = text;
    public Color Color { get; } = color;
    public float Age { get; set; }
}

public partial class StageArt : Node2D
{
    public Game Game { get; set; }
    public Level Level { get; set; }
    public int Stage { get; set; }
    public Color Accent { get; set; }
    public float Time { get; set; }
    public int Shards { get; set; }
    public bool Checkpoint { get; set; }
    public bool GateReady { get; set; }
    public bool InLobby { get; set; }
    public Villager[] LobbyPeople { get; set; }
    public Refuge Refuge { get; set; }
    public bool InTutorial { get; set; }
    public Expedition Expedition { get; set; }
    public int Loot { get; set; }
    public Vector2? BossChest { get; set; }
    public bool BossChestOpen { get; set; }
    public System.Collections.Generic.List<MonsterDrop> Drops { get; } = new();
    public bool RelayLit { get; set; }
    public bool CacheOpened { get; set; }
    public bool EliteCacheOpen { get; set; }
    public bool SecretFound { get; set; }
    public Mine Mine { get; set; }
    public bool MineChestOpen { get; set; }
    public bool EchoActive { get; set; }
    public Rect2? CrackedFloor { get; set; }
    public bool CrackBroken { get; set; }
    public bool LampReturned { get; set; }
    public bool DummyVulnerable { get; set; }
    public System.Collections.Generic.List<HitLabel> HitLabels { get; } = new();
    public Rect2? FeaturePlatform { get; set; }
    public Practice PracticeSteps { get; set; }
    public PlayerController Player { get; set; }
    public List<Enemy> Enemies { get; } = new();
    public List<Bolt> Bolts { get; } = new();
    public List<Spark> Sparks { get; } = new();
    private Texture2D tiles;
    private Texture2D slime;

    public override void _Ready()
    {
        TextureFilter = TextureFilterEnum.Nearest;
        tiles = GD.Load<Texture2D>(Scenery.Art + "Tileset/Fantasy-TileSet.png");
        slime = GD.Load<Texture2D>(Scenery.Art + "Enemies/Slime-jumping-Sheet.png");
    }

    public override void _Draw()
    {
        if (InLobby) DrawOutpost();
        foreach (Rect2 ground in Level.Ground) DrawPlatform(ground);
        if (InTutorial) DrawTrainingCourse();
        if (Expedition is Expedition.Meadow or Expedition.Undercroft) DrawExpedition();
        if (Level.Feature is RouteFeature route) DrawRoute(route);

        for (int i = 0; i < Level.Shards.Length; i++)
        {
            if ((Shards & (1 << i)) != 0) continue;
            var pickup = Level.Shards[i];
            Vector2 p = new(pickup.X, pickup.Y + 3 * Mathf.Sin(Time * 3.2f + i));
            Glyph(p, 9 + Mathf.Sin(Time * 3.2f + i), Accent);
        }

        if (!InLobby && !InTutorial && Expedition == Expedition.None) DrawBeacon();
        if (Mine == null) DrawGate();
        else DrawMine();
        foreach (MonsterDrop drop in Drops)
        {
            Vector2 p = drop.Position.Round() - new Vector2(0, 8 + Mathf.Round(2 * Mathf.Sin((int)(Time * 8) * 0.65f)));
            Color tint = new("ff9b9a");
            DrawCircle(p, 12, new Color(tint, 0.16f));
            if (drop.Potion)
            {
                DrawRect(new Rect2(p.X - 3, p.Y - 9, 6, 5), new Color("e0c89b"));
                DrawCircle(p + new Vector2(0, 2), 6, tint);
            }
            else
            {
                DrawLine(p - new Vector2(5, 0), p + new Vector2(5, 0), tint, 3);
                DrawLine(p - new Vector2(0, 5), p + new Vector2(0, 5), tint, 3);
            }
        }
        if (BossChest is Vector2 reward) DrawChest(reward, BossChestOpen);
        foreach (Enemy enemy in Enemies)
            if (enemy.Alive) DrawEnemy(enemy);

        foreach (Bolt bolt in Bolts)
        {
            Color color = bolt.Arrow ? new Color("eed6a5") : bolt.Friendly ? Accent : new Color("ff926c");
            Vector2 wake = bolt.Velocity.Normalized() * (bolt.Friendly ? 24 : 13);
            DrawLine(bolt.Position - wake, bolt.Position, new Color(color, 0.45f), 4);
            DrawCircle(bolt.Position, bolt.Friendly ? 7 : 5, new Color(color, 0.46f));
            DrawCircle(bolt.Position, bolt.Friendly ? 4 : 3, color.Lightened(0.4f));
        }
        foreach (Spark spark in Sparks)
        {
            float fraction = spark.Age / spark.Life;
            Color color = new(spark.Color, 1 - fraction);
            if (spark.Slash)
            {
                float angle = spark.Facing > 0 ? 0 : Mathf.Pi;
                DrawArc(spark.Position, spark.Size * (0.72f + fraction * 0.28f),
                    angle - 1.05f, angle + 1.05f, 24, color, 3, true);
            }
            else
            {
                DrawArc(spark.Position, spark.Size * (0.3f + fraction * 0.7f),
                    0, Mathf.Tau, 28, color, 2, true);
                for (int i = 0; i < 7; i++)
                {
                    Vector2 p = spark.Position + Vector2.FromAngle(i * Mathf.Tau / 7) * spark.Size * fraction;
                    DrawRect(new Rect2(p, new Vector2(2, 2)), color);
                }
            }
        }

        if (Player.WardActive)
            DrawArc(Player.Position, 29, 0, Mathf.Tau, 36, Accent.Lightened(0.25f), 2, true);
        foreach (HitLabel hit in HitLabels)
        {
            Vector2 p = hit.Position - new Vector2(0, 24 + Mathf.Floor(hit.Age * 49));
            Color color = new(hit.Color, Mathf.Clamp((0.6f - hit.Age) * 4, 0, 1));
            DrawCentered(hit.Text, p, 13, color);
            if (hit.Text == "BLOCKED" && hit.Age < 0.25f)
                for (int i = 0; i < 6; i++)
                {
                    Vector2 spark = hit.Position + Vector2.FromAngle(i * Mathf.Tau / 6) * (13 + hit.Age * 58);
                    DrawRect(new Rect2(spark.Round(), new Vector2(3, 3)), color);
                }
        }
    }

    private void DrawMine()
    {
        Vector2 lamp = Mine.Level.Exit;
        DrawLine(lamp, lamp - new Vector2(0, 42), new Color("aa8861"), 4);
        Glyph(lamp - new Vector2(0, 42), 10, Accent);
        DrawCentered("RETURN LAMP", lamp - new Vector2(0, 65), 11, Accent.Lightened(0.2f));
        Vector2 chest = Mine.Chest;
        if (MineChestOpen) DrawChest(chest, true);
        else
        {
            DrawRect(new Rect2(chest.X - 21, chest.Y - 15, 42, 15), new Color("242c39"));
            DrawRect(new Rect2(chest.X - 19, chest.Y - 12, 37, 3), new Color("303a47"));
            if (EchoActive)
                DrawRect(new Rect2(chest.X - 25, chest.Y - 20, 50, 21), new Color(Accent, 0.24f), false, 1);
            if (Player.Position.DistanceTo(chest) < 43 && (int)(Time * 3) % 3 == 0)
                DrawRect(new Rect2(chest.X + 4, chest.Y - 8, 2, 2), new Color("bdad87"));
        }
        if (CrackedFloor is Rect2 cracked && !CrackBroken)
        {
            DrawRect(cracked, new Color("3a4756"));
            DrawPolyline(new[] { cracked.Position + new Vector2(36, 0), cracked.Position + new Vector2(51, 4),
                cracked.Position + new Vector2(42, 7), cracked.Position + new Vector2(63, 12) }, new Color("91a5b0"), 2);
        }
        foreach (Rect2 floor in Level.Ground)
        {
            if (floor.Size.Y != 32) continue;
            Vector2 p = floor.Position + new Vector2(58, -15);
            DrawRect(new Rect2(p, new Vector2(42, 12)), new Color("5e4642"));
            DrawRect(new Rect2(p + new Vector2(3, -8), new Vector2(35, 8)), new Color("344657"));
            DrawCircle(p + new Vector2(7, 14), 4, new Color("111922"));
            DrawCircle(p + new Vector2(35, 14), 4, new Color("111922"));
        }
    }

    private void DrawRoute(RouteFeature route)
    {
        if (Stage >= 3)
        {
            if (Stage == 3)
            {
                float y = route.Cache.Y + 24;
                DrawRect(new Rect2(route.Cache.X - 69, y, 138, 33), new Color("112536"));
                for (int n = 0; n < 3; n++)
                {
                    float x = route.Cache.X - 63 + n * 41 + 5 * Mathf.Sin(Time * 2 + n);
                    DrawLine(new Vector2(x, y + 3 + n * 3), new Vector2(x + 25, y + 3 + n * 3),
                        new Color("426479"), 1);
                }
            }
            DrawRect(new Rect2(route.Cache.X - 37, route.Cache.Y - 9, 74, 8), new Color("273848"));
            for (int i = -1; i <= 1; i++)
            {
                Vector2 timber = route.Cache + new Vector2(i * 27, -13);
                DrawLine(timber, timber - new Vector2(9, 27), new Color("746052"), 3);
            }
        }
        DrawChest(route.Cache, CacheOpened);
        if (route.Elite is EliteSite elite) DrawEliteBranch(elite);
        if (EchoActive && route.Secret is RouteSecret echo && !SecretFound &&
            Mathf.Abs(Player.Position.X - echo.Trailhead.X) < 320)
            for (int i = 0; i < 5; i++)
            {
                Vector2 p = echo.Trailhead.Lerp(echo.Feet, i / 6f) - new Vector2(0, 9);
                DrawRect(new Rect2(p.Round(), new Vector2(4, 3)), new Color(Accent, 0.58f));
            }
        if (route.Secret is RouteSecret secret)
        {
            Vector2 feet = secret.Feet;
            DrawRect(new Rect2(feet.X - 22, feet.Y - 20, 44, 20), new Color("263342"));
            DrawRect(new Rect2(feet.X - 20, feet.Y - 16, 40, 5), new Color("48576c"));
            if (!SecretFound)
            {
                DrawRect(new Rect2(feet.X - 2, feet.Y - 12, 4, 4), new Color("c6accf"));
            }
            else DrawChest(feet, true);
        }
        Vector2 lore = route.Lore;
        DrawLine(lore, lore - new Vector2(0, 34), new Color("737e85"), 5);
        DrawRect(new Rect2(lore.X - 16, lore.Y - 41, 32, 20), new Color("465762"));
        DrawLine(lore - new Vector2(10, 34), lore + new Vector2(9, -34), Accent, 2);
        DrawLine(lore - new Vector2(10, 29), lore + new Vector2(5, -29), Accent.Darkened(0.3f), 2);
        if (route.Lock is PortalLock.Relay or PortalLock.Pulse)
        {
            Vector2 relay = route.Relay;
            Color color = RelayLit ? Accent : route.Lock == PortalLock.Pulse ? new Color("6daff4") : new Color("e7a56f");
            DrawRect(new Rect2(relay.X - 11, relay.Y - 17, 22, 17), new Color("3d4f61"));
            Glyph(relay - new Vector2(0, 25), 10, color);
            if (route.LinkedShaft != Vector2.Zero && RelayLit)
                DrawArc(relay - new Vector2(0, 24), 27, 0, Mathf.Tau, 34, new Color(color, 0.7f), 2, true);
        }
        if (FeaturePlatform is Rect2 deck)
        {
            Color deckColor = route.Terrain == TerrainFeature.Crumbling ? new Color("ab7658") : new Color("668da8");
            DrawRect(deck, deckColor.Darkened(0.53f));
            DrawLine(deck.Position, new Vector2(deck.End.X, deck.Position.Y), deckColor, 3);
            if (route.Terrain == TerrainFeature.Lift)
            {
                for (int n = -1; n <= 1; n += 2)
                {
                    Vector2 p = deck.GetCenter() + new Vector2(n * 14, 0);
                    DrawLine(p, new Vector2(p.X, route.Platform.Position.Y - 78), new Color(deckColor, 0.45f), 1);
                }
            }
        }
    }

    private void DrawEliteBranch(EliteSite elite)
    {
        Color gold = new("e9ba70");
        Vector2 marker = elite.Marker - new Vector2(0, 13);
        DrawRect(new Rect2(marker.X - 1, marker.Y - 13, 3, 26), new Color("7f625a"));
        DrawColoredPolygon(new[] { marker + new Vector2(2, -12), marker + new Vector2(23, -12),
            marker + new Vector2(19, -6), marker + new Vector2(23, 0), marker + new Vector2(2, 0) }, gold.Darkened(0.27f));
        DrawRect(new Rect2(marker.X + 9, marker.Y - 9, 5, 5), gold);
        DrawChest(elite.Chest, EliteCacheOpen);
        if (!EliteCacheOpen) Glyph(elite.Chest - new Vector2(0, 45), 7, gold);
    }

    private void DrawExpedition()
    {
        SideArea area = Adventure.Area(Expedition);
        foreach (Rect2 ground in Level.Ground)
        {
            for (int i = 32; i < ground.Size.X - 14; i += 29)
            {
                Vector2 anchor = ground.Position + new Vector2(i, 0);
                if (Expedition == Expedition.Meadow)
                {
                    float height = 6 + i % 8;
                    DrawLine(anchor, anchor + new Vector2(-3, -height), new Color("c5ad61"), 1.5f);
                    DrawCircle(anchor + new Vector2(-3, -height), 2, new Color(i % 3 == 0 ? "fae4a3" : "f0b382"));
                }
                else if (i % 4 == 0) Glyph(anchor - new Vector2(0, 7), 5 + i % 5, Accent.Darkened(0.22f));
            }
        }
        foreach (Treasure treasure in area.Treasures)
            DrawChest(treasure.Feet, GearInfo.Owns(Loot, treasure.Item));
    }

    private void DrawChest(Vector2 p, bool open)
    {
        Color bronze = open ? new Color("8a7968") : new Color("dcac66");
        DrawRect(new Rect2(p.X - 24, p.Y - 21, 48, 20), new Color("352b37"));
        DrawRect(new Rect2(p.X - 24, p.Y - 21, 48, 20), bronze, false, 2);
        DrawRect(new Rect2(p.X - 4, p.Y - 16, 8, 10), bronze);
        if (open) DrawLine(p + new Vector2(-23, -22), p + new Vector2(20, -33), bronze, 4);
        else
        {
            DrawLine(p + new Vector2(-23, -15), p + new Vector2(23, -15), bronze, 2);
            Glyph(p - new Vector2(0, 35 + 2 * Mathf.Sin(Time * 3)), 6, Accent);
        }
    }

    private void DrawTrainingCourse()
    {
        Color wood = new("60463f");
        Color gold = new("f6ca83");
        var beam = Training.CrawlBeam;
        DrawRect(beam, wood);
        DrawRect(new Rect2(beam.Position.X, beam.Position.Y, beam.Size.X, 5), new Color("a77759"));
        for (float x = beam.Position.X + 9; x < beam.End.X; x += 17)
            DrawLine(new Vector2(x, beam.Position.Y + 9), new Vector2(x - 3, beam.End.Y - 5), wood.Darkened(0.27f), 2);
        DrawCentered($"HOLD {ControlBindings.Label("crouch").ToUpperInvariant()} TO CROUCH", new Vector2(beam.GetCenter().X, beam.Position.Y - 8), 12, gold);
        DrawCentered($"{ControlBindings.Label("jump").ToUpperInvariant()}  •  JUMP", new Vector2(290, 311), 12, gold);

        Vector2 dummy = new(Training.DummyX, Training.GroundY);
        Color straw = (PracticeSteps & Practice.Strike) != 0 ? Accent : new Color("dca964");
        DrawRect(new Rect2(dummy.X - 4, dummy.Y - 44, 8, 44), wood);
        DrawRect(new Rect2(dummy.X - 23, dummy.Y - 33, 46, 5), wood);
        DrawCircle(dummy - new Vector2(0, 40), 10, straw);
        DrawColoredPolygon(new[] { dummy + new Vector2(-13, -33), dummy + new Vector2(13, -33),
            dummy + new Vector2(9, -16), dummy + new Vector2(-10, -16) }, straw.Darkened(0.24f));
        DrawLine(dummy + new Vector2(-9, -21), dummy + new Vector2(9, -21), wood, 2);
        DrawCentered($"{ControlBindings.Label("strike").ToUpperInvariant()}  •  STRIKE", dummy - new Vector2(0, 64), 12, gold);
    }

    private void DrawOutpost()
    {
        Hut(182, 244, Refuge?.Buildings[0] ?? "LANTERN INN", Accent.Darkened(0.63f));
        Hut(549, 181, Refuge?.Buildings[1] ?? "EAST WATCH", new Color("435b5b"));
        Hut(865, 197, Refuge?.Buildings[2] ?? "ARCHIVE", new Color("5a4b66"));
        float testX = Refuge == null ? 980 : Discoveries.DummyX;
        DrawRect(new Rect2(testX - 3, 320, 6, 40), new Color("956754"));
        DrawRect(new Rect2(testX - 15, 323, 30, 21), new Color("cf9e69"));
        DrawRect(new Rect2(testX - 9, 309, 18, 11), new Color("e8be85"));
        DrawRect(new Rect2(testX - 4, 328, 8, 8), new Color("9d6050"));
        DrawCentered(DummyVulnerable ? "VULNERABLE DUMMY" : "FORGE DUMMY", new Vector2(testX, 300), 10, Accent);
        if (Refuge?.Level.Name == "Deepwater Refuge")
        {
            DrawRect(new Rect2(774, 345, 54, 10), new Color("5f7183"));
            DrawRect(new Rect2(778, 336, 46, 11), new Color("73564e"));
            DrawRect(new Rect2(779, 354, 8, 5), new Color("182030"));
            DrawRect(new Rect2(815, 354, 8, 5), new Color("182030"));
        }
        if (LampReturned && (Refuge?.Level.Name is "Lantern Archive" or "First Light"))
        {
            Vector2 light = Refuge.Level.Name == "First Light" ? new Vector2(1190, 298) : new Vector2(863, 294);
            DrawRect(new Rect2(light - new Vector2(3, 8), new Vector2(6, 3)), new Color("765e56"));
            DrawRect(new Rect2(light - new Vector2(7, 5), new Vector2(14, 16)), new Color("ffd785"));
            DrawRect(new Rect2(light - new Vector2(2, 1), new Vector2(4, 8)), new Color("fff1bd"));
        }

        DrawRect(new Rect2(132, 347, 79, 11), new Color("704c3f"));
        DrawRect(new Rect2(132, 339, 78, 9), new Color("b58e6d"));
        DrawRect(new Rect2(132, 338, 20, 8), new Color("e0d1ae"));
        DrawRect(new Rect2(154, 341, 53, 7), new Color("607e79"));

        foreach (Villager villager in LobbyPeople ?? ChapterRest.StartingPeople)
        {
            float x = villager.X;
            Color coat = new(villager.Color);
            if (villager.Name == ChapterRest.Smith.Name)
            {
                DrawRect(new Rect2(x + 15, 347, 23, 11), new Color("674e44"));
                DrawRect(new Rect2(x + 12, 344, 29, 5), new Color("989189"));
                DrawCircle(new Vector2(x + 28, 341), 5 + 2 * Mathf.Sin(Time * 7), new Color("f69c57"));
            }
            DrawVillagerSprite(villager, coat);
            if (villager.Name == "Tovin")
            {
                DrawLine(new Vector2(x + 18, 318), new Vector2(x + 18, 357), new Color("96744e"), 3);
                DrawColoredPolygon(new[] { new Vector2(x + 14, 319), new(x + 22, 319), new(x + 18, 307) }, coat);
            }
            else if (villager.Name == "Ilyra")
            {
                DrawRect(new Rect2(x + 4, 336, 15, 10), new Color("584361"));
                DrawLine(new Vector2(x + 5, 338), new Vector2(x + 17, 338), coat, 1);
            }
            DrawVillageSign(villager.Name, new Vector2(x, 299), 11, new Color("f2e8d5"));
        }
    }

    private static readonly string[] VillagerPixels =
    {
        ".........oooo.......",
        ".......oohhhho......",
        "......ohhhhhhho.....",
        ".....ohhkkkkhhho....",
        ".....ohkkkhhhhhho...",
        "....ohkkhhhhhssho...",
        "....ohkhhhhspssho...",
        "....ohhhhdspsseoo...",
        "....ohhhddspsssso...",
        ".....ohhhddssdsso...",
        ".....ohhddssdsdo....",
        "......ohoddddo......",
        ".....ogggdodoo......",
        "....oglgggollgo.....",
        "...oglllgggllcgo....",
        "...ogllccgllccggo...",
        "...oclgccgcaacggo...",
        "...ocgcccgaaacgco...",
        "..occgcccgaaacgco...",
        "..ocgbcccccaacgso...",
        "..ocggbbbbbmmbooo...",
        "..occcccgccaacdo....",
        "..occccgcccaaao.....",
        "..ogcccgccccaco.....",
        "..oggccgccccaco.....",
        "..ooggcccccacoo.....",
        "...ooogggggcgoo.....",
        ".....oobbobboo......",
        ".....obbo.oboo......",
        ".....obbbo.obbo.....",
        "....obbboo.obbbbo...",
        "....ooooo..oooooo..."
    };

    private readonly Dictionary<string, ImageTexture> villagerSprites = new();

    private void DrawVillagerSprite(Villager npc, Color coat)
    {
        string key = npc.Name + npc.Color;
        if (!villagerSprites.TryGetValue(key, out ImageTexture texture))
        {
            Color skin = npc.Name switch { "Mara" => new("d39a7c"), "Riven" => new("bb876d"), _ => new("edbc96") };
            Color hair = npc.Name switch { "Tovin" => new("617586"), "Mara" => new("7d4b3f"),
                "Riven" => new("ad7653"), _ => new("504561") };
            Color trim = npc.Name is "Mara" or "Riven" ? new("755246") : coat.Lightened(0.12f);
            var palette = new Dictionary<char, Color>
            {
                ['o'] = new("201c27"), ['h'] = hair.Darkened(0.2f), ['k'] = hair.Lightened(0.22f),
                ['s'] = skin, ['p'] = skin.Lightened(0.16f), ['d'] = skin.Darkened(0.34f), ['e'] = new("2e2530"),
                ['l'] = coat.Lightened(0.13f), ['c'] = coat.Darkened(0.31f), ['g'] = coat.Darkened(0.52f),
                ['a'] = trim, ['m'] = new("efca82"), ['b'] = new("534044")
            };
            using Image sprite = Image.CreateEmpty(VillagerPixels[0].Length, VillagerPixels.Length, false, Image.Format.Rgba8);
            for (int y = 0; y < VillagerPixels.Length; y++)
                for (int x = 0; x < VillagerPixels[y].Length; x++)
                    if (palette.TryGetValue(VillagerPixels[y][x], out Color color)) sprite.SetPixel(x, y, color);
            texture = ImageTexture.CreateFromImage(sprite);
            villagerSprites.Add(key, texture);
        }
        Vector2 size = texture.GetSize() * 1.55f;
        DrawTextureRect(texture, new Rect2(new Vector2(npc.X - size.X / 2, 360 - size.Y).Round(), size), false);
    }

    private void Hut(float center, float width, string sign, Color roof)
    {
        float left = center - width / 2;
        Color wall = new("473e40");
        DrawRect(new Rect2(left, 253, width, 106), wall);
        DrawRect(new Rect2(left - 6, 350, width + 12, 10), new Color("66544d"));
        for (float y = 269; y < 348; y += 9)
            DrawLine(new Vector2(left,y),new Vector2(left+width,y),wall.Lightened(0.09f),1);
        DrawColoredPolygon(new[] { new Vector2(left - 17, 258), new(center - 38, 208),
            new(center + 38, 208), new(left + width + 17, 258) }, roof);
        for (int row = 1; row < 7; row++)
        {
            float y = 208 + row * 7;
            float halfSpan = Mathf.Lerp(38, width / 2 + 17, (y - 208) / 50);
            DrawRect(new Rect2(center - halfSpan, y, 2 * halfSpan, 1), roof.Darkened(0.19f));
            for (float x = center - halfSpan + 8 + row % 2 * 7; x < center + halfSpan - 7; x += 14)
                DrawRect(new Rect2(x, y - 5, 1, 5), roof.Darkened(0.16f));
        }
        DrawLine(new Vector2(left - 15, 257), new Vector2(left + width + 15, 257), roof.Lightened(0.22f), 3);
        for (float x = left + 13; x < left + width; x += 24)
            DrawLine(new Vector2(x, 261), new Vector2(x, 358), new Color("3c3539"), 2);
        DrawRect(new Rect2(center - 13, 309, 26, 50), new Color("272732"));
        DrawRect(new Rect2(center - 10, 312, 20, 47), new Color("403137"), false, 2);
        DrawRect(new Rect2(center + 5, 337, 3, 3), new Color("a68052"));
        foreach (int direction in new[] { -1, 1 })
        {
            Vector2 light = new(center + direction * width * 0.29f, 291);
            DrawCircle(light, 30, new Color(0.98f, 0.67f, 0.24f, 0.08f));
            DrawRect(new Rect2(light - new Vector2(16, 13), new Vector2(32, 26)), new Color("654c40"));
            DrawRect(new Rect2(light - new Vector2(13, 10), new Vector2(26, 20)), new Color("dda86c"));
            DrawLine(light - new Vector2(0, 10), light + new Vector2(0, 10), wall, 2);
            DrawLine(light - new Vector2(13, 0), light + new Vector2(13, 0), wall, 2);
        }
        DrawVillageSign(sign, new Vector2(center, 272), 11, new Color("f7d4a0"));
    }

    private void DrawVillageSign(string text, Vector2 baseline, int size, Color color)
    {
        Font font = ThemeDB.FallbackFont;
        float width = font.GetStringSize(text, fontSize: size).X;
        Vector2 start = (baseline - new Vector2(width / 2, 0)).Round();
        var board = new Rect2(start.X - 7, start.Y - size - 2, width + 14, size + 7);
        DrawRect(board, new Color("2d252a"));
        DrawRect(board, new Color("8e694e"), false, 1);
        DrawString(font, start, text, fontSize: size, modulate: color);
    }

    private void DrawCentered(string value, Vector2 p, int size, Color color)
    {
        Font font = ThemeDB.FallbackFont;
        Vector2 start = p - new Vector2(font.GetStringSize(value, fontSize: size).X * 0.5f, 0);
        DrawStringOutline(font, start, value, fontSize: size, size: 4, modulate: new Color("171921"));
        DrawString(font, start, value, fontSize: size, modulate: color);
    }

    private void DrawPlatform(Rect2 ground)
    {
        Color baseColor = new Color("182132").Lerp(Accent.Darkened(0.72f), 0.35f);
        DrawRect(ground, baseColor.Darkened(0.27f));
        for (float offset = 0; offset < ground.Size.X; offset += 16)
        {
            float width = Mathf.Min(16, ground.Size.X - offset);
            float x = ground.Position.X + offset;
            if (Stage < 2)
            {
                for (int row = 0; row < ground.Size.Y / 16; row++)
                    DrawTextureRectRegion(tiles, new Rect2(x, ground.Position.Y + row * 16, width, 16),
                        new Rect2(16, (row == 0 ? 1 : 2) * 16, width, 16),
                        Stage == 0 ? Colors.White : new Color("a0c89b"));
            }
            else
            {
                int brick = (int)(offset / 16);
                float tone = (brick % 5) * 0.033f;
                DrawRect(new Rect2(x, ground.Position.Y + 3, Mathf.Max(1, width - 1), ground.Size.Y - 6), baseColor.Lightened(tone));
                if (brick % 3 == 1)
                    DrawLine(new Vector2(x + 5, ground.Position.Y + 8), new Vector2(x + 10, ground.Position.Y + 12), Accent.Darkened(0.6f), 1);
            }
        }
        DrawLine(ground.Position, ground.Position + new Vector2(ground.Size.X, 0), Accent.Darkened(0.27f), 2);
    }

    private void DrawBeacon()
    {
        Vector2 foot = Level.Checkpoint;
        Color color = Checkpoint ? Accent : Accent.Darkened(0.5f);
        DrawRect(new Rect2(foot.X - 10, foot.Y - 7, 20, 7), new Color("283446"));
        DrawLine(foot - new Vector2(0, 5), foot - new Vector2(0, 33), color.Darkened(0.3f), 4);
        Glyph(foot - new Vector2(0, 40), 7, color);
    }

    private void DrawGate()
    {
        Vector2 foot = Level.Exit;
        Color color = GateReady ? Accent : new Color("6f859e");
        var opening = new Rect2(foot.X - 22, foot.Y - 65, 44, 65);
        DrawRect(opening, new Color("131a2d"));
        DrawRect(opening, color, false, 3);
        DrawRect(new Rect2(foot.X - 28, foot.Y - 66, 56, 6), color.Darkened(0.2f));
        DrawRect(new Rect2(foot.X - 28, foot.Y - 7, 56, 7), color.Darkened(0.25f));
        Glyph(foot - new Vector2(0, 36), 10, color);
        if (!InLobby && !InTutorial && Expedition == Expedition.None)
        {
            Vector2 p = foot - new Vector2(0, 33);
            for (int ring = 0; ring < 3; ring++)
                DrawArc(p, 12 + ring * 6 + Mathf.Sin(Time * 2 + ring) * 2,
                    Time * (1 + ring * 0.3f), Time * (1 + ring * 0.3f) + 4.5f, 25,
                    new Color(color, GateReady ? 0.66f : 0.28f), 1.5f, true);
        }
        for (int i = 0; i < 4; i++)
        {
            float height = 11 + Mathf.PosMod(Time * (13 + i) + i * 9, 44);
            float x = foot.X - 13 + i * 8 + (GateReady ? Mathf.Round(Mathf.Sin((int)(Time * 9) * .7f + i) * 5) : 0);
            DrawRect(new Rect2(Mathf.Round(x), Mathf.Round(foot.Y - height), 3, 3), new Color(color, 0.7f));
        }
    }

    private void DrawEnemy(Enemy enemy)
    {
        Vector2 p = enemy.Center;
        if (enemy.Buried)
        {
            Vector2 mound = new(p.X, enemy.Spawn.Ground - 5);
            DrawRect(new Rect2(mound - new Vector2(13, 0), new Vector2(26, 5)), new Color("8e6649"));
            DrawCircle(mound + new Vector2(2 * Mathf.Sin(Time * 7), -2), 2, new Color("f6b771"));
            if (enemy.Elite == EliteKind.BurrowHunter)
            {
                DrawRect(new Rect2(mound.X - 21, mound.Y + 2, 42, 3), new Color("be845c"));
                DrawRect(new Rect2(mound.X - 7, mound.Y - 6, 14, 4), new Color("d19a63"));
            }
            return;
        }
        float r = enemy.Radius;
        bool warning = enemy.Phase == EnemyPhase.Windup;
        Color ink = new("141728");
        Color color = enemy.Kind switch
        {
            Foe.Slime => new Color("c0fa81"),
            Foe.Bat => new Color("e5a8f1"),
            Foe.Sentinel => new Color("e6bc7f"),
            Foe.Burrower => new Color("edaa68"),
            Foe.Moth => new Color("9de8e3"),
            Foe.Miner => new Color("b2a38c"),
            Foe.Brambleback => new Color("acdf72"),
            Foe.Canopy => new Color("9dd2b6"),
            Foe.Warden => new Color("c0a3ff"),
            Foe.Keeper => new Color("81e4fb"),
            _ => new Color("ff947b")
        };
        if (enemy.Flash > 0) color = Colors.White;
        if (warning)
        {
            DrawArc(p, r + 8 + 3 * Mathf.Sin(Time * 29), 0, Mathf.Tau, 32,
                enemy.Feint ? new Color("ffde90") : new Color("ffa778"), 2, true);
            if (enemy.Kind == Foe.Keeper && enemy.Enraged)
                DrawLine(new Vector2(enemy.Target.X, 140), new Vector2(enemy.Target.X, enemy.Spawn.Ground),
                    new Color(1, 0.53f, 0.31f, 0.28f), 3);
            if (enemy.Elite == EliteKind.BurrowHunter)
            {
                for (int i = -3; i <= 3; i++)
                {
                    Vector2 dust = enemy.Target + new Vector2(i * 7, -5 - Mathf.Round(5 * Mathf.Abs(Mathf.Sin(Time * 13 + i))));
                    DrawRect(new Rect2(dust, new Vector2(5, 3)), new Color("ffc786"));
                }
            }
        }
        if (enemy.Kind is Foe.Slime or Foe.Brambleback)
        {
            int frame = (int)(enemy.Time * 8) % 4;
            float scale = enemy.Boss ? 92 : 40;
            DrawTextureRectRegion(slime, new Rect2(p.X - scale / 2, p.Y - scale / 2, scale, scale),
                new Rect2(frame * 16, 0, 16, 16), color);
            if (enemy.Boss)
            {
                for (int i = -2; i <= 2; i++)
                {
                    Vector2 thorn = p + new Vector2(i * 12, -21 + Mathf.Abs(i) * 4);
                    DrawColoredPolygon(new[] {thorn + new Vector2(-8, 6), thorn + new Vector2(-1, -15),
                        thorn + new Vector2(6, 6)}, color.Darkened(0.38f));
                }
                Glyph(p + new Vector2(0, 8), 10, color.Lightened(0.4f));
            }
        }
        else if (enemy.Kind is Foe.Bat or Foe.Canopy or Foe.Moth)
        {
            float flap = 8 * Mathf.Sin(Time * 14);
            float wing = enemy.Boss ? 1.65f : 1;
            DrawColoredPolygon(new[] { p + wing * new Vector2(-29, -9 + flap), p + wing * new Vector2(-15, -16),
                p, p + wing * new Vector2(15, -16), p + wing * new Vector2(29, -9 + flap), p + wing * new Vector2(14, 7),
                p + wing * new Vector2(8, 3), p + wing * new Vector2(0, 12), p + wing * new Vector2(-8, 3), p + wing * new Vector2(-14, 7) }, color.Darkened(0.35f));
            Glyph(p, 7 * wing, color);
        }
        else
        {
            DrawColoredPolygon(new[] { p + new Vector2(-r, -r * 0.45f), p + new Vector2(-r * 0.61f, -r * 0.86f),
                p + new Vector2(r * 0.61f, -r * 0.86f), p + new Vector2(r, -r * 0.45f),
                p + new Vector2(r * 0.75f, r * 0.69f), p + new Vector2(0, r),
                p + new Vector2(-r * 0.75f, r * 0.69f) }, color.Darkened(0.63f));
            DrawRect(new Rect2(p.X - r * 0.59f, p.Y + 8, r * 1.18f, 10), ink);
            Glyph(p - new Vector2(0, 4), r * 0.42f, color);
            if (enemy.Boss)
            {
                for (int i = -1; i <= 1; i++)
                {
                    Vector2 horn = p + new Vector2(i * r * 0.50f, -r * 0.74f);
                    DrawColoredPolygon(new[] { horn + new Vector2(-7, 5), horn + new Vector2(0, -11 - (i == 0 ? 7 : 0)), horn + new Vector2(7, 5) }, color);
                }
            }
        }
        if (enemy.Elite == EliteKind.ShieldCaptain)
        {
            Vector2 shield = p + new Vector2(enemy.Facing * 16, 0);
            DrawRect(new Rect2(shield - new Vector2(8, 14), new Vector2(16, 27)), new Color("463549"));
            DrawRect(new Rect2(shield - new Vector2(6, 12), new Vector2(12, 23)), new Color("d7aa72"), false, 2);
            DrawRect(new Rect2(shield - new Vector2(2, 3), new Vector2(4, 6)), new Color("f8d18c"));
        }
        else if (enemy.Elite == EliteKind.LanternSentinel)
        {
            Vector2 lantern = p + new Vector2(0, 12);
            DrawRect(new Rect2(lantern.X - 6, lantern.Y - 8, 12, 16), new Color("55405f"));
            DrawRect(new Rect2(lantern.X - 3, lantern.Y - 5, 6, 10), new Color(warning ? "fff1bd" : "d09258"));
            if (warning) DrawCircle(lantern, 18, new Color(1, 0.72f, 0.36f, 0.20f));
        }
        else if (enemy.Elite == EliteKind.BurrowHunter)
        {
            Color plates = new("e98f60");
            DrawRect(new Rect2(p.X - 16, p.Y - 11, 7, 16), plates);
            DrawRect(new Rect2(p.X + 9, p.Y - 11, 7, 16), plates);
            DrawRect(new Rect2(p.X - 5, p.Y - 18, 10, 6), plates);
        }
        if (enemy.Shielded)
            DrawArc(p, r + 4, 0, Mathf.Tau, 36, new Color(color, 0.63f), 2, true);
        if (enemy.ArrowGuard || enemy.CaptainGuard)
        {
            float direction = enemy.Facing < 0 ? Mathf.Pi : 0;
            DrawArc(p, r + 7, direction - 1.28f, direction + 1.28f, 18, new Color("f5d698"), 3, true);
        }
        if (!enemy.Boss && (enemy.Health != enemy.MaxHealth || warning || enemy.Elite != EliteKind.None))
        {
            DrawRect(new Rect2(p.X - 13, p.Y - r - 10, 26, 3), ink);
            DrawRect(new Rect2(p.X - 13, p.Y - r - 10, 26f * enemy.Health / enemy.MaxHealth, 3), color);
        }
    }

    private void Glyph(Vector2 p, float size, Color color)
    {
        DrawCircle(p, size * 1.8f, new Color(color, 0.10f));
        DrawCircle(p, size * 1.28f, new Color(color, 0.18f));
        DrawColoredPolygon(new[] { p + new Vector2(0, -size), p + new Vector2(size * 0.66f, 0),
            p + new Vector2(0, size), p + new Vector2(-size * 0.66f, 0) }, color);
        DrawColoredPolygon(new[] { p + new Vector2(0, -size * 0.9f), p + new Vector2(0, size * 0.8f),
            p + new Vector2(-size * 0.58f, 0) }, color.Lightened(0.41f));
    }
}

