using System.Collections.Generic;
using UnityEngine;

namespace SlagBowl
{
    /// <summary>The drift track: a closed loop of dark tarmac with painted kerbs through every generated fight arena, made of sweepers and S-bends wide enough to hold a slide.
    /// It is laid first and everything else keeps off it: hills flatten to floor level, and modules, zones, decks, lamps, the crane, vents and depots stay outside its edges.</summary>
    public partial class Arena
    {
        /// <summary>Centre line of the loop, about 4 m apart, last point joins the first. Empty when this arena has no track.</summary>
        [System.NonSerialized] public readonly List<Vector3> track = new List<Vector3>();
        /// <summary>Scrap the player has already found in boxes this fight.</summary>
        [System.NonSerialized] public int boxScrap;
        float trackHalf;

        /// <summary>Metres from the track's centre line, or a huge number without a track.</summary>
        public float TrackDist(float x, float z)
        {
            if (track.Count == 0) return 1e9f; float best = 1e18f; var a = track[track.Count - 1];
            foreach (var b in track) { float ex = b.x - a.x, ez = b.z - a.z, px = x - a.x, pz = z - a.z, t = Mathf.Clamp01((px * ex + pz * ez) / (ex * ex + ez * ez)); px -= ex * t; pz -= ez * t; best = Mathf.Min(best, px * px + pz * pz); a = b; }
            return Mathf.Sqrt(best);
        }
        /// <summary>True on the track or within m metres of its edge.</summary>
        public bool OnTrack(float x, float z, float m = 0) { return track.Count > 0 && TrackDist(x, z) < trackHalf + m; }

        void TrackSetup()
        {
            track.Clear(); trackHalf = GameTuning.I.trackWidth * .5f; if (trackHalf < 3 || id > 2 || half < 120) return; var r = new System.Random(seed * 53 + id * 17 + 11); float F(float a, float b) { return a + (float)r.NextDouble() * (b - a); }
            for (int tries = 0; tries < 250; tries++)
            {
                float R = half * F(.58f, .64f), a2 = half * F(.05f, .13f), a3 = half * F(.05f, .11f), a4 = half * F(.02f, .06f), p2 = F(0, 6.28f), p3 = F(0, 6.28f), p4 = F(0, 6.28f); var raw = new List<Vector3>();
                for (int i = 0; i < 720; i++) { float t = i / 720f * 6.28318f, d = R + a2 * Mathf.Cos(2 * t + p2) + a3 * Mathf.Cos(3 * t + p3) + a4 * Mathf.Cos(4 * t + p4); raw.Add(new Vector3(Mathf.Sin(t) * d, 0, Mathf.Cos(t) * d)); }
                float len = 0; for (int i = 0; i < 720; i++) len += Vector3.Distance(raw[i], raw[(i + 1) % 720]); int n = Mathf.RoundToInt(len / 4); track.Clear(); float run = 0, step = len / n;
                for (int i = 0; i < 720 && track.Count < n; i++) { var q = raw[(i + 1) % 720]; float l = Vector3.Distance(raw[i], q); while (track.Count < n && track.Count * step <= run + l) track.Add(Vector3.Lerp(raw[i], q, (track.Count * step - run) / l)); run += l; }
                bool ok = TrackDist(playerStart.x, playerStart.z) > trackHalf + 12; float tight = 1e9f; for (int i = 0; i < track.Count && ok; i++) { ok = WallDist(track[i].x, track[i].z) > trackHalf + 14; tight = Mathf.Min(tight, Radius(i)); }
                if (ok && tight > 27 && (tight < 40 || tries > 180)) return; /* at least one bend to really slide through */
            }
            track.Clear();
        }
        Vector3 At(int i) { int n = track.Count; return track[(i % n + n) % n]; }
        Vector3 Way(int i) { return (At(i + 1) - At(i - 1)).normalized; }
        /// <summary>How tight the bend is at a point: the radius of its circle in metres.</summary>
        float Radius(int i) { float a = Vector3.Angle(At(i) - At(i - 3), At(i + 3) - At(i)) * Mathf.Deg2Rad; return a < .001f ? 1e4f : Vector3.Distance(At(i), At(i + 3)) / a; }

        /// <summary>Presses the hills down to floor level along the track, with soft shoulders.</summary>
        void TrackFlatten() { if (track.Count == 0) return; for (int i = 0; i < gn; i++) for (int j = 0; j < gn; j++) if (gh[i, j] > 0) gh[i, j] *= Mathf.SmoothStep(0, 1, Mathf.InverseLerp(trackHalf + 3, trackHalf + 24, TrackDist(-half + i * GCell, -half + j * GCell))); }

