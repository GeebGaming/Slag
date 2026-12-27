using UnityEngine;

namespace CrashCrew
{
    /// <summary>The laser's beam: one line from the gun to whatever it touches, redrawn every frame for as long as the trigger is held.
    /// It carries its own lights, so gunfire and explosions never steal them and it never steals theirs.</summary>
    public class LaserBeam : MonoBehaviour
    {
        Vehicle owner; Transform root; LineRenderer core, sheath; Light spot; BeamGlow glow; AudioSource hum;

        public static LaserBeam Create(Vehicle v)
        {
            var b = new GameObject("Laser").AddComponent<LaserBeam>(); b.owner = v; b.hum = AudioMan.Loop(b.gameObject, "beam", 90); float cap = GameTuning.I.laserGlowCap;
            b.root = new GameObject("Laser beam").transform; b.root.SetParent(b.transform, false); b.sheath = Line(b.root, Mathf.Min(cap, 2.2f)); b.core = Line(b.root, Mathf.Min(cap, 6));
            b.spot = b.root.gameObject.AddComponent<Light>(); b.spot.type = LightType.Point; b.spot.shadows = LightShadows.None; b.glow = new BeamGlow(b.transform, Perf.Low ? 1 : v.isPlayer ? 5 : 2);
            b.root.gameObject.SetActive(false); b.LateUpdate(); Highlights.Track(b.root); return b;
        }
        static LineRenderer Line(Transform p, float gain)
        {
            var l = new GameObject("Line").AddComponent<LineRenderer>(); l.transform.SetParent(p, false); l.sharedMaterial = Assets.Fx("fx_scorch_line", true, gain); l.positionCount = 2; l.alignment = LineAlignment.View; l.numCapVertices = 2; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return l;
        }

        void LateUpdate()
        {
            if (!owner) { Destroy(gameObject); return; }
            bool on = owner.LaserOn; hum.volume = Mathf.MoveTowards(hum.volume, on ? .5f : 0, Time.unscaledDeltaTime * 6); if (root.gameObject.activeSelf != on) root.gameObject.SetActive(on);
            if (!on) { glow.Off(); return; }
            bool hit = owner.LaserPath(out var a, out var b, out var h); float k = owner.LaserGlow, beat = 1 + .07f * Mathf.Sin(Time.time * 61) + .05f * Mathf.Sin(Time.time * 97); var c = Vehicle.LaserColor(k); var lit = Color.Lerp(new Color(1, .18f, .1f), new Color(1, .42f, .16f), k); /* the light stays orange so it never bleaches what it falls on */
            transform.position = a; hum.pitch = AudioMan.Warp * (.9f + .35f * k); root.position = hit ? b + h.normal * .5f : b;
            Set(sheath, a, b, c, (.42f + .24f * k) * beat); Set(core, a, b, Color.Lerp(c, Color.white, .55f), (.13f + .1f * k) * beat);
            spot.enabled = hit; spot.color = lit; spot.range = 11 + 6 * k; spot.intensity = (40 + 30 * k) * beat * BeamGlow.Dim; glow.Place(a, b, lit, (1 + .5f * k) * beat);
        }
        static void Set(LineRenderer l, Vector3 a, Vector3 b, Color c, float w) { l.SetPosition(0, a); l.SetPosition(1, b); l.startColor = l.endColor = c; l.widthMultiplier = w; }
    }

    /// <summary>A few small lights strung along a beam, so the ground, cars and walls beside it light up.</summary>
    public class BeamGlow
    {
        const float Reach = 45; readonly Light[] l;
        /// <summary>Night arenas are graded much brighter, so the same light needs less power there.</summary>
        public static float Dim { get { return FX.Night ? .5f : 1; } }
        public BeamGlow(Transform parent, int n)
        {
            l = new Light[n]; for (int i = 0; i < n; i++) { var g = new GameObject("Beam light"); g.transform.SetParent(parent, false); l[i] = g.AddComponent<Light>(); l[i].type = LightType.Point; l[i].shadows = LightShadows.None; l[i].enabled = false; }
        }
        public void Place(Vector3 a, Vector3 b, Color c, float power)
        {
            float len = Mathf.Min(Reach, Vector3.Distance(a, b)), step = len / l.Length; var dir = (b - a).normalized;
            for (int i = 0; i < l.Length; i++) { var x = l[i]; x.enabled = true; x.transform.position = a + dir * (step * (i + .5f)) + Vector3.up * .8f; x.color = c; x.range = Mathf.Max(9, step * 1.6f); x.intensity = power * Dim * Mathf.Lerp(10, 34, step / 9); }
        }
        public void Off() { foreach (var x in l) if (x) x.enabled = false; }
    }
}
