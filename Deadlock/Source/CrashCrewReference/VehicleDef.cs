using System;
using UnityEngine;

namespace CrashCrew
{
	[Serializable]
	public class VehicleDef
	{
		public string name = "Viper";

		public string role = "";

		[TextArea]
		public string blurb = "";

		[Tooltip("Hex material name in the Blender pack that paint jobs replace.")]
		public string hullHex = "e73329";

		public WeaponId weapon;

		public float armor = 200f;

		public float topSpeed = 34f;

		public float accel = 24f;

		public float turn = 2.4f;

		public float mass = 1500f;

		public float ram = 1f;

		public int unlockCost;
	}
}
