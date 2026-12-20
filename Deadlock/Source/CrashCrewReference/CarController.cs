using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace CrashCrew
{
	[RequireComponent(typeof(Rigidbody))]
	public class CarController : MonoBehaviour
	{
		private const float Probe = 0.6f;

		private const float Droop = 0.3f;

		public DriveCommand cmd;

		public float speedMult = 1f;

		public float accelMult = 1f;

		public float turboMult = 1f;

		public float slow;

		[NonSerialized]
		public float turbo = 60f;

		private VehicleDef def;

		private VehicleRig rig;

		private float[] spin;

		private float[] travel;

		private bool[] contact;

		private float air;

		private float steerVis;

		private float lean;

		private float pitch;

		private float jumpReady;

		private float flipTime;

		private float lastVf;

		private TrailRenderer[] skids;

		public bool Grounded { get; private set; }

		public bool Boosting { get; private set; }

		public bool Skidding { get; private set; }

		public float ForwardSpeed { get; private set; }

		public float LateralSpeed { get; private set; }

		public float TopSpeed => def.topSpeed * speedMult;

		public Rigidbody Body { get; private set; }

		public Vector3 PrevVelocity { get; private set; }

		public void Init(VehicleDef d, VehicleRig r)
		{
			def = d;
			rig = r;
			Body = GetComponent<Rigidbody>();
			Body.mass = d.mass;
			Body.useGravity = true;
			Body.linearDamping = 0.02f;
			Body.angularDamping = 0.6f;
			Body.maxAngularVelocity = 7f;
			Body.interpolation = RigidbodyInterpolation.Interpolate;
			Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
			Body.centerOfMass = new Vector3(0f, r.radii[0] * 0.75f, 0f);
			int count = r.wheels.Count;
			spin = new float[count];
			travel = new float[count];
			contact = new bool[count];
			skids = new TrailRenderer[2];
			int num = 0;
			for (int i = 0; i < count; i++)
			{
				if (num >= 2)
				{
					break;
				}
				bool flag = true;
				for (int j = 0; j < count; j++)
				{
					if (r.pivots[j].x * r.pivots[i].x > 0f && r.pivots[j].z < r.pivots[i].z - 0.1f)
					{
						flag = false;
					}
				}
				if (flag)
				{
					GameObject obj = new GameObject("Skid");
					obj.transform.SetParent(base.transform, worldPositionStays: false);
					obj.transform.localPosition = new Vector3(r.pivots[i].x, 0.04f, r.pivots[i].z);
					obj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
					TrailRenderer trailRenderer = obj.AddComponent<TrailRenderer>();
					trailRenderer.time = 5f;
					float startWidth = (trailRenderer.endWidth = 0.34f);
					trailRenderer.startWidth = startWidth;
					trailRenderer.minVertexDistance = 0.5f;
					trailRenderer.alignment = LineAlignment.Local;
					trailRenderer.sharedMaterial = Assets.Fx("fx_scorch_line", add: false);
					trailRenderer.emitting = false;
					trailRenderer.shadowCastingMode = ShadowCastingMode.Off;
					trailRenderer.startColor = new Color(0.03f, 0.03f, 0.03f, 0.55f);
					trailRenderer.endColor = new Color(0.03f, 0.03f, 0.03f, 0f);
					skids[num++] = trailRenderer;
				}
			}
		}

		private void FixedUpdate()
		{
			if (def == null)
			{
				return;
			}
			float fixedDeltaTime = Time.fixedDeltaTime;
			float num = 0f - Physics.gravity.y;
			int count = rig.wheels.Count;
			int num2 = 0;
			Vector3 zero = Vector3.zero;
			Vector3 up = base.transform.up;
			float num3 = num / ((float)count * 0.3f);
			float num4 = 1.1f * Mathf.Sqrt(num / 0.3f) / (float)count;
			for (int i = 0; i < count; i++)
			{
				Vector3 vector = base.transform.TransformPoint(rig.pivots[i] + Vector3.up * 0.6f);
				float num5 = 0.6f + rig.radii[i] + 0.3f;
				contact[i] = Physics.Raycast(vector, -up, out var hitInfo, num5, Layers.World, QueryTriggerInteraction.Ignore);
				if (contact[i])
				{
					float num6 = num5 - hitInfo.distance;
					float value = num3 * num6 - num4 * Vector3.Dot(Body.GetPointVelocity(vector), up);
					Body.AddForceAtPosition(up * Mathf.Clamp(value, 0f, num * 5f / (float)count) * Body.mass, vector);
					travel[i] = Mathf.Lerp(travel[i], num6 - 0.3f, 0.5f);
					num2++;
					zero += hitInfo.normal;
				}
				else
				{
					travel[i] = Mathf.Lerp(travel[i], -0.3f, 0.2f);
				}
			}
			bool grounded = Grounded;
			Grounded = num2 > 0;
			if (!Grounded)
			{
				air += fixedDeltaTime;
			}
			else
			{
				if (!grounded && air > 0.3f)
				{
					GetComponent<Vehicle>().Landed(air);
				}
				air = 0f;
			}
			Vector3 vector2 = (PrevVelocity = Body.linearVelocity);
			slow = Mathf.MoveTowards(slow, 0f, fixedDeltaTime * 0.55f);
			float num7 = 1f - slow * 0.55f;
			if (Boosting = cmd.turbo && turbo > 0f && cmd.throttle > -0.1f)
			{
				turbo = Mathf.Max(0f, turbo - GameTuning.I.turboDrain * fixedDeltaTime);
			}
			else
			{
				turbo = Mathf.Min(100f, turbo + GameTuning.I.turboRegen * turboMult * fixedDeltaTime);
			}
			if (Grounded)
			{
				zero.Normalize();
				Vector3 normalized = Vector3.ProjectOnPlane(base.transform.forward, zero).normalized;
				Vector3 vector3 = Vector3.Cross(zero, normalized);
				float num8 = Vector3.Dot(vector2, normalized);
				float num9 = Vector3.Dot(vector2, vector3);
				float num10 = TopSpeed * num7 * (Boosting ? GameTuning.I.turboSpeed : 1f);
				float num11 = def.accel * accelMult * (Boosting ? GameTuning.I.turboAccel : 1f);
				float num12 = (Boosting ? Mathf.Max(cmd.throttle, 1f) : cmd.throttle);
				float num13 = 0f;
				num13 = ((num12 > 0.02f) ? ((num8 < -1f) ? (45f * num12) : ((num8 < num10) ? (num11 * num12 * (1f - Mathf.Pow(Mathf.Clamp01(num8 / num10), 3f))) : ((0f - (num8 - num10)) * 1.2f))) : ((!(num12 < -0.02f)) ? (0f - Mathf.Clamp(num8 * 0.9f, -9f, 9f)) : ((num8 > 1f) ? (46f * num12) : ((num8 > (0f - num10) * 0.45f) ? (num11 * 0.8f * num12) : 0f))));
				if (cmd.drift)
				{
					num13 -= Mathf.Clamp(num8 * 0.35f, -8f, 8f);
				}
				float num14 = Mathf.Clamp01((float)num2 / (float)count * 1.5f);
				Body.AddForce(normalized * num13 * num14, ForceMode.Acceleration);
				bool flag2 = cmd.drift && Mathf.Abs(num8) > 7f;
				float num15 = Mathf.Clamp((0f - num9) * (flag2 ? 1.6f : 9f), flag2 ? (-13) : (-48), flag2 ? 13 : 48);
				Body.AddForce(vector3 * num15 * num14, ForceMode.Acceleration);
				if (Mathf.Abs(num12) < 0.02f && vector2.magnitude < 1.5f)
				{
					Body.AddForce(-Vector3.ProjectOnPlane(vector2, zero) * 6f + Vector3.ProjectOnPlane(Vector3.up * num, zero), ForceMode.Acceleration);
				}
				float num16 = Vector3.Dot(Body.angularVelocity, up);
				float num17 = Mathf.Clamp(num8 / 7f, -1f, 1f) * Mathf.Lerp(1f, 0.62f, Mathf.Abs(num8) / TopSpeed) * (cmd.drift ? 1.4f : 1f);
				float num18 = cmd.steer * def.turn * num17;
				Body.AddTorque(up * (num18 - num16) * 11f, ForceMode.Acceleration);
				ForwardSpeed = num8;
				LateralSpeed = num9;
				Skidding = (Mathf.Abs(num9) > 5.5f && vector2.magnitude > 8f) || (num12 < -0.5f && num8 > 14f);
				pitch = Mathf.Lerp(pitch, Mathf.Clamp((num8 - lastVf) / fixedDeltaTime * -0.07f, -2.2f, 2.8f), 0.12f);
				lean = Mathf.Lerp(lean, Mathf.Clamp((0f - num16) * num8 * 0.075f, -5f, 5f), 0.15f);
				lastVf = num8;
			}
			else
			{
				Skidding = false;
				ForwardSpeed = Vector3.Dot(vector2, base.transform.forward);
				Vector3 angularVelocity = Body.angularVelocity;
				Vector3 torque = Vector3.Cross(up, Vector3.up) * 9f - new Vector3(angularVelocity.x, 0f, angularVelocity.z) * 1.6f;
				torque += base.transform.right * cmd.throttle * 1.5f + up * (cmd.steer * 2.2f - Vector3.Dot(angularVelocity, up) * 1.2f);
				Body.AddTorque(torque, ForceMode.Acceleration);
				lean = Mathf.Lerp(lean, 0f, 0.05f);
				pitch = Mathf.Lerp(pitch, 0f, 0.05f);
				if (Boosting)
				{
					Body.AddForce(base.transform.forward * def.accel * 0.6f, ForceMode.Acceleration);
				}
			}
			if (cmd.jump && Grounded && Time.time > jumpReady)
			{
				jumpReady = Time.time + 1.6f;
				Body.AddForce(Vector3.up * 9.5f, ForceMode.VelocityChange);
				AudioMan.Play("jump", base.transform.position, 0.6f);
				FX.Dust(base.transform.position, 10, 2f);
			}
			flipTime = ((up.y < 0.35f && vector2.magnitude < 4f) ? (flipTime + fixedDeltaTime) : 0f);
			if (flipTime > 0.9f)
			{
				flipTime = 0f;
				Vector3 forward = Vector3.ProjectOnPlane(base.transform.forward, Vector3.up);
				if (forward.sqrMagnitude < 0.01f)
				{
					forward = Vector3.forward;
				}
				Body.position += Vector3.up * 1.4f;
				Body.rotation = Quaternion.LookRotation(forward);
				Body.angularVelocity = Vector3.zero;
				Body.linearVelocity = Vector3.up * 2f;
			}
		}

		private void Update()
		{
			if (def == null)
			{
				return;
			}
			float deltaTime = Time.deltaTime;
			steerVis = Mathf.Lerp(steerVis, cmd.steer * 28f, deltaTime * 12f);
			for (int i = 0; i < rig.wheels.Count; i++)
			{
				float num = ((cmd.drift && rig.pivots[i].z < 0f) ? 0.15f : 1f);
				spin[i] += ForwardSpeed / rig.radii[i] * 57.29578f * deltaTime * num;
				spin[i] %= 360f;
				Vector3 localPosition = rig.pivots[i];
				localPosition.y += Mathf.Clamp(travel[i], -0.3f, 0.28f);
				rig.wheels[i].localPosition = localPosition;
				rig.wheels[i].localRotation = Quaternion.Euler(0f, (localPosition.z > 0.6f) ? steerVis : 0f, 0f) * Quaternion.Euler(spin[i], 0f, 0f);
			}
			rig.body.localRotation = Quaternion.Slerp(rig.body.localRotation, Quaternion.Euler(pitch, 0f, 0f - lean), deltaTime * 10f);
			TrailRenderer[] array = skids;
			foreach (TrailRenderer trailRenderer in array)
			{
				if ((bool)trailRenderer)
				{
					trailRenderer.emitting = Skidding && Grounded;
				}
			}
			if (!Skidding || !Grounded || !(UnityEngine.Random.value < deltaTime * 30f))
			{
				return;
			}
			array = skids;
			foreach (TrailRenderer trailRenderer2 in array)
			{
				if ((bool)trailRenderer2)
				{
					FX.TireSmoke(trailRenderer2.transform.position);
				}
			}
		}

		public void Teleport(Vector3 pos, Quaternion rot)
		{
			base.transform.SetPositionAndRotation(pos, rot);
			Body.position = pos;
			Body.rotation = rot;
			Body.linearVelocity = Vector3.zero;
			Body.angularVelocity = Vector3.zero;
			TrailRenderer[] array = skids;
			foreach (TrailRenderer trailRenderer in array)
			{
				if ((bool)trailRenderer)
				{
					trailRenderer.Clear();
				}
			}
		}
	}
}
