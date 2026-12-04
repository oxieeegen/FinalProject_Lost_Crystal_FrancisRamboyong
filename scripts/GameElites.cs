using Godot;
using System.Collections.Generic;
using System.Linq;

public partial class Game
{
    private EliteSite EliteBranch => Level.Feature?.Elite;
    private bool EliteCacheClaimed => EliteBranch is EliteSite site && (eliteClaims & site.Flag) != 0;
    private bool EliteCacheNearby => EliteBranch is EliteSite site && !EliteCacheClaimed && NearFeature(site.Chest);
    private bool EliteGuardAlive => world.Enemies.Exists(enemy => enemy.Elite != EliteKind.None && enemy.Alive);

    private IEnumerable<EnemySpawn> EliteRoster()
    {
        if (EliteBranch is not EliteSite site || EliteCacheClaimed) yield break;
        yield return site.Spawn;
        if (difficulty is Difficulty.Hard or Difficulty.Insane)
        {
            Foe support = site.Spawn.Elite == EliteKind.LanternSentinel ? Foe.Slime : Foe.Bat;
            yield return new EnemySpawn(support, site.Spawn.X - 59, site.Spawn.Ground, 18);
        }
        if (difficulty == Difficulty.Insane)
            yield return new EnemySpawn(Foe.Slime, site.Spawn.X + 55, site.Spawn.Ground, 15);
    }

    private IEnumerable<EnemySpawn> InsaneReinforcements(IEnumerable<EnemySpawn> roster, int biome)
    {
        if (difficulty != Difficulty.Insane || inLobby || inTutorial) yield break;
        var occupied = roster.ToList();
        int budget = biome < 2 ? 2 : 3;
        foreach (EnemySpawn anchor in Level.Enemies.Where(spawn => !Enemy.IsBoss(spawn.Kind)))
        {
            Rect2 landing = Level.Ground.FirstOrDefault(rect => rect.Size.Y == 32 &&
                rect.Position.Y == anchor.Ground && anchor.X >= rect.Position.X && anchor.X < rect.End.X);
            if (landing.Size == Vector2.Zero) continue;
            foreach (int offset in new[] { -119, -185 })
            {
                float x = anchor.X + offset;
                if (x < landing.Position.X + 55 || x > landing.End.X - 48 || x < 230 ||
                    Mathf.Abs(x - Level.Checkpoint.X) < 74 || occupied.Any(other =>
                        other.Ground == anchor.Ground && Mathf.Abs(other.X - x) < 44)) continue;
                Foe kind = anchor.Kind is Foe.Sentinel or Foe.Miner ? Foe.Bat :
                    biome < 2 ? (budget % 2 == 0 ? Foe.Slime : Foe.Bat) :
                    budget % 2 == 0 ? Foe.Sentinel : Foe.Burrower;
                var enemy = new EnemySpawn(kind, x, anchor.Ground, 22);
                occupied.Add(enemy);
                yield return enemy;
                if (--budget == 0) yield break;
                break;
            }
        }
    }

    private float? ShieldCoverPosition(Enemy guard)
    {
        if (guard.Elite != EliteKind.ShieldCaptain || guard.Phase != EnemyPhase.Idle) return null;
        Enemy ally = world.Enemies.Find(enemy => enemy != guard && enemy.Alive &&
            enemy.Spawn.Ground == guard.Spawn.Ground && Mathf.Abs(enemy.Center.X - guard.Center.X) < 125);
        return ally == null ? null : ally.Center.X + Mathf.Sign(player.Position.X - ally.Center.X) * 38;
    }

    private void OpenEliteCache()
    {
        if (!EliteCacheNearby) return;
        EliteSite site = EliteBranch;
        if (EliteGuardAlive)
        {
            Message($"Defeat the {site.Spawn.Title} to open its cache");
            return;
        }

        eliteClaims |= site.Flag;
        int chapter = pastRoute?.Chapter ?? stage;
        int forgeReward = 3 + chapter / 2;
        bool foundFletching = GD.Randf() < (chapter < 3 ? 0.35f : 0.55f);
        if (foundFletching) eliteFletching++;
        forgeShards = Mathf.Min(Smithing.MaxShards, forgeShards + forgeReward);
        SaveGear();
        audio.Play(4);
        Effect(site.Chest - new Vector2(0, 18), Accent, 45);
        Message($"Elite cache  •  +{forgeReward} forge shards" + (foundFletching ? "  •  +1 fletching shard" : ""));
    }
}
