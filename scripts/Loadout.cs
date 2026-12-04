using Godot;
using System.Linq;
using System.Numerics;

public enum Bow { None, Longbow, Recurve, Bramble }
public enum Armor { None, TrailCoat, GuardPlate }
public record BowStats(string Name, int Volley, float Refill, int Damage, int Price, string Color, int FirstChapter = 1);
public record ArmorStats(string Name, string Effect, int Flag);

public static class Loadout
{
    public static readonly BowStats[] Bows =
    {
        new("No bow",0,0,0,0,"b2bac5"),
        new("Longbow",3,2.7f,2,9,"72b8ff",2),
        new("Recurve Bow",4,2.5f,1,0,"b2bac5"),
        new("Bramble Shortbow",5,2.2f,1,11,"91e075",4)
    };
    public static readonly ArmorStats[] Armors =
    {
        new("No armor","",0),
        new("Trail Coat","Move 8% faster.",1),
        new("Guard Plate","Reduce incoming damage by 1, to a minimum of 1. Dash recovers more slowly.",2)
    };

    public static int BowFlag(Bow bow) => bow == Bow.None ? 0 : 1 << ((int)bow - 1);
    public static int Rank(int ranks, Bow bow) => (ranks >> ((int)bow * 2)) & 3;
    public static int Raise(int ranks, Bow bow) => ranks + (1 << ((int)bow * 2));
    public static int ArrowDamage(Bow bow, int rank) => Bows[(int)bow].Damage + rank;
    public static int UpgradeChapter(int rank) => rank + 2;
    public static int FletchingCost(int rank) => rank + 1;
    public static int FletchingTotal(int bossChests, int eliteFletching) =>
        BitOperations.PopCount((uint)(bossChests & BossArenas.ChapterChestMask)) + eliteFletching;
    public static int Pressure(int rank, int rarity, Difficulty difficulty) =>
        difficulty == Difficulty.Easy ? 0 : rank >= 3 || (rank == 2 && rarity >= 3) ? 2 : rank >= 2 ? 1 : 0;

    public const int BagSize = 24;
    public const string ItemIds = "PFLJ123ABDEC";
    public static bool ValidLayout(string layout) => string.IsNullOrEmpty(layout) ||
        (layout.Length == BagSize && layout.All(item => item == '.' || ItemIds.Contains(item)) &&
            layout.Where(item => item != '.').Distinct().Count() == layout.Count(item => item != '.'));
}

