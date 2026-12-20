using UnityEngine;

namespace CrashCrew
{
	public class ChaseCamera : MonoBehaviour
	{
		public static ChaseCamera I;

		public Camera cam;

		public Vehicle target;

		public bool lookBack;

		private float shake;

		private float fov = 62f;

		private float seat;

		private Vector3 dir = Vector3.forward;

		private Vector3 vel;

		private Vector3 smoothPos;

		public static float ShakeScale
		{
			get
			{
				return PlayerPrefs.GetFloat("shake", 1f);
			}
			set
			{
				PlayerPrefs.SetFloat("shake", value);
			}
		}

		private void Awake()
		{
			I = this;
			cam = GetComponent<Camera>();
		}

		public static void Shake(Vector3 p, float amt)
		{
			if (I != null)
			{
				I.shake = Mathf.Min(1.6f, I.shake + amt * Mathf.Clamp01(1f - Vector3.Distance(p, I.transform.position) / 50f));
			}
		}

		public static void Kick(float a)
		{
			if (I != null)
			{
				I.shake = Mathf.Min(1.6f, I.shake + a);
			}
		}

		private float Zoom()
		{
			return (target.current == 2) ? 20 : ((target.current == 5) ? 6 : 10);
		}

		public void Snap()
		{
			if (!(target == null))
			{
				dir = Vector3.ProjectOnPlane(target.transform.forward, Vector3.up).normalized;
				smoothPos = target.transform.position;
				LateUpdate();
			}
		}

		private void LateUpdate()
		{
			if (!(target == null))
			{
				float deltaTime = Time.deltaTime;
				Vector3 linearVelocity = target.car.Body.linearVelocity;
				linearVelocity.y = 0f;
				Vector3 normalized = Vector3.ProjectOnPlane(target.transform.forward, Vector3.up).normalized;
				if (normalized.sqrMagnitude > 0.1f)
				{
					Vector3 b = ((linearVelocity.magnitude > 9f && Vector3.Dot(linearVelocity, normalized) > 0f) ? (normalized * 1.7f + linearVelocity.normalized).normalized : normalized);
					dir = Vector3.Slerp(dir, b, 1f - Mathf.Exp((0f - deltaTime) * 5.5f));
				}
				float num = target.rig.bounds.size.z / 4.6f;
				float t = Mathf.Clamp01(linearVelocity.magnitude / 45f);
				Vector3 vector = (lookBack ? (-dir) : dir);
				Vector3 position = target.transform.position;
				smoothPos = new Vector3(position.x, Mathf.Lerp(smoothPos.y, position.y, 1f - Mathf.Exp((0f - deltaTime) * 9f)), position.z);
				Vector3 vector2 = smoothPos + Vector3.up * (1.9f * num) + vector * 4.5f;
				Vector3 vector3 = smoothPos + Vector3.up * (3.9f * num + 0.2f) - vector * (Mathf.Lerp(8.2f, 9.4f, t) * num);
				Vector3 vector4 = smoothPos + Vector3.up * 2.2f;
				Vector3 vector5 = vector3 - vector4;
				if (Physics.SphereCast(vector4, 0.45f, vector5.normalized, out var hitInfo, vector5.magnitude, Layers.World, QueryTriggerInteraction.Ignore))
				{
					vector3 = vector4 + vector5.normalized * Mathf.Max(1.5f, hitInfo.distance);
				}
				Quaternion quaternion = Quaternion.LookRotation(vector2 - vector3);
				seat = Mathf.MoveTowards(seat, target.manned ? 1 : 0, deltaTime * 6f);
				if (seat > 0f && target.HasTurret)
				{
					float t2 = Mathf.SmoothStep(0f, 1f, seat);
					vector3 = Vector3.Lerp(vector3, target.Eye, t2);
					quaternion = Quaternion.Slerp(quaternion, target.AimRotation * Quaternion.Euler(0f - target.kick, 0f, 0f), t2);
				}
				cam.nearClipPlane = ((seat > 0.5f) ? 0.06f : 0.2f);
				base.transform.position = vector3;
				base.transform.rotation = quaternion;
				shake = Mathf.MoveTowards(shake, 0f, deltaTime * 2.4f);
				float num2 = shake * shake * ShakeScale * (1f - seat * 0.55f);
				float x = Time.time * 27f;
				base.transform.rotation *= Quaternion.Euler((Mathf.PerlinNoise(x, 1f) - 0.5f) * 7f * num2, (Mathf.PerlinNoise(x, 5f) - 0.5f) * 7f * num2, (Mathf.PerlinNoise(x, 9f) - 0.5f) * 8f * num2);
				fov = Mathf.Lerp(fov, Mathf.Lerp(62f, 72f, t) + (float)(target.car.Boosting ? 9 : 0) - (target.manned ? Zoom() : 0f), 1f - Mathf.Exp((0f - deltaTime) * (float)(target.manned ? 9 : 4)));
				cam.fieldOfView = fov;
			}
		}
	}
}
