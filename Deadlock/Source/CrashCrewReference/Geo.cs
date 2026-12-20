using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrashCrew
{
	public static class Geo
	{
		private class MB
		{
			public List<Vector3> v = new List<Vector3>();

			public List<Vector3> n = new List<Vector3>();

			public List<Vector2> u = new List<Vector2>();

			public List<int> t = new List<int>();

			public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 sz)
			{
				int count = v.Count;
				Vector3 normalized = Vector3.Cross(b - a, c - a).normalized;
				v.Add(a);
				v.Add(b);
				v.Add(c);
				v.Add(d);
				for (int i = 0; i < 4; i++)
				{
					n.Add(normalized);
				}
				u.Add(Vector2.zero);
				u.Add(new Vector2(0f, sz.y));
				u.Add(sz);
				u.Add(new Vector2(sz.x, 0f));
				t.AddRange(new int[6]
				{
					count,
					count + 1,
					count + 2,
					count,
					count + 2,
					count + 3
				});
			}

			public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc)
			{
				int count = v.Count;
				Vector3 normalized = Vector3.Cross(b - a, c - a).normalized;
				v.Add(a);
				v.Add(b);
				v.Add(c);
				for (int i = 0; i < 3; i++)
				{
					n.Add(normalized);
				}
				u.Add(ua);
				u.Add(ub);
				u.Add(uc);
				t.AddRange(new int[3]
				{
					count,
					count + 1,
					count + 2
				});
			}

			public Mesh Make(string name)
			{
				Mesh mesh = new Mesh();
				mesh.name = name;
				mesh.SetVertices(v);
				mesh.SetNormals(n);
				mesh.SetUVs(0, u);
				mesh.SetTriangles(t, 0);
				mesh.RecalculateBounds();
				return mesh;
			}
		}

		public static Mesh Box(Vector3 s, float tile = 4f, bool fit = false)
		{
			MB mB = new MB();
			Vector3 h = s / 2f;
			float f = 1f / tile;
			mB.Quad(P(-1f, -1f, -1f), P(-1f, 1f, -1f), P(1f, 1f, -1f), P(1f, -1f, -1f), U(s.x, s.y));
			mB.Quad(P(1f, -1f, 1f), P(1f, 1f, 1f), P(-1f, 1f, 1f), P(-1f, -1f, 1f), U(s.x, s.y));
			mB.Quad(P(-1f, -1f, 1f), P(-1f, 1f, 1f), P(-1f, 1f, -1f), P(-1f, -1f, -1f), U(s.z, s.y));
			mB.Quad(P(1f, -1f, -1f), P(1f, 1f, -1f), P(1f, 1f, 1f), P(1f, -1f, 1f), U(s.z, s.y));
			mB.Quad(P(-1f, 1f, -1f), P(-1f, 1f, 1f), P(1f, 1f, 1f), P(1f, 1f, -1f), U(s.x, s.z));
			mB.Quad(P(-1f, -1f, 1f), P(-1f, -1f, -1f), P(1f, -1f, -1f), P(1f, -1f, 1f), U(s.x, s.z));
			return mB.Make("Box");
			Vector3 P(float x, float y, float z)
			{
				return new Vector3(x * h.x, y * h.y, z * h.z);
			}
			Vector2 U(float a, float b)
			{
				if (!fit)
				{
					return new Vector2(a * f, b * f);
				}
				return Vector2.one;
			}
		}

		public static Mesh Ramp(Vector3 s)
		{
			MB mB = new MB();
			float num = s.x / 2f;
			float num2 = s.z / 2f;
			float y = s.y;
			float y2 = Mathf.Sqrt(s.y * s.y + s.z * s.z);
			Vector3 a = new Vector3(0f - num, 0f, 0f - num2);
			Vector3 vector = new Vector3(num, 0f, 0f - num2);
			Vector3 vector2 = new Vector3(num, y, num2);
			Vector3 vector3 = new Vector3(0f - num, y, num2);
			Vector3 vector4 = new Vector3(0f - num, 0f, num2);
			Vector3 vector5 = new Vector3(num, 0f, num2);
			mB.Quad(a, vector3, vector2, vector, new Vector2(s.x, y2) / 4f);
			mB.Quad(vector5, vector2, vector3, vector4, new Vector2(s.x, y) / 4f);
			mB.Tri(a, vector4, vector3, Vector2.zero, new Vector2(s.z, 0f) / 4f, new Vector2(s.z, y) / 4f);
			mB.Tri(vector, vector2, vector5, Vector2.zero, new Vector2(s.z, y) / 4f, new Vector2(s.z, 0f) / 4f);
			mB.Quad(a, vector, vector5, vector4, new Vector2(s.x, s.z) / 4f);
			return mB.Make("Ramp");
		}

		public static Mesh Cylinder(float r, float h, int seg, float top = -1f)
		{
			MB mB = new MB();
			if (top < 0f)
			{
				top = r;
			}
			float num = h / 2f;
			for (int i = 0; i < seg; i++)
			{
				float f = (float)i * MathF.PI * 2f / (float)seg;
				float f2 = (float)(i + 1) * MathF.PI * 2f / (float)seg;
				Vector3 vector = new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f));
				Vector3 vector2 = new Vector3(Mathf.Cos(f2), 0f, Mathf.Sin(f2));
				Vector3 vector3 = Vector3.up * num;
				int count = mB.v.Count;
				mB.Quad(vector * r - vector3, vector * top + vector3, vector2 * top + vector3, vector2 * r - vector3, new Vector2(r * MathF.PI * 2f / (float)seg, h) / 4f);
				Vector3 vector4 = Vector3.up * (r - top) / h;
				List<Vector3> n = mB.n;
				Vector3 value = (mB.n[count + 1] = (vector + vector4).normalized);
				n[count] = value;
				List<Vector3> n2 = mB.n;
				int index = count + 2;
				value = (mB.n[count + 3] = (vector2 + vector4).normalized);
				n2[index] = value;
				float x = (float)i * r * MathF.PI * 2f / (float)seg / 4f;
				float x2 = (float)(i + 1) * r * MathF.PI * 2f / (float)seg / 4f;
				mB.u[count] = new Vector2(x, 0f);
				mB.u[count + 1] = new Vector2(x, h / 4f);
				mB.u[count + 2] = new Vector2(x2, h / 4f);
				mB.u[count + 3] = new Vector2(x2, 0f);
				if (top > 0f)
				{
					mB.Tri(vector3, vector * top + vector3, vector2 * top + vector3, Vector2.zero, T(vector * top), T(vector2 * top));
				}
				mB.Tri(-vector3, vector2 * r - vector3, vector * r - vector3, Vector2.zero, T(vector2 * r), T(vector * r));
			}
			for (int j = 0; j < mB.t.Count; j += 3)
			{
				Vector3 vector5 = mB.v[mB.t[j]];
				Vector3 vector6 = mB.n[mB.t[j]];
				if (Mathf.Abs(vector6.y) < 0.99f)
				{
					continue;
				}
				float y = vector5.y;
				if (!(vector6.y * y >= 0f))
				{
					int value2 = mB.t[j + 1];
					mB.t[j + 1] = mB.t[j + 2];
					mB.t[j + 2] = value2;
					for (int k = 0; k < 3; k++)
					{
						mB.n[mB.t[j + k]] = -vector6;
					}
				}
			}
			return mB.Make("Cylinder");
			static Vector2 T(Vector3 p)
			{
				return new Vector2(p.x, p.z) / 4f;
			}
		}

		public static GameObject Obj(string name, Mesh mesh, Material mat, Transform parent, Vector3 pos, Quaternion rot)
		{
			GameObject gameObject = new GameObject(name);
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			gameObject.transform.localPosition = pos;
			gameObject.transform.localRotation = rot;
			gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
			gameObject.AddComponent<MeshRenderer>().sharedMaterial = mat;
			return gameObject;
		}
	}
}
