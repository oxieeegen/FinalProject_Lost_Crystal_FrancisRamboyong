using Godot;
using System;

[Flags] public enum MineAbility { None = 0, EchoLantern = 1, CrystalDescent = 2 }
public record Mine(string Name, Level Level, int Section, int Gap, Vector2 Chest, string Note);

public static class HiddenMines
{
    private record Plan(string Name, int Section, int Gap, string Color, string Note, Foe[] Monsters);
    private static readonly Plan[] Plans =
    {
        new("Buried Watchpost",2,1,"aecc91","The watch buried supplies when the road fell.",
            new[] { Foe.Slime, Foe.Burrower, Foe.Slime }),
        new("Smuggler's Hollow",2,2,"cfb887","An abandoned smuggling road runs beneath the roots.",
            new[] { Foe.Burrower, Foe.Moth, Foe.Slime }),
        new("The Unlit Archive",2,1,"c6a7ed","Rows of slate records vanished below the shrine.",
            new[] { Foe.Sentinel, Foe.Moth, Foe.Miner }),
        new("The Lost Pumpworks",0,0,"8dcdf4","Old pumps and a miners' camp sit below the shaft.",
            new[] { Foe.Miner, Foe.Moth, Foe.Burrower }),
        new("The Royal Escape Tunnel",1,3,"e4b595","Royal guards once led refugees through these flooded halls.",
            new[] { Foe.Miner, Foe.Sentinel, Foe.Moth, Foe.Miner })
    };
    private static readonly double[] Rates = { 0.001, 0.005, 0.02, 0.06, 0.15 };

    public static bool Available(int chapter, int section, Difficulty difficulty) =>
        section == Plans[chapter].Section &&
        (difficulty == Difficulty.Insane || difficulty == Difficulty.Hard && chapter == 3);

    public static Mine Build(int chapter)
    {
        Plan plan = Plans[chapter];
        float shift = chapter * 26;
        var floor = new[] { new Rect2(0,360,380,32), new(468,339,362+shift,32),
            new(930+shift,366,430,32), new(1460+shift,339,545,32),
            new(225,295,114,16), new(541,265,140,16),
            new(1120+shift,297,137,16), new(1640+shift,270,142,16),
            new(1360+shift,422,100,23) };
        var enemies = new EnemySpawn[plan.Monsters.Length];
        for (int i = 0; i < enemies.Length; i++)
        {
            Rect2 platform = floor[Math.Min(3,i+1)];
            enemies[i] = new EnemySpawn(plan.Monsters[i], platform.Position.X + (i == 3 ? 315 : 244), platform.Position.Y, 50);
        }

        return new Mine(plan.Name, new Level(plan.Name, "HIDDEN UNDERGROUND", plan.Color, plan.Note, "",
            floor, enemies, Array.Empty<ShardSpawn>(), new Vector2(90,360), new Vector2(1933+shift,339)),
            plan.Section, plan.Gap, new Vector2(1718+shift,270), plan.Note);
    }

    public static MineAbility Reward(int chapter, Difficulty difficulty, MineAbility owned, double roll, bool chooseDescent)
    {
        if (owned == (MineAbility.EchoLantern | MineAbility.CrystalDescent)) return MineAbility.None;
        if (difficulty == Difficulty.Hard)
            return chapter == 3 && !owned.HasFlag(MineAbility.CrystalDescent) ? MineAbility.CrystalDescent : MineAbility.None;
        if (difficulty != Difficulty.Insane || (!(chapter == 4 && owned == MineAbility.None) && roll >= Rates[chapter]))
            return MineAbility.None;
        if (owned == MineAbility.EchoLantern) return MineAbility.CrystalDescent;
        if (owned == MineAbility.CrystalDescent) return MineAbility.EchoLantern;
        return chooseDescent ? MineAbility.CrystalDescent : MineAbility.EchoLantern;
    }
}

