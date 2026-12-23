using System.Collections.Generic;
using UnityEngine;

namespace CrashCrew
{
    /// <summary>Height-sampled grid built from the arena at load, with A*. Cars may climb ramps and drop off ledges.</summary>
    public class NavGrid
    {
        public const float Cell = 4; const int Sub = 4; // 1 m samples
        readonly int n, m; readonly float half; readonly float[,] h; readonly float[] height, cost; readonly bool[] walk; readonly bool[] reach;
        readonly float[] g; readonly int[] from, stamp; int run; readonly List<(float f, int i)> heap = new List<(float, int)>();

        public NavGrid(float half)
        {
            this.half = half; n = Mathf.FloorToInt(half * 2 / Cell); m = n * Sub + 1; h = new float[m, m];
            for (int x = 0; x < m; x++) for (int z = 0; z < m; z++)
                    h[x, z] = Physics.Raycast(new Vector3(x * Cell / Sub - half, 60, z * Cell / Sub - half), Vector3.down, out var hit, 100, Layers.World, QueryTriggerInteraction.Ignore) ? hit.point.y : -50;
            height = new float[n * n]; cost = new float[n * n]; walk = new bool[n * n]; reach = new bool[n * n]; g = new float[n * n]; from = new int[n * n]; stamp = new int[n * n];
            for (int x = 0; x < n; x++) for (int z = 0; z < n; z++)
                {
                    int i = z * n + x, cx = x * Sub + 2, cz = z * Sub + 2; height[i] = h[cx, cz]; bool ok = h[cx, cz] > -5; float c = 1;
                    for (int a = -3; a <= 3; a++) for (int b = -3; b <= 3; b++)
                        {
                            int sx = cx + a, sz = cz + b; if (sx < 1 || sz < 1 || sx >= m - 1 || sz >= m - 1) { c += .5f; continue; }
                            float step = Mathf.Max(Mathf.Abs(h[sx + 1, sz] - h[sx, sz]), Mathf.Abs(h[sx, sz + 1] - h[sx, sz])); bool near = Mathf.Abs(a) <= 1 && Mathf.Abs(b) <= 1;
                            if (step > .95f) { if (near && h[sx, sz] > h[cx, cz] - .3f) ok = false; c += .22f; }
                        }
                    walk[i] = ok; cost[i] = Mathf.Min(c, 5);
                }
            // flood from the middle of the largest region so spawns and pickups are always reachable
            int best = 0; var seen = new bool[n * n];
            for (int s = 0; s < n * n; s++)
            {
                if (seen[s] || !walk[s]) continue; var q = new Queue<int>(); var all = new List<int>(); q.Enqueue(s); seen[s] = true;
                while (q.Count > 0) { int i = q.Dequeue(); all.Add(i); for (int d = 0; d < 4; d++) { int j = Step(i, d); if (j >= 0 && !seen[j] && Pass(i, j) && Pass(j, i)) { seen[j] = true; q.Enqueue(j); } } }
                if (all.Count > best) { best = all.Count; System.Array.Clear(reach, 0, reach.Length); foreach (int i in all) reach[i] = true; }
            }
            Reachable = best;
        }
        public int Reachable;
        static readonly int[] dx = { 1, -1, 0, 0, 1, 1, -1, -1 }, dz = { 0, 0, 1, -1, 1, -1, 1, -1 };
        int Step(int i, int d) { int x = i % n + dx[d], z = i / n + dz[d]; return x < 0 || z < 0 || x >= n || z >= n ? -1 : z * n + x; }
        bool Pass(int a, int b)
        {
            if (!walk[b]) return false; int ax = a % n * Sub + 2, az = a / n * Sub + 2, sx = System.Math.Sign(b % n - a % n), sz = System.Math.Sign(b / n - a / n);
            float p = h[ax, az]; for (int k = 1; k <= Sub; k++) { float q = h[ax + sx * k, az + sz * k]; if (q - p > .9f || p - q > 7) return false; p = q; }
            return true;
        }
        int Idx(Vector3 p) { int x = Mathf.Clamp((int)((p.x + half) / Cell), 0, n - 1), z = Mathf.Clamp((int)((p.z + half) / Cell), 0, n - 1); return z * n + x; }
        Vector3 Pos(int i) { return new Vector3((i % n + .5f) * Cell - half, height[i], (i / n + .5f) * Cell - half); }

