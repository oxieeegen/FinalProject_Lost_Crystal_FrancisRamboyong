# The Lost Crystal

A single-player 2D action platformer built with Godot .NET and C#.

## Run the project

1. Extract the ZIP if you received an archive.
2. In **Godot 4.7.2 .NET**, import `project.godot`. Install the **.NET 8 SDK** if needed.
3. Press **F5** to build and run the game from the title screen.

## Play

After each chapter boss, the portal leads to a safe refuge with a forge. Small monsters and boss chests award forge shards. At Lantern Rest, talk to Riven and choose **Bows** to claim the free Recurve. The Longbow costs 9 forge shards and becomes craftable in Chapter 2. The Bramble Shortbow costs 11 forge shards and becomes craftable in Chapter 4. Equip your weapon in the Armory.

Sword upgrades use forge shards. Bow ranks +1, +2, and +3 unlock in Chapters 2, 3, and 4 and cost 1, 2, and 3 fletching shards. Every chapter boss chest contains a fletching shard, and some optional elite caches hold one. Upgrade any owned weapon at Lantern Rest or the weapon you brought to a refuge.

The inventory shows sword rarity from grey Common through gold Mythical. Find Deepglass Edge in a hidden cave route and earn Crownshard through the rider's lamp and miner's journal quest. At the forge dummy, strike to compare attacks, interact to toggle between standard and vulnerable targets, or interact with Ward selected to launch a practice bolt.

From a completed save, choose **Continue → Explore cleared routes** to look for missed loot.

The Backpack starts empty and shows only acquired items and empty slots. Select an item and another slot to move it, or choose **Use**. The Armory shows one active weapon, one armor piece, and one accessory. Equip either a sword or a bow at **Lantern Rest**. Bows have unlimited arrows and 3–5 shots per volley. A spent volley refills in 2.2–2.7 seconds. Arrows aim at the nearest visible enemy when fired and then fly straight. A full-health ordinary enemy takes at least two arrows. Against a miniboss or boss, shoot during recovery or get around its arrow guard. Crystal Pulse still breaks wards and activates shrine relays.

Easy keeps forgiving combat and no gear reinforcements. Normal, Hard, and Insane use a five-second potion cooldown and add pressure with heavily upgraded weapons. Hard has one full underground map in 4-1 that guarantees Crystal Descent in its hidden chest. Insane has one underground map per chapter, with ability chances of 0.1%, 0.5%, 2%, 6%, and 15%. The fifth chest guarantees an ability if you have neither. No duplicate abilities can drop. The underground return lamp takes you back to the stage beacon. The regular stage portal controls progression.

Gold flags mark optional climbs to elite branches in each chapter. Defeat the Shield Captain, Burrow Hunter, or Lantern Sentinel guarding the branch and open its cache. Elites have backup on Hard and Insane. You can leave the branch and use the stage portal at any time once its regular requirements are met.

Optional rooms and lower routes keep you inside the current stage. Only its portal advances the campaign. Pin a stage in the map or revisit cleared routes to recover missed secrets. Revisiting keeps your campaign location and returns you there through the portal. Boss maximum HP uses the difficulty multiplier, and boss bars show the actual scaled HP.

Open **Controls** from the title screen or pause menu to change a key or mouse button. If the input is already assigned, the two actions swap bindings. Use **Restore defaults** to return to the controls below. Escape always opens pause or backs out of a control change. Custom bindings save separately from the campaign.

| Key | Action |
| --- | --- |
| A / D | Move |
| W | Tap for a short hop or hold for full jump height |
| Hold S | Crouch and move slowly |
| Left-click | Strike. Starting in Deep Forest, click again after the first swing for a stronger follow-up. |
| Ctrl | Crystal Dash, unlocked at 2-1 |
| Right-click | Cast Crystal Pulse, unlocked at 3-1, or use Crystal Ward when selected |
| W again in midair | Crystal Step, unlocked at 4-1 |
| Q | Switch between Pulse and Ward after Ward unlocks at 5-1. Right-click with Ward selected to parry. |
| E | Talk or open a ready seal |
| M | Open the world map or travel to an optional area |
| Tab | Open Backpack or Armory |
| H | Drink a healing potion during gameplay, starting in 1-1 |
| F | Echo Lantern, once discovered |
| Hold S + attack in midair | Crystal Descent, once discovered |
| Escape | Pause or close the pause menu |

