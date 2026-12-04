using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public record BagItem(char Id, string Name, string Icon, string Detail, int Count, Action Use);
public record BagCell(string Icon, string Detail, bool Selected, Action Select);

public partial class Game
{
    private int selectedBag = -1;
    private static readonly Bow[] BowStashOrder = { Bow.Recurve, Bow.Longbow, Bow.Bramble };

    private Dictionary<char,BagItem> BagContents()
    {
        var items = new Dictionary<char,BagItem>();
        void Add(char id, string name, string icon, string detail, int count, Action use = null)
        {
            if (count > 0) items[id] = new BagItem(id,name,icon,detail,count,use);
        }
        Add('P',"Healing Potion","✚","Restore up to three hearts.",potions,() => ShowBackpack(DrinkPotion()));
        Add('F',"Forge Shards","◆","Spend them at Riven's forge.",forgeShards);
        Add('C',"Fletching Shards","✧","Upgrade bows at Riven's forge.",FletchingShards);
        Add('L',"Rider's Lamp","♢","Return it to Sela.",hasLamp() ? 1 : 0);
        Add('J',"Miner's Journal","▤","An account of the evacuation.",(secrets & (1 << 3)) != 0 ? 1 : 0);
        for (int i = 1; i < GearInfo.Charms.Length; i++)
        {
            Charm value = (Charm)i;
            Equipment charm = GearInfo.Charms[i];
            Add((char)('0' + i), charm.Name, "◇", charm.Effect,
                GearInfo.Owns(loot, charm) && player.Charm != value ? 1 : 0, () => ChangeCharm(value));
        }
        for (int i = 1; i < Loadout.Armors.Length; i++)
        {
            Armor value = (Armor)i;
            var item = Loadout.Armors[i];
            Add((char)('A' + i - 1), item.Name, "▣", item.Effect,
                (armors & item.Flag) != 0 && armor != value ? 1 : 0, () => ChangeArmor(value));
        }
        Add('D',"Crystal Descent","▼","Use crouch + attack in midair.",HasMineAbility(MineAbility.CrystalDescent) ? 1 : 0);
        Add('E',"Echo Lantern","✦","Reveal nearby traces for a short time.",HasMineAbility(MineAbility.EchoLantern) ? 1 : 0);
        return items;
    }

    private bool hasLamp() => !lampReturned && (secrets & Discoveries.RiderLamp) != 0;

    private char[] BagOrder(Dictionary<char,BagItem> items)
    {
        char[] cells = (bagLayout.Length == Loadout.BagSize ? bagLayout : new string('.',Loadout.BagSize)).ToCharArray();
        for (int i = 0; i < cells.Length; i++)
            if (!items.ContainsKey(cells[i])) cells[i] = '.';
        foreach (char id in items.Keys)
            if (Array.IndexOf(cells,id) == -1) cells[Array.IndexOf(cells,'.')] = id;
        return cells;
    }

    private void ShowBackpack(string status = null)
    {
        screen = Screen.Inventory;
        var inventory = BagContents();
        char[] order = BagOrder(inventory);
        var cells = new BagCell[Loadout.BagSize];
        for (int i = 0; i < cells.Length; i++)
        {
            int slot = i;
            inventory.TryGetValue(order[i],out BagItem item);
            string icon = item == null ? "" : item.Icon + (item.Count > 1 ? $" {item.Count}" : "");
            cells[i] = new(icon, item == null ? "Empty slot" : $"{item.Name} — {item.Detail}",
                i == selectedBag, () => SelectBagSlot(slot, order));
        }
        BagItem use = selectedBag >= 0 && inventory.TryGetValue(order[selectedBag],out var current) ? current : null;
        ui.Backpack(Accent, cells, status ?? (use == null ? "Select a stack, then choose a slot to move it." : $"{use.Name}  •  {use.Detail}"),
            ShowArmory, Resume, use?.Use == null ? null : new MenuAction("Use " + use.Name, use.Use));
    }

    private void SelectBagSlot(int slot, char[] order)
    {
        if (selectedBag == slot) selectedBag = -1;
        else if (selectedBag == -1)
        {
            if (order[slot] != '.') selectedBag = slot;
        }
        else
        {
            (order[slot],order[selectedBag]) = (order[selectedBag],order[slot]);
            bagLayout = new string(order);
            selectedBag = -1;
            SaveGear();
        }
        ShowBackpack();
    }

    private string WeaponName => BowEquipped ? Loadout.Bows[(int)bow].Name : GearInfo.Swords[(int)player.Sword].Name;

