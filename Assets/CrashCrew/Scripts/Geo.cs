using System.Collections.Generic;
using UnityEngine;

namespace CrashCrew
{
    /// <summary>Small mesh library. UVs are in metres / 4 so textures keep a constant size on any piece.</summary>
    public static class Geo
    {
        class MB
        {
            public List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public List<Vector2> u = new List<Vector2>(); public List<int> t = new List<int>();
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 sz)
            {   // clockwise from outside
                int i = v.Count; var nn = Vector3.Cross(b - a, c - a).normalized; v.Add(a); v.Add(b); v.Add(c); v.Add(d); for (int k = 0; k < 4; k++) n.Add(nn);
                u.Add(Vector2.zero); u.Add(new Vector2(0, sz.y)); u.Add(sz); u.Add(new Vector2(sz.x, 0)); t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc)
            { int i = v.Count; var nn = Vector3.Cross(b - a, c - a).normalized; v.Add(a); v.Add(b); v.Add(c); for (int k = 0; k < 3; k++) n.Add(nn); u.Add(ua); u.Add(ub); u.Add(uc); t.AddRange(new[] { i, i + 1, i + 2 }); }
            public Mesh Make(string name) { var m = new Mesh { name = name }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateBounds(); return m; }
        }

        public static Mesh Box(Vector3 s, float tile = 4, bool fit = false)
        {
            var m = new MB(); var h = s / 2; float f = 1 / tile;
            Vector2 U(float a, float b) { return fit ? Vector2.one : new Vector2(a * f, b * f); }
            Vector3 P(float x, float y, float z) { return new Vector3(x * h.x, y * h.y, z * h.z); }
            m.Quad(P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1), U(s.x, s.y)); m.Quad(P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), P(-1, -1, 1), U(s.x, s.y));
            m.Quad(P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), P(-1, -1, -1), U(s.z, s.y)); m.Quad(P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1), U(s.z, s.y));
            m.Quad(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), U(s.x, s.z)); m.Quad(P(-1, -1, 1), P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), U(s.x, s.z));
            return Soft.NoteBox(m.Make("Box"), s);
        }

        /// <summary>Wedge rising toward +Z. Origin: bottom centre.</summary>
        public static Mesh Ramp(Vector3 s)
        {
            var m = new MB(); float x = s.x / 2, z = s.z / 2, y = s.y; float sl = Mathf.Sqrt(s.y * s.y + s.z * s.z);
            Vector3 a = new Vector3(-x, 0, -z), b = new Vector3(x, 0, -z), c = new Vector3(x, y, z), d = new Vector3(-x, y, z), e = new Vector3(-x, 0, z), f = new Vector3(x, 0, z);
            m.Quad(a, d, c, b, new Vector2(s.x, sl) / 4); m.Quad(f, c, d, e, new Vector2(s.x, y) / 4);
            m.Tri(a, e, d, Vector2.zero, new Vector2(s.z, 0) / 4, new Vector2(s.z, y) / 4); m.Tri(b, c, f, Vector2.zero, new Vector2(s.z, y) / 4, new Vector2(s.z, 0) / 4);
            m.Quad(a, b, f, e, new Vector2(s.x, s.z) / 4); return m.Make("Ramp");
        }

        public static Mesh Cylinder(float r, float h, int seg, float top = -1)
        {
            var m = new MB(); if (top < 0) top = r; float y = h / 2;
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2 / seg, a1 = (i + 1) * Mathf.PI * 2 / seg; Vector3 d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)); Vector3 Y = Vector3.up * y;
                int k = m.v.Count; m.Quad(d0 * r - Y, d0 * top + Y, d1 * top + Y, d1 * r - Y, new Vector2(r * Mathf.PI * 2 / seg, h) / 4);
                var sl = Vector3.up * (r - top) / h; m.n[k] = m.n[k + 1] = (d0 + sl).normalized; m.n[k + 2] = m.n[k + 3] = (d1 + sl).normalized;
                float u0 = i * r * Mathf.PI * 2 / seg / 4, u1 = (i + 1) * r * Mathf.PI * 2 / seg / 4; m.u[k] = new Vector2(u0, 0); m.u[k + 1] = new Vector2(u0, h / 4); m.u[k + 2] = new Vector2(u1, h / 4); m.u[k + 3] = new Vector2(u1, 0);
                Vector2 T(Vector3 p) { return new Vector2(p.x, p.z) / 4; }
                if (top > 0) m.Tri(Y, d0 * top + Y, d1 * top + Y, Vector2.zero, T(d0 * top), T(d1 * top)); m.Tri(-Y, d1 * r - Y, d0 * r - Y, Vector2.zero, T(d1 * r), T(d0 * r));
            }
            // the cap winding follows Cross(b-a, c-a); flip caps that came out inverted
            for (int i = 0; i < m.t.Count; i += 3)
            {
                Vector3 a = m.v[m.t[i]], n = m.n[m.t[i]]; if (Mathf.Abs(n.y) < .99f) continue; float want = a.y; if (n.y * want >= 0) continue;
                int tmp = m.t[i + 1]; m.t[i + 1] = m.t[i + 2]; m.t[i + 2] = tmp; for (int k = 0; k < 3; k++) m.n[m.t[i + k]] = -n;
            }
            return Soft.NoteDrum(m.Make("Cylinder"), r, h, top, seg);
        }

        static Mesh puff;
        /// <summary>Smooth ball that the smoke and fire shader turns into a soft cloud.</summary>
        public static Mesh Puff()
        {
            if (puff) return puff; const int A = 12, B = 8; var v = new List<Vector3>(); var t = new List<int>(); for (int b = 0; b <= B; b++) for (int a = 0; a <= A; a++) { float u = a * Mathf.PI * 2 / A, w = b * Mathf.PI / B; v.Add(new Vector3(Mathf.Sin(w) * Mathf.Cos(u), Mathf.Cos(w), Mathf.Sin(w) * Mathf.Sin(u)) * .5f); }
            void Tri(int x, int y, int z) { var n = Vector3.Cross(v[y] - v[x], v[z] - v[x]); if (n.sqrMagnitude < 1e-9f) return; if (Vector3.Dot(n, v[x] + v[y] + v[z]) < 0) { int k = y; y = z; z = k; } t.Add(x); t.Add(y); t.Add(z); }
            for (int b = 0; b < B; b++) for (int a = 0; a < A; a++) { int i = b * (A + 1) + a; Tri(i, i + 1, i + A + 2); Tri(i, i + A + 2, i + A + 1); } var nr = new List<Vector3>(); foreach (var p in v) nr.Add(p.normalized);
            puff = new Mesh { name = "Puff" }; puff.SetVertices(v); puff.SetNormals(nr); puff.SetTriangles(t, 0); puff.RecalculateBounds(); return puff;
        }

        /// <summary>A bunch of cards, about one unit across: tongues standing up like a campfire for the flame shader, or the lumps of a fireball for the blast shader.</summary>
        public static Mesh Flames(bool burst)
        {
            int n = burst ? 14 : 7; var v = new List<Vector3>(); var c = new List<Color>(); var uv = new List<Vector4>(); var mid = new List<Vector4>(); var tip = new List<Vector3>(); var t = new List<int>(); var rnd = new System.Random(5); float R(float a, float b) { return a + (b - a) * (float)rnd.NextDouble(); }
            for (int i = 0; i < n; i++)
            {
                float a = i * 2.4f, up = burst ? R(-.3f, 1) : 1; var d = new Vector3(Mathf.Cos(a), up, Mathf.Sin(a)).normalized; var p = burst ? d * R(.05f, .42f) : new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * .06f * i * .6f + Vector3.up * R(-.35f, -.1f); var q = burst ? d : new Vector3(Mathf.Cos(a) * .25f, 1, Mathf.Sin(a) * .25f).normalized; float r0 = R(0, 1), r1 = R(0, 1), size = burst ? R(.26f, .46f) : R(.45f, .8f); int o = v.Count;
                for (int k = 0; k < 4; k++) { int x = k == 1 || k == 2 ? 1 : 0, y = k > 1 ? 1 : 0; v.Add(p); c.Add(Color.white); uv.Add(new Vector4(x, y, r0, r1)); mid.Add(new Vector4(p.x, p.y, p.z, size)); tip.Add(burst ? new Vector3(-20, .5f, .1f) : q * 1.2f); } t.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 });
            }
            var m = new Mesh { name = "Flames" }; m.SetVertices(v); m.SetColors(c); m.SetUVs(0, uv); m.SetUVs(1, mid); m.SetUVs(2, tip); m.SetTriangles(t, 0); m.bounds = new Bounds(Vector3.zero, Vector3.one * 2.4f); return m;
        }

        public static GameObject Obj(string name, Mesh mesh, Material mat, Transform parent, Vector3 pos, Quaternion rot)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = pos; go.transform.localRotation = rot;
            go.AddComponent<MeshFilter>().sharedMesh = Soft.Twin(mesh, mat); go.AddComponent<MeshRenderer>().sharedMaterial = mat; return go;
        }
    }
}
