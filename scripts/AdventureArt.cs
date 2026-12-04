using Godot;

public partial class TitleArt : Control
{
    private float time;

    public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;
    public override void _Process(double delta)
    {
        time += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        for (int row = 0; row < 30; row++)
        {
            float fraction = row / 29f;
            Color sky = new Color("080f24").Lerp(new Color("213f4c"), fraction * fraction);
            DrawRect(new Rect2(0, row * Size.Y / 30, Size.X, Size.Y / 30 + 1), sky);
        }

        Vector2 heart = new(Size.X * 0.75f, Size.Y * 0.46f);
        float unit = Mathf.Min(Size.X, Size.Y) / 648;
        for (int i = 16; i >= 1; i--)
            DrawCircle(heart, i * 17 * unit, new Color(0.43f, 0.93f, 0.81f, 0.021f));
        for (int i = 0; i < 92; i++)
        {
            Vector2 star = new(Mathf.PosMod(i * 109.3f + time * (i % 3 + 1), Size.X),
                Mathf.PosMod(i * 53.9f - time * 2, Size.Y));
            DrawCircle(star, i % 11 == 0 ? 2 : 1, new Color(0.73f, 0.96f, 0.89f, 0.17f + (i % 4) * 0.08f));
        }

        for (int i = 0; i < 3; i++)
        {
            Color rock = new Color("1f3d4c").Darkened(i * 0.29f);
            float y = Size.Y * (0.80f + i * 0.07f);
            var ridge = new Vector2[18];
            for (int peak = 0; peak < 16; peak++)
                ridge[peak] = new Vector2(Size.X * peak / 15, y - (Mathf.PosMod(peak * 81 + i * 27, 101) + 14) * unit);
            ridge[16] = Size + new Vector2(0, 1);
            ridge[17] = new Vector2(0, Size.Y + 1);
            DrawColoredPolygon(ridge, rock);
        }

        DrawArc(heart, 169 * unit, 0, Mathf.Tau, 90, new Color("469788"), 1, true);
        DrawArc(heart, 184 * unit, -time * 0.16f, -time * 0.16f + 4.7f, 80, new Color("295f62"), 1, true);
        for (int i = 0; i < 12; i++)
        {
            Vector2 outward = Vector2.FromAngle(i * Mathf.Tau / 12 + time * 0.025f);
            DrawLine(heart + outward * 159 * unit, heart + outward * 175 * unit, new Color("77baa6"), 1, true);
        }

        Vector2 floating = heart + new Vector2(0, Mathf.Sin(time * 1.6f) * 6);
        Vector2[] crystal = Points(floating, unit, new(0, -125), new(71, -41), new(45, 66),
            new(0, 127), new(-50, 64), new(-68, -37));
        DrawColoredPolygon(crystal, new Color("359e94"));
        DrawColoredPolygon(new[] { crystal[0], crystal[1], crystal[2], floating }, new Color("b9ffdf"));
        DrawColoredPolygon(new[] { crystal[0], floating, crystal[4], crystal[5] }, new Color("61d7b3"));
        DrawColoredPolygon(new[] { floating, crystal[2], crystal[3], crystal[4] }, new Color("237177"));
        DrawLine(crystal[0], floating, new Color("edfff1"), 2, true);
        DrawLine(floating, crystal[3], new Color("82e9cf"), 2, true);
        DrawPolyline(new[] { crystal[0], crystal[1], crystal[2], crystal[3], crystal[4], crystal[5], crystal[0] },
            new Color("baffdb"), 2, true);
    }

    private static Vector2[] Points(Vector2 center, float scale, params Vector2[] points)
    {
        for (int i = 0; i < points.Length; i++) points[i] = center + points[i] * scale;
        return points;
    }
}

public partial class AtlasArt : Control
{
    public int Chapter { get; set; }
    public int Section { get; set; }
    public bool Completed { get; set; }
    public bool BeforeCampaign { get; set; }
    public int SupplyCaches { get; set; }
    public int BossChests { get; set; }
    public int MapMarks { get; set; }
    public int Secrets { get; set; }

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(0, 186);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        if (Size.X < 1) return;
        DrawRect(new Rect2(Vector2.Zero, Size), new Color("0b1524"));
        var font = ThemeDB.FallbackFont;
        float step = Size.X / 5;
        DrawLine(new Vector2(step * 0.5f, 48), new Vector2(Size.X - step * 0.5f, 48), new Color("41566a"), 2);
        for (int chapter = 0; chapter < 5; chapter++)
        {
            float x = (chapter + 0.5f) * step;
            Color color = new(Campaign.Chapters[chapter][4].Color);
            bool reached = Completed || (!BeforeCampaign && chapter <= Chapter);
            DrawCircle(new Vector2(x, 48), 18, new Color("1d2939"));
            DrawArc(new Vector2(x, 48), 18, 0, Mathf.Tau, 28, reached ? color : new Color("586c7d"), 2, true);
            Center(font, (chapter + 1).ToString(), x, 53, 15, reached ? color : new Color("bdc8d1"));
            string name = Campaign.Chapters[chapter][4].Name;
            int split = name.LastIndexOf(' ');
            Center(font, name[..split], x, 88, 12, Colors.White);
            Center(font, name[(split + 1)..], x, 104, 12, Colors.White);
            for (int section = 0; section <= BossArenas.BossStage; section++)
            {
                bool cleared = Completed || (!BeforeCampaign &&
                    (chapter < Chapter || (chapter == Chapter && section < Section)));
                bool active = !BeforeCampaign && !Completed && chapter == Chapter && section == Section;
                Vector2 pip = new(x + (section - 2.5f) * 12, 128);
                Color pipColor = cleared || active ? color : new Color("374b5e");
                if (section == BossArenas.BossStage)
                    DrawColoredPolygon(new[] { pip + new Vector2(0, -4), pip + new Vector2(4, 0),
                        pip + new Vector2(0, 4), pip + new Vector2(-4, 0) }, pipColor);
                else DrawCircle(pip, active ? 4 : 3, pipColor);
                if (active) DrawArc(pip, 6, 0, Mathf.Tau, 16, color, 1, true);
                if ((MapMarks & (1 << (chapter * 6 + section))) != 0)
                    DrawRect(new Rect2(pip.X - 2, pip.Y - 15, 4, 4), new Color("ffda76"));
            }
            int caches = System.Numerics.BitOperations.PopCount((uint)(SupplyCaches >> (chapter * 4) & 15));
            int chests = System.Numerics.BitOperations.PopCount((uint)(BossChests >> (chapter * 2) & 3));
            Center(font, $"Caches {caches}/4", x, 149, 10, new Color("b0c7d5"));
            Center(font, $"Boss loot {chests}/2", x, 163, 10, new Color("b0c7d5"));
            Center(font, (Secrets & (1 << chapter)) != 0 ? "Secret found" : "Secret hidden",
                x, 176, 10, new Color("b0c7d5"));
        }
    }

    private void Center(Font font, string line, float x, float y, int size, Color color) =>
        DrawString(font, new Vector2(x - font.GetStringSize(line, fontSize: size).X / 2, y),
            line, fontSize: size, modulate: color);
}
