using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrashCrew
{
	public class NavGrid
	{
		public const float Cell = 4f;

		private const int Sub = 4;

		private readonly int n;

		private readonly int m;

		private readonly float half;

		private readonly float[,] h;

		private readonly float[] height;

		private readonly float[] cost;

		private readonly bool[] walk;

		private readonly bool[] reach;

		private readonly float[] g;

		private readonly int[] from;

		private readonly int[] stamp;

		private int run;

		private readonly List<(float f, int i)> heap = new List<(float, int)>();

		public int Reachable;

		private static readonly int[] dx = new int[8] { 1, -1, 0, 0, 1, 1, -1, -1 };

		private static readonly int[] dz = new int[8] { 0, 0, 1, -1, 1, -1, 1, -1 };

		public NavGrid(float half)
		{
			this.half = half;
			this.n = Mathf.FloorToInt(half * 2f / 4f);
			this.m = this.n * 4 + 1;
			h = new float[this.m, this.m];
			for (int i = 0; i < this.m; i++)
			{
				for (int j = 0; j < this.m; j++)
				{
					h[i, j] = (Physics.Raycast(new Vector3((float)i * 4f / 4f - half, 60f, (float)j * 4f / 4f - half), Vector3.down, out var hitInfo, 100f, Layers.World, QueryTriggerInteraction.Ignore) ? hitInfo.point.y : (-50f));
				}
			}
			height = new float[this.n * this.n];
			cost = new float[this.n * this.n];
			walk = new bool[this.n * this.n];
			reach = new bool[this.n * this.n];
			g = new float[this.n * this.n];
			from = new int[this.n * this.n];
			stamp = new int[this.n * this.n];
			for (int k = 0; k < this.n; k++)
			{
				for (int l = 0; l < this.n; l++)
				{
					int num = l * this.n + k;
					int num2 = k * 4 + 2;
					int num3 = l * 4 + 2;
					height[num] = h[num2, num3];
					bool flag = h[num2, num3] > -5f;
					float num4 = 1f;
					for (int m = -3; m <= 3; m++)
					{
						for (int n = -3; n <= 3; n++)
						{
							int num5 = num2 + m;
							int num6 = num3 + n;
							if (num5 < 1 || num6 < 1 || num5 >= this.m - 1 || num6 >= this.m - 1)
							{
								num4 += 0.5f;
								continue;
							}
							float num7 = Mathf.Max(Mathf.Abs(h[num5 + 1, num6] - h[num5, num6]), Mathf.Abs(h[num5, num6 + 1] - h[num5, num6]));
							bool flag2 = Mathf.Abs(m) <= 1 && Mathf.Abs(n) <= 1;
							if (num7 > 0.95f)
							{
								if (flag2 && h[num5, num6] > h[num2, num3] - 0.3f)
								{
									flag = false;
								}
								num4 += 0.22f;
							}
						}
					}
					walk[num] = flag;
					cost[num] = Mathf.Min(num4, 5f);
				}
			}
			int num8 = 0;
			bool[] array = new bool[this.n * this.n];
			for (int num9 = 0; num9 < this.n * this.n; num9++)
			{
				if (array[num9] || !walk[num9])
				{
					continue;
				}
				Queue<int> queue = new Queue<int>();
				List<int> list = new List<int>();
				queue.Enqueue(num9);
				array[num9] = true;
				while (queue.Count > 0)
				{
					int num10 = queue.Dequeue();
					list.Add(num10);
					for (int num11 = 0; num11 < 4; num11++)
					{
						int num12 = Step(num10, num11);
						if (num12 >= 0 && !array[num12] && Pass(num10, num12) && Pass(num12, num10))
						{
							array[num12] = true;
							queue.Enqueue(num12);
						}
					}
				}
				if (list.Count <= num8)
				{
					continue;
				}
				num8 = list.Count;
				Array.Clear(reach, 0, reach.Length);
				foreach (int item in list)
				{
					reach[item] = true;
				}
			}
			Reachable = num8;
		}

		private int Step(int i, int d)
		{
			int num = i % n + dx[d];
			int num2 = i / n + dz[d];
			if (num >= 0 && num2 >= 0 && num < n && num2 < n)
			{
				return num2 * n + num;
			}
			return -1;
		}

		private bool Pass(int a, int b)
		{
			if (!walk[b])
			{
				return false;
			}
			int num = a % n * 4 + 2;
			int num2 = a / n * 4 + 2;
			int num3 = Math.Sign(b % n - a % n);
			int num4 = Math.Sign(b / n - a / n);
			float num5 = h[num, num2];
			for (int i = 1; i <= 4; i++)
			{
				float num6 = h[num + num3 * i, num2 + num4 * i];
				if (num6 - num5 > 0.9f || num5 - num6 > 7f)
				{
					return false;
				}
				num5 = num6;
			}
			return true;
		}

		private int Idx(Vector3 p)
		{
			int num = Mathf.Clamp((int)((p.x + half) / 4f), 0, n - 1);
			return Mathf.Clamp((int)((p.z + half) / 4f), 0, n - 1) * n + num;
		}

		private Vector3 Pos(int i)
		{
			return new Vector3(((float)(i % n) + 0.5f) * 4f - half, height[i], ((float)(i / n) + 0.5f) * 4f - half);
		}

		public Vector3 Nearest(Vector3 p)
		{
			int num = -1;
			float num2 = 1E+09f;
			for (int i = 0; i < n * n; i++)
			{
				if (reach[i])
				{
					float num3 = (Pos(i) - p).sqrMagnitude + cost[i] * 4f;
					if (num3 < num2)
					{
						num2 = num3;
						num = i;
					}
				}
			}
			if (num >= 0)
			{
				return Pos(num);
			}
			return p;
		}

		public Vector3 Random()
		{
			for (int i = 0; i < 200; i++)
			{
				int num = UnityEngine.Random.Range(0, n * n);
				if (reach[num] && cost[num] < 3f)
				{
					return Pos(num);
				}
			}
			return Nearest(Vector3.zero);
		}

		private void Push(float f, int i)
		{
			heap.Add((f, i));
			int num = heap.Count - 1;
			while (num > 0)
			{
				int num2 = (num - 1) / 2;
				if (!(heap[num2].f <= heap[num].f))
				{
					List<(float f, int i)> list = heap;
					int index = num2;
					List<(float, int)> list2 = heap;
					int index2 = num;
					(float, int) tuple = heap[num];
					(float, int) tuple2 = heap[num2];
					(float, int) tuple3 = (list[index] = tuple);
					tuple3 = (list2[index2] = tuple2);
					num = num2;
					continue;
				}
				break;
			}
		}

		private int Pop()
		{
			int item = heap[0].i;
			int num = heap.Count - 1;
			heap[0] = heap[num];
			heap.RemoveAt(num);
			int num2 = 0;
			while (true)
			{
				int num3 = num2 * 2 + 1;
				int num4 = num3 + 1;
				int num5 = num2;
				if (num3 < num && heap[num3].f < heap[num5].f)
				{
					num5 = num3;
				}
				if (num4 < num && heap[num4].f < heap[num5].f)
				{
					num5 = num4;
				}
				if (num5 == num2)
				{
					break;
				}
				List<(float f, int i)> list = heap;
				int index = num2;
				List<(float, int)> list2 = heap;
				int index2 = num5;
				(float, int) tuple = heap[num5];
				(float, int) tuple2 = heap[num2];
				(float, int) tuple3 = (list[index] = tuple);
				tuple3 = (list2[index2] = tuple2);
				num2 = num5;
			}
			return item;
		}

		public bool Path(Vector3 a, Vector3 b, List<Vector3> path)
		{
			path.Clear();
			int num = Idx(a);
			int num2 = Idx(b);
			if (!walk[num])
			{
				num = Idx(Nearest(a));
			}
			if (!reach[num2])
			{
				num2 = Idx(Nearest(b));
			}
			run++;
			heap.Clear();
			g[num] = 0f;
			from[num] = -1;
			stamp[num] = run;
			Push(0f, num);
			int num3 = 0;
			Vector3 b2 = Pos(num2);
			while (heap.Count > 0 && num3++ < 6000)
			{
				int num4 = Pop();
				if (num4 == num2)
				{
					for (int num5 = num2; num5 != -1; num5 = from[num5])
					{
						path.Add(Pos(num5));
					}
					path.Reverse();
					return true;
				}
				for (int i = 0; i < 8; i++)
				{
					int num6 = Step(num4, i);
					if (num6 >= 0 && Pass(num4, num6) && (i <= 3 || (walk[num4 / n * n + num6 % n] && walk[num6 / n * n + num4 % n])))
					{
						float num7 = g[num4] + ((i > 3) ? 1.414f : 1f) * cost[num6] * 4f;
						if (stamp[num6] != run || !(num7 >= g[num6]))
						{
							stamp[num6] = run;
							g[num6] = num7;
							from[num6] = num4;
							Push(num7 + Vector3.Distance(Pos(num6), b2), num6);
						}
					}
				}
			}
			return false;
		}

		public bool Clear(Vector3 a, Vector3 b)
		{
			float magnitude = new Vector2(b.x - a.x, b.z - a.z).magnitude;
			if (magnitude < 1f)
			{
				return true;
			}
			int num = Mathf.CeilToInt(magnitude / 1f);
			Vector3 vector = Vector3.Cross(Vector3.up, (b - a) / magnitude).normalized * 1.5f;
			for (int i = -1; i <= 1; i++)
			{
				float num2 = H(a + vector * i);
				for (int j = 1; j <= num; j++)
				{
					float num3 = H(Vector3.Lerp(a, b, (float)j / (float)num) + vector * i);
					if (num3 - num2 > 0.9f || num2 - num3 > 2.5f)
					{
						return false;
					}
					num2 = num3;
				}
			}
			return true;
		}

		private float H(Vector3 p)
		{
			return h[Mathf.Clamp(Mathf.RoundToInt((p.x + half) * 4f / 4f), 0, m - 1), Mathf.Clamp(Mathf.RoundToInt((p.z + half) * 4f / 4f), 0, m - 1)];
		}
	}
}