    private void ShowArmory()
    {
        screen = Screen.Inventory;
        string description = VillageLoadout ? "Choose your weapon before leaving Lantern Rest." : "Weapons can be changed at Lantern Rest.";
        var actions = new List<MenuAction>();
        if (VillageLoadout)
        {
            actions.Add(new("Choose a sword", ShowSwordStash));
            actions.Add(new("Choose a bow", () => ShowBowStash()));
            actions.Add(new("Armor shop", ShowArmorShop));
        }
        if (armor != Armor.None) actions.Add(new("Remove armor", () => ChangeArmor(Armor.None)));
        if (player.Charm != Charm.None) actions.Add(new("Remove accessory", () => ChangeCharm(Charm.None)));
        actions.Add(new("Backpack", () => ShowBackpack()));
        actions.Add(new("Close inventory", Resume));
        Equipment sword = GearInfo.Swords[(int)player.Sword];
        var plating = Loadout.Armors[(int)armor];
        var charm = GearInfo.Charms[(int)player.Charm];
        var stats = Loadout.Bows[(int)bow];
        string rank = $"+{ActiveWeaponRank}";
        InventorySlot weapon = BowEquipped ?
            new($"{WeaponName} {rank}", $"{stats.Volley} shots • Equipped", $"{Loadout.ArrowDamage(bow,ActiveWeaponRank)} damage per arrow.",
                ItemKind.Bow, new Color(stats.Color), true, null) :
            new($"{WeaponName} {rank}", $"{BladeDesign.Tier(player.Sword)} • Equipped", sword.Effect,
                ItemKind.Sword, BladeDesign.ColorFor(player.Sword), true, null, player.Sword);
        ui.Armory(Accent, description, new[]
        {
            weapon, new InventorySlot(plating.Name, "Armor", plating.Effect, ItemKind.Armor, new Color("87b8d5"), true, null),
            new InventorySlot(charm.Name, "Accessory", charm.Effect, ItemKind.Charm, new Color("dfb284"), true, null)
        }, actions.ToArray());
    }

    private void ShowSwordStash()
    {
        if (!VillageLoadout) return;
        var actions = new List<MenuAction>();
        for(int i = 0; i < GearInfo.Swords.Length; i++)
        {
            Sword sword = (Sword)i;
            Equipment item = GearInfo.Swords[i];
            if (!GearInfo.Owns(loot,item)) continue;
            actions.Add(new($"{item.Name}  •  {BladeDesign.Tier(sword)}  +{Smithing.Rank(swordRanks,sword)}",() =>
            {
                bow = Bow.None;
                player.Equip(sword,player.Charm);
                SaveGear();
                ShowArmory();
            }));
        }
        actions.Add(new("Back", ShowArmory));
        ui.Modal(Accent,"LANTERN REST","Sword stash","Carry one weapon at a time.",false,actions.ToArray());
    }

    private void ShowBowStash(string status = null)
    {
        if (!VillageLoadout) return;
        var actions = new List<MenuAction>();
        foreach (Bow option in BowStashOrder)
        {
            var stats=Loadout.Bows[(int)option];
            bool owned=(bows & Loadout.BowFlag(option))!=0;
            string detail = owned ? $"Equip +{Loadout.Rank(bowRanks, option)}" :
                stage + 1 < stats.FirstChapter ? $"Craftable in Chapter {stats.FirstChapter}" :
                stats.Price == 0 ? "Claim starter bow" : $"Craft for {stats.Price} forge shards";
            actions.Add(new($"{stats.Name}  •  {stats.Volley} shots  •  {detail}", () => PickBow(option)));
        }
        actions.Add(new("Back",ShowArmory));
        ui.Modal(Accent,"LANTERN REST","Bow stash",status ?? "Arrows are unlimited. A spent volley refills after 2–3 seconds.",false,actions.ToArray());
    }

    private void PickBow(Bow option)
    {
        if (!VillageLoadout) return;
        string error = ClaimBow(option);
        if (error != null)
        {
            ShowBowStash(error);
            return;
        }
        bow=option;
        volley=Loadout.Bows[(int)bow].Volley;
        reload=0;
        SaveGear();
        ShowArmory();
    }

    private void ChangeArmor(Armor value)
    {
        armor=value;
        player.Armor=value;
        selectedBag=-1;
        SaveGear();
        ShowArmory();
    }

