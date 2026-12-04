using Godot;
using System;

public enum EnemyPhase { Idle, Windup, Charge, Recover }
public enum EliteKind { None, ShieldCaptain, BurrowHunter, LanternSentinel }

public sealed class Enemy
{
    public EnemySpawn Spawn { get; }
    public Foe Kind => Spawn.Kind;
    public EliteKind Elite => Spawn.Elite;
    public bool Boss => IsBoss(Kind);
    public static bool IsBoss(Foe kind) => kind >= Foe.Brambleback;
    public int Health { get; private set; }
    public int MaxHealth { get; }
    public bool Alive => Health > 0;
    public bool Enraged => Boss && Health * 2 <= MaxHealth;
    public bool Shielded => Elite != EliteKind.ShieldCaptain && (Kind is Foe.Sentinel or Foe.Warden or Foe.Miner) &&
        Phase != EnemyPhase.Recover && Broken <= 0;
    public bool ArrowGuard => bowsDrawGuard && Phase != EnemyPhase.Recover && Broken <= 0;
    public bool CaptainGuard => Elite == EliteKind.ShieldCaptain && Phase != EnemyPhase.Recover && Broken <= 0;
    public bool Buried => Kind == Foe.Burrower && Phase == EnemyPhase.Idle;
    public bool Targetable => Alive && !Buried;
    public EnemyPhase Phase { get; private set; }
    public float Broken { get; private set; }
    public float Flash { get; private set; }
    public Vector2 Center { get; private set; }
    public Vector2 Target { get; private set; }
    public int Facing { get; private set; } = -1;
    public float Time { get; private set; }
    public float Radius => Spawn.MainBoss ? 44 : Boss ? 37 : Elite != EliteKind.None ? 24 : Kind == Foe.Sentinel ? 22 : 16;
    public string Name => Spawn.Title ?? (Kind switch
    {
        Foe.Brambleback => "Brambleback",
        Foe.Canopy => "Canopy Revenant",
        Foe.Warden => "Shrine Warden",
        Foe.Keeper => "Hollow Keeper",
        Foe.Regent => "Abyssal Regent",
        Foe.Burrower => "Root Burrower",
        Foe.Moth => "Lantern Moth",
        Foe.Miner => "Hollow Miner",
        _ => Kind.ToString()
    });

    private float timer = 0.6f;
    private int attacks;
    private bool struck;
    public bool Feint { get; private set; }
    private readonly float pace;
    private readonly bool bowsDrawGuard;

    public Enemy(EnemySpawn spawn, DifficultyRules rules, int pressure = 0, bool bowEquipped = false)
    {
        Spawn = spawn;
        bowsDrawGuard = Boss && bowEquipped;
        int baseHealth = Kind switch
        {
            Foe.Slime or Foe.Bat => 2, Foe.Burrower or Foe.Moth => 3, Foe.Sentinel => 4, Foe.Miner => 5,
            Foe.Brambleback => 7, Foe.Canopy => 10, Foe.Warden => 11, Foe.Keeper => 15, _ => 20
        };
        int bossHealth = Kind switch
        {
            Foe.Brambleback => Spawn.MainBoss ? 16 : 8,
            Foe.Canopy => Spawn.MainBoss ? 23 : 12,
            Foe.Warden => Spawn.MainBoss ? 30 : 16,
            Foe.Keeper => Spawn.MainBoss ? 38 : 21,
            Foe.Regent => Spawn.MainBoss ? 46 : 26,
            _ => baseHealth
        };
        int regularHealth = Elite != EliteKind.None ? baseHealth + 4 : baseHealth;
        MaxHealth = Boss ? Mathf.RoundToInt(rules.EnemyHitPoints(bossHealth, true) * (1 + pressure * 0.09f)) :
            rules.EnemyHitPoints(regularHealth);
        pace = rules.EnemyPace * (Spawn.MainBoss ? 1.17f + pressure * 0.025f : 1);
        Pressure = pressure;
        Health = MaxHealth;
        Center = new Vector2(spawn.X, spawn.Ground - (Kind is Foe.Bat or Foe.Moth ? 53 : Boss ? 34 : 16));
    }

