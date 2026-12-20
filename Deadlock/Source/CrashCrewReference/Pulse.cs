using UnityEngine;

namespace CrashCrew
{
	public class Pulse : MonoBehaviour
	{
		private void Update()
		{
			base.transform.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 4.5f) * 0.045f);
		}
	}
}
