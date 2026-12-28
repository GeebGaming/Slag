using System.Collections.Generic;
using UnityEngine;

namespace SlagBowl
{
    /// <summary>Noise hills for generated fight arenas, hand-made set pieces, and noise-clustered cover.
    /// Shape comes from the map type's GroundRecipe in GameTuning. Everything uses the arena's seed, so a seed always rebuilds the same level.</summary>
    public partial class Arena
    {
        const float GCell = 2;
        GroundRecipe gr; float[,] gh; int gn; float sx0, sz0;
        readonly List<(Vector2 c, float r, float b, float h)> pads = new List<(Vector2, float, float, float)>();
        public int SetPiecesPlaced, ScatterPlaced; public float HillTop;
        /// <summary>Raised decks (centre, half size, height) and the ramps up to them (foot centre, outward direction, length, width, top height).</summary>
        public readonly List<(Vector2 c, Vector2 e, float h)> decks = new List<(Vector2, Vector2, float)>();
        public readonly List<(Vector2 top, Vector2 dir, float len, float w, float h, float baseH)> ramps = new List<(Vector2, Vector2, float, float, float, float)>();
        List<SetPiece> pieces; int looseCount;
        /// <summary>Crates and barrels become physics props, up to a cap per arena so the physics stays cheap; the rest stay put.</summary>
        void Loose(GameObject go, float mass, PropKind k) { if (looseCount >= GameTuning.I.looseProps) return; looseCount++; Prop.Loosen(go, mass, k); }

        /// <summary>True when this arena's floor has hills.</summary>
        public bool Hilly { get { return gh != null; } }

