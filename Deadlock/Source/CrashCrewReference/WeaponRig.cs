using System.Collections.Generic;
using UnityEngine;

namespace CrashCrew
{
	public class WeaponRig
	{
		public WeaponId id;

		public Transform root;

		public Transform spinner;

		public List<Transform> elevations = new List<Transform>();

		public Vector3 Muzzle(int i)
		{
			switch (id)
			{
			case WeaponId.TwinGuns:
				return elevations[i % 2].TransformPoint(0f, 0f, 1.45f);
			case WeaponId.Cannon:
				return elevations[0].TransformPoint(0f, 0f, 2.05f);
			case WeaponId.Mortar:
				return elevations[0].TransformPoint(0f, 0.95f, 0.9f);
			case WeaponId.Rotary:
				return root.TransformPoint(0f, 0.34f, 1.7f);
			default:
			{
				float num = ((i % 2 == 0) ? 1 : (-1));
				return root.TransformPoint(num * (0.36f + 0.17f * (float)(i / 2 % 3)), 0.28f + 0.2f * (float)(i / 6 % 2), 0.7f);
			}
			}
		}
	}
}
