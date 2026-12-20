using System.Collections.Generic;
using UnityEngine;

namespace CrashCrew
{
	public class VehicleRig
	{
		public Transform root;

		public Transform body;

		public Transform socket;

		public Transform ram;

		public List<Transform> wheels = new List<Transform>();

		public List<Vector3> pivots = new List<Vector3>();

		public List<float> radii = new List<float>();

		public List<Transform> plates = new List<Transform>();

		public Bounds bounds;

		public Material material;

		public Renderer[] renderers;
	}
}