    private void ShowArmorShop()
    {
        if (!VillageLoadout) return;
        var actions = new List<MenuAction>();
        for (int i = 1; i < Loadout.Armors.Length; i++)
        {
            Armor option = (Armor)i;
            var item = Loadout.Armors[i];
            if ((armors & item.Flag) != 0) continue;
            int price = i * 4;
            actions.Add(new($"{item.Name}  •  {price} shards", () =>
            {
                if (forgeShards < price) return;
                forgeShards -= price;
                armors |= item.Flag;
                SaveGear();
                ShowBackpack($"{item.Name} added to backpack.");
            }));
        }
        actions.Add(new("Back", ShowArmory));
        ui.Modal(Accent, $"LANTERN REST  /  {forgeShards} SHARDS", "Armor shop",
            "Trail Coat speeds up movement. Guard Plate trades dash recovery for protection.", false, actions.ToArray());
    }

    private void ChangeCharm(Charm value)
    {
        player.Equip(player.Sword,value);
        selectedBag=-1;
        SaveGear();
        ShowArmory();
    }

    private void ShowBowForge(string status = null)
    {
        if (!VillageLoadout) return;
        var actions = new List<MenuAction>();
        foreach (Bow option in BowStashOrder)
        {
            BowStats stats = Loadout.Bows[(int)option];
            int rank = Loadout.Rank(bowRanks, option);
            if ((bows & Loadout.BowFlag(option)) == 0)
            {
                string label = stage + 1 < stats.FirstChapter ? $"{stats.Name}  •  Chapter {stats.FirstChapter}" :
                    stats.Price == 0 ? $"Claim {stats.Name}  •  Free" : $"Craft {stats.Name}  •  {stats.Price} forge shards";
                actions.Add(new(label, () => CraftBowAtForge(option)));
            }
            else if (rank < Smithing.MaxRank)
                actions.Add(BowUpgradeAction(option, rank, ShowBowForge));
        }
        actions.Add(new("Back to forge", () => ShowForge(ChapterRest.Smith.Greeting)));
        ui.Modal(Accent, "RIVEN'S FORGE", "Bows",
            (status ?? "Craft a bow or upgrade one you own. Equip it from the Armory.") +
            $"\n{forgeShards} forge shards   •   {FletchingShards} fletching shards", false, actions.ToArray());
    }

    private string ClaimBow(Bow option)
    {
        int flag = Loadout.BowFlag(option);
        if ((bows & flag) != 0) return null;
        BowStats stats = Loadout.Bows[(int)option];
        if (stage + 1 < stats.FirstChapter) return $"{stats.Name} becomes available in Chapter {stats.FirstChapter}.";
        int cost = stats.Price;
        if (forgeShards < cost) return $"You need {cost - forgeShards} more forge shards.";
        forgeShards -= cost;
        bows |= flag;
        return null;
    }

    private void CraftBowAtForge(Bow option)
    {
        if (!VillageLoadout) return;
        string error = ClaimBow(option);
        if (error != null)
        {
            ShowBowForge(error);
            return;
        }
        SaveGear();
        audio.Play(4);
        ShowBowForge($"{Loadout.Bows[(int)option].Name} is ready. Equip it from the Armory.");
    }

    private MenuAction BowUpgradeAction(Bow option, int rank, Action<string> showResult)
    {
        int chapter = Loadout.UpgradeChapter(rank);
        string requirement = stage + 1 < chapter ? $"Chapter {chapter}" : $"{Loadout.FletchingCost(rank)} fletching";
        return new($"{Loadout.Bows[(int)option].Name}  +{rank + 1}  •  {requirement}",
            () => UpgradeBow(option, showResult));
    }

    private void UpgradeBow(Bow option, Action<string> showResult)
    {
        int rank = Loadout.Rank(bowRanks, option);
        if ((!VillageLoadout && (!BowEquipped || bow != option)) ||
            (bows & Loadout.BowFlag(option)) == 0 || rank >= Smithing.MaxRank) return;
        int chapter = Loadout.UpgradeChapter(rank);
        if (stage + 1 < chapter)
        {
            showResult($"+{rank + 1} bow upgrades unlock in Chapter {chapter}.");
            return;
        }
        int cost = Loadout.FletchingCost(rank);
        if (FletchingShards < cost)
        {
            showResult($"You need {cost - FletchingShards} more fletching shards.");
            return;
        }
        bowRanks = Loadout.Raise(bowRanks, option);
        fletchingSpent += cost;
        SaveGear();
        audio.Play(4);
        showResult($"{Loadout.Bows[(int)option].Name} strengthened to +{rank + 1}.");
    }
}

