using System.Collections.Generic;
using UnityEngine;

namespace SlagBowl
{
    /// <summary>
    /// Oil or sludge bursting out of a spout at the back of the car. The stream is a chain of rings of liquid: each leaves the spout with the car's own speed, falls, and splashes where it lands,
    /// so the stream bends when the car swerves. It surges, throws drops, and sputters when the tank runs low.
    /// </summary>
    public class Gush : MonoBehaviour
    {
        class Ring { public Vector3 p, v; public float age, power, seed, at, floor; public bool first; }
        class Bead { public Vector3 p, v; public float size, age, life, floor; public bool flat; }
        const float Gravity = 17, High = .82f, Every = .024f; const int Sides = 16, MaxBeads = 260, Strands = 3, Smooth = 3, Round = 9; static readonly float[] Thick = { 1, .5f, .42f };
        /// <summary>Metres behind the spout, and seconds after leaving it, that the stream lands.</summary>
        public const float Reach = 2.5f, Fall = .4f;

        Vehicle owner; Transform spout; float power, kick, clock, emit, bead, mist; bool on, cut = true; float tank; Vector3 mouthWas; AudioSource roar; int kind;
        readonly List<Ring>[] strands = { new List<Ring>(), new List<Ring>(), new List<Ring>() }; readonly List<Bead> beads = new List<Bead>(); Mesh mesh; MeshRenderer rend;
        readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Vector2> u = new List<Vector2>(); readonly List<int> t = new List<int>();

        public static Gush Create(Vehicle o, Transform parent)
        {
            var g = new GameObject("Gush").AddComponent<Gush>(); g.transform.SetParent(parent, false); g.owner = o; g.mesh = new Mesh { name = "Gush" }; g.mesh.MarkDynamic(); g.gameObject.AddComponent<MeshFilter>().sharedMesh = g.mesh; g.rend = g.gameObject.AddComponent<MeshRenderer>(); g.rend.enabled = false; g.Fit(); g.mouthWas = g.Mouth; return g;
        }
        /// <summary>The spout: a stubby steel pipe with a rusty collar and a green valve wheel, bolted to the rear.</summary>
        void Fit()
        {
            spout = new GameObject("Spout").transform; spout.SetParent(owner.transform, false); spout.localPosition = new Vector3(0, High, owner.rig.bounds.min.z); var back = Quaternion.Euler(-90, 0, 0); Material steel = Assets.Flat(0x5E656C, 0, .55f), rust = Assets.Flat(0x7A4526, 0, .2f), green = Assets.Flat(0x4FA51E, 0, .4f), dark = Assets.Flat(0x0B0C0D);
            Geo.Obj("Pipe", Geo.Cylinder(.17f, .62f, 20), steel, spout, new Vector3(0, 0, .16f), back); Geo.Obj("Collar", Geo.Cylinder(.25f, .09f, 20), rust, spout, new Vector3(0, 0, .06f), back); Geo.Obj("Lip", Geo.Cylinder(.215f, .07f, 20), rust, spout, new Vector3(0, 0, -.12f), back); Geo.Obj("Hole", Geo.Cylinder(.145f, .02f, 20), dark, spout, new Vector3(0, 0, -.152f), back);
            Geo.Obj("Stem", Geo.Cylinder(.035f, .22f, 10), steel, spout, new Vector3(0, .22f, .02f), Quaternion.identity); Geo.Obj("Valve", Geo.Cylinder(.13f, .035f, 16), green, spout, new Vector3(0, .33f, .02f), Quaternion.identity);
        }
        Vector3 Mouth { get { return spout ? spout.TransformPoint(0, 0, -.14f) : transform.position; } }
        public void Flow(bool open, float left, int what) { if (open && !on) { kick = 1; AudioMan.Play("gush_start", Mouth, .7f, Random.Range(.94f, 1.06f), 60); } on = open; tank = left; kind = what; }
        void OnDestroy() { if (spout) Destroy(spout.gameObject); if (mesh) Destroy(mesh); }