New campaigns begin at **Lantern Rest**, a forest outpost. Walk up to Mara, Tovin, or Ilyra and press **E** to talk. Take the east gate to the **Watch Yard** and practice walking, jumping a gap, crouching under a beam, and striking a dummy before heading into **1-1**. **Practice tutorial** on the title screen lets you replay the drills without changing your campaign save.

Defeated small monsters drop potions or vital sparks. Walk over a potion to store it, or walk over a vital spark while injured to recover one heart. Press **H** to use a stored potion for up to three hearts. A potion is consumed only if you need healing.

An on-screen notification shows the new move and its controls when you enter **2-1** (Dash), **3-1** (Pulse), **4-1** (Step), or **5-1** (Ward).

Each chapter has five numbered stages and a separate boss arena labeled **1-B** through **5-B**. Explore to find the portal. Some portals open on sight, some require three shards, and others take a relay activated by interacting or using Crystal Pulse. The fifth stage has a miniboss, and its portal leads to the chapter boss. Each victory triggers a flashback and reveals a reward chest near the portal. Open that chest to proceed.

The main routes have optional supply caches, lore markers, and chapter-specific obstacles. Deep Forest has crumbling branches. The caves and ruins have lower routes and lifts. In **4-1**, use Crystal Step to cross the shaft, find the relay, and use its shortcut back to the portal. Visit Lantern Rest using the map to hear new dialogue as the campaign progresses. The map tracks caches and boss chests for each chapter.

Crystal Pulse stops at the first monster or piece of terrain it hits. Ward rings signal a shield that Pulse can break. Orange rings mark enemy windups. Dash, Pulse, and Ward have 1.3, 1.8, and 2.0 second base cooldowns, respectively. The HUD shows the remaining cooldown.

Open the map in Lantern Rest or during a campaign stage to visit **Sunbreak Meadow** or **Echo Undercroft**. Their five chests contain two swords and three accessories. The map and the far gate return you to the current campaign stage entrance or checkpoint. Treasure and equipped items persist immediately and carry across stages. Equip gear under **Tab**. Amber Heart increases maximum health, with the extra hearts filled on the next refill.

Choose **Easy**, **Normal**, **Hard**, or **Insane** under **New game**. Insane adds groups of regular enemies. Enemy hits and pit falls cost one heart. A surviving fall returns you to the stage entrance or its lit beacon with brief protection. Secret drops still lead into their hidden routes. Losing your last heart shows the cause, your furthest stage, and your personal best before restarting the run at **1-1** with starter gear.

Your difficulty is stored with the campaign. Each region has its own looping score, and **Sound** in the pause menu toggles music and effects.

The campaign autosaves at stage transitions and when a beacon is lit. After a beacon is lit, shard pickups and boss clearance update the save. A retry restores health at the entrance or beacon and repopulates ordinary enemies. **Continue** loads the latest progress, including a flashback left unfinished. Earlier saves keep their stage, checkpoint, and shards. The game keeps a backup of the previous valid save in Godot's user data folder.

## Project layout

- `scenes/Game.tscn` is the campaign entry point.
- `scripts/Campaign.cs` and `scripts/Routes.cs` define the five chapters and their stage layouts, encounters, shards, and story text.
- `assets/music/` contains five original instrumental loops.
- `scripts/PlayerController.cs` uses the supplied player scene and sprite sheets.
- `scenes/World.tscn` and `scenes/forest_level.tscn` are the supplied prototype scenes.
- The supplied art and forest asset license are in `assets/`. Forest tiles and backgrounds are by KilluaKage. See the asset pack's `Read me.txt`.

