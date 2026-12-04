using Godot;

public enum Foe { Slime, Bat, Sentinel, Burrower, Moth, Miner, Brambleback, Canopy, Warden, Keeper, Regent }
public record EnemySpawn(Foe Kind, float X, float Ground, float Patrol = 0, string Title = null, bool MainBoss = false,
	EliteKind Elite = EliteKind.None);
public record ShardSpawn(float X, float Y);
public record Level(string Name, string Region, string Color,
	string Opening, string Memory, Rect2[] Ground, EnemySpawn[] Enemies,
	ShardSpawn[] Shards, Vector2 Checkpoint, Vector2 Exit, RouteFeature Feature = null);

public static class Campaign
{
	private static Rect2 Floor(float x, float width, float y = 360) => new(x, y, width, 32);
	private static Rect2 Ledge(float x, float y, float width) => new(x, y, width, 16);

	private static readonly Level[] Finales =
	{
		new("Forest Entrance", "THE SURFACE", "73dec2",
			"Beyond the last watchfire, a shard shines with the same mark as the one on your pouch.",
			"For a moment you see a castle hall, a crown, and a flash of white. When the vision fades, the shard's light follows you.",
			new[] { Floor(0, 370), Floor(460, 370), Floor(930, 285, 340), Floor(1305, 520),
				Ledge(190, 300, 112), Ledge(604, 290, 122), Ledge(1440, 292, 106) },
			new[] { new EnemySpawn(Foe.Slime, 545, 360, 49), new(Foe.Slime, 1109, 340, 52),
				new(Foe.Slime, 1510, 360, 53) },
			new[] { new ShardSpawn(242, 276), new(678, 266), new(1490, 268) },
			new(978, 340), new(1735, 360)),
		new("Deep Forest", "THE OVERGROWTH", "a5eb79",
			"Beyond the old road, roots have split the stones. The shard pulls you toward a light moving under the canopy.",
			"You recognise the old road. Riders once carried lamps from Elarion along it. The last rider never made it home.",
			new[] { Floor(0, 310), Floor(435, 330, 328), Floor(900, 270, 360),
				Floor(1299, 310, 335), Floor(1732, 550), Ledge(555, 257, 118), Ledge(1440, 267, 112) },
			new[] { new EnemySpawn(Foe.Slime, 537, 328, 48), new(Foe.Bat, 718, 316, 63),
				new(Foe.Slime, 1065, 360, 67), new(Foe.Bat, 1535, 329, 54),
				new(Foe.Slime, 1950, 360, 72) },
			new[] { new ShardSpawn(600, 235), new(1060, 321), new(1485, 243) },
			new(941, 360), new(2205, 360)),
		new("Crystal Shrine", "THE OLD SEAL", "b2a4ff",
			"The shrine door opens to your touch. Its guardian wakes with one command still burning in its core.",
			"The crystal was Elarion's pillar and its seal. You remember your father warning that the light was keeping something beneath the city asleep.",
			new[] { Floor(0, 348), Floor(466, 380, 344), Floor(970, 322, 360), Floor(1404, 678),
				Ledge(534, 278, 125), Ledge(1070, 280, 120) },
			new[] { new EnemySpawn(Foe.Sentinel, 744, 344, 58), new(Foe.Bat, 1165, 360, 55),
				new(Foe.Warden, 1785, 360, 150) },
			new[] { new ShardSpawn(590, 255), new(1125, 255), new(1460, 324) },
			new(1010, 360), new(2012, 360)),
		new("Hollow Caves", "BENEATH ELARION", "75cdf5",
			"The broken shrine reveals a stairway into the earth. Far below, old mining lamps flicker in sequence.",
			"You stood beside the pillar when the first crack opened. The blast threw you clear. The kingdom below was still full of people.",
			new[] { Floor(0, 305), Floor(475, 285, 314), Floor(955, 290, 350),
				Floor(1416, 246, 305), Floor(1845, 590, 360), Ledge(619, 232, 102), Ledge(1510, 223, 100) },
			new[] { new EnemySpawn(Foe.Bat, 579, 310, 64), new(Foe.Sentinel, 1106, 350, 66),
				new(Foe.Bat, 1530, 292, 60), new(Foe.Keeper, 2156, 360, 146) },
			new[] { new ShardSpawn(658, 207), new(1127, 314), new(1556, 200) },
			new(985, 350), new(2350, 360)),
		new("Ruined Kingdom", "THE HEART OF ELARION", "ffa389",
			"The throne room lies beneath a sky of stone. On the empty throne, a shadow wears the crown from your memory.",
			"You were Elarion's crown prince. The seal broke on the day you were meant to inherit it. This time, you choose what the crown protects.",
			new[] { Floor(0, 325), Floor(504, 307, 309), Floor(994, 320, 355),
				Floor(1490, 297, 311), Floor(1952, 696, 360), Ledge(640, 230, 108), Ledge(1600, 230, 110) },
			new[] { new EnemySpawn(Foe.Sentinel, 641, 309, 63), new(Foe.Bat, 1119, 352, 70),
				new(Foe.Sentinel, 1650, 311, 75), new(Foe.Regent, 2290, 360, 180) },
			new[] { new ShardSpawn(690, 205), new(1159, 318), new(1655, 206) },
			new(1024, 355), new(2556, 360))
	};

	public static readonly Level[][] Chapters = Routes.Expand(Finales);
}