        void LateUpdate()
        {
            float dt = Time.deltaTime; if (dt <= 0) return; if (!owner) on = false; clock += dt; kick = Mathf.MoveTowards(kick, 0, dt * 2.6f); power = Mathf.MoveTowards(power, on ? 1 : 0, dt * (on ? 9 : 6));
            float surge = power * (.86f + .14f * Mathf.Sin(clock * 19) + .5f * (Mathf.PerlinNoise(clock * 5, 3) - .5f)) + kick * .55f * power; if (on && tank < .16f && Mathf.PerlinNoise(clock * 9, 8) < .47f) surge *= .12f; /* spits air when nearly empty */
            if (spout) spout.localScale = new Vector3(1 + .07f * surge * Mathf.Sin(clock * 31), 1 + .07f * surge * Mathf.Cos(clock * 27), 1);
            Pump(dt, surge); Drops(dt); if (strands[0].Count + strands[1].Count + strands[2].Count == 0 && beads.Count == 0 && power <= 0) { if (rend.enabled) { rend.enabled = false; mesh.Clear(); } } else Build();
            if (!roar) { if (power <= 0 || !spout) return; roar = AudioMan.Loop(spout.gameObject, "gush", 65); } roar.volume = Mathf.MoveTowards(roar.volume, on ? .35f + .3f * Mathf.Clamp01(surge) : 0, dt * 4); roar.pitch = .9f + .16f * surge;
        }

        void Pump(float dt, float surge)
        {
            var mouth = Mouth; if (owner && surge > .15f)
            {
                var body = owner.car.Body; var from = body.GetPointVelocity(mouth); Vector3 back = -owner.transform.forward, up = owner.transform.up; float floor = Floor(mouth + back * Reach); emit += dt;
                while (emit >= Every)
                {
                    emit -= Every; float late = emit; var p = Vector3.Lerp(mouth, mouthWas, late / dt); float c = clock - late;
                    for (int k = 0; k < Strands; k++)
                    {   // the thinner strands weave from side to side round the thick one
                        float weave = k == 0 ? .35f * Mathf.Sin(c * 6) : (k == 1 ? 1 : -1) * (.75f + 1.5f * Mathf.PerlinNoise(c * 3.1f, k * 9)), jump = k == 0 ? 0 : 1.7f * Mathf.PerlinNoise(c * 4.3f, k * 17) - .2f; var out_ = from + back * (4.6f + 1.9f * surge + jump * .5f) + up * (.7f + .9f * surge + jump) + owner.transform.right * weave;
                        strands[k].Add(new Ring { p = p + out_ * late, v = out_, age = late, power = Mathf.Min(1.5f, surge) * Thick[k], seed = c * 5 + k * 31, at = c + k * 3, floor = floor, first = cut });
                    }
                    cut = false;
                }
                bead += dt * (55 + 130 * kick) * surge; while (bead > 1) { bead--; Throw(mouth, from + back * Random.Range(3f, 9.5f) + up * Random.Range(-.2f, 3.4f) + owner.transform.right * Random.Range(-2.1f, 2.1f), Random.Range(.02f, .075f), floor); }
            }
            else { cut = true; emit = 0; }
            mouthWas = mouth;
            foreach (var rings in strands)
            {
            for (int i = 0; i < rings.Count; i++)
            {
                var r = rings[i]; bool air = r.p.y > r.floor; r.age += dt; r.v.y -= Gravity * dt; r.p += r.v * dt; if (!air || r.p.y > r.floor) continue; r.p.y = r.floor - .06f; Splash(r);
            }
            /* the landed end stays one ring deep, so the stream always reaches the ground */ while (rings.Count > 0 && rings[0].p.y <= rings[0].floor && (rings.Count == 1 || rings[1].p.y <= rings[1].floor || rings[1].first)) rings.RemoveAt(0); if (rings.Count > 0 && rings[0].age > 1.6f) rings.RemoveAt(0);
            }
        }
        static float Floor(Vector3 p) { return Physics.Raycast(p + Vector3.up * .6f, Vector3.down, out var h, 14, Layers.World, QueryTriggerInteraction.Ignore) ? h.point.y : p.y - 6; }
        void Splash(Ring r)
        {
            var at = r.p + Vector3.up * .08f; var on_ = new Vector3(r.v.x, 0, r.v.z) * .55f; int many = Perf.Low ? 1 : r.power > .6f ? 4 : 2; for (int i = 0; i < many; i++) { var c = Random.insideUnitCircle.normalized * Random.Range(.9f, 3.4f); Throw(at + new Vector3(c.x, 0, c.y) * .14f, on_ + new Vector3(c.x, Random.Range(1.6f, 5.2f) * (.5f + .5f * r.power), c.y), (Random.value < .2f ? Random.Range(.1f, .17f) : Random.Range(.03f, .09f)) * (.7f + .4f * r.power), r.floor); }
            mist -= Every; if (mist > 0) return; mist = .07f; if (kind > 0) FX.Fume(at + Vector3.up * .2f, Random.Range(.7f, 1.3f), .2f, on_ + Vector3.up * 1.2f, .7f); else FX.Smoke(at + Vector3.up * .15f, Random.Range(.5f, 1), .05f, .2f, on_ + Vector3.up * 1.1f, .45f);
        }
        void Throw(Vector3 p, Vector3 v0, float size, float floor) { if (beads.Count < (Perf.Low ? 50 : MaxBeads)) beads.Add(new Bead { p = p, v = v0, size = size, floor = floor, life = 1.4f }); }
        void Drops(float dt)
        {
            for (int i = beads.Count - 1; i >= 0; i--)
            {
                var b = beads[i]; b.age += dt; if (b.age > b.life) { beads[i] = beads[beads.Count - 1]; beads.RemoveAt(beads.Count - 1); continue; } if (b.flat) continue; b.v.y -= Gravity * .8f * dt; b.p += b.v * dt; if (b.p.y <= b.floor + .02f && b.v.y < 0) { b.flat = true; b.p.y = b.floor + .03f; b.age = 0; b.life = Random.Range(.7f, 1.6f); }
            }
        }

