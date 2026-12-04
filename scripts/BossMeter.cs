using Godot;

public partial class BossMeter : Control
{
    private Enemy source;
    private float health, trail, flash, delay, clock;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        CustomMinimumSize = new Vector2(0, 16);
    }

    public void SetBoss(Enemy boss)
    {
        float next = boss.Health / (float)boss.MaxHealth;
        if (source != boss)
        {
            source = boss;
            health = trail = next;
            flash = 0;
        }
        else if (next < health)
        {
            trail = Mathf.Max(health, trail);
            delay = 0.22f;
            flash = 0.21f;
        }
        health = next;
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree()) return;
        float dt = (float)delta;
        clock += dt;
        delay -= dt;
        flash -= dt;
        if (delay <= 0) trail = Mathf.MoveToward(trail, health, dt * 0.9f);
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (source == null || Size.X < 4) return;
        Color color = source.Shielded ? new Color("83bdf1") : source.ArrowGuard ? new Color("d9af6f") :
            source.Enraged ? new Color("f36780") : new Color("ed8f77");
        DrawRect(new Rect2(Vector2.Zero, Size), new Color("344357"));
        Rect2 track = new(2, 2, Size.X - 4, Size.Y - 4);
        DrawRect(track, new Color("172231"));
        DrawRect(new Rect2(track.Position, new Vector2(Mathf.Floor(track.Size.X * trail / 2) * 2, track.Size.Y)), new Color("e5b66e"));
        Vector2 fill = new(Mathf.Floor(track.Size.X * health / 2) * 2, track.Size.Y);
        DrawRect(new Rect2(track.Position, fill), color);
        if (fill.X > 5)
        {
            Color glint = color.Lightened(0.38f + 0.10f * Mathf.Sin(clock * 6));
            DrawLine(track.Position, track.Position + new Vector2(fill.X, 0), glint, 1);
            if (flash > 0)
                DrawRect(new Rect2(track.Position, fill), new Color(1, 1, 1, flash * 2));
        }
        float mid = track.GetCenter().X;
        DrawLine(new Vector2(mid, 1), new Vector2(mid, Size.Y - 1), new Color("101a28"), 2);
    }
}

