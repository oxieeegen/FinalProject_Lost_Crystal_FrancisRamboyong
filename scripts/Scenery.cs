using Godot;

public partial class Scenery : Node2D
{
    public static readonly string Art = "res://assets/Fantasy Forest Tiles/";
    public int Stage { get; set; }
    public bool Meadow { get; set; }
    public float Travel { get; set; }
    private readonly Texture2D[] forest = new Texture2D[4];
    private float time;

    public override void _Ready()
    {
        TextureFilter = TextureFilterEnum.Nearest;
        for (int i = 0; i < forest.Length; i++)
            forest[i] = GD.Load<Texture2D>($"{Art}Background/BG-{i + 1}.png");
    }

    public override void _Process(double delta)
    {
        time += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        Vector2 size = GetViewportRect().Size;
        Color light = new(Campaign.Chapters[Stage][0].Color);
        DrawRect(new Rect2(Vector2.Zero, size), new Color("101526"));
        if (Stage <= 1)
        {
            float width = size.Y * 640 / 360;
            Color tint = Meadow ? new Color("fff0b1") : Stage == 0 ? Colors.White : new Color("94adb8");
            for (int i = 0; i < forest.Length; i++)
            {
                float shift = Mathf.PosMod(Travel * (0.06f + 0.11f * i), width);
                for (float x = -shift; x < size.X; x += width)
                    DrawTextureRect(forest[i], new Rect2(x, 0, width + 1, size.Y), false, tint);
            }
            DrawRect(new Rect2(Vector2.Zero, size), new Color(0.018f, 0.036f, 0.06f, 0.21f));
        }
        else DrawUnderground(size, light);

        for (int i = 0; i < 37; i++)
        {
            float x = Mathf.PosMod(i * 111.7f - Travel * 0.22f + time * (4 + i % 4), size.X);
            float y = Mathf.PosMod(i * 63.17f + 8 * Mathf.Sin(time + i), size.Y);
            DrawCircle(new Vector2(x, y), 1 + i % 3 * 0.35f,
                new Color(light.R, light.G, light.B, 0.12f + 0.13f * (1 + Mathf.Sin(time * 1.7f + i))));
        }
    }

    private void DrawUnderground(Vector2 size, Color light)
    {
        for (int i = 0; i < 24; i++)
        {
            float factor = i / 24f;
            Color band = new Color("101123").Lerp(light.Darkened(0.76f), factor * factor);
            DrawRect(new Rect2(0, i * size.Y / 24, size.X, size.Y / 24 + 1), band);
        }
        Vector2 moon = new(size.X * 0.67f, size.Y * 0.39f);
        for (int r = 170; r >= 30; r -= 14)
            DrawCircle(moon, r, new Color(light.R, light.G, light.B, 0.023f));

        float shift = Mathf.PosMod(Travel * 0.28f, 1560);
        for (int i = -1; i < 19; i++)
        {
            float cx = Mathf.PosMod(i * 117 - shift, 1560) - 100;
            float h = 65 + Mathf.PosMod(i * 93, 197);
            Color dark = Stage == 3 ? new Color("12243a") : new Color("191629");
            if (Stage == 3)
            {
                DrawColoredPolygon(new[] { new Vector2(cx - 60, 0), new(cx + 62, 0), new(cx + 14, h), new(cx - 7, h + 35) }, dark);
                DrawColoredPolygon(new[] { new Vector2(cx - 74, size.Y), new(cx + 48, size.Y), new(cx, size.Y - h) }, dark);
                DrawColoredPolygon(new[] { new Vector2(cx - 8, size.Y), new(cx + 13, size.Y - h + 40), new(cx + 28, size.Y) }, light.Darkened(0.64f));
            }
            else
            {
                float top = Stage == 2 ? 93 : 46 + h * 0.56f;
                DrawRect(new Rect2(cx, top, 33, size.Y - top), dark);
                DrawRect(new Rect2(cx - 7, top, 48, 11), dark.Lightened(0.08f));
                DrawRect(new Rect2(cx + 6, top + 16, 4, size.Y - top - 16), dark.Lightened(0.045f));
                if (i % 3 == 0)
                {
                    Vector2 lamp = new(cx + 51, top + 169);
                    DrawLine(new Vector2(lamp.X, top), lamp, dark.Lightened(0.12f), 2);
                    DrawCircle(lamp, 13, new Color(light.R, light.G, light.B, 0.11f));
                    DrawCircle(lamp, 3, light);
                }
            }
        }
    }
}