        // ---------------------------------------------------------------- looks
        void Build()
        {
            var m = Slick.Wet(kind); if (rend.sharedMaterial != m) rend.sharedMaterial = m; rend.enabled = true; v.Clear(); n.Clear(); u.Clear(); t.Clear();
            foreach (var rings in strands)
            {
                int from = 0; for (int i = 1; i <= rings.Count; i++) if (i == rings.Count || rings[i].first) { Stream(rings, from, i, i == rings.Count && !cut && spout); from = i; }
            }
            foreach (var b in beads) Ball(b); mesh.Clear(); mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, u); mesh.SetTriangles(t, 0); mesh.RecalculateBounds();
        }
        /// <summary>One unbroken stretch of a strand, rings a to b, as a smooth lumpy tube. Its newest end stays on the spout while it flows (fed).</summary>
        void Stream(List<Ring> rings, int a, int b, bool fed)
        {
            int count = b - a + (fed ? 1 : 0), first = v.Count, rows = 0; if (count < 2) return; float thick = rings[b - 1].power; var mouth = fed ? Mouth : Vector3.zero; bool landed = rings[a].p.y <= rings[a].floor;
            Vector3 At(int i) { i = Mathf.Clamp(i, 0, count - 1); return i >= b - a ? mouth : rings[a + i].p; }
            for (int i = 0; i < count - 1; i++) for (int k = 0; k < Smooth || i == count - 2 && k == Smooth; k++)
            {
                float f = k / (float)Smooth, z = i + f; Vector3 p0 = At(i - 1), p1 = At(i), p2 = At(i + 1), p3 = At(i + 2), p = .5f * (2 * p1 + (p2 - p0) * f + (2 * p0 - 5 * p1 + 4 * p2 - p3) * f * f + (3 * p1 - p0 - 3 * p2 + p3) * f * f * f), way = p2 - p1; if (i > 0 && f < .5f) way = Vector3.Lerp(p2 - p0, way, f * 2); way = way.sqrMagnitude < 1e-6f ? Vector3.up : way.normalized;
                var r = rings[a + i]; bool tip = a + i + 1 >= b; float age = Mathf.Lerp(r.age, tip ? 0 : rings[a + i + 1].age, f), power = Mathf.Lerp(r.power, tip ? thick : rings[a + i + 1].power, f), seed = Mathf.Lerp(r.seed, tip ? r.seed + .12f : rings[a + i + 1].seed, f), at = Mathf.Lerp(r.at, tip ? r.at + Every : rings[a + i + 1].at, f);
                float w = Mathf.Clamp01(age / Fall), ends = landed ? 1 : Mathf.Sqrt(Mathf.Clamp01(z / 4 + .02f)); if (!fed) ends *= Mathf.Sqrt(Mathf.Clamp01((count - 1 - z) / 4 + .02f)); float wide = Mathf.Lerp(.14f, .5f, w) * Mathf.Sqrt(power) * ends, tall = Mathf.Lerp(.14f, .17f, w) * Mathf.Sqrt(power) * ends, lumps = .12f + .5f * w;
                var side = Vector3.Cross(Vector3.up, way); side = side.sqrMagnitude < .01f ? Vector3.right : side.normalized; var up = Vector3.Cross(way, side); rows++;
                for (int j = 0; j <= Sides; j++) { float g = (j % Sides) * Mathf.PI * 2 / Sides, c = Mathf.Cos(g), s = Mathf.Sin(g), bulge = 1 + lumps * (Mathf.PerlinNoise(c * .9f + 5 + seed * 1.1f, s * .9f + seed * .6f) - .5f) * 2 + lumps * .22f * Mathf.Sin(g * 3 + seed * 5); v.Add(p + side * c * wide * bulge + up * s * tall * bulge); u.Add(new Vector2(.5f + .42f * c, at * .5f)); }
            }
            const int N = Sides + 1; for (int i = 0; i < rows; i++) for (int j = 0; j < N; j++)
            {   // lit by the lumps it really has
                int up = Mathf.Min(rows - 1, i + 1) * N, dn = Mathf.Max(0, i - 1) * N, l = (j + Sides - 1) % Sides, r = (j + 1) % Sides; var q = Vector3.Cross(v[first + up + j] - v[first + dn + j], v[first + i * N + r] - v[first + i * N + l]); n.Add(q.sqrMagnitude > 1e-12f ? q.normalized : Vector3.up);
            }
            for (int i = 1; i < rows; i++) for (int j = 0; j < Sides; j++) { int o = first + i * N + j, q = o - N; t.Add(q); t.Add(q + 1); t.Add(o); t.Add(o); t.Add(q + 1); t.Add(o + 1); }
        }
        /// <summary>A drop: stretched along its flight, flat once it has landed.</summary>
        void Ball(Bead b)
        {
            float left = b.flat ? Mathf.Clamp01((b.life - b.age) / .5f) : 1, s = b.size * left; if (s < .004f) return; Vector3 way = b.flat ? Vector3.up : b.v.sqrMagnitude > .01f ? b.v.normalized : Vector3.up, side = Vector3.Cross(way, Mathf.Abs(way.y) > .9f ? Vector3.right : Vector3.up).normalized, up = Vector3.Cross(way, side);
            float lon = b.flat ? s * .3f : s * (1 + Mathf.Min(1.6f, b.v.magnitude * .12f)), wide = b.flat ? s * 1.9f : s; int o = v.Count; var uv = new Vector2(.5f + b.size * 2, b.floor + b.size * 9); v.Add(b.p + way * lon); n.Add(way); u.Add(uv); v.Add(b.p - way * lon); n.Add(-way); u.Add(uv);
            for (int r = 0; r < 2; r++) for (int i = 0; i < Round; i++) { float a = (i + r * .5f) * Mathf.PI * 2 / Round, h = r == 0 ? .5f : -.5f; var d = (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * .87f; v.Add(b.p + d * wide + way * h * lon); n.Add((d + way * h).normalized); u.Add(uv); }
            for (int i = 0; i < Round; i++) { int j = (i + 1) % Round, a = o + 2 + i, c = o + 2 + j, d = a + Round, e = c + Round; t.Add(o); t.Add(a); t.Add(c); t.Add(a); t.Add(d); t.Add(c); t.Add(c); t.Add(d); t.Add(e); t.Add(o + 1); t.Add(e); t.Add(d); }
        }
    }
}