    private int Pressure { get; }

    public void Shock()
    {
        if (!Alive || (Boss && Phase != EnemyPhase.Recover)) return;
        Phase = EnemyPhase.Recover;
        timer = Mathf.Max(timer, 0.65f);
    }

    public bool Hit(int damage, bool breaksWard, bool arrow = false, float? sourceX = null)
    {
        if (!Targetable) return false;
        bool fromFront = !sourceX.HasValue || (sourceX.Value - Center.X) * Facing >= 0;
        if (!breaksWard && (Shielded || fromFront && (CaptainGuard || arrow && ArrowGuard))) return false;
        Health = Mathf.Max(0, Health - damage);
        Flash = 0.15f;
        if (breaksWard)
        {
            if (Shielded && Spawn.MainBoss && Kind == Foe.Warden)
            {
                Phase = EnemyPhase.Recover;
                timer = 1.15f;
            }
            Broken = 1.45f;
        }
        return true;
    }

    public void Tick(float dt, PlayerController player, Action<Enemy, Vector2, Vector2, int> fire, float? coverX = null)
    {
        dt *= pace;
        Time += dt;
        Broken -= dt;
        Flash -= dt;
        timer -= dt;
        Vector2 offset = player.Position - Center;
        switch (Phase)
        {
            case EnemyPhase.Idle:
                float patrol = coverX.HasValue ? Mathf.Clamp(coverX.Value, Spawn.X - Spawn.Patrol, Spawn.X + Spawn.Patrol) :
                    Spawn.X + Mathf.Sin(Time * 1.55f) * Spawn.Patrol;
                float speed = Kind == Foe.Slime ? 55 : 87;
                float x = Mathf.MoveToward(Center.X, patrol, speed * dt);
                Facing = Center.X > player.Position.X ? -1 : 1;
                float y = Kind switch
                {
                    Foe.Bat or Foe.Moth => Spawn.Ground - 58 + 15 * Mathf.Sin(Time * 3.4f),
                    Foe.Slime => Spawn.Ground - 12 - 15 * Mathf.Max(0, Mathf.Sin(Time * 5)),
                    Foe.Canopy => Spawn.Ground - 52 + 13 * Mathf.Sin(Time * 3.1f),
                    Foe.Warden when Spawn.MainBoss && Enraged =>
                        Mathf.MoveToward(Center.Y, Spawn.Ground - 34 - 42 * Mathf.Max(0, Mathf.Sin(Time * 1.7f)), 105 * dt),
                    _ => Center.Y
                };
                Center = new Vector2(x, y);
                float reach = bowsDrawGuard ? 385 : Boss ? 280 : Elite == EliteKind.BurrowHunter ? 138 :
                    Kind is Foe.Slime or Foe.Burrower ? 78 : 173;
                if (timer <= 0 && Mathf.Abs(offset.X) < reach && Mathf.Abs(offset.Y) < 101)
                {
                    Phase = EnemyPhase.Windup;
                    Target = player.Position;
                    if (Elite == EliteKind.BurrowHunter)
                        Target = new Vector2(Mathf.Clamp(Target.X, Spawn.X - Spawn.Patrol, Spawn.X + Spawn.Patrol), Spawn.Ground);
                    timer = Elite == EliteKind.BurrowHunter ? 0.86f : Enraged ? 0.34f : Kind == Foe.Slime ? 0.33f : 0.62f;
                    struck = false;
                }
                break;
            case EnemyPhase.Windup:
                if (timer <= 0 && Spawn.MainBoss && Kind == Foe.Brambleback && Enraged && attacks % 2 == 0 && !Feint)
                {
                    Feint = true;
                    timer = 0.34f;
                }
                else if (timer <= 0)
                {
                    Feint = false;
                    BeginAttack(fire);
                }
                break;
            case EnemyPhase.Charge:
                float charge = Elite == EliteKind.BurrowHunter ? 0 :
                    Kind == Foe.Regent ? 331 : Kind == Foe.Brambleback ? 265 : Kind == Foe.Sentinel ? 155 : 185;
                float next = Mathf.Clamp(Center.X + Facing * charge * dt, Spawn.X - Spawn.Patrol - 14, Spawn.X + Spawn.Patrol + 14);
                float chargeY = Kind is Foe.Moth or Foe.Canopy ?
                    Mathf.MoveToward(Center.Y, Spawn.Ground - 17, 240 * dt) : Center.Y;
                Center = new Vector2(next, chargeY);
                if (!struck && Mathf.Abs(offset.X) < Radius + 13 && Mathf.Abs(offset.Y) < Radius + 16)
                {
                    struck = true;
                    player.TakeHit((Boss && Kind != Foe.Brambleback) || Elite != EliteKind.None ? 2 : 1, Center.X, Name);
                }
                if (timer <= 0) Recover();
                break;
            case EnemyPhase.Recover:
                if (timer <= 0)
                {
                    Phase = EnemyPhase.Idle;
                    timer = 0.24f;
                }
                break;
        }
    }

