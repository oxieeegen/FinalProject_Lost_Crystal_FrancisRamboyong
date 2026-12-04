using Godot;
using System;

public enum ItemKind { Sword, Charm, Potion, Bow, Armor }

public record InventorySlot(string Name, string Detail, string Effect, ItemKind Icon, Color Color,
    bool Equipped, Action Use, Sword Sword = Sword.Wanderer);

public partial class ItemIcon : Control
{
    public ItemKind Kind { get; set; }
    public Color Tint { get; set; }
    public Sword Sword { get; set; }
    private float time;
    private static readonly string[][] Blades =
    {
        new[] {"........#",".......##","......##.",".....##..","....##...","...##....",".+##.....","..++.....",".+..+...."},
        new[] {"......#.#",".....####","....####.","....###..","...###...","..###....",".+##.....","..++.....",".+..+...."},
        new[] {"......###",".....####","....####.","...####..","..####...","..###....",".+##.....","..++.....",".+..+...."},
        new[] {"......#.#",".....####","....#*##.","...##*#..","..##*#...","..###....",".+##.....","..++.....",".+..+...."},
        new[] {"......###",".....#*##","....#**#.","...#**#..","...#*#...","..###....","++##.....",".+++.....","..+.+...."}
    };

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(0, 46);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Process(double delta)
    {
        if (Kind != ItemKind.Sword || Sword != Sword.Crownshard) return;
        time += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        Vector2 p = new(Size.X / 2, 23);
        DrawRect(new Rect2(p - new Vector2(17, 19), new Vector2(34, 38)), new Color(Tint, 0.10f));
        switch (Kind)
        {
            case ItemKind.Sword:
                string[] blade = Blades[(int)Sword];
                int shine = (int)(time * 10) % 25;
                Vector2 origin = new(Mathf.Floor(p.X) - 18, 5);
                for (int y = 0; y < blade.Length; y++)
                    for (int x = 0; x < blade[y].Length; x++)
                    {
                        char pixel = blade[y][x];
                        if (pixel == '.') continue;
                        Color color = pixel == '+' ? Tint.Darkened(0.34f) : pixel == '*' ? Tint.Lightened(0.38f) :
                            (x + y) % 3 == 0 ? Tint.Lightened(0.15f) : Tint;
                        if (Sword == Sword.Crownshard && x - y + 9 == shine && pixel != '+') color = new Color("fffbe3");
                        DrawRect(new Rect2(origin + new Vector2(x * 4, y * 4), new Vector2(4, 4)), color);
                    }
                break;
            case ItemKind.Charm:
                DrawArc(p - new Vector2(0, 5), 13, Mathf.Pi, Mathf.Tau, 24, Tint.Darkened(0.2f), 2, true);
                DrawColoredPolygon(new[] { p - new Vector2(0, 8), p + new Vector2(10, 3),
                    p + new Vector2(0, 16), p - new Vector2(10, -3) }, Tint);
                break;
            case ItemKind.Potion:
                DrawRect(new Rect2(p.X - 5, p.Y - 15, 10, 8), new Color("c9ab78"));
                DrawCircle(p + new Vector2(0, 4), 12, Tint.Darkened(0.37f));
                DrawCircle(p + new Vector2(1, 7), 9, Tint);
                DrawCircle(p + new Vector2(-5, 1), 2, Colors.White);
                break;
            case ItemKind.Bow:
                DrawPolyline(new[] { p + new Vector2(-8,-15), p + new Vector2(2,-15), p + new Vector2(8,-9),
                    p + new Vector2(10,0), p + new Vector2(8,9), p + new Vector2(2,15), p + new Vector2(-8,15) }, Tint, 3);
                DrawLine(p + new Vector2(-8,-15), p + new Vector2(-8,15), Tint.Lightened(0.35f), 1);
                DrawLine(p + new Vector2(-13,0), p + new Vector2(15,0), new Color("dfba8a"), 2);
                break;
            case ItemKind.Armor:
                DrawColoredPolygon(new[] { p + new Vector2(-7,-13), p + new Vector2(-16,-7), p + new Vector2(-11,0),
                    p + new Vector2(-8,-1),p + new Vector2(-8,14), p + new Vector2(8,14), p + new Vector2(8,-1),
                    p + new Vector2(11,0), p + new Vector2(16,-7), p + new Vector2(7,-13),p + new Vector2(0,-9) }, Tint);
                DrawRect(new Rect2(p.X - 7,p.Y + 4,14,3),Tint.Darkened(0.36f));
                break;
        }
    }
}

