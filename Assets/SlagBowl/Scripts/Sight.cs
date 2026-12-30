using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace SlagBowl
{
    /// <summary>The gun camera. Manning the roof gun is a plain zoomed aim. The Targeting Scope upgrade turns it into a green targeting screen with lock-on;
    /// the X-ray Scope upgrade makes the same screen blue night vision with every car lit up, even behind cover.</summary>
    [DefaultExecutionOrder(-50)]
    public class Sight : MonoBehaviour
    {
        public static Sight I; public static bool On, XRay; public static readonly Color Green = new Color(.36f, 1, .42f); Volume vol, feed; ColorAdjustments tone; Material mat; MaterialPropertyBlock[] looks;
        class Body { public MeshRenderer r; public Mesh m; } readonly Dictionary<Vehicle, List<Body>> bodies = new Dictionary<Vehicle, List<Body>>(); float rescan;

        public static void Create()
        {
            if (I) return; On = XRay = false; I = new GameObject("Sight").AddComponent<Sight>(); var v = I.vol = I.gameObject.AddComponent<Volume>(); v.isGlobal = true; v.priority = 30; v.weight = 0; var p = ScriptableObject.CreateInstance<VolumeProfile>(); v.sharedProfile = p;
            // one phosphor: everything becomes a shade of cyan-blue (X-ray Scope)
            var c = p.Add<ChannelMixer>(false); c.redOutRedIn.Override(4); c.redOutGreenIn.Override(9); c.redOutBlueIn.Override(3); c.greenOutRedIn.Override(18); c.greenOutGreenIn.Override(40); c.greenOutBlueIn.Override(11); c.blueOutRedIn.Override(27); c.blueOutGreenIn.Override(60); c.blueOutBlueIn.Override(16);
            var t = I.tone = p.Add<ColorAdjustments>(false); t.saturation.Override(0); t.contrast.Override(14); t.postExposure.Override(0); p.Add<WhiteBalance>(false).temperature.Override(0); var g = p.Add<Vignette>(false); g.intensity.Override(.46f); g.smoothness.Override(.5f); var n = p.Add<FilmGrain>(false); n.type.Override(FilmGrainLookup.Medium3); n.intensity.Override(.4f); var b = p.Add<Bloom>(false); b.intensity.Override(.7f); b.threshold.Override(.9f);
            // Targeting Scope: the same screen showing an ordinary, slightly washed-out camera picture
            var fv = I.feed = I.gameObject.AddComponent<Volume>(); fv.isGlobal = true; fv.priority = 29; fv.weight = 0; var fp = ScriptableObject.CreateInstance<VolumeProfile>(); fv.sharedProfile = fp; var ft = fp.Add<ColorAdjustments>(false); ft.saturation.Override(-42); ft.colorFilter.Override(new Color(.86f, .96f, .88f)); var fg = fp.Add<Vignette>(false); fg.intensity.Override(.4f); fg.smoothness.Override(.5f); var fn = fp.Add<FilmGrain>(false); fn.type.Override(FilmGrainLookup.Medium3); fn.intensity.Override(.35f);
            I.mat = new Material(Resources.Load<Shader>("Shaders/Highlight")); I.looks = new MaterialPropertyBlock[3]; for (int i = 0; i < 3; i++) { var m = I.looks[i] = new MaterialPropertyBlock(); m.SetColor("_Color", Color.white * (i == 0 ? .16f : i == 1 ? .85f : 1.9f)); m.SetFloat("_Body", i == 0 ? .25f : i == 1 ? .42f : .5f); m.SetFloat("_Line", i == 2 ? 1.5f : i == 0 ? .7f : 1); m.SetFloat("_Ghost", 1); }
        }

        void LateUpdate()
        {
            var G = GameManager.I; var me = G ? G.player : null; var C = ChaseCamera.I; bool aim = me && me.InSeat && me.Alive && me.HasTurret && C && C.Cine < .02f; if (me) me.ShowSelf(!(aim && C.Seat > .6f), !me.mods.Scoped); /* the car drops out once the camera is most of the way into the seat; a plain aim keeps the gun in view, a scope hides it */
            // without a scope upgrade manning the gun is a plain zoomed aim: normal picture, no screen, no lock-on
            bool on = aim && me.mods.Scoped && CrewGuns.Scope(me), pred = Predator.Live && !Predator.Live.Done; if (pred) on = false; if (on && !On) AudioMan.UI("lock", .35f); On = on; XRay = on && me.mods.xray > 0; vol.weight = XRay ? 1 : 0; feed.weight = on || pred ? 1 : 0; if (!on && !pred) return;
            var rig = G.arena ? G.arena.rig : null; if (rig != null) tone.postExposure.value = rig.exposure + (rig.Night ? 1.5f : rig.headlights ? -.15f : -.75f);
            // X-ray: white highlights the phosphor tints blue, seen through walls. Targeting: green highlights, only where the car is in plain view.
            float even = XRay ? Mathf.Pow(2, -.5f * tone.postExposure.value) : 1; Color hue = XRay ? Color.white : Green; for (int i = 0; i < 3; i++) { looks[i].SetColor("_Color", hue * even * (i == 0 ? .2f : i == 1 ? .95f : 1.25f)); looks[i].SetFloat("_Ghost", XRay ? 1 : 0); }
            rescan -= Time.unscaledDeltaTime; if (rescan <= 0) { rescan = .4f; bodies.Clear(); }
            foreach (var v in G.vehicles)
            {
                if (!v || v == me || !v.Alive) continue; if (!bodies.TryGetValue(v, out var l)) { bodies[v] = l = new List<Body>(); foreach (var r in v.GetComponentsInChildren<MeshRenderer>()) { var f = r.GetComponent<MeshFilter>(); if (r.enabled && f && f.sharedMesh && r.sharedMaterial && r.sharedMaterial.shader.name.EndsWith("Surface")) l.Add(new Body { r = r, m = f.sharedMesh }); } }
                var rp = new RenderParams(mat) { camera = C.cam, matProps = looks[v.team == me.team ? 0 : v == me.lockOn ? 2 : 1], shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false };
                foreach (var b in l) if (b.r && b.r.transform.IsChildOf(v.transform)) for (int s = 0; s < b.m.subMeshCount; s++) Graphics.RenderMesh(rp, b.m, s, b.r.localToWorldMatrix);
            }
        }
        void OnDestroy() { if (I == this) On = XRay = false; }
    }

    /// <summary>The targeting terminal: tabs for the guns, rulers for height and range, and what the car is doing in the corner.</summary>
    public partial class HUD
    {
        // green for the Targeting Scope, cyan-blue for the X-ray Scope
        static readonly Color[] PhosG = { new Color(.36f, 1, .42f), new Color(.2f, .66f, .27f), new Color(.01f, .07f, .025f) }, PhosB = { new Color(.36f, .8f, 1), new Color(.2f, .5f, .74f), new Color(.01f, .045f, .08f) };
        static Color Phos { get { return Sight.XRay ? PhosB[0] : PhosG[0]; } }
        static Color PhosDim { get { return Sight.XRay ? PhosB[1] : PhosG[1]; } }
        static Color PhosInk { get { return Sight.XRay ? PhosB[2] : PhosG[2]; } }
        bool termBlue;
        /// <summary>Swaps every fixed screen element between the green and blue phosphor.</summary>
        void Retint(bool blue)
        {
            termBlue = blue; Color[] from = blue ? PhosG : PhosB, to = blue ? PhosB : PhosG;
            foreach (var g in term.GetComponentsInChildren<Graphic>(true)) for (int k = 0; k < 3; k++) { var c = g.color; if (Mathf.Abs(c.r - from[k].r) + Mathf.Abs(c.g - from[k].g) + Mathf.Abs(c.b - from[k].b) < .03f) { g.color = new Color(to[k].r, to[k].g, to[k].b, c.a); break; } }
        }
        RectTransform term; Image sight, caretL, caretR, shutA, shutB; RawImage lines, snow; Text lockWord, rangeWord, telem, elev, reach, warnWord; class Tab { public RectTransform r; public Image bg, bar; public Text t; } readonly Tab[] gunTabs = new Tab[GameTuning.Guns], foot = new Tab[4]; bool wasOn; float cut;

        Tab MakeTab(bool top) { var bg = Kit.Img(term, null, Phos, top ? Kit.TC : Kit.BC, Vector2.zero, new Vector2(100, 34)); return new Tab { r = bg.rectTransform, bg = bg, t = Kit.Txt(bg.transform, "", 25, Phos, Kit.CC, Vector2.zero, new Vector2(600, 34), TextAnchor.MiddleCenter, true), bar = Kit.Img(bg.transform, null, Phos, Kit.BL, new Vector2(0, -7), new Vector2(0, 4)) }; }
        void BuildTerminal()
        {
            term = Kit.Fill(root, "Terminal"); RawImage Raw(Texture2D t, Color c) { var r = Kit.Fill(term, "Raw").gameObject.AddComponent<RawImage>(); r.texture = t; r.color = c; r.raycastTarget = false; return r; }
            var rule = new Texture2D(1, 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point }; for (int i = 0; i < 4; i++) rule.SetPixel(0, i, new Color(0, .04f, .01f, i < 2 ? .34f : 0)); rule.Apply(); lines = Raw(rule, Color.white);
            void Line(Vector2 a, Vector2 at, Vector2 size) { Kit.Img(term, null, PhosDim, a, at, size); }
            Line(Kit.TC, new Vector2(0, -88), new Vector2(1700, 2)); Line(Kit.BC, new Vector2(0, 88), new Vector2(1700, 2)); foreach (int s in new[] { -1, 1 }) { Line(Kit.TC, new Vector2(s * 850, -88), new Vector2(2, 26)); Line(Kit.BC, new Vector2(s * 850, 88), new Vector2(2, 26)); }
            sight = Kit.Img(term, "Tex/ui_sight", Phos, Kit.CC, Vector2.zero, new Vector2(600, 600)); lockWord = Kit.Txt(term, "LOCKED", 26, PhosInk, Kit.CC, new Vector2(60, -86), new Vector2(100, 30), TextAnchor.MiddleCenter, true); rangeWord = Kit.Txt(term, "", 28, Phos, Kit.CC, new Vector2(-64, -86), new Vector2(140, 30), TextAnchor.MiddleLeft, true);
            Image Ruler(int s) { var r = Kit.Img(term, "Tex/ui_ruler", PhosDim, Kit.CC, new Vector2(s * 780, 0), new Vector2(64, 640)); r.rectTransform.localScale = new Vector3(-s, 1, 1); return Kit.Img(term, "Tex/ui_arrow", Phos, Kit.CC, new Vector2(s * 732, 0), new Vector2(26, 26)); } caretL = Ruler(-1); caretR = Ruler(1); caretL.rectTransform.localRotation = Quaternion.Euler(0, 0, 90); caretR.rectTransform.localRotation = Quaternion.Euler(0, 0, -90);
            elev = Kit.Txt(term, "", 24, Phos, Kit.CC, new Vector2(-640, 0), new Vector2(110, 30), TextAnchor.MiddleLeft, true); reach = Kit.Txt(term, "", 24, Phos, Kit.CC, new Vector2(640, 0), new Vector2(110, 30), TextAnchor.MiddleRight, true); Kit.Txt(term, "ELEV", 20, PhosDim, Kit.CC, new Vector2(-770, 336), new Vector2(100, 26), TextAnchor.MiddleCenter, true); Kit.Txt(term, "RANGE", 20, PhosDim, Kit.CC, new Vector2(770, 336), new Vector2(100, 26), TextAnchor.MiddleCenter, true);
            telem = Kit.Txt(term, "", 21, PhosDim, Kit.BL, new Vector2(112, 112), new Vector2(420, 120), TextAnchor.LowerLeft); warnWord = Kit.Txt(term, "CHECK ENGINE", 30, PhosInk, Kit.BC, new Vector2(0, 128), new Vector2(240, 40), TextAnchor.MiddleCenter, true); Plate(warnWord, Phos); Plate(lockWord, Phos);
            for (int i = 0; i < GameTuning.Guns; i++) gunTabs[i] = MakeTab(true); for (int i = 0; i < 4; i++) { foot[i] = MakeTab(false); foot[i].bar.enabled = false; }
            var noise = new Texture2D(240, 135, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point }; var px = new Color32[240 * 135]; var rnd = new System.Random(5); for (int i = 0; i < px.Length; i++) { byte b = (byte)rnd.Next(30, 190); px[i] = new Color32((byte)(b / 3), b, (byte)(b / 3), 255); } noise.SetPixels32(px); noise.Apply(); snow = Raw(noise, Color.clear);
            shutA = Kit.Img(full, null, Color.black, Kit.TC, Vector2.zero, new Vector2(4000, 0)); shutB = Kit.Img(full, null, Color.black, Kit.BC, Vector2.zero, new Vector2(4000, 0)); term.gameObject.SetActive(false);
        }
        /// <summary>A solid block behind dark text.</summary>
        static void Plate(Text t, Color c) { var s = t.rectTransform; var p = Kit.Img(s.parent, null, c, s.anchorMin, s.anchoredPosition, s.sizeDelta); p.transform.SetSiblingIndex(t.transform.GetSiblingIndex()); t.name = "Plated"; }
        static void ShowPlated(Text t, bool on, float a = 1) { t.enabled = on; var p = t.transform.parent.GetChild(t.transform.GetSiblingIndex() - 1).GetComponent<Image>(); p.enabled = on; p.color = new Color(Phos.r, Phos.g, Phos.b, a); }
        static float Put(Tab t, float x, float y, string s, bool sel, bool live, float fill)
        {
            t.r.gameObject.SetActive(true); t.t.text = "[ " + s + " ]"; float w = t.t.preferredWidth + 14; t.r.sizeDelta = new Vector2(w, 34); t.r.anchoredPosition = new Vector2(x + w / 2, y); t.bg.color = sel ? live ? Phos : PhosDim : Color.clear; t.t.color = sel ? PhosInk : live ? Phos : new Color(PhosDim.r, PhosDim.g, PhosDim.b, .6f); t.bar.rectTransform.sizeDelta = new Vector2(w * fill, 4); t.bar.color = sel ? Phos : PhosDim; return w + 18;
        }

        void Terminal(float dt)
        {
            bool on = Sight.On; if (on != wasOn) { wasOn = on; cut = on ? .3f : .16f; term.gameObject.SetActive(on); } if (on && termBlue != Sight.XRay) Retint(Sight.XRay); cut -= dt; float c = Mathf.Clamp01(cut / .3f), shut = on ? Mathf.Pow(Mathf.Clamp01((cut - .13f) / .17f), 2) : Mathf.Pow(Mathf.Clamp01(cut / .16f), 2); shutA.rectTransform.sizeDelta = shutB.rectTransform.sizeDelta = new Vector2(4000, 538 * shut); if (!on) return;
            var T = GameTuning.I; float time = Time.unscaledTime; snow.color = new Color(1, 1, 1, .6f * c + gaugeHit * .2f); snow.enabled = snow.color.a > .01f; snow.uvRect = new Rect(Mathf.Floor(time * 30) * .37f % 1, Mathf.Floor(time * 30) * .61f % 1, 1.5f, 1.5f); lines.uvRect = new Rect(0, time * .6f % 1, 1, 270);
            // guns
            float total = 0; for (int pass = 0; pass < 2; pass++) { float x = -total / 2; total = 0; for (int i = 0; i < GameTuning.Guns; i++) { if (p.level[i] <= 0) { gunTabs[i].r.gameObject.SetActive(false); continue; } int n = p.Charges(i); float w = Put(gunTabs[i], x, -42, T.weapons[i].name + "  " + n, i == p.current, n > 0, p.charge[i] >= p.MaxCharge(i) ? 1 : p.charge[i] % 1); x += w; total += w; } total -= 18; }
            // what the sight sees
            float dist = Vector3.Distance(p.aimHit, p.Eye); var lk = p.lockOn; bool far = dist > 200, ready = p.Charges(p.current) > 0; sight.color = ready ? Phos : new Color(PhosDim.r, PhosDim.g, PhosDim.b, .6f); sight.rectTransform.sizeDelta = Vector2.one * (600 + p.kick * 16); if (!ready) rangeWord.text = p.Scavenged(p.current) ? "EMPTY" : "RELOADING"; else rangeWord.text = far ? "--- M" : Mathf.RoundToInt(dist) + " M"; ShowPlated(lockWord, lk && ready, .75f + .25f * Mathf.Sin(time * 12));
            float ey = Mathf.Clamp(-p.aimPitch / 60 * 300, -300, 300), ry = Mathf.Clamp01(dist / 210) * 600 - 300; caretL.rectTransform.anchoredPosition = new Vector2(-732, ey); caretR.rectTransform.anchoredPosition = new Vector2(732, ry); elev.rectTransform.anchoredPosition = new Vector2(-655, ey); reach.rectTransform.anchoredPosition = new Vector2(655, ry); elev.text = (-p.aimPitch).ToString("+00;-00;00"); reach.text = far ? "---" : Mathf.RoundToInt(dist).ToString();
            telem.text = "HEADING   " + Mathf.RoundToInt(Mathf.Repeat(p.aimYaw, 360)).ToString("000") + "\nSPEED   " + Mathf.RoundToInt(shown) + " MPH\nTURBO   " + Mathf.RoundToInt(p.car.turbo) + "%\nTARGET   " + (lk ? lk.driver.ToUpper() + "  " + Mathf.CeilToInt(100 * lk.health / lk.maxHealth) + "%" : "NONE");
            float hp = p.health / p.maxHealth; string a = "ARMOR  " + Mathf.CeilToInt(p.health), b = "MINES  " + p.mines; total = 0; for (int pass = 0; pass < 2; pass++) { float x = -total / 2; total = 0; float w = Put(foot[0], x, 42, a, hp < EngineAt || gaugeHit > 0, true, 0); x += w; total += w; w = Put(foot[1], x, 42, status, false, true, 0); x += w; total += w; w = Put(foot[2], x, 42, b, false, p.mines > 0, 0); x += w; total += w; if (Sight.XRay) total += Put(foot[3], x, 42, "X-RAY", true, true, 0); else foot[3].r.gameObject.SetActive(false); total -= 18; }
            ShowPlated(warnWord, hp < EngineAt, hp < EngineAt * .5f ? .35f + .65f * Mathf.Abs(Mathf.Sin(time * 5)) : .85f);
        }
    }
}
