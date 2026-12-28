using System.Collections.Generic;
using UnityEngine;

namespace SlagBowl
{
    /// <summary>Torch flames out of a car's exhaust pipes while it boosts. They are parts of the car, so they can never trail behind or point the wrong way.</summary>
    public class Exhaust
    {
        static Mesh mesh; static readonly int Power = Shader.PropertyToID("_Power"), Seed = Shader.PropertyToID("_Seed"), Gain = Shader.PropertyToID("_Gain"), Tint = Shader.PropertyToID("_Tint");
        readonly VehicleRig rig; readonly bool lit; Transform[] jets; MeshRenderer[] skins; Light glow; float amount, clock; Color tint = Color.clear; readonly MaterialPropertyBlock look = new MaterialPropertyBlock();
        public Exhaust(VehicleRig r, bool light) { rig = r; lit = light; }

        /// <summary>Finds the pipes on a car body, and bolts a pair on under the rear bumper when the model has none.</summary>
        public static void Pipes(VehicleRig rig, string name, int kit)
        {
            var b = rig.bounds;
            for (int s = -1; s <= 1; s += 2)
            {
                if (kit >= 0) { rig.pipes.Add((new Vector3(s * .63f, .495f, -2.25f), Vector3.back)); continue; } /* modelled into every Deadlock body */
                if (name == "SKIPJACK" && rig.modelled) { rig.pipes.Add((new Vector3(s * .3f, 1.5f, -2.1f), new Vector3(s * .1f, .8f, -.3f).normalized)); continue; }
                if (name == "SKIPJACK") { rig.pipes.Add((new Vector3(s * .5f, 1.75f, -2.05f), new Vector3(s * .15f, .65f, -.2f).normalized)); continue; } /* its tall chrome stacks */
                var p = new Vector3(s * b.extents.x * .5f, b.min.y + .1f, b.min.z - .07f); rig.pipes.Add((p, Vector3.back)); if (rig.modelled) continue;
                Geo.Obj("Exhaust", Geo.Cylinder(.095f, .5f, 10), Assets.Surface("", new Color(.3f, .32f, .35f), .6f, .8f), rig.body, p + Vector3.forward * .24f, Quaternion.Euler(90, 0, 0)); Geo.Obj("Exhaust bore", Geo.Cylinder(.066f, .02f, 10), Assets.Flat(0x050506), rig.body, p + Vector3.back * .012f, Quaternion.Euler(90, 0, 0));
            }
        }

        /// <summary>Call every frame. The flame punches out fast and sucks back in when the boost ends.</summary>
        public void Set(bool on, float dt)
        {
            amount = Mathf.MoveTowards(amount, on ? 1 : 0, dt * (on ? 10 : 7)); if (amount <= 0) { if (jets != null && jets.Length > 0 && jets[0] && jets[0].gameObject.activeSelf) Off(); return; }
            if (jets == null) Build(); clock += dt;
            for (int i = 0; i < jets.Length; i++)
            {
                if (!jets[i]) continue; jets[i].gameObject.SetActive(true); float f = .86f + .28f * Mathf.PerlinNoise(clock * 19, i * 7.3f), kick = 1 + .35f * Mathf.Exp(-clock * 7);
                jets[i].localScale = new Vector3(.25f, .25f, 2.7f * f * kick) * Mathf.Lerp(.35f, 1, amount); look.SetFloat(Power, amount); look.SetFloat(Seed, i * 3.7f + 1); look.SetColor(Tint, tint); look.SetFloat(Gain, FX.Night ? .75f : 1.25f); skins[i].SetPropertyBlock(look);
            }
            if (glow) { glow.enabled = true; glow.intensity = (FX.Night ? 5 : 2.5f) * amount * (.8f + .4f * Mathf.PerlinNoise(clock * 21, 3)); }
        }
        public void Off() { amount = clock = 0; if (jets != null) foreach (var j in jets) if (j) j.gameObject.SetActive(false); if (glow) glow.enabled = false; }

        void Build()
        {
            var fl = rig.flame > 0 ? Loot.Find(LootKind.Flame, rig.flame) : null; if (fl != null) { tint = fl.tint; tint.a = 1; } if (!mesh) mesh = Cone(); jets = new Transform[rig.pipes.Count]; skins = new MeshRenderer[jets.Length]; var mid = Vector3.zero;
            for (int i = 0; i < jets.Length; i++) { var g = Geo.Obj("Jet", mesh, Assets.Jet(), rig.body, rig.pipes[i].p, Quaternion.LookRotation(rig.pipes[i].dir, Mathf.Abs(rig.pipes[i].dir.y) > .9f ? Vector3.forward : Vector3.up)); jets[i] = g.transform; skins[i] = g.GetComponent<MeshRenderer>(); skins[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; skins[i].receiveShadows = false; mid += rig.pipes[i].p + rig.pipes[i].dir * 1.7f; }
            if (lit && jets.Length > 0) { glow = new GameObject("Jet light").AddComponent<Light>(); glow.transform.SetParent(rig.body, false); glow.transform.localPosition = mid / jets.Length + Vector3.up * .45f; glow.type = LightType.Point; glow.range = 9; glow.color = tint.a > 0 ? Color.Lerp(tint, Color.white, .25f) : new Color(.45f, .62f, 1); glow.shadows = LightShadows.None; }
        }

        /// <summary>Two closed cones along +Z, one unit long: the wide sheath, and the short hot core inside it.</summary>
        static Mesh Cone()
        {
            const int A = 14, B = 10; var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int k = 0; k < 2; k++)
            {
                float len = k == 0 ? 1 : .5f, wide = k == 0 ? 1 : .46f; int o = v.Count;
                for (int b = 0; b <= B; b++) { float y = b / (float)B, r = wide * Mathf.Lerp(.62f, 1, Mathf.SmoothStep(0, 1, y / .22f)) * Mathf.Pow(1 - y, .8f) * 1.15f; for (int a = 0; a <= A; a++) { float g = a * Mathf.PI * 2 / A; var d = new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0); v.Add(d * r + Vector3.forward * y * len); n.Add(d); uv.Add(new Vector2(k, y)); } }
                for (int b = 0; b < B; b++) for (int a = 0; a < A; a++) { int i = o + b * (A + 1) + a; t.AddRange(new[] { i, i + 1, i + A + 2, i, i + A + 2, i + A + 1 }); }
            }
            var m = new Mesh { name = "Jet" }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.bounds = new Bounds(Vector3.forward * .5f, new Vector3(3, 3, 1.4f)); return m;
        }
    }
}
