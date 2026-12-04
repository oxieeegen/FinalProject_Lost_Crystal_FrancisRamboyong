using Godot;

public enum Rarity { Common, Uncommon, Rare, Epic, Mythical }

public static class BladeDesign
{
    public static Rarity Tier(Sword sword) => (Rarity)sword;
    public static Color ColorFor(Sword sword) => new(sword switch
    {
        Sword.Wanderer => "b2bac5", Sword.Thornblade => "91e075", Sword.Dawnsteel => "72b8ff",
        Sword.Deepglass => "c996ff", _ => "ffe279"
    });

    public static int BaseBonus(Sword sword) => Mathf.Min(2, (int)sword);
    public static float Reach(Sword sword) => sword switch
    {
        Sword.Thornblade => 36, Sword.Dawnsteel => 54, Sword.Deepglass => 46, _ => 42
    };

    public static int StrikeDamage(Sword sword, int rank, int swing, bool followUp, bool recovering, bool broken, bool empowered)
    {
        int bonus = sword switch
        {
            Sword.Wanderer when rank == 3 && recovering => 1,
            Sword.Thornblade when rank == 3 && followUp => 1,
            Sword.Dawnsteel when rank == 3 && broken => 1,
            Sword.Deepglass when recovering => rank == 3 ? 3 : 2,
            Sword.Crownshard when empowered => rank == 3 ? 3 : 2,
            _ => 0
        };
        return swing + rank + bonus;
    }
}

