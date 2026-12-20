using System;
using UnityEngine;

namespace CrashCrew
{
	[Serializable]
	public class WeaponDef
	{
		public string name = "";

		public string packGroup = "";

		public string sfx = "";

		[TextArea]
		public string blurb = "";

		public float damage = 10f;

		public float radius = 3f;

		public float interval = 0.1f;

		public float speed = 60f;

		public float spread = 1f;

		public float homing;

		public float gravity;

		public float force = 4f;

		public float life = 4f;

		public float recharge = 10f;

		public float aiMin = 8f;

		public float aiMax = 60f;

		public int count = 1;

		public int bounces;

		public int ammoPickup = 2;
	}
}
