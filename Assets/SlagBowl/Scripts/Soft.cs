using System.Collections.Generic;
using UnityEngine;

namespace SlagBowl
{
    /// <summary>
    /// Rounded versions of the game's blocky shapes. Only looks change: colliders, bounds, pivots and part names stay those of the sharp model,
    /// so driving, damage, panels, toppers and gun mounts work the same. Soft.On = false builds everything sharp again (for before and after pictures).
    /// </summary>
    public static partial class Soft
    {
        public static bool On = true;
        public static bool Car(string name) { return On; }

        // ---- everything made with Geo.Box and Geo.Cylinder is swapped for its higher-poly twin when it is shown (Geo.Obj). Colliders keep the simple mesh.
        class Spec { public bool drum; public Vector3 s; public float r, top; public int seg; }
        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Mesh, Spec> specs = new System.Runtime.CompilerServices.ConditionalWeakTable<Mesh, Spec>();
        public static Mesh NoteBox(Mesh m, Vector3 s) { specs.Add(m, new Spec { s = s }); return m; }
        public static Mesh NoteDrum(Mesh m, float r, float h, float top, int seg) { specs.Add(m, new Spec { drum = true, s = Vector3.up * h, r = r, top = top, seg = seg }); return m; }
        public static Mesh Twin(Mesh m, Material mat)
        {
            if (!On || !m || !mat || !mat.shader || mat.shader.name != Assets.Lit.shader.name || !specs.TryGetValue(m, out var k)) return m; // beams and glows keep their plain shapes
            if (!k.drum) { float min = Mathf.Min(k.s.x, Mathf.Min(k.s.y, k.s.z)); return min < .03f ? m : Box(k.s, Mathf.Min(.12f, min * .22f)); }
            if (k.s.y < .03f) return m; float big = Mathf.Max(k.r, k.top); return Can(k.r, k.s.y, k.seg, k.top, Mathf.Min(.12f, Mathf.Min(k.s.y * .3f, big * .16f)));
        }

        class MB
        {
            public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public readonly List<Vector2> u = new List<Vector2>(); public readonly List<int> t = new List<int>();
            public int Add(Vector3 p, Vector3 q, Vector2 w) { v.Add(p); n.Add(q); u.Add(w); return v.Count - 1; }
            /// <summary>Adds a triangle facing the way its corner normals do. Triangles without area are left out.</summary>
            public void Tri(int a, int b, int c) { var x = Vector3.Cross(v[b] - v[a], v[c] - v[a]); if (x.sqrMagnitude < 1e-14f) return; t.Add(a); if (Vector3.Dot(x, n[a] + n[b] + n[c]) >= 0) { t.Add(b); t.Add(c); } else { t.Add(c); t.Add(b); } }
            public Mesh Make(string name) { var m = new Mesh { name = name }; if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateBounds(); return m; }
        }

