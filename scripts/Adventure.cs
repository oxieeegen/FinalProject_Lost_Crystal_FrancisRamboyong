using Godot;
using System;

public enum Sword { Wanderer, Thornblade, Dawnsteel, Deepglass, Crownshard }
public enum Charm { None, AmberHeart, OwlPendant, WindKnot }
public enum Expedition { None, Meadow, Undercroft, LanternRest, PastRoute }

public record Equipment(string Name, string Effect, int Flag);
public record Treasure(Vector2 Feet, Sword Sword, Charm Charm)
{
    public Equipment Item => Charm == Charm.None ? GearInfo.Swords[(int)Sword] : GearInfo.Charms[(int)Charm];
}

public static class GearInfo
{
    public const int AllLoot = 127;
    public static readonly Equipment[] Swords =
    {
        new("Wanderer's Blade", "Standard sword damage", 0),
        new("Thornblade", "+1 damage, faster swing, shorter reach", 1),
        new("Dawnsteel", "+2 damage, longer reach. +3 rewards striking a broken ward.", 2),
        new("Deepglass Edge", "Extra damage during boss recovery. The bonus increases at +3.", 32),
        new("Crownshard", "A successful Ward parry empowers your next clean sword hit.", 64)
    };
    public static readonly Equipment[] Charms =
    {
        new("No accessory", "Leave the accessory slot empty", 0),
        new("Amber Heart", "+2 maximum health", 4),
        new("Owl Pendant", "Faster Pulse recharge and shorter Ward recovery after parrying", 8),
        new("Wind Knot", "Crystal Dash recharges 25% faster", 16)
    };

    public static bool Owns(int loot, Equipment item) => (loot & item.Flag) == item.Flag;

    public static bool IsValid(int loot, Sword sword, Charm charm) =>
        (loot & ~AllLoot) == 0 && Enum.IsDefined(sword) && Enum.IsDefined(charm) &&
        Owns(loot, Swords[(int)sword]) && Owns(loot, Charms[(int)charm]);
}

public record SideArea(Level Level, Treasure[] Treasures, int Biome);
public record RouteVisit(int Chapter, int Section, SideArea Area);

public static class Adventure
{
    private static readonly SideArea Meadow = new(
        new("Sunbreak Meadow", "SURFACE", "f2ce78",
            "An old trade route crosses the grasslands. The merchants left their lockboxes behind when they fled Elarion.",
            "", new[] { new Rect2(0, 360, 370, 32), new(463, 344, 365, 32), new(929, 360, 463, 32),
                new(1498, 344, 590, 32), new(520, 281, 136, 16), new(1130, 290, 130, 16), new(1680, 279, 142, 16) },
            new[] { new EnemySpawn(Foe.Slime, 690, 344, 55), new(Foe.Slime, 1130, 360, 72),
                new(Foe.Bat, 1760, 344, 66) }, Array.Empty<ShardSpawn>(), Vector2.Zero, new(2022, 344)),
        new[] { new Treasure(new(600, 281), Sword.Thornblade, Charm.None),
            new Treasure(new(1197, 290), Sword.Wanderer, Charm.AmberHeart),
            new Treasure(new(1750, 279), Sword.Wanderer, Charm.WindKnot) }, 0);

    private static readonly SideArea Undercroft = new(
        new("Echo Undercroft", "UNDERGROUND", "80cdf2",
            "A forgotten stair leads to blue crystal chambers beneath the outpost. Two reliquaries still shine in the dark.",
            "", new[] { new Rect2(0, 360, 356, 32), new(468, 338, 377, 32), new(968, 360, 400, 32),
                new(1468, 332, 582, 32), new(602, 268, 137, 16), new(1620, 263, 142, 16) },
            new[] { new EnemySpawn(Foe.Bat, 660, 338, 77), new(Foe.Slime, 1173, 360, 63),
                new(Foe.Bat, 1720, 332, 88), new(Foe.Slime, 1850, 332, 55) },
            Array.Empty<ShardSpawn>(), Vector2.Zero, new(1985, 332)),
        new[] { new Treasure(new(670, 268), Sword.Wanderer, Charm.OwlPendant),
            new Treasure(new(1690, 263), Sword.Dawnsteel, Charm.None) }, 3);

    private static readonly SideArea Rest = new(Story.Lobby, Array.Empty<Treasure>(), 0);

    public static SideArea Area(Expedition expedition) => expedition switch
    {
        Expedition.Meadow => Meadow,
        Expedition.Undercroft => Undercroft,
        Expedition.LanternRest => Rest,
        _ => null
    };
}