        void GroundSetup()
        {
            gr = null; gh = null; pads.Clear(); SetPiecesPlaced = ScatterPlaced = 0; HillTop = 0; var T = GameTuning.I;
            if (!generated || id > 2 || T.grounds == null || id >= T.grounds.Length || T.grounds[id] == null) return; gr = T.grounds[id]; if (Cheats.Style >= 0) { gr = JsonUtility.FromJson<GroundRecipe>(JsonUtility.ToJson(gr)); gr.style = (GroundStyle)Cheats.Style; } if (gr.Height < .05f) { gr = null; return; }
            pieces = new List<SetPiece>(); foreach (var p in Resources.LoadAll<SetPiece>("SetPieces")) if (p.ForMap(id) && p.weight > 0) pieces.Add(p);
            gn = Mathf.CeilToInt(half * 2 / GCell) + 1; gh = new float[gn, gn]; sx0 = rnd.Next(10000) * .37f; sz0 = rnd.Next(10000) * .53f;
            float H = gr.Height, f = 1 / Mathf.Max(8, gr.hillSize * (gr.Long ? 2.2f : 1)), inner = half - 14;
            for (int i = 0; i < gn; i++) for (int j = 0; j < gn; j++)
                {
                    float x = -half + i * GCell, z = -half + j * GCell, rr = Mathf.Sqrt(x * x + z * z) / inner;
                    float mid = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(gr.FlatMiddle, gr.FlatMiddle + .3f, rr)), wall = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(14, 30, WallDist(x, z)));
                    float u = x * f + sx0, v = z * f + sz0, n = Mathf.Lerp(Fbm(u, v), RidgeN(u * .8f + 9.1f, v * .8f + 3.3f), gr.ridges);
                    gh[i, j] = gr.Long ? H * Mathf.Clamp01(Fbm(u, v) * 1.6f - .45f) * wall : H * Mathf.Clamp01((n - .32f) / .6f) * mid * wall; // the low third of the noise stays flat: valleys to drive along
                }
            SlopeCap(Mathf.Tan(gr.maxSlope * Mathf.Deg2Rad) * GCell);
            TrackFlatten(); decks.Clear(); ramps.Clear(); if (gr.style == GroundStyle.Tiers) Tiers();
        }

        // ---- tiers: flat raised decks with cliff edges you can jump off, each reached by at least two wide ramps
        static float BoxSd(Vector2 p, Vector2 c, Vector2 e, float r) { var q = new Vector2(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - (e - Vector2.one * r); return new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - r; }
        /// <summary>Signed distance to the nearest deck edge (negative on top of one).</summary>
        public float DeckSd(float x, float z) { float d = 1e9f; foreach (var k in decks) d = Mathf.Min(d, BoxSd(new Vector2(x, z), k.c, k.e, 5)); return d; }
        bool OnRamp(float x, float z, float m) { var p = new Vector2(x, z); foreach (var r in ramps) { var o = p - r.top; float s = Vector2.Dot(o, r.dir), t = Vector2.Dot(o, new Vector2(-r.dir.y, r.dir.x)); if (s > -m && s < r.len + m && Mathf.Abs(t) < r.w / 2 + m) return true; } return false; }
        /// <summary>True if a spot is on, under or right next to a deck or ramp.</summary>
        public bool OnTier(float x, float z, float m) { return DeckSd(x, z) < m || OnRamp(x, z, m); }

        void Tiers()
        {
            float inner = half - 14, tan = Mathf.Tan(gr.rampSlope * Mathf.Deg2Rad), W = gr.rampWidth; Vector2 start = new Vector2(playerStart.x, playerStart.z); int want = Mathf.Max(0, gr.tierCount + rnd.Next(-1, 2));
            Vector2[] sides = { Vector2.right, Vector2.left, Vector2.up, Vector2.down };
            // try to give a deck n ramps leading off its sides onto lower ground (or onto the deck below, for an upper level)
            List<(Vector2, Vector2, float, float, float, float)> Ramps(Vector2 c, Vector2 e, float h, float baseH, System.Func<Vector2, bool> footOk)
            {
                var got = new List<(Vector2, Vector2, float, float, float, float)>(); int first = rnd.Next(4); float len = (h - baseH) / tan;
                for (int k = 0; k < 4 && got.Count < 3; k++)
                {
                    var dir = sides[(first + k) % 4]; var across = new Vector2(-dir.y, dir.x); float span = Mathf.Abs(Vector2.Dot(e, across)) - W / 2 - 3; if (span < 0) continue;
                    var top = c + dir * Mathf.Abs(Vector2.Dot(e, dir)) + across * ((float)rnd.NextDouble() * 2 - 1) * span; var foot = top + dir * (len + 4);
                    bool ok = footOk(foot) && footOk(top + dir * len * .5f + across * W * .5f) && footOk(top + dir * len * .5f - across * W * .5f); if (ok) got.Add((top, dir, len, W, h, baseH));
                }
                return got;
            }
            for (int tries = 0; tries < (track.Count > 0 ? 500 : 80) && decks.Count < want; tries++)
            {
                var e = new Vector2(14 + (float)rnd.NextDouble() * 11, 14 + (float)rnd.NextDouble() * 11); float h = gr.tierMin + (float)rnd.NextDouble() * (gr.tierMax - gr.tierMin), room = inner - 30;
                var c = new Vector2(((float)rnd.NextDouble() * 2 - 1) * (room - e.x), ((float)rnd.NextDouble() * 2 - 1) * (room - e.y));
                if (BoxSd(Vector2.zero, c, e, 5) < inner * .28f || BoxSd(start, c, e, 5) < 24) continue; // keep the middle and the spawn open
                bool clash = false; foreach (var k in decks) if (BoxSd(c, k.c, k.e + e + Vector2.one * 32, 5) < 0) clash = true; foreach (var q in track) if (BoxSd(new Vector2(q.x, q.z), c, e, 5) < trackHalf + 6) { clash = true; break; } if (clash) continue;
                var rs = Ramps(c, e, h, 0, f => WallDist(f.x, f.y) > 18 && !OnTrack(f.x, f.y, 4) && DeckSd(f.x, f.y) > 6 && BoxSd(f, c, e, 5) > 2); if (rs.Count < 2) continue;
                decks.Add((c, e, h)); ramps.AddRange(rs);
                if (e.x > 19 && e.y > 19 && rnd.NextDouble() < .5f)
                {   // a second level on top, reached by two ramps that land on the deck below
                    var e2 = e * .45f; var c2 = c + new Vector2(((float)rnd.NextDouble() * 2 - 1) * (e.x - e2.x) * .3f, ((float)rnd.NextDouble() * 2 - 1) * (e.y - e2.y) * .3f); float h2 = h + 3.5f;
                    var r2 = Ramps(c2, e2, h2, h, f => BoxSd(f, c, e, 5) < -3 && BoxSd(f, c2, e2, 5) > 2); if (r2.Count >= 2) { decks.Add((c2, e2, h2)); ramps.AddRange(r2); }
                }
            }
            for (int i = 0; i < gn; i++) for (int j = 0; j < gn; j++)
                {
                    var p = new Vector2(-half + i * GCell, -half + j * GCell); float h = gh[i, j];
                    foreach (var k in decks) if (BoxSd(p, k.c, k.e, 5) < 0) h = Mathf.Max(h, k.h);
                    foreach (var r in ramps) { var o = p - r.top; float s = Vector2.Dot(o, r.dir), t = Vector2.Dot(o, new Vector2(-r.dir.y, r.dir.x)); if (s >= -1 && s <= r.len && Mathf.Abs(t) <= r.w / 2) h = Mathf.Max(h, Mathf.Lerp(r.h, r.baseH, Mathf.Clamp01(s / r.len))); }
                    gh[i, j] = h;
                }
        }

        // ---- noise
        float N(float x, float y) { return Mathf.PerlinNoise(x, y); }
        float Fbm(float x, float y) { return N(x, y) * .62f + N(x * 2.1f + 7, y * 2.1f + 1) * .27f + N(x * 4.3f + 3, y * 4.3f + 9) * .11f; }
        float RidgeN(float x, float y) { float v = 0, a = .6f; for (int i = 0; i < 3; i++) { float r = 1 - Mathf.Abs(N(x, y) * 2 - 1); v += r * r * a; x = x * 2.03f + 5.3f; y = y * 2.03f + 1.7f; a *= .45f; } return v / .96f; }

        /// <summary>Distance to the rounded-square wall line, positive inside.</summary>
        float WallDist(float x, float z) { float c = half - CornerR, qx = Mathf.Abs(x) - c, qz = Mathf.Abs(z) - c; float o = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qz, 0)).magnitude, ins = Mathf.Min(Mathf.Max(qx, qz), 0); return -(o + ins - CornerR); }

        /// <summary>Cuts peaks down until no step between neighbouring samples is steeper than the recipe allows. Only ever lowers ground.</summary>
        void SlopeCap(float step)
        {
            float diag = step * 1.4142f;
            for (int pass = 0; pass < 3; pass++)
            {
                for (int i = 0; i < gn; i++) for (int j = 0; j < gn; j++) { float h = gh[i, j]; if (i > 0) h = Mathf.Min(h, gh[i - 1, j] + step); if (j > 0) h = Mathf.Min(h, gh[i, j - 1] + step); if (i > 0 && j > 0) h = Mathf.Min(h, gh[i - 1, j - 1] + diag); if (i > 0 && j < gn - 1) h = Mathf.Min(h, gh[i - 1, j + 1] + diag); gh[i, j] = h; }
                for (int i = gn - 1; i >= 0; i--) for (int j = gn - 1; j >= 0; j--) { float h = gh[i, j]; if (i < gn - 1) h = Mathf.Min(h, gh[i + 1, j] + step); if (j < gn - 1) h = Mathf.Min(h, gh[i, j + 1] + step); if (i < gn - 1 && j < gn - 1) h = Mathf.Min(h, gh[i + 1, j + 1] + diag); if (i < gn - 1 && j > 0) h = Mathf.Min(h, gh[i + 1, j - 1] + diag); gh[i, j] = h; }
            }
        }

        float Raw(float x, float z)
        {
            float fx = Mathf.Clamp((x + half) / GCell, 0, gn - 1.001f), fz = Mathf.Clamp((z + half) / GCell, 0, gn - 1.001f); int i = (int)fx, j = (int)fz; float a = fx - i, b = fz - j;
            return Mathf.Lerp(Mathf.Lerp(gh[i, j], gh[i + 1, j], a), Mathf.Lerp(gh[i, j + 1], gh[i + 1, j + 1], a), b);
        }

        /// <summary>Ground height at a spot, with every flattened pad applied. Zero on a flat arena.</summary>
        public float Ground(float x, float z)
        {
            if (gh == null) return 0; float h = Raw(x, z);
            foreach (var p in pads) { float d = Vector2.Distance(p.c, new Vector2(x, z)), w = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(p.r, p.r + p.b, d)); if (w > 0) h = Mathf.Lerp(h, p.h, w); }
            return Mathf.Max(0, h);
        }
        float PadWeight(float x, float z) { float w = 0; foreach (var p in pads) { float d = Vector2.Distance(p.c, new Vector2(x, z)); w = Mathf.Max(w, 1 - Mathf.InverseLerp(p.r, p.r + p.b, d)); } return w; }

        /// <summary>Flattens a round spot (radius r, blended over b metres) and returns its height. Pass at to force a height, e.g. 0 for things built at floor level.</summary>
        float Pad(float x, float z, float r, float b, float at = -1)
        {
            if (gh == null) return 0; if (at < 0 && OnTrack(x, z, r + b + 3)) at = 0; /* beside the track everything stands at floor level */ float h = at >= 0 ? at : Ground(x, z); pads.Add((new Vector2(x, z), r, b, h)); return h;
        }

        /// <summary>Most module picks may become one of the hand-made set pieces for this map type.</summary>
        int MaybePiece(int m)
        {
            if (gr == null || pieces == null || pieces.Count == 0 || rnd.NextDouble() >= gr.setPieces) return m;
            float total = 0; foreach (var p in pieces) total += p.weight; float x = (float)rnd.NextDouble() * total; for (int i = 0; i < pieces.Count; i++) { x -= pieces[i].weight; if (x <= 0) return 100 + i; } return 100 + pieces.Count - 1;
        }

        void PlacePiece(int i, float x, float z, float yaw)
        {
            var p = pieces[i]; float by = Pad(x, z, p.radius, p.blend); var go = Instantiate(p.gameObject, transform); go.name = "SetPiece " + p.name;
            go.transform.localPosition = new Vector3(x, by, z); go.transform.localRotation = Quaternion.Euler(0, p.spin ? yaw : 0, 0); SetPiecesPlaced++;
            if (Scene3D.On) { foreach (var d in go.GetComponentsInChildren<Destructible>()) Scene3D.Reskin(d); Redress(go.transform); } foreach (var d in go.GetComponentsInChildren<Destructible>()) if (!d.target && !d.depot && !d.GetComponent<Rigidbody>()) Loose(d.gameObject, d.explosive ? 60 : 45, d.explosive ? PropKind.Can : PropKind.Box);
            foreach (var t in go.GetComponentsInChildren<Transform>()) if (t.name.StartsWith("Pickup") && WallDist(t.position.x, t.position.z) > 8) P(t.name.Contains("Health") ? PickupKind.Health : t.name.Contains("Turbo") ? PickupKind.Turbo : PickupKind.Weapon, t.position.x, t.position.z, (WeaponId)rnd.Next(6));
        }

        /// <summary>Junk, crates and barrels clustered where a second noise is high, on ground that isn't too steep.</summary>
        void Scatter()
        {
            if (gr == null || gr.scatter <= 0) return; float ox = rnd.Next(5000) * .31f, oz = rnd.Next(5000) * .29f;
            for (float x = -half + 22; x < half - 22; x += 9) for (float z = -half + 22; z < half - 22; z += 9)
                {
                    float px = x + (float)rnd.NextDouble() * 6 - 3, pz = z + (float)rnd.NextDouble() * 6 - 3; double roll = rnd.NextDouble(); int kind = rnd.Next(10);
                    if (decks.Count > 0 && (OnRamp(px, pz, 3) || DeckSd(px, pz) > -5 && DeckSd(px, pz) < 6)) continue;
                    if (WallDist(px, pz) < 22 || OnTrack(px, pz, 3) || (new Vector3(px, 0, pz) - playerStart).magnitude < 20 || PadWeight(px, pz) > .02f) continue;
                    if (Mathf.PerlinNoise(px * .028f + ox, pz * .028f + oz) < 1 - gr.scatter * .55f || roll > .6f) continue;
                    float y = Ground(px, pz), sl = Mathf.Max(Mathf.Abs(Ground(px + 1.5f, pz) - Ground(px - 1.5f, pz)), Mathf.Abs(Ground(px, pz + 1.5f) - Ground(px, pz - 1.5f))) / 3; if (sl > .32f) continue;
                    y -= .08f; ScatterPlaced++;
                    if (kind < 5) Crate(px, pz, y); else if (kind < 8) Junk(rnd.Next(6), px, y, pz, new Vector3(0, rnd.Next(360), 0)); else Barrels(px, pz, 2, y);
                }
        }

        /// <summary>Builds the hill mesh over the flat floor. Only where the ground rises, so floor markings show everywhere else.</summary>
        void BuildGround()
        {
            if (gh == null) return; var hgt = new float[gn, gn]; for (int i = 0; i < gn; i++) for (int j = 0; j < gn; j++) { hgt[i, j] = Ground(-half + i * GCell, -half + j * GCell); HillTop = Mathf.Max(HillTop, hgt[i, j]); }
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>(); var idx = new int[gn, gn];
            for (int i = 0; i < gn; i++) for (int j = 0; j < gn; j++) { idx[i, j] = v.Count; float x = -half + i * GCell, z = -half + j * GCell; v.Add(new Vector3(x, hgt[i, j], z)); uv.Add(new Vector2(x, z) / 4); }
            const float up = .02f; void T(int a, int b, int c) { if (v[a].y > up || v[b].y > up || v[c].y > up) { tri.Add(a); tri.Add(b); tri.Add(c); } }
            for (int i = 0; i < gn - 1; i++) for (int j = 0; j < gn - 1; j++) { T(idx[i, j], idx[i, j + 1], idx[i + 1, j + 1]); T(idx[i, j], idx[i + 1, j + 1], idx[i + 1, j]); }
            if (tri.Count == 0) return; var mesh = new Mesh { name = "Hills", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var g = Geo.Obj("Hills", mesh, ground, transform, Vector3.zero, Quaternion.identity); g.AddComponent<MeshCollider>().sharedMesh = mesh;
        }
    }
}
