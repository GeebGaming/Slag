using UnityEngine;

namespace CrashCrew
{
	public class Wreck : MonoBehaviour
	{
		private float t;

		private void Update()
		{
			t += Time.deltaTime;
			if (Random.value < Time.deltaTime * 9f)
			{
				FX.Flame(base.transform.position + Vector3.up + Random.insideUnitSphere, 1.6f, Vector3.up * 2.5f, 0.6f);
				FX.Smoke(base.transform.position + Vector3.up * 2f, 2f, 0.08f, 0.55f, Vector3.up * 3f, 2f);
			}
			if (t > 9f)
			{
				FX.Explosion(base.transform.position, 3f, null);
				Object.Destroy(base.gameObject);
			}
		}
	}
}