        void BuildTrack()
        {
            if (track.Count == 0) return; int n = track.Count; int tar = District.Hex(Color.Lerp(asphalt.GetColor("_BaseColor"), new Color(.09f, .1f, .12f), .6f)); var road = Assets.Flat(tar, 0, rig.wet ? .3f : .12f);
            // the road itself has a collider, so tires, skid marks and oil all sit on top of it
            var g = Strip("Track", 0, trackHalf * 2, .05f, road, 0, n); g.AddComponent<MeshCollider>().sharedMesh = g.GetComponent<MeshFilter>().sharedMesh;
            var worn = Assets.Flat(District.Shade(tar, .72f)); var r = new System.Random(seed * 7 + 3); for (int i = 0; i < n; i += 9 + r.Next(9)) if (Radius(i) < 90) { float off = ((float)r.NextDouble() - .5f) * trackHalf; int l = 5 + r.Next(8); Strip("Rubber", off - .9f, .45f, .066f, worn, i, l); Strip("Rubber", off + .9f, .45f, .066f, worn, i, l); }
            for (int i = 0; i < n; i++)
            {
                Vector3 a = At(i), b = At(i + 1), f = (b - a).normalized, mid = (a + b) / 2; var q = Quaternion.LookRotation(f); var side = q * Vector3.right; float turn = Vector3.SignedAngle(Way(i), Way(i + 1), Vector3.up);
                foreach (int s in new[] { -1, 1 })
                {   // red and white kerbs, wider on the inside of a bend
                    float w = Mathf.Abs(turn) > 1.2f && turn * s > 0 ? 1.5f : .8f, l = Vector3.Distance(a, b) * (1 + turn * -s * Mathf.Deg2Rad * trackHalf / 4) / 2;
                    for (int k = 0; k < 2; k++) art.Piece(mid + side * s * (trackHalf - w / 2) + f * (k - .5f) * l + Vector3.up * .07f, new Vector3(w, .05f, l), q, k == 0 ? 0xD23A2A : 0xEDE9DC, 1);
                    if (i % 4 == 0) art.Piece(mid + side * s * (trackHalf + .35f) + Vector3.up * .08f, new Vector3(.22f, .14f, .7f), q, District.Amber, 1, rig.glow * .8f);
                }
                if (i % 12 == 6) for (int k = -1; k <= 1; k += 2) art.Piece(mid + side * k * .8f + Vector3.up * .058f, new Vector3(.45f, .03f, 2.6f), q * Quaternion.Euler(0, -k * 38, 0), District.Amber, 1);
            }
            // a chequered line where the loop comes closest to the start of the fight
            int first = 0; float bd = 1e9f; for (int i = 0; i < n; i++) { float d = (track[i] - playerStart).sqrMagnitude; if (d < bd) { bd = d; first = i; } } var lq = Quaternion.LookRotation(Way(first)); int cells = Mathf.FloorToInt((trackHalf * 2 - 3) / 1.1f);
            for (int x = 0; x < cells; x++) for (int z = 0; z < 3; z++) art.Piece(At(first) + lq * new Vector3((x - (cells - 1) / 2f) * 1.1f, .062f, (z - 1) * 1.1f), new Vector3(1.1f, .03f, 1.1f), lq, (x + z) % 2 == 0 ? 0xEDE9DC : 0x15181C, 1);
        }
        /// <summary>A flat ribbon that follows the track, off metres to the right of the centre line.</summary>
        GameObject Strip(string name, float off, float width, float y, Material m, int from, int count)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>(); var nn = new List<Vector3>();
            for (int i = 0; i <= count; i++) { var p = At(from + i) + Vector3.up * y; var s = Vector3.Cross(Vector3.up, Way(from + i)); for (int k = -1; k <= 1; k += 2) { var c = p + s * (off + k * width / 2); v.Add(c); uv.Add(new Vector2(c.x, c.z) / 4); nn.Add(Vector3.up); } if (i > 0) { int o = i * 2; tri.AddRange(new[] { o - 2, o, o - 1, o - 1, o, o + 1 }); } }
            var mesh = new Mesh { name = name }; mesh.SetVertices(v); mesh.SetNormals(nn); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0); mesh.RecalculateBounds(); return Geo.Obj(name, mesh, m, transform, Vector3.zero, Quaternion.identity);
        }
    }
}
