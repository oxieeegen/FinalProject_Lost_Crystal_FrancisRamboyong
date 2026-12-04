using Godot;

public sealed class MonsterDrop(Vector2 position, bool potion)
{
    public Vector2 Position = position;
    public bool Potion { get; } = potion;
    public float Life = 24;
}
