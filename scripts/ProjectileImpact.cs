using Godot;

public static class ProjectileImpact
{
    public static bool WallBefore(Vector2 from, Vector2 to, Rect2[] terrain, ref float first)
    {
        bool hit = false;
        foreach (Rect2 wall in terrain)
            hit |= WallBefore(from, to, wall, ref first);
        return hit;
    }

    public static bool WallBefore(Vector2 from, Vector2 to, Rect2 wall, ref float first)
    {
        Vector2 travel = to - from;
        float enter = 0;
        float exit = first;
        if (!Clip(from.X, travel.X, wall.Position.X, wall.End.X, ref enter, ref exit) ||
            !Clip(from.Y, travel.Y, wall.Position.Y, wall.End.Y, ref enter, ref exit))
            return false;
        first = enter;
        return true;
    }

    private static bool Clip(float from, float travel, float low, float high, ref float enter, ref float exit)
    {
        if (Mathf.IsZeroApprox(travel)) return from >= low && from <= high;
        float one = (low - from) / travel;
        float two = (high - from) / travel;
        enter = Mathf.Max(enter, Mathf.Min(one, two));
        exit = Mathf.Min(exit, Mathf.Max(one, two));
        return enter <= exit;
    }

    public static bool CircleBefore(Vector2 from, Vector2 to, Vector2 center, float radius, out float entry)
    {
        Vector2 travel = to - from;
        Vector2 offset = from - center;
        float c = offset.LengthSquared() - radius * radius;
        entry = 0;
        if (c <= 0) return true;
        float a = travel.LengthSquared();
        if (Mathf.IsZeroApprox(a)) return false;
        float b = offset.Dot(travel);
        float discriminant = b * b - a * c;
        if (discriminant < 0) return false;
        entry = (-b - Mathf.Sqrt(discriminant)) / a;
        return entry is >= 0 and <= 1;
    }
}