        // ---- a rounded block between any eight corners (bit 0 = x, bit 1 = y, bit 2 = z)
        static Vector3 Mix(Vector3[] c, float x, float y, float z) { return Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(c[0], c[1], x), Vector3.Lerp(c[2], c[3], x), y), Vector3.Lerp(Vector3.Lerp(c[4], c[5], x), Vector3.Lerp(c[6], c[7], x), y), z); }
        static void Round(MB m, Vector3[] c, Vector3 r, int k, int div, float crown, Vector2 uv, Vector2? post = null)
        {
            Vector3 s; s.x = ((c[1] - c[0]).magnitude + (c[3] - c[2]).magnitude + (c[5] - c[4]).magnitude + (c[7] - c[6]).magnitude) / 4; s.y = ((c[2] - c[0]).magnitude + (c[3] - c[1]).magnitude + (c[6] - c[4]).magnitude + (c[7] - c[5]).magnitude) / 4; s.z = ((c[4] - c[0]).magnitude + (c[5] - c[1]).magnitude + (c[6] - c[2]).magnitude + (c[7] - c[3]).magnitude) / 4;
            var h = s / 2; for (int i = 0; i < 3; i++) { h[i] = Mathf.Max(h[i], 1e-4f); r[i] = Mathf.Clamp(r[i], 1e-5f, h[i] * .98f); }
            // crown bends the long faces a little, the way pressed car panels do: full size in the middle, slightly narrower toward the ends
            Vector3 Map(Vector3 p) { var q = new Vector3(p.x / h.x, p.y / h.y, p.z / h.z); if (crown > 0) { var g = new Vector3(q.x * q.x, q.y * q.y, q.z * q.z); q = new Vector3(q.x * (1 - crown * (g.y + g.z) / 2), q.y * (1 - crown * (g.x + g.z) / 2), q.z * (1 - crown * (g.x + g.y) / 2)); } return Mix(c, q.x * .5f + .5f, q.y * .5f + .5f, q.z * .5f + .5f); }
            int N = 2 * (k + 1) + div; float[][] at = new float[3][];
            for (int i = 0; i < 3; i++) { at[i] = new float[N]; float e = h[i] - r[i]; for (int j = 0; j <= k; j++) { float d = Mathf.Tan((1 - j / (float)k) * Mathf.PI / 4) * r[i]; at[i][j] = -e - d; at[i][N - 1 - j] = e + d; } for (int j = 0; j < div; j++) at[i][k + 1 + j] = Mathf.Lerp(-e, e, (j + 1f) / (div + 1)); }
            float eps = Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * .02f;
            for (int a = 0; a < 3; a++) for (int side = -1; side <= 1; side += 2)
                {
                    int b = (a + 1) % 3, w = (a + 2) % 3, o = m.v.Count;
                    for (int i = 0; i < N; i++) for (int j = 0; j < N; j++)
                        {
                            Vector3 p = default; p[a] = side * h[a]; p[b] = at[b][i]; p[w] = at[w][j]; Vector3 q = default, d = default; for (int x = 0; x < 3; x++) { q[x] = Mathf.Clamp(p[x], r[x] - h[x], h[x] - r[x]); d[x] = (p[x] - q[x]) / r[x]; } d.Normalize();
                            var f = q + Vector3.Scale(d, r); var g = new Vector3(d.x / r.x, d.y / r.y, d.z / r.z); g.Normalize();
                            Vector3 X = (Map(f + Vector3.right * eps) - Map(f - Vector3.right * eps)) / eps, Y = (Map(f + Vector3.up * eps) - Map(f - Vector3.up * eps)) / eps, Z = (Map(f + Vector3.forward * eps) - Map(f - Vector3.forward * eps)) / eps;
                            var nn = g.x * Vector3.Cross(Y, Z) + g.y * Vector3.Cross(Z, X) + g.z * Vector3.Cross(X, Y); if (Vector3.Dot(Vector3.Cross(X, Y), Z) < 0) nn = -nn; m.Add(Map(f), nn.normalized, uv);
                        }
                    var twin = new Dictionary<int, int>(); // post: the upright corners get their own colour (window pillars), so they need points of their own
                    for (int i = 0; i < N - 1; i++) for (int j = 0; j < N - 1; j++) { int p = o + i * N + j, e = b == 1 ? j : i; if (post == null || a == 1 || e >= k && e < N - 1 - k) { m.Tri(p, p + 1, p + N + 1); m.Tri(p, p + N + 1, p + N); continue; } int T(int x) { if (!twin.TryGetValue(x, out int y)) twin[x] = y = m.Add(m.v[x], m.n[x], post.Value); return y; } m.Tri(T(p), T(p + 1), T(p + N + 1)); m.Tri(T(p), T(p + N + 1), T(p + N)); }
                }
        }

        /// <summary>A round solid along an axis: profile points are (distance along, radius), smoothed between neighbours unless the corner is sharper than 50 degrees.</summary>
        static void Lathe(MB m, Vector3 mid, Vector3 axis, List<Vector2> prof, int seg, Vector2 uv)
        {
            var s = Vector3.Cross(axis, Mathf.Abs(axis.y) > .9f ? Vector3.right : Vector3.up).normalized; var f = Vector3.Cross(axis, s);
            Vector2 Out(int i) { var d = prof[i + 1] - prof[i]; return new Vector2(-d.y, d.x).normalized; }
            for (int i = 0; i < prof.Count - 1; i++)
            {
                if ((prof[i + 1] - prof[i]).sqrMagnitude < 1e-10f) continue; Vector2 n = Out(i), n0 = n, n1 = n; if (i > 0 && Vector2.Dot(Out(i - 1), n) > .64f) n0 = (n + Out(i - 1)).normalized; if (i < prof.Count - 2 && Vector2.Dot(Out(i + 1), n) > .64f) n1 = (n + Out(i + 1)).normalized; int o = m.v.Count;
                for (int a = 0; a <= seg; a++) { float g = a * Mathf.PI * 2 / seg; var d = s * Mathf.Cos(g) + f * Mathf.Sin(g); m.Add(mid + axis * prof[i].x + d * prof[i].y, axis * n0.x + d * n0.y, uv); m.Add(mid + axis * prof[i + 1].x + d * prof[i + 1].y, axis * n1.x + d * n1.y, uv); }
                for (int a = 0; a < seg; a++) { int p = o + a * 2; m.Tri(p, p + 1, p + 3); m.Tri(p, p + 3, p + 2); }
            }
        }
        /// <summary>Profile of a drum with rolled rims, from one end to the other.</summary>
        static List<Vector2> Drum(float r0, float r1, float half, float edge, int k)
        {
            var p = new List<Vector2> { new Vector2(-half, 0) }; float e0 = Mathf.Min(edge, r0 * .9f), e1 = Mathf.Min(edge, r1 * .9f), y = Mathf.Min(edge, half * .95f);
            for (int i = 0; i <= k; i++) { float a = i * Mathf.PI / 2 / k; p.Add(new Vector2(-half + y * (1 - Mathf.Sin(a)), r0 - e0 * (1 - Mathf.Cos(a)))); } // starts on the wall
            p.Reverse(1, k + 1); for (int i = 0; i <= k; i++) { float a = i * Mathf.PI / 2 / k; p.Add(new Vector2(half - y * (1 - Mathf.Sin(a)), r1 - e1 * (1 - Mathf.Cos(a)))); } p.Add(new Vector2(half, 0)); return p;
        }

        // ---- ready-made pieces, kept between uses
        static readonly Dictionary<string, Mesh> kept = new Dictionary<string, Mesh>();
        static Mesh Keep(string k, System.Func<Mesh> make) { if (!kept.TryGetValue(k, out var m) || !m) kept[k] = m = make(); return m; }
        /// <summary>Box with rounded edges; the same as Geo.Box when Soft is off.</summary>
        public static Mesh Box(Vector3 s, float r = .06f)
        {
            if (!On) return Keep("box" + s.ToString("F3"), () => Geo.Box(s)); return Keep("soft" + s.ToString("F3") + "/" + r, () => { var c = new Vector3[8]; for (int i = 0; i < 8; i++) c[i] = new Vector3((i & 1) - .5f, (i >> 1 & 1) - .5f, (i >> 2) - .5f); for (int i = 0; i < 8; i++) c[i].Scale(s); var m = new MB(); if (Mathf.Min(s.x, Mathf.Min(s.y, s.z)) < .3f) Nip(m, c, Mathf.Min(r, Mathf.Min(s.x, Mathf.Min(s.y, s.z)) * .4f), Vector2.zero); else Round(m, c, Vector3.one * Mathf.Min(r, Mathf.Min(s.x, Mathf.Min(s.y, s.z)) * .49f), 2, 0, 0, Vector2.zero); return m.Make("Soft box"); });
        }
        /// <summary>Upright drum or cone with rolled rims; the same as Geo.Cylinder when Soft is off (seg is only used then).</summary>
        public static Mesh Can(float r, float h, int seg, float top = -1, float edge = .05f)
        {
            if (!On) return Keep("cyl" + r + "/" + h + "/" + seg + "/" + top, () => Geo.Cylinder(r, h, seg, top)); return Keep("can" + r + "/" + h + "/" + top + "/" + edge, () => { float t1 = top < 0 ? r : top, w = Mathf.Max(r, t1); var m = new MB(); Lathe(m, Vector3.zero, Vector3.up, Drum(r, t1, h / 2, edge, 2), w > 3 ? 40 : w > .3f ? 28 : 16, Vector2.zero); return m.Make("Soft can"); });
        }
        /// <summary>A tire lying flat: a rounded ring with a hole through it.</summary>
        public static Mesh Tire(float r, float hole, float h)
        {
            return Keep("tire" + r + "/" + hole + "/" + h, () => { var p = new List<Vector2>(); float a = h / 2, b = (r - hole) / 2; for (int i = 0; i <= 14; i++) { float g = -i * Mathf.PI * 2 / 14, c = Mathf.Cos(g), s = Mathf.Sin(g); p.Add(new Vector2(-a * Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), .6f), hole + b + b * Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), .6f))); } var m = new MB(); Lathe(m, Vector3.zero, Vector3.up, p, 24, Vector2.zero); return m.Make("Soft tire"); });
        }

        /// <summary>The light version for arena pieces that are baked together by the thousand: a bevel that shares the box's own 24 points, so light rolls over the edge and only triangles are added.</summary>
        public static void Bevel(List<Vector3> v, List<Vector3> n, List<int> t, Vector3 at, Vector3 size, Quaternion q, float r, bool ground)
        {
            var h = size / 2; int o = v.Count; Vector3 sg = default;
            for (int a = 0; a < 3; a++) for (int s = 0; s < 8; s++)
                {   // point of corner s that lies on the face looking along axis a
                    sg = new Vector3((s & 1) * 2 - 1, (s >> 1 & 1) * 2 - 1, (s >> 2) * 2 - 1); var p = Vector3.Scale(sg, h); for (int b = 0; b < 3; b++) if (b != a && !(b == 1 && ground && sg.y < 0)) p[b] -= sg[b] * r; if (a == 1 && ground && sg.y < 0) { p.x = sg.x * h.x; p.z = sg.z * h.z; } var d = Vector3.zero; d[a] = sg[a]; v.Add(at + q * p); n.Add(q * d);
                }
            int P(int a, int s) { return o + a * 8 + s; }
            void Tri(int a, int b, int c) { var x = Vector3.Cross(v[b] - v[a], v[c] - v[a]); if (x.sqrMagnitude < 1e-12f) return; t.Add(a); if (Vector3.Dot(x, n[a] + n[b] + n[c]) > 0) { t.Add(b); t.Add(c); } else { t.Add(c); t.Add(b); } }
            for (int a = 0; a < 3; a++)
            {
                int A = 1 << a, B = 1 << (a + 1) % 3, C = 1 << (a + 2) % 3; int b = (a + 1) % 3;
                for (int s = 0; s <= A; s += A) { if (a == 1 && s == 0 && ground) continue; Tri(P(a, s), P(a, s | B), P(a, s | B | C)); Tri(P(a, s), P(a, s | B | C), P(a, s | C)); }
                for (int i = 0; i <= A; i += A) for (int j = 0; j <= B; j += B) { if (ground && (a == 1 && i == 0 || b == 1 && j == 0)) continue; int s = i | j; Tri(P(a, s), P(b, s), P(b, s | C)); Tri(P(a, s), P(b, s | C), P(a, s | C)); }
            }
            for (int s = 0; s < 8; s++) if (!ground || (s & 2) != 0) Tri(P(0, s), P(1, s), P(2, s));
        }

        // ---- car parts out of the Blender pack: every piece there is a box or a drum with a hair-thin flat bevel. Find the pieces and build them again, round.
        class Piece { public List<int> tri = new List<int>(), raw = new List<int>(); public HashSet<Vector3> pts = new HashSet<Vector3>(); public Vector2 uv; public Vector2? uv2; public Vector3[] c; public Vector3 lo, hi; public Vector3 Size { get { return hi - lo; } } public Vector3 Mid { get { return (lo + hi) / 2; } } }

        static List<Piece> Pieces(Mesh src)
        {
            var v = src.vertices; var u = src.uv; var t = src.triangles; var id = new Dictionary<Vector3Int, int>(); var w = new int[v.Length]; var rep = new List<Vector3>(); for (int i = 0; i < v.Length; i++) { var k = Vector3Int.RoundToInt(v[i] * 4000); if (!id.TryGetValue(k, out w[i])) { id[k] = w[i] = rep.Count; rep.Add(v[i]); } }
            var up = new int[rep.Count]; for (int i = 0; i < up.Length; i++) up[i] = i; int Root(int a) { while (up[a] != a) a = up[a] = up[up[a]]; return a; }
            for (int i = 0; i < t.Length; i += 3) { int a = Root(w[t[i]]); up[Root(w[t[i + 1]])] = a; up[Root(w[t[i + 2]])] = Root(a); }
            var by = new Dictionary<int, Piece>(); var all = new List<Piece>();
            for (int i = 0; i < t.Length; i += 3) { int a = Root(w[t[i]]); if (!by.TryGetValue(a, out var p)) { by[a] = p = new Piece { uv = u[t[i]], lo = Vector3.one * 1e9f, hi = Vector3.one * -1e9f }; all.Add(p); } if (Mathf.Abs(u[t[i]].x - p.uv.x) > .01f) p.uv2 = u[t[i]]; for (int k = 0; k < 3; k++) { var q = rep[w[t[i + k]]]; p.tri.Add(w[t[i + k]]); p.raw.Add(t[i + k]); p.pts.Add(q); p.lo = Vector3.Min(p.lo, q); p.hi = Vector3.Max(p.hi, q); } }
            foreach (var p in all) if (p.pts.Count == 24 || p.pts.Count == 8) p.c = Corners(p, rep); else if (p.pts.Count == 16) p.c = Slab(p); return all;
        }
        /// <summary>A Deadlock hull, cabin or roof: a box whose four upright corners were cut off.</summary>
        static Vector3[] Slab(Piece p)
        {
            var c = new Vector3[8]; for (int up = 0; up < 2; up++) { float y = up == 0 ? p.lo.y : p.hi.y, x0 = 1e9f, x1 = -1e9f, z0 = 1e9f, z1 = -1e9f; int n = 0; foreach (var q in p.pts) if (Mathf.Abs(q.y - y) < .002f) { n++; x0 = Mathf.Min(x0, q.x); x1 = Mathf.Max(x1, q.x); z0 = Mathf.Min(z0, q.z); z1 = Mathf.Max(z1, q.z); } if (n != 8) return null; for (int i = 0; i < 4; i++) c[(i & 1) | up << 1 | (i & 2) << 1] = new Vector3((i & 1) > 0 ? x1 : x0, y, (i & 2) > 0 ? z1 : z0); } return c;
        }
        /// <summary>The eight corners the piece had before its bevel, or null when it is not a box.</summary>
        static Vector3[] Corners(Piece p, List<Vector3> rep)
        {
            var faces = new List<(Vector3 n, HashSet<int> at)>(); for (int i = 0; i < p.tri.Count; i += 3) { var n = Vector3.Cross(rep[p.tri[i + 1]] - rep[p.tri[i]], rep[p.tri[i + 2]] - rep[p.tri[i]]).normalized; int f = faces.FindIndex(x => Vector3.Dot(x.n, n) > .9998f && (x.at.Contains(p.tri[i]) ? 1 : 0) + (x.at.Contains(p.tri[i + 1]) ? 1 : 0) + (x.at.Contains(p.tri[i + 2]) ? 1 : 0) >= 2); if (f < 0) { f = faces.Count; faces.Add((n, new HashSet<int>())); } for (int k = 0; k < 3; k++) faces[f].at.Add(p.tri[i + k]); }
            var tips = faces.FindAll(f => f.at.Count == 3); if (p.pts.Count == 8) { tips.Clear(); foreach (int i in new HashSet<int>(p.tri)) tips.Add((Vector3.zero, new HashSet<int> { i })); } var main = faces.FindAll(f => { if (f.at.Count != 4) return false; foreach (var c in tips) { int same = 0; foreach (var i in c.at) if (f.at.Contains(i)) same++; if (same > 1) return false; } return true; }); if (tips.Count != 8 || main.Count != 6) return null;
            var touch = new List<int>[8]; for (int i = 0; i < 8; i++) { touch[i] = new List<int>(); for (int f = 0; f < 6; f++) foreach (var k in tips[i].at) if (main[f].at.Contains(k)) { touch[i].Add(f); break; } if (touch[i].Count != 3) return null; }
            // pair up opposite faces, then hand each pair to the axis it points along most
            var pairs = new List<(int a, int b)>(); var used = new bool[6]; for (int a = 0; a < 6; a++) { if (used[a]) continue; int b = -1; for (int f = a + 1; f < 6; f++) if (!used[f] && !System.Array.Exists(touch, x => x.Contains(a) && x.Contains(f))) b = f; if (b < 0) return null; used[a] = used[b] = true; pairs.Add((a, b)); } if (pairs.Count != 3) return null;
            var ax = new (int a, int b)[3]; var free = new List<int> { 0, 1, 2 }; for (int k = 0; k < 3; k++) { float best = -1; int bi = 0, ba = 0; for (int i = 0; i < pairs.Count; i++) foreach (int x in free) { var d = main[pairs[i].b].n - main[pairs[i].a].n; float g = Mathf.Abs(d[x]); if (g > best) { best = g; bi = i; ba = x; } } var pr = pairs[bi]; if ((main[pr.b].n - main[pr.a].n)[ba] < 0) pr = (pr.b, pr.a); ax[ba] = pr; pairs.RemoveAt(bi); free.Remove(ba); }
            Vector3 On(int f) { foreach (var k in main[f].at) return rep[k]; return default; } var c8 = new Vector3[8];
            for (int s = 0; s < 8; s++) { int f = (s & 1) > 0 ? ax[0].b : ax[0].a, g = (s & 2) > 0 ? ax[1].b : ax[1].a, h = (s & 4) > 0 ? ax[2].b : ax[2].a; Vector3 A = main[f].n, B = main[g].n, C = main[h].n; float det = Vector3.Dot(A, Vector3.Cross(B, C)); if (Mathf.Abs(det) < 1e-3f) return null; c8[s] = (Vector3.Cross(B, C) * Vector3.Dot(A, On(f)) + Vector3.Cross(C, A) * Vector3.Dot(B, On(g)) + Vector3.Cross(A, B) * Vector3.Dot(C, On(h))) / det; }
            return c8;
        }

        /// <summary>Highest point of the mesh above (x, z), or -99.</summary>
        static float Top(MB m, float x, float z)
        {
            float best = -99; for (int i = 0; i < m.t.Count; i += 3) { Vector3 a = m.v[m.t[i]], b = m.v[m.t[i + 1]], c = m.v[m.t[i + 2]]; float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z); if (Mathf.Abs(d) < 1e-9f) continue; float u = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / d, w = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / d; if (u < -1e-4f || w < -1e-4f || u + w > 1.0001f) continue; best = Mathf.Max(best, u * a.y + w * b.y + (1 - u - w) * c.y); }
            return best;
        }

        /// <summary>Small box pieces: a bevel with the light blended across it, on only 24 points.</summary>
        static void Nip(MB m, Vector3[] c, float r, Vector2 uv)
        {
            var mid = Vector3.zero; foreach (var q in c) mid += q / 8; int o = m.v.Count;
            for (int a = 0; a < 3; a++) { int A = 1 << a, B = 1 << (a + 1) % 3, C = 1 << (a + 2) % 3; for (int s = 0; s < 8; s++) { Vector3 x = c[s ^ B] - c[s], y = c[s ^ C] - c[s], n = Vector3.Cross(x, y).normalized; if (Vector3.Dot(n, c[s] - mid) < 0) n = -n; m.Add(c[s] + x.normalized * Mathf.Min(r, x.magnitude * .49f) + y.normalized * Mathf.Min(r, y.magnitude * .49f), n, uv); } }
            int P(int a, int s) { return o + a * 8 + s; }
            for (int a = 0; a < 3; a++) { int A = 1 << a, B = 1 << (a + 1) % 3, C = 1 << (a + 2) % 3, b = (a + 1) % 3; for (int s = 0; s <= A; s += A) { m.Tri(P(a, s), P(a, s | B), P(a, s | B | C)); m.Tri(P(a, s), P(a, s | B | C), P(a, s | C)); } for (int i = 0; i <= A; i += A) for (int j = 0; j <= B; j += B) { int s = i | j; m.Tri(P(a, s), P(b, s), P(b, s | C)); m.Tri(P(a, s), P(b, s | C), P(a, s | C)); } }
            for (int s = 0; s < 8; s++) m.Tri(P(0, s), P(1, s), P(2, s));
        }
        /// <summary>One smooth wheel arch from x0 to x1 around (y, z).</summary>
        static void Arch(MB m, float x0, float x1, float y, float z, float r0, float r1, Vector2 uv)
        {
            const int N = 18; float e = .035f; Vector2[] ring = { new Vector2(x0, r0), new Vector2(x0, r1 - e), new Vector2(x0 + e, r1), new Vector2(x1 - e, r1), new Vector2(x1, r1 - e), new Vector2(x1, r0 + e), new Vector2(x1 - e, r0), new Vector2(x0, r0) }; var mid = new Vector2((x0 + x1) / 2, (r0 + r1) / 2);
            for (int k = 0; k < ring.Length - 1; k++)
            {
                Vector2 N2(int i) { var d = ring[i + 1] - ring[i]; var q = new Vector2(-d.y, d.x).normalized; return Vector2.Dot(q, (ring[i] + ring[i + 1]) / 2 - mid) < 0 ? -q : q; } var n = N2(k); Vector2 a = k > 0 && Vector2.Dot(N2(k - 1), n) > .6f ? (n + N2(k - 1)).normalized : n, b = k < ring.Length - 2 && Vector2.Dot(N2(k + 1), n) > .6f ? (n + N2(k + 1)).normalized : n; int o = m.v.Count;
                for (int i = 0; i <= N; i++) { float g = Mathf.Lerp(-2, 182, i / (float)N) * Mathf.Deg2Rad; var d = new Vector3(0, Mathf.Sin(g), Mathf.Cos(g)); Vector3 At(Vector2 q) { return new Vector3(q.x, y, z) + d * q.y; } m.Add(At(ring[k]), Vector3.right * a.x + d * a.y, uv); m.Add(At(ring[k + 1]), Vector3.right * b.x + d * b.y, uv); }
                for (int i = 0; i < N; i++) { int p = o + i * 2; m.Tri(p, p + 1, p + 3); m.Tri(p, p + 3, p + 2); }
            }
        }
        static void Copy(MB m, Mesh src, Piece p)
        {   // not a shape this file knows: leave it as it was
            for (int i = 0; i < p.raw.Count; i += 3) { int o = m.v.Count; for (int k = 0; k < 3; k++) { int j = p.raw[i + k]; m.Add(src.vertices[j], src.normals[j], src.uv[j]); } m.t.Add(o); m.t.Add(o + 1); m.t.Add(o + 2); }
        }
        public static int left;
        /// <summary>Rounded copy of a Deadlock body (the other BODY choice in the garage). rubber is the palette spot of the black trim.</summary>
        public static Mesh Kit(Mesh src, float rubber)
        {
            if (done.TryGetValue(src, out var ready) && ready) return ready; var m = new MB(); var all = Pieces(src); left = 0; bool Is(Piece p, float u) { return Mathf.Abs(p.uv.x - u) < .01f; }
            // the big shapes, bottom to top. Each reaches down into the one below so no groove opens between the rounded edges
            var big = all.FindAll(p => p.pts.Count == 16 && p.c != null && p.Size.x > 1); big.Sort((a, b) => a.lo.y.CompareTo(b.lo.y));
            foreach (var p in big)
            {
                var c = p.c; float tall = p.Size.y; bool under = Is(p, rubber), hull = !under && tall > .3f && p.uv2 == null; if (!under && !hull) for (int i = 0; i < 8; i++) if ((i & 2) == 0) c[i] += p.uv2 != null ? (c[i] - c[i | 2]) * (.11f / tall) : Vector3.down * .11f;
                Vector3 r = under ? new Vector3(.2f, .07f, .2f) : hull ? new Vector3(.24f, .09f, .24f) : p.uv2 != null ? new Vector3(.2f, .07f, .24f) : p.Size.z > 2.5f ? new Vector3(.3f, .1f, .34f) : new Vector3(.24f, .085f, .26f); Round(m, c, r, under ? 1 : 3, under ? 0 : hull ? 1 : 2, under ? 0 : hull ? .02f : .03f, p.uv, p.uv2);
            }
            int skin = m.t.Count; var arches = new HashSet<int>();
            foreach (var p in all)
            {
                if (big.Contains(p)) continue; var s = p.Size; float min = Mathf.Min(s.x, Mathf.Min(s.y, s.z)), side = Mathf.Sign(p.Mid.x), axle = Mathf.Sign(p.Mid.z) * 1.5f;
                if (Is(p, rubber) && Mathf.Abs(p.Mid.x) > .97f && Mathf.Abs(s.x - .19f) < .02f && Mathf.Abs(p.Mid.z - axle) < .66f && p.lo.y > .5f && p.hi.y < 1.13f) { if (arches.Add((side > 0 ? 1 : 0) + (axle > 0 ? 2 : 0))) Arch(m, side > 0 ? .84f : -1.12f, side > 0 ? 1.12f : -.84f, .5f, axle, .535f, .64f, p.uv); continue; }
                if (p.c == null) { if (p.pts.Count == 16 && s.x < .3f) Tail(m, p); else { left++; Copy(m, src, p); } continue; }
                if (s.y < .035f && s.z > .4f && s.x < .3f) { Drape(m, p, skin); continue; }
                var q = p.c; float end = Mathf.Abs(p.Mid.z); if (end > 2.15f && s.z < .09f) for (int i = 0; i < 8; i++) if ((i & 4) > 0 != p.Mid.z > 0) q[i] += Vector3.back * Mathf.Sign(p.Mid.z) * .06f; // lamps and grille bars reach back into their curved panel
                if (s.x > 1.5f || s.y > .07f && s.x > .3f && s.z > .5f) Round(m, q, new Vector3(Mathf.Min(.16f, s.x * .45f), min * .42f, Mathf.Min(.16f, s.z * .45f)), min > .1f ? 2 : 1, 0, 0, p.uv); else Nip(m, q, Mathf.Min(.03f, min * .35f), p.uv);
            }
            var o = m.Make(src.name + " soft"); o.bounds = src.bounds; done[src] = o; return o;
        }
        /// <summary>The tail pipes.</summary>
        static void Tail(MB m, Piece p) { float r = p.Size.x / 2; Lathe(m, p.Mid, Vector3.forward, Drum(r, r, p.Size.z / 2, Mathf.Min(.025f, p.Size.z * .4f), 2), 16, p.uv); }

        /// <summary>True for any palette spot that is not glass, rubber or bare metal.</summary>
        static bool Paintwork(float u) { int i = Mathf.FloorToInt(u * 16); return i != 0 && i != 1 && i != 3 && i != 5 && i != 7; }

        /// <summary>Collects the rounded version of a car that is built in code (CustomCars).</summary>
        public class Shell
        {
            readonly MB m = new MB();
            /// <summary>corners in this file's order: bit 0 = x, bit 1 = y, bit 2 = z.</summary>
            public void Block(Vector3[] c, Vector2 uv)
            {
                float x = Mathf.Max((c[1] - c[0]).magnitude, (c[3] - c[2]).magnitude), y = (c[2] - c[0]).magnitude, z = Mathf.Max((c[4] - c[0]).magnitude, (c[6] - c[2]).magnitude), min = Mathf.Min(x, Mathf.Min(y, z));
                if (x > 1 && z > 1 && y > .05f) { float ry = Mathf.Min(.16f, y * .4f); if (c[0].y > .8f) for (int i = 0; i < 8; i++) if ((i & 2) == 0) c[i] += Vector3.down * Mathf.Min(ry, .1f); Round(m, c, new Vector3(Mathf.Min(.24f, x * .16f), ry, Mathf.Min(.32f, z * .16f)), 3, 2, y > .3f ? .03f : .015f, uv); }
                else if (min > .1f && x * y * z > .02f) Round(m, c, Vector3.one * Mathf.Min(.09f, min * .34f), 2, 0, 0, uv); else Nip(m, c, Mathf.Min(.03f, min * .35f), uv);
            }
            public void Rod(Vector3 a, Vector3 b, float r, Vector2 uv) { Lathe(m, (a + b) / 2, (b - a).normalized, Drum(r, r, (b - a).magnitude / 2, r * .3f, 1), 14, uv); }
            public Mesh Make(string name, Bounds b) { var o = m.Make(name); o.bounds = b; return o; }
        }

        static readonly Dictionary<Mesh, Mesh> done = new Dictionary<Mesh, Mesh>();
        /// <summary>Rounded copy of one part of a pack car. Same bounds as the original, because wheel size, the hit box and mounts are read from them.</summary>
        public static Mesh Part(Mesh src, string part)
        {
            if (!src) return src; if (done.TryGetValue(src, out var ready) && ready) return ready; if (part.StartsWith("Wheel")) return done[src] = Wheel(src, 0); var m = new MB(); var all = Pieces(src); Piece hull = null; bool body = part == "Body", wheel = part.StartsWith("Wheel"), lights = part.EndsWith("lights");
            float Vol(Piece p) { var s = p.Size; return s.x * s.y * s.z; } if (body) foreach (var p in all) if (p.c != null && Paintwork(p.uv.x) && (hull == null || Vol(p) > Vol(hull))) hull = p; if (hull != null) Round(m, hull.c, new Vector3(.2f, .1f, .14f), 3, 3, .035f, hull.uv); int skin = m.t.Count;
            /* the window posts become the painted corners of the rounded cabin: as loose sticks they would stand off its curves */
            var posts = hull == null ? new List<Piece>() : all.FindAll(p => p != hull && p.c != null && Paintwork(p.uv.x) && p.Size.y > .45f && p.Size.x < .6f && p.Size.z < .7f && p.lo.y > hull.hi.y - .06f); Piece cabin = posts.Count == 4 ? all.Find(p => p.c != null && Mathf.FloorToInt(p.uv.x * 16) == 0 && p.Size.x > 1 && p.Size.y > .4f) : null;
            foreach (var p in all)
            {
                if (p == hull || cabin != null && posts.Contains(p)) continue; var s = p.Size; float min = Mathf.Min(s.x, Mathf.Min(s.y, s.z));
                if (p.c == null) { Turn(m, p, wheel); continue; }
                if (part == "Armor_Ram" && s.x < .3f && s.y < .3f && s.z > .2f) { float w = s.x / 2, tip = Mathf.Abs(p.c[5].x - p.c[4].x) / 2; Lathe(m, p.Mid, Vector3.forward, Drum(w * 1.08f, Mathf.Max(.02f, tip * .8f), s.z / 2, .02f, 3), 16, p.uv); continue; } // spikes
                if (hull != null && s.y < .035f && p.lo.y > hull.hi.y - .04f && s.z > .5f) { Drape(m, p, skin); continue; } // stripes follow the curve of the hood
                var c = p.c; if (body && p.Mid.z > hull.hi.z - .06f || lights && p.Mid.z > 0) for (int i = 0; i < 4; i++) c[i] += new Vector3(0, (i & 2) != 0 ? -s.y * .45f : 0, -.17f); else if (lights) for (int i = 4; i < 8; i++) c[i] += new Vector3(0, (i & 2) != 0 ? -s.y * .45f : 0, .17f); // reach back to the curved bodywork behind them
                if (hull == null || s.x < .8f || s.z < .8f) { float r = Mathf.Min(wheel ? .035f : lights ? .05f : .08f, min * .45f); if (wheel || min < .05f) { Nip(m, c, min * .35f, p.uv); continue; } Round(m, c, Vector3.one * r, min > .15f ? 2 : 1, 0, 0, p.uv); continue; }
                bool slab = s.y < .16f; if (!slab && p.lo.y > hull.lo.y) for (int i = 0; i < 8; i++) if ((i & 2) == 0) c[i] += Vector3.down * .12f; /* the cabin sinks into the hull, so its rounded foot leaves no gap */ Round(m, c, slab ? new Vector3(.16f, s.y * .48f, .2f) : p.lo.y < hull.lo.y ? new Vector3(.2f, .08f, .3f) : new Vector3(.13f, .12f, .2f), 3, slab ? 2 : 3, slab ? .02f : .05f, p.uv, p == cabin ? posts[0].uv : (Vector2?)null);
            }
            var o = m.Make(src.name + " soft"); o.bounds = src.bounds; done[src] = o; return o;
        }
        /// <summary>Hubs, tires and bolts: anything round. The axis is the way the piece is thinnest or, for guns and pipes, longest.</summary>
        static void Turn(MB m, Piece p, bool tire)
        {
            var s = p.Size; int a = 0; float odd = -1; for (int i = 0; i < 3; i++) { float d = Mathf.Abs(s[i] - (s[(i + 1) % 3] + s[(i + 2) % 3]) / 2) - Mathf.Abs(s[(i + 1) % 3] - s[(i + 2) % 3]); if (d > odd || i == 0) { odd = d; a = i; } } if (tire) a = 0;
            float r = 0; foreach (var q in p.pts) { var d = q - p.Mid; d[a] = 0; r = Mathf.Max(r, d.magnitude); } float half = s[a] / 2, r0 = r, r1 = r; if (!tire) { r0 = r1 = 0; foreach (var q in p.pts) { var d = q - p.Mid; float e = d[a]; d[a] = 0; if (e < 0) r0 = Mathf.Max(r0, d.magnitude); else r1 = Mathf.Max(r1, d.magnitude); } } /* spikes keep their taper */ var ax = Vector3.zero; ax[a] = 1; bool rubber = tire && r > .35f; Lathe(m, p.Mid, ax, Drum(r0, r1, half, rubber ? .1f : Mathf.Min(half * .8f, r * .3f), rubber ? 3 : 1), rubber ? 28 : r > .1f ? tire ? 40 : 20 : 12, p.uv);
        }
        static void Drape(MB m, Piece p, int skin)
        {
            const int N = 22; int o = m.v.Count; var hull = new MB(); hull.v.AddRange(m.v); hull.t.AddRange(m.t.GetRange(0, skin)); float lift = .012f; var row = new List<float>(); for (int i = 0; i <= N; i++) row.Add(Mathf.Lerp(p.lo.z, p.hi.z, i / (float)N)); int rows = 0;
            foreach (float z in row) { float l = Top(hull, p.lo.x, z), r = Top(hull, p.hi.x, z); if (l < -9 || r < -9 || Mathf.Max(l, r) > p.hi.y + .004f) { if (rows > 0) break; continue; } /* not up the windshield */ float l2 = Top(hull, p.lo.x, z - .02f), slope = (l2 - l) / .02f; if (slope > 1.4f) break; var n = new Vector3(0, 1, slope).normalized; m.Add(new Vector3(p.lo.x, l, z) + n * lift, n, p.uv); m.Add(new Vector3(p.hi.x, r, z) + n * lift, n, p.uv); rows++; }
            for (int i = 0; i < rows - 1; i++) { int q = o + i * 2; m.Tri(q, q + 1, q + 3); m.Tri(q, q + 3, q + 2); }
        }

        /// <summary>For checks (dev bridge: call SlagBowl.Soft.Count x): triangles of each part before and after.</summary>
        public static string Count(string _) { var b = new System.Text.StringBuilder(); foreach (var k in done) if (k.Key && k.Value) b.Append(k.Key.name + " " + k.Key.triangles.Length / 3 + ">" + k.Value.triangles.Length / 3 + " tris, " + k.Key.vertexCount + ">" + k.Value.vertexCount + " points | "); return b.ToString(); }
    }
}
