using Godot;
using System;

[Flags]
public enum Practice { None = 0, Move = 1, Jump = 2, Crouch = 4, Strike = 8, All = 15 }

public record AbilityUnlock(string Name, string Binding, string Description);

public static class Training
{
    public const float FirstLanding = 435;
    public const float DummyX = 900;
    public const float GroundY = 360;
    public static readonly Rect2 CrawlBeam = new(590, 290, 140, 36);
    public static readonly Vector2 Spawn = new(83, 333);

    public static readonly Level Course = new("Watch Yard", "LANTERN REST TRAINING GROUNDS", "f4d499",

        "Tovin keeps a practice yard just past the outpost. Cross the gap, crawl under the beam, and strike the straw dummy before taking the road east.",
        "", new[] { new Rect2(0, GroundY, 333, 32), new Rect2(FirstLanding, GroundY, 715, 32), CrawlBeam },
        Array.Empty<EnemySpawn>(), Array.Empty<ShardSpawn>(), Vector2.Zero, new Vector2(1075, GroundY));

    public static int Completed(Practice steps) => System.Numerics.BitOperations.PopCount((uint)steps);

    public static string Objective(Practice steps) => steps switch
    {
        var done when !done.HasFlag(Practice.Move) => $"{KeyFor("move_left")} / {KeyFor("move_right")}  •  Move toward the gap",
        var done when !done.HasFlag(Practice.Jump) => $"Hold {KeyFor("jump")}  •  Jump across the gap",
        var done when !done.HasFlag(Practice.Crouch) => $"{KeyFor("crouch")} + {KeyFor("move_right")}  •  Crawl under the beam",
        var done when !done.HasFlag(Practice.Strike) => $"{KeyFor("strike")}  •  Strike the dummy",
        _ => $"{KeyFor("interact")}  •  Open the east gate"
    };

    public static AbilityUnlock UnlockFor(int chapter) => chapter switch
    {
        1 => new("Crystal Dash", KeyFor("dash"),
            $"Dash on the ground or once per jump.\nSword follow-up unlocked too. Use {KeyFor("strike")} again after a strike."),
        2 => new("Crystal Pulse", KeyFor("ability"), "Fire a bolt that breaks wards and stops on the first hit."),
        3 => new("Crystal Step", $"{KeyFor("jump")} ×2", "Use your jump binding again in midair."),
        4 => new("Crystal Ward", $"{KeyFor("switch_ability")}, then {KeyFor("ability")}", "Switch to Ward and time a parry to counter an attack."),
        _ => null
    };

    private static string KeyFor(string id) => ControlBindings.Label(id);
}

