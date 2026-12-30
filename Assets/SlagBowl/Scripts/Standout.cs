using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace SlagBowl
{
    /// <summary>
    /// Keeps cars readable in a crowded fight without touching the explosions: a thin outline drawn over smoke and fire. The boss always has one,
    /// your own car gets one while it is thrown about or hidden by a blast, and rivals get one while a blast hides them. Never through walls.
    /// It only draws: nothing here aims a gun.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class Standout : MonoBehaviour
    {
        public static Standout I; public static readonly Color Boss = new Color(1, .3f, .9f), Me = new Color(.37f, .88f, 1), Foe = new Color(1, .84f, .78f);
        class Look { public readonly List<(MeshRenderer r, Mesh m)> parts = new List<(MeshRenderer, Mesh)>(); public readonly MaterialPropertyBlock block = new MaterialPropertyBlock(); public float k, rescan; }
        readonly Dictionary<Vehicle, Look> looks = new Dictionary<Vehicle, Look>(); readonly List<Vehicle> gone = new List<Vehicle>(); Material mat;
        struct Cloud { public Vector3 p; public float r, born; } static readonly List<Cloud> clouds = new List<Cloud>(); const float Hang = 3.2f;

        public static void Create() { if (!I) I = new GameObject("Standout").AddComponent<Standout>(); }

        /// <summary>A blast big enough to hide a car went off here. Its smoke hangs for about three seconds.</summary>
        public static void Boom(Vector3 p, float r) { if (r < 2.5f) return; if (clouds.Count > 40) clouds.RemoveAt(0); clouds.Add(new Cloud { p = p + Vector3.up * r * .4f, r = r * 1.25f, born = Time.time }); }
        public static void Clear() { clouds.Clear(); }

        /// <summary>How much fresh blast smoke lies between the eye and a point, 0 to 1.</summary>
        public static float Murk(Vector3 eye, Vector3 at)
        {
            float most = 0, now = Time.time; var d = at - eye; float len = Mathf.Max(d.sqrMagnitude, .01f);
            for (int i = clouds.Count - 1; i >= 0; i--)
            {
                var c = clouds[i]; float age = now - c.born; if (age > Hang || age < 0) { clouds.RemoveAt(i); continue; }
                var near = eye + d * Mathf.Clamp01(Vector3.Dot(c.p - eye, d) / len); float off = Vector3.Distance(near, c.p);
                most = Mathf.Max(most, Mathf.Clamp01((c.r * 1.3f - off) / (c.r * .5f)) * Mathf.Clamp01((Hang - age) * 1.5f));
            }
            return most;
        }

        void LateUpdate()
        {
            var G = GameManager.I; var C = ChaseCamera.I; if (!G || !C || !G.player || !GameTuning.I.standout) return;
            Draw(G, C, Time.deltaTime);
        }

        /// <summary>One frame of outlines; the editor test calls it by itself.</summary>
        public void Draw(GameManager G, ChaseCamera C, float dt)
        {
            if (!mat) mat = new Material(Resources.Load<Shader>("Shaders/Highlight")); var eye = C.cam.transform.position; bool off = !G.Fighting || Sight.On || C.Cine > .02f;
            foreach (var v in looks.Keys) if (!v || !v.Alive) gone.Add(v); foreach (var v in gone) looks.Remove(v); gone.Clear();
            foreach (var v in G.vehicles)
            {
                if (!v || !v.Alive) continue; bool me = v == G.player; float want = 0;
                if (!off)
                {
                    if (me) want = C.Seat > .1f ? 0 : Mathf.Max(C.Loose, Murk(eye, v.Center)); else if (v.boss) want = Mathf.Max(.6f, Murk(eye, v.Center)); else if (Net.Mate(v)) want = 1; else if (Net.Person(v)) want = Vector3.Distance(eye, v.Center) < 140 ? Mathf.Max(.7f, Murk(eye, v.Center)) : 0; else if (v.team != G.player.team && Vector3.Distance(eye, v.Center) < 90) want = Murk(eye, v.Center);
                }
                if (!looks.TryGetValue(v, out var l)) { if (want <= 0) continue; looks[v] = l = new Look(); }
                l.k = Mathf.MoveTowards(l.k, want, dt * (want > l.k ? 7 : 2.5f)); if (l.k <= .02f) continue;
                l.rescan -= dt; if (l.rescan <= 0)
                {   // guns and wheels come and go, so the list of parts is read again now and then
                    l.rescan = .5f; l.parts.Clear(); foreach (var r in v.GetComponentsInChildren<MeshRenderer>()) { var f = r.GetComponent<MeshFilter>(); if (r.enabled && f && f.sharedMesh && r.sharedMaterial && r.sharedMaterial.shader.name.EndsWith("Surface")) l.parts.Add((r, f.sharedMesh)); }
                }
                var c = me ? Net.Fight ? Net.SeatColor(Net.Me) : Me : v.boss ? Boss : Net.Person(v) ? Net.SeatColor(v.owner) : Foe; float even = FX.Night ? .5f : 1; l.block.SetColor("_Color", c * l.k * even); l.block.SetFloat("_Body", 0); l.block.SetFloat("_Line", l.k * (v.boss ? 1.15f : Net.Mate(v) ? 1.35f : 1)); l.block.SetFloat("_Ghost", 0);
                var rp = new RenderParams(mat) { camera = C.cam, matProps = l.block, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false };
                foreach (var (r, m) in l.parts) if (r && r.enabled && r.transform.IsChildOf(v.transform)) for (int s = 0; s < m.subMeshCount; s++) Graphics.RenderMesh(rp, m, s, r.localToWorldMatrix);
            }
        }
        /// <summary>For the editor test: how strongly a car is outlined now.</summary>
        public float Strength(Vehicle v) { return looks.TryGetValue(v, out var l) ? l.k : 0; }
        void OnDestroy() { if (I == this) I = null; }
    }

    public partial class CarController
    {
        /// <summary>Thrown by a hit and not driving: spinning in the air, on its roof or rolling back up. Jumps, flips and wall rides do not count.</summary>
        public bool Thrown { get { return tumble > 0 && !Grounded || righting > 0 || Rolled || !Grounded && transform.up.y < .3f && !Flipping && wallT <= 0; } }
        float braceAt = -99, braceMax;
        /// <summary>How much of a push the player's car takes. A big one lands in full; more within a moment of it only count in full for what they are stronger by, so a barrage cannot juggle the car. Damage is not changed.</summary>
        public float Brace(float push)
        {
            if (push < 3) return 1; var T = GameTuning.I; if (clock - braceAt >= T.braceTime) { braceAt = clock; braceMax = push; return 1; }
            float k = Mathf.Max(T.repeatPush, (push - braceMax) / push); braceMax = Mathf.Max(braceMax, push); return k;
        }
    }

    public partial class HUD
    {
        class Threat { public Image i; public Text t; } Threat bossTag; readonly List<Threat> threats = new List<Threat>(); readonly List<(float d, Vehicle v)> around = new List<(float, Vehicle)>();
        Threat NewThreat(Color c, float size) { var i = Rimmed(Kit.Img(root, "Tex/ui_arrow", c, Kit.CC, Vector2.zero, Vector2.one * size)); var t = Kit.Txt(root, "", 27, Kit.Paper, Kit.CC, Vector2.zero, new Vector2(260, 32), TextAnchor.MiddleCenter, true, true); i.rectTransform.SetAsFirstSibling(); t.rectTransform.SetAsFirstSibling(); return new Threat { i = i, t = t }; }
        /// <summary>Where an arrow for something out of view sits: on an oval inside the dashboard, on the side to turn to.</summary>
        static void Edge(RectTransform r, Vector3 l, float rx, float ry, out Vector2 at) { float an = Mathf.Atan2(l.x, l.z); at = new Vector2(Mathf.Sin(an) * rx, Mathf.Cos(an) * ry - 10); r.anchoredPosition = at; r.localRotation = Quaternion.Euler(0, 0, -an * Mathf.Rad2Deg); }

        /// <summary>The boss's tag, on him or at the edge pointing to him, and small arrows for the nearest rivals closing in from out of view.</summary>
        void Threats(GameManager gm, Quaternion rot)
        {
            bool on = p.Alive && GameTuning.I.standout && !Sight.On && ChaseCamera.I.Cine < .05f && momentT <= 0; var b = gm.enc ? gm.enc.boss : null; bool bs = on && b && b.Alive; if (bossTag == null) bossTag = NewThreat(Standout.Boss, 54);
            bossTag.i.enabled = bossTag.t.enabled = bs; float rx = Mathf.Min(760, full.rect.width * .5f - 170), ry = 285;
            if (bs)
            {
                int m = Mathf.RoundToInt(Vector3.Distance(b.Center, p.Center)); bossTag.t.text = "BOSS  " + m + " m";
                if (ToUI(b.transform.position + Vector3.up * (b.rig.bounds.max.y + 1.2f), out var at) && Mathf.Abs(at.y) < full.rect.height * .5f - 60) { at.y = Mathf.Min(at.y + (b == locked ? 46 : 34), full.rect.height * .5f - 300); bossTag.i.rectTransform.anchoredPosition = at; bossTag.i.rectTransform.localRotation = Quaternion.Euler(0, 0, 180); bossTag.t.rectTransform.anchoredPosition = at + Vector2.up * 40; }
                else { Edge(bossTag.i.rectTransform, rot * (b.transform.position - p.transform.position), rx, ry, out var e); bossTag.t.rectTransform.anchoredPosition = e * .88f + Vector2.down * 6; }
            }
            around.Clear(); if (on) foreach (var v in gm.vehicles) { if (!v || v == p || v.boss || !v.Alive || v.team == p.team) continue; float d = Vector3.Distance(v.Center, p.Center); if (d < 50 && !ToUI(v.Center, out _)) around.Add((d, v)); }
            around.Sort((x, y) => x.d.CompareTo(y.d)); int n = Mathf.Min(4, around.Count);
            for (int i = 0; i < Mathf.Max(n, threats.Count); i++)
            {
                if (i >= threats.Count) { var q = NewThreat(Kit.Red, 34); q.t.enabled = false; threats.Add(q); } var h = threats[i]; h.i.enabled = i < n; if (i >= n) continue;
                float near = 1 - around[i].d / 50; Edge(h.i.rectTransform, rot * (around[i].v.transform.position - p.transform.position), rx - 70, ry - 45, out _); h.i.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(26, 46, near); h.i.color = A(Kit.Red, .5f + .5f * near);
            }
        }
    }
}
