using UnityEngine;

namespace CrashCrew
{
	public static class Layers
	{
		public const int Vehicle = 8;

		public const int Debris = 9;

		public const int Blocker = 10;

		public static readonly int World = 1;

		public static readonly int Shootable = 257;

		public static void Setup()
		{
			Physics.IgnoreLayerCollision(9, 8, ignore: true);
			Physics.IgnoreLayerCollision(9, 9, ignore: true);
			Physics.IgnoreLayerCollision(9, 10, ignore: true);
			Physics.gravity = Vector3.down * GameTuning.I.gravity;
		}
	}
}
