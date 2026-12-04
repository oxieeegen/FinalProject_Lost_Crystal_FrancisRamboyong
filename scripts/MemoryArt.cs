using Godot;

public partial class MemoryArt : Control
{
    public int Chapter { get; set; }
    public int Beat { get; set; }
    public Color Accent { get; set; }
    private float time;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(0, 122);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Process(double delta)
    {
        time += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), new Color("0b1320"));
        Vector2 p = Size * 0.5f;
        float spread = 43 + 3 * Mathf.Sin(time * 2);
        for (int ring = 5; ring >= 1; ring--)
            DrawCircle(p, spread * ring / 3, new Color(Accent, 0.024f), true, -1, true);
        for (int i = 0; i < 16; i++)
        {
            float x = Mathf.PosMod(i * 91.9f + time * (6 + i % 4), Size.X);
            float y = Mathf.PosMod(i * 43.3f - time * 5, Size.Y);
            DrawCircle(new Vector2(x, y), 1 + i % 2, new Color(Accent, 0.12f + (i % 3) * 0.10f));
        }
        DrawLine(new Vector2(20, Size.Y - 21), new Vector2(Size.X - 20, Size.Y - 21), new Color(Accent, 0.23f), 1);
        if (Beat == 1 || Chapter == 3)
        {
            Vector2[] edges = { p + new Vector2(0, -42), p + new Vector2(28, -3), p + new Vector2(12, 35),
                p + new Vector2(-16, 31), p + new Vector2(-28, -6) };
            DrawColoredPolygon(edges, new Color(Accent, 0.4f));
            DrawColoredPolygon(new[] { edges[0], edges[1], p + new Vector2(2, 7), edges[4] }, Accent.Lightened(0.22f));
            DrawPolyline(new[] { p + new Vector2(1, -39), p + new Vector2(-3, -13), p + new Vector2(12, 2),
                p + new Vector2(-6, 18), p + new Vector2(-8, 31) }, new Color("0b1320"), 2, true);
        }
        else if (Chapter is 0 or 4)
        {
            DrawColoredPolygon(new[] { p + new Vector2(-39, -24), p + new Vector2(-19, -3),
                p + new Vector2(0, -29), p + new Vector2(19, -3), p + new Vector2(39, -24),
                p + new Vector2(27, 21), p + new Vector2(-27, 21) }, Accent);
            DrawLine(p + new Vector2(-29, 28), p + new Vector2(29, 28), Accent.Darkened(0.34f), 3);
        }
        else
        {
            DrawArc(p, 32, Mathf.Pi, Mathf.Tau, 26, Accent, 3, true);
            DrawRect(new Rect2(p.X - 32, p.Y, 64, 31), new Color(Accent, 0.28f), false, 2);
            for (int i = -1; i <= 1; i++)
                DrawCircle(p + new Vector2(i * 16, 13), i == 0 ? 7 : 4, Accent.Lightened(0.3f));
        }
    }
}

