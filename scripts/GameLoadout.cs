using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class Game
{
    private Bow bow;
    private int bows, bowRanks, armors, mineChests;
    private int eliteClaims, eliteFletching, fletchingSpent;
    private Armor armor;
    private MineAbility mineAbilities;
    private string bagLayout;
    private Mine activeMine;
    private RunSave mineOrigin;
    private int mineChapter, volley;
    private float reload, arrowDelay, potionWait, descentWait, echoWait, echoActive;
    private CollisionShape2D crackedShape;
    private bool BowEquipped => bow != Bow.None && !inTutorial;
    private bool VillageLoadout => inLobby && Refuge == null;
    private int FletchingShards => Loadout.FletchingTotal(bossChests, eliteFletching) - fletchingSpent;
    private int ActiveWeaponRank => BowEquipped ? Loadout.Rank(bowRanks, bow) : Smithing.Rank(swordRanks, player.Sword);

    private void ReadLoadout(RunSave save)
    {
        bow = save.Bow;
        bows = save.Bows;
        bowRanks = save.BowRanks;
        armor = save.Armor;
        armors = save.Armors;
        mineChests = save.MineChests;
        mineAbilities = save.MineAbilities;
        eliteClaims = save.EliteClaims;
        eliteFletching = save.EliteFletching;
        fletchingSpent = save.FletchingSpent;
        bagLayout = save.BagLayout ?? "";
        volley = Loadout.Bows[(int)bow].Volley;
        reload = arrowDelay = potionWait = descentWait = echoWait = echoActive = 0;
        crackedShape = null;
    }

    private RunSave SaveLoadout(RunSave save) => save with
    {
        Bow = bow, Bows = bows, BowRanks = bowRanks, Armor = armor, Armors = armors,
        MineChests = mineChests, MineAbilities = mineAbilities, BagLayout = bagLayout,
        EliteClaims = eliteClaims, EliteFletching = eliteFletching, FletchingSpent = fletchingSpent
    };

    private static IEnumerable<EnemySpawn> ReinforcedRoster(Level level, int pressure)
    {
        foreach (EnemySpawn spawn in level.Enemies) yield return spawn;
        if (pressure == 0) yield break;
        foreach (EnemySpawn spawn in level.Enemies.Where(e => !Enemy.IsBoss(e.Kind)).Where((_, index) => index % 2 == 1).Take(pressure))
        {
            float x = spawn.X - 85;
            if (level.Ground.Any(floor => floor.Position.Y == spawn.Ground && x >= floor.Position.X + 30 && x < floor.End.X - 30))
                yield return new EnemySpawn(pressure == 2 ? Foe.Burrower : Foe.Slime, x, spawn.Ground, 24);
        }
    }

    private void TickLoadout(float dt)
    {
        arrowDelay -= dt;
        potionWait -= dt;
        descentWait -= dt;
        echoWait -= dt;
        echoActive -= dt;
        if (reload > 0)
        {
            reload -= dt;
            if (reload <= 0) volley = Loadout.Bows[(int)bow].Volley;
        }
        if (Input.IsActionJustPressed("echo_lantern") && HasMineAbility(MineAbility.EchoLantern) && echoWait <= 0 && !inTutorial)
        {
            echoWait = 14;
            echoActive = 4;
            audio.Play(4);
            Message("Echo Lantern reveals nearby traces for four seconds");
        }
    }

    public bool UsesBow => BowEquipped;
    public bool DescentReady => HasMineAbility(MineAbility.CrystalDescent) && descentWait <= 0 && !inLobby && !inTutorial;
    private bool HasMineAbility(MineAbility ability) => (mineAbilities & ability) != 0;
    public string CombatIndicator => string.Join("   ", new[]
    {
        BowEquipped ? reload > 0 ? $"Bow refill {reload:0.0}s" : $"Arrows {volley}/{Loadout.Bows[(int)bow].Volley}" : "",
        potionWait > 0 ? $"Heal {potionWait:0.0}s" : "",
        HasMineAbility(MineAbility.CrystalDescent) ? descentWait > 0 ? $"Descent {descentWait:0.0}s" : "Descent ready" : "",
        HasMineAbility(MineAbility.EchoLantern) ? echoWait > 0 ? $"Echo {echoWait:0.0}s" : $"{KeyFor("echo_lantern")} Echo" : ""
    }.Where(value => value.Length != 0));

    public bool ShootBow(Vector2 point, int facing)
    {
        if (!BowEquipped || volley <= 0 || arrowDelay > 0) return false;
        BowStats stats = Loadout.Bows[(int)bow];
        arrowDelay = 0.16f;
        volley--;
        if (volley == 0) reload = stats.Refill;
        if (inLobby && Mathf.Abs(point.X - DummyPosition) < 430)
        {
            int damage = Loadout.ArrowDamage(bow, ActiveWeaponRank);
            world.HitLabels.Add(new HitLabel(new Vector2(DummyPosition, 330), damage.ToString(), new Color(stats.Color)));
            Message($"Bow practice: {damage} damage");
        }
        else
        {
            Vector2 aim = new(facing, 0);
            Enemy target = world.Enemies.Where(enemy => enemy.Targetable && enemy.Center.DistanceTo(point) < 440)
                .OrderBy(enemy => enemy.Center.DistanceSquaredTo(point))
                .FirstOrDefault(enemy => LineVisible(point, enemy.Center));
            if (target != null && point.DistanceSquaredTo(target.Center) > 1) aim = (target.Center - point).Normalized();
            world.Bolts.Add(new Bolt(point + aim * 12, aim * 520, Loadout.ArrowDamage(bow, ActiveWeaponRank), true)
                { Arrow = true, Life = 0.9f });
        }
        audio.Play(0);
        return true;
    }

    private bool LineVisible(Vector2 from, Vector2 to)
    {
        float first = 1;
        if (ProjectileImpact.WallBefore(from, to, Level.Ground, ref first)) return false;
        return world.FeaturePlatform is not Rect2 platform || !ProjectileImpact.WallBefore(from, to, platform, ref first);
    }

    public void DescentImpact(Vector2 point)
    {
        descentWait = 10;
        audio.Play(2);
        Effect(point, Accent.Lightened(0.3f), 69);
        if (crackedShape != null && !crackedShape.Disabled &&
            point.DistanceTo(crackedShape.GlobalPosition) < 45)
        {
            crackedShape.SetDeferred(CollisionShape2D.PropertyName.Disabled, true);
            world.CrackBroken = true;
        }
        foreach (Enemy enemy in world.Enemies)
        {
            if (!enemy.Targetable || enemy.Center.DistanceTo(point) >= 74) continue;
            Damage(enemy, enemy.Boss ? 3 : 4, false);
            enemy.Shock();
            if (!Playing) return;
        }
    }

    private bool TryEnterMine()
    {
        if (activeMine != null || inLobby || inTutorial || (Side != null && pastRoute == null) ||
            player.Position.Y < 421 || player.Velocity.Y <= 0) return false;
        int chapter = pastRoute?.Chapter ?? stage;
        int part = pastRoute?.Section ?? section;
        if (!HiddenMines.Available(chapter, part, difficulty)) return false;
        Mine mine = HiddenMines.Build(chapter);
        var floor = Level.Ground.Where(rect => rect.Size.Y == 32).OrderBy(rect => rect.Position.X).ToArray();
        if (floor.Length <= mine.Gap + 1 || player.Position.X < floor[mine.Gap].End.X + 11 ||
            player.Position.X > floor[mine.Gap + 1].Position.X - 11) return false;
        int health = player.Health;
        mineOrigin = pastRoute == null ? CurrentProgress(false) : WithGear(returnPoint);
        if (pastRoute == null) Persist(mineOrigin);
        activeMine = mine;
        mineChapter = chapter;
        screen = Screen.Opening;
        Callable.From(() =>
        {
            LoadLevel(mineOrigin, false);
            player.RestoreHealth(health);
            if (mineChapter == 3)
            {
                Rect2 cracked = new(1360 + mineChapter * 26, 369, 100, 12);
                var body = new StaticBody2D { Position = cracked.GetCenter() };
                crackedShape = new CollisionShape2D { Shape = new RectangleShape2D { Size = cracked.Size }, OneWayCollision = true };
                body.AddChild(crackedShape);
                world.AddChild(body);
                world.CrackedFloor = cracked;
            }
            Message(mine.Name + " discovered");
        }).CallDeferred();
        return true;
    }

    private void TickMine()
    {
        bool lamp = NearFeature(activeMine.Level.Exit);
        bool chest = (mineChests & (1 << mineChapter)) == 0 && player.Position.DistanceTo(activeMine.Chest - new Vector2(0, 22)) < 29;
        if (Input.IsActionJustPressed("interact"))
        {
            if (lamp)
            {
                int health = player.Health;
                RunSave origin = WithGear(mineOrigin);
                activeMine = null;
                mineOrigin = null;
                screen = Screen.Opening;
                Callable.From(() =>
                {
                    LoadLevel(origin, false);
                    if (Level.Checkpoint != Vector2.Zero)
                    {
                        player.Position = Level.Checkpoint - new Vector2(0, 26);
                        player.GetNode<Camera2D>("Camera2D").ResetSmoothing();
                    }
                    if (origin.AtCheckpoint || pastRoute != null) player.RestoreHealth(health);
                    Message("Return lamp  •  Back at the stage beacon");
                }).CallDeferred();
                return;
            }
            if (chest) OpenMineChest();
        }
        world.MineChestOpen = (mineChests & (1 << mineChapter)) != 0;
        world.EchoActive = echoActive > 0;
        world.QueueRedraw();
        backdrop.Travel = player.Position.X;
        string objective = lamp ? $"{KeyFor("interact")}  •  Use return lamp" :
            chest ? $"{KeyFor("interact")}  •  Open hidden chest" : "Explore the underground";
        ui.UpdateHud(stage, "HIDDEN", activeMine.Name, Accent, player, 0, 0, objective, Status, null, false, false, true, potions);
    }

    private void OpenMineChest()
    {
        int bit = 1 << mineChapter;
        if ((mineChests & bit) != 0) return;
        mineChests |= bit;
        MineAbility reward = HiddenMines.Reward(mineChapter, difficulty, mineAbilities, GD.Randf(), GD.Randf() < 0.5f);
        mineAbilities |= reward;
        string lootNote = mineChapter switch
        {
            0 => "Supplies and forge shards",
            1 => "A potion and extra forge shards",
            2 => "Guard Plate and a potion",
            3 => "Deepglass Edge sent to Lantern Rest",
            _ => "Owl Pendant and forge shards"
        };
        if (mineChapter == 2) armors |= Loadout.Armors[(int)Armor.GuardPlate].Flag;
        if (mineChapter == 3) loot |= GearInfo.Swords[(int)Sword.Deepglass].Flag;
        if (mineChapter == 4) loot |= GearInfo.Charms[(int)Charm.OwlPendant].Flag;
        potions = Mathf.Min(BossArenas.MaxPotions, potions + (mineChapter == 0 ? 3 : 1));
        forgeShards = Mathf.Min(Smithing.MaxShards, forgeShards + 3 + mineChapter);
        SaveGear();
        audio.Play(4);
        if (reward == MineAbility.None) Message(lootNote);
        else
        {
            screen = Screen.Dialogue;
            string title = reward == MineAbility.CrystalDescent ? "Crystal Descent" : "Echo Lantern";
            string instruction = reward == MineAbility.CrystalDescent ?
                $"{KeyFor("crouch")} + {KeyFor("strike")} in midair. Slam the ground, then wait 10 seconds." :
                $"{KeyFor("echo_lantern")} reveals nearby traces for four seconds.";
            ui.Modal(Accent, "SECRET ABILITY UNLOCKED", title, instruction + "\n\n" + lootNote, false,
                new MenuAction("Keep exploring", Resume));
        }
    }
}