        public Vector3 Nearest(Vector3 p)
        {
            int b = -1; float bd = 1e9f; for (int i = 0; i < n * n; i++) { if (!reach[i]) continue; float d = (Pos(i) - p).sqrMagnitude + cost[i] * 4; if (d < bd) { bd = d; b = i; } }
            return b < 0 ? p : Pos(b);
        }
        public Vector3 Random() { for (int k = 0; k < 200; k++) { int i = UnityEngine.Random.Range(0, n * n); if (reach[i] && cost[i] < 3) return Pos(i); } return Nearest(Vector3.zero); }

        void Push(float f, int i) { heap.Add((f, i)); int c = heap.Count - 1; while (c > 0) { int p = (c - 1) / 2; if (heap[p].f <= heap[c].f) break; (heap[p], heap[c]) = (heap[c], heap[p]); c = p; } }
        int Pop()
        {
            int r = heap[0].i; int l = heap.Count - 1; heap[0] = heap[l]; heap.RemoveAt(l); int p = 0;
            while (true) { int a = p * 2 + 1, b = a + 1, s = p; if (a < l && heap[a].f < heap[s].f) s = a; if (b < l && heap[b].f < heap[s].f) s = b; if (s == p) break; (heap[p], heap[s]) = (heap[s], heap[p]); p = s; }
            return r;
        }

        public bool Path(Vector3 a, Vector3 b, List<Vector3> path)
        {
            path.Clear(); int s = Idx(a), t = Idx(b); if (!walk[s]) s = Idx(Nearest(a)); if (!reach[t]) t = Idx(Nearest(b));
            run++; heap.Clear(); g[s] = 0; from[s] = -1; stamp[s] = run; Push(0, s); int guard = 0; Vector3 tp = Pos(t);
            while (heap.Count > 0 && guard++ < Mathf.Max(6000, n * n * 5 / 4))
            {
                int i = Pop(); if (i == t) { for (int c = t; c != -1; c = from[c]) path.Add(Pos(c)); path.Reverse(); return true; }
                for (int d = 0; d < 8; d++)
                {
                    int j = Step(i, d); if (j < 0 || !Pass(i, j)) continue;
                    if (d > 3 && (!walk[i / n * n + j % n] || !walk[j / n * n + i % n])) continue;
                    float ng = g[i] + (d > 3 ? 1.414f : 1) * cost[j] * Cell; if (stamp[j] == run && ng >= g[j]) continue;
                    stamp[j] = run; g[j] = ng; from[j] = i; Push(ng + Vector3.Distance(Pos(j), tp), j);
                }
            }
            return false;
        }

        /// <summary>True when a car can drive the straight line without steps or ledges.</summary>
        public bool Clear(Vector3 a, Vector3 b)
        {
            float d = new Vector2(b.x - a.x, b.z - a.z).magnitude; if (d < 1) return true; int steps = Mathf.CeilToInt(d / 1f); Vector3 side = Vector3.Cross(Vector3.up, (b - a) / d).normalized * 1.5f;
            for (int s = -1; s <= 1; s++)
            {
                float p = H(a + side * s); for (int i = 1; i <= steps; i++) { float q = H(Vector3.Lerp(a, b, (float)i / steps) + side * s); if (q - p > .9f || p - q > 2.5f) return false; p = q; }
            }
            return true;
        }
        float H(Vector3 p) { return h[Mathf.Clamp(Mathf.RoundToInt((p.x + half) * Sub / Cell), 0, m - 1), Mathf.Clamp(Mathf.RoundToInt((p.z + half) * Sub / Cell), 0, m - 1)]; }
    }
}
