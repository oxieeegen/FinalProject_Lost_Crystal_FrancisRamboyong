using Godot;
using System;
using System.IO;
using System.Text.Json;

public sealed record RunSave(int Version, int Level, bool AtCheckpoint, int Shards, bool BossDefeated,
    bool Completed, int Section, Difficulty Difficulty, bool InLobby = false, bool MemoryPending = false,
    bool InTutorial = false, bool UnlockPending = false,
    int Loot = 0, Sword Sword = Sword.Wanderer, Charm Charm = Charm.None, int BossChests = 0, int Potions = 0,
    bool RelayLit = false, int SupplyCaches = 0, int RestStop = 0, int ForgeShards = 0, int SwordRanks = 0,
    int Secrets = 0, bool LampReturned = false, int MapMarks = 0, Bow Bow = Bow.None,
    int Bows = 0, int BowRanks = 0, Armor Armor = Armor.None, int Armors = 0,
    MineAbility MineAbilities = MineAbility.None, int MineChests = 0, string BagLayout = "",
    int EliteClaims = 0, int EliteFletching = 0, int FletchingSpent = 0)
{
    public static RunSave Start(int level, int section, Difficulty difficulty) =>
        new(2, level, false, 0, false, false, section, difficulty, UnlockPending: level > 0 && section == 0);

    public string StageNumber => BossArenas.Number(Level, Section);
}

public static class SaveStore
{
    private static string PathToSave => ProjectSettings.GlobalizePath("user://campaign.json");

    public static RunSave Read() => ReadFile(PathToSave) ?? ReadFile(PathToSave + ".bak");

    private static RunSave ReadFile(string path)
    {
        try
        {
            if (!File.Exists(path)) return null;
            var save = JsonSerializer.Deserialize<RunSave>(File.ReadAllText(path));
            if (save == null || save.Level < 0 || save.Level >= Campaign.Chapters.Length ||
                save.Shards is < 0 or > 7)
                return null;

            // The five original maps are the finales, so the old beacon and shard coordinates still work.
            if (save.Version == 1)
                save = save with { Version = 2, Section = 4, Difficulty = Difficulty.Normal };

            if (save.Version != 2 || save.Section < 0 || save.Section >= Campaign.Chapters[save.Level].Length ||
                !Enum.IsDefined(save.Difficulty) || !GearInfo.IsValid(save.Loot, save.Sword, save.Charm))
                return null;
            if ((save.BossChests & ~BossArenas.ChestMask) != 0 || save.Potions is < 0 or > BossArenas.MaxPotions)
                return null;
            if (save.SupplyCaches is < 0 or >= (1 << 20) ||
                (save.RelayLit && (save.InLobby || save.InTutorial || save.Section >= BossArenas.MiniStage)))
                return null;
            if (save.Completed && (save.Level != Campaign.Chapters.Length - 1 || !BossArenas.IsBossStage(save.Section)))
                return null;
            if (save.ForgeShards is < 0 or > Smithing.MaxShards || save.SwordRanks is < 0 or >= (1 << 10) ||
                save.RestStop is < 0 or > 5) return null;
            if ((save.Secrets & ~Discoveries.All) != 0 || save.MapMarks is < 0 or >= (1 << 30) ||
                (save.LampReturned && (save.Secrets & Discoveries.RiderLamp) == 0)) return null;
            if (!Enum.IsDefined(save.Bow) || !Enum.IsDefined(save.Armor) || save.Bows is < 0 or > 7 ||
                save.BowRanks is < 0 or > 255 || save.Armors is < 0 or > 3 || save.MineChests is < 0 or > 31 ||
                (int)save.MineAbilities is < 0 or > 3 || !Loadout.ValidLayout(save.BagLayout)) return null;
            if ((save.Bows & Loadout.BowFlag(save.Bow)) != Loadout.BowFlag(save.Bow) ||
                (save.Armors & Loadout.Armors[(int)save.Armor].Flag) != Loadout.Armors[(int)save.Armor].Flag) return null;
            if ((save.EliteClaims & ~EliteSite.ClaimMask) != 0 || save.EliteFletching < 0 ||
                save.EliteFletching > System.Numerics.BitOperations.PopCount((uint)save.EliteClaims) ||
                save.FletchingSpent < 0 || save.FletchingSpent > Loadout.FletchingTotal(save.BossChests, save.EliteFletching)) return null;
            if (save.RestStop > 0 && (save.InLobby || save.InTutorial || save.MemoryPending ||
                (save.RestStop == 5 ? !save.Completed || save.Section != BossArenas.BossStage :
                    save.Completed || save.Level != save.RestStop || save.Section != 0))) return null;
            if ((save.InLobby || save.InTutorial) && (save.Level != 0 || save.Section != 0 ||
                save.Completed || save.AtCheckpoint || save.Shards != 0 || save.BossDefeated || save.MemoryPending ||
                save.UnlockPending || (save.InLobby && save.InTutorial)))
                return null;
            if (save.MemoryPending && (!BossArenas.IsBossStage(save.Section) || !save.BossDefeated || save.Completed))
                return null;
            if (save.UnlockPending && (save.Level == 0 || save.Section != 0 || save.Completed))
                return null;
            return save;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    private static string PathToInsaneBest => ProjectSettings.GlobalizePath("user://insane-best.txt");

    public static int ReadInsaneBest()
    {
        try
        {
            return File.Exists(PathToInsaneBest) && int.TryParse(File.ReadAllText(PathToInsaneBest), out int result) &&
                result >= 0 && result < Campaign.Chapters.Length * (BossArenas.BossStage + 1) ? result : 0;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return 0;
        }
    }

    public static void WriteInsaneBest(int step)
    {
        string path = PathToInsaneBest;
        try
        {
            File.WriteAllText(path + ".tmp", step.ToString(System.Globalization.CultureInfo.InvariantCulture));
            File.Move(path + ".tmp", path, true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Could not save the Insane personal best: {error.Message}");
        }
    }

    public static bool Write(RunSave save)
    {
        string path = PathToSave;
        try
        {
            File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(save));
            if (ReadFile(path) != null)
            {
                try
                {
                    File.Replace(path + ".tmp", path, path + ".bak");
                }
                catch (IOException error) when (OS.HasFeature("windows") && (error.HResult & 0xffff) == 1175 &&
                    File.Exists(path + ".tmp") && ReadFile(path + ".bak") != null)
                {
                    // Keep the existing valid backup when Windows cannot rotate the files.
                    File.Move(path + ".tmp", path, true);
                }
            }
            else
                File.Move(path + ".tmp", path, true);
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Could not save campaign: {error.Message}");
            return false;
        }
    }
}

