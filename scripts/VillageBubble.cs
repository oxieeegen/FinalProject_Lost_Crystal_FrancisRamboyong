using Godot;
using System;

public partial class VillageBubble : Control
{
    public Func<Vector2> SpeakerPosition { get; set; }
    public PanelContainer Card { get; set; }
    private Vector2 point;

    public override void _Process(double delta)
    {
        point = SpeakerPosition();
        Vector2 view = GetViewportRect().Size;
        Vector2 size = Card.Size;
        Card.Position = new Vector2(Mathf.Clamp(point.X - size.X / 2, 12, Mathf.Max(12, view.X - size.X - 12)),
            Mathf.Max(18, point.Y - size.Y - 13));
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (Card == null) return;
        float x = Mathf.Clamp(point.X, Card.Position.X + 10, Card.Position.X + Card.Size.X - 10);
        float y = Card.Position.Y + Card.Size.Y - 1;
        DrawColoredPolygon(new[] { new Vector2(x - 7,y),new Vector2(x + 7,y),new Vector2(x,y + 13) },
            new Color("172637"));
    }
}

