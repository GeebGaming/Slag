namespace CrashCrew
{
	public class EnemyKind
	{
		public string name;

		public int car;

		public int weapon = -1;

		public int minDepth;

		public int paint;

		public float hp;

		public float dmg = 1f;

		public float cost = 1f;

		public float speed = 1f;

		public float near;

		public bool gun;

		public bool bomb;

		public static readonly EnemyKind[] All = new EnemyKind[8]
		{
			new EnemyKind
			{
				name = "Scrapper",
				car = 1,
				hp = 62f,
				cost = 1f,
				paint = 8,
				speed = 0.95f
			},
			new EnemyKind
			{
				name = "Gunner",
				car = 0,
				hp = 85f,
				cost = 1.5f,
				paint = 8,
				gun = true,
				near = 14f
			},
			new EnemyKind
			{
				name = "Firecracker",
				car = 4,
				hp = 40f,
				cost = 1.4f,
				paint = 3,
				bomb = true,
				minDepth = 2,
				speed = 0.92f
			},
			new EnemyKind
			{
				name = "Podder",
				car = 1,
				hp = 80f,
				cost = 2f,
				paint = 1,
				weapon = 1,
				minDepth = 1,
				near = 18f
			},
			new EnemyKind
			{
				name = "Shredder",
				car = 4,
				hp = 90f,
				cost = 2.2f,
				paint = 4,
				weapon = 4,
				minDepth = 4,
				near = 20f
			},
			new EnemyKind
			{
				name = "Lobber",
				car = 3,
				hp = 150f,
				cost = 2.8f,
				paint = 8,
				weapon = 3,
				minDepth = 5,
				near = 34f
			},
			new EnemyKind
			{
				name = "Cannoneer",
				car = 2,
				hp = 170f,
				cost = 3.2f,
				paint = 8,
				weapon = 2,
				minDepth = 8,
				near = 32f
			},
			new EnemyKind
			{
				name = "Hunter",
				car = 5,
				hp = 230f,
				cost = 4f,
				paint = 5,
				weapon = 5,
				gun = true,
				minDepth = 11,
				near = 28f
			}
		};

		public static readonly string[] Affix = new string[4] { "ARMORED", "FRENZIED", "BLAZING", "MENDING" };

		public static readonly string[] BossName = new string[3] { "THE FOREMAN", "THE HARBORMASTER", "THE LANDLORD" };

		public static readonly int[] BossCar = new int[3] { 3, 2, 5 };

		public static readonly float[] BossHp = new float[3] { 900f, 1500f, 2300f };
	}
}