    private void BeginAttack(Action<Enemy, Vector2, Vector2, int> fire)
    {
        attacks++;
        if (Elite == EliteKind.BurrowHunter)
        {
            Center = Target - new Vector2(0, 16);
            Phase = EnemyPhase.Charge;
            timer = 0.23f;
            return;
        }
        if (Elite == EliteKind.LanternSentinel)
        {
            Vector2 aim = (Target - Center).Normalized();
            fire(this, Center, aim * 255, 2);
            Recover();
            return;
        }
        if (Kind is Foe.Slime or Foe.Sentinel or Foe.Burrower or Foe.Moth or Foe.Miner ||
            (Kind == Foe.Canopy && attacks % 2 == 1) ||
            (Kind == Foe.Brambleback && (!Enraged || attacks % 2 == 1)) ||
            (Kind == Foe.Regent && attacks % 2 == 1))
        {
            Phase = EnemyPhase.Charge;
            timer = Kind is Foe.Regent or Foe.Brambleback ? 0.58f : 0.37f;
            return;
        }
        if (Kind is Foe.Warden or Foe.Brambleback)
        {
            var basePoint = new Vector2(Center.X, Spawn.Ground - 10);
            fire(this, basePoint, new Vector2(-230, 0), 1);
            fire(this, basePoint, new Vector2(230, 0), 1);
            if (Enraged && Kind == Foe.Warden) fire(this, Center, (Target - Center).Normalized() * 230, 1);
            if (Spawn.MainBoss)
                fire(this, new Vector2(Target.X, 122), new Vector2(0, 250), 2);
        }
        else
        {
            Vector2 aim = (Target - Center).Normalized();
            if (aim == Vector2.Zero) aim = new Vector2(Facing, 0);
            fire(this, Center, aim * (Kind is Foe.Bat or Foe.Canopy ? 172 : 237), 1);
            if (Boss && (Kind != Foe.Canopy || Enraged || Spawn.MainBoss))
            {
                fire(this, Center, aim.Rotated(-0.24f) * 215, 1);
                fire(this, Center, aim.Rotated(0.24f) * 215, 1);
            }
            if ((Kind == Foe.Keeper && Enraged) || (Spawn.MainBoss && Enraged))
                fire(this, new Vector2(Target.X, 135), new Vector2(0, 250), 1);
            if (Spawn.MainBoss && Pressure > 0 && Enraged)
                fire(this, Center, aim.Rotated(0.43f) * 215, 1);
            if (Kind == Foe.Keeper)
                fire(this, new Vector2(Center.X, Spawn.Ground - 11), new Vector2(Facing * 220, 0), 1);
        }
        Recover();
    }

    private void Recover()
    {
        Phase = EnemyPhase.Recover;
        timer = bowsDrawGuard ? (Enraged ? 0.92f : 1.26f) :
            Enraged ? 0.69f : Boss ? 1.05f : Elite != EliteKind.None ? 0.84f : 0.65f;
    }
}

public sealed class Bolt(Vector2 position, Vector2 velocity, int damage, bool friendly)
{
    public Vector2 Position = position;
    public Vector2 Velocity = velocity;
    public int Damage = damage;
    public bool Friendly = friendly;
    public bool Arrow;
    public string Source = "a crystal bolt";
    public float Life = friendly ? 0.94f : 2.2f;
}

