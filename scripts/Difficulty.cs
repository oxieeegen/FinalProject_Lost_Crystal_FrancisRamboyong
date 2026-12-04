using Godot;

public enum Difficulty { Easy, Normal, Hard, Insane }

public record DifficultyRules(int PlayerHealth, float EnemyHealth, float EnemyPace, int DamageAdjustment,
    float BossHealth = 1, bool SingleHeartHits = false)
{
    public static DifficultyRules For(Difficulty difficulty) => difficulty switch
    {
        Difficulty.Easy => new(8, 0.75f, 0.80f, -1),
        Difficulty.Hard => new(5, 1.35f, 1.20f, 1),
        Difficulty.Insane => new(5, 1.35f, 1.20f, 0, SingleHeartHits: true),
        _ => new(6, 1, 1.12f, 0, 1.10f)
    };

    public int EnemyHitPoints(int baseHealth, bool boss = false) =>
        Mathf.Max(1, Mathf.RoundToInt(baseHealth * EnemyHealth * (boss ? BossHealth : 1)));
    public int IncomingDamage(int baseDamage) => SingleHeartHits ? 1 : Mathf.Max(1, baseDamage + DamageAdjustment);
}

