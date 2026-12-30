using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace SlagBowl
{
    /// <summary>The 3D model of an upgrade or a roof gun, made by Tools/Menu/parts. Ids are upgrade ids and gun0 to gun13.</summary>
    public static partial class PartMesh
    {
        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>(); static readonly Dictionary<string, float> tops = new Dictionary<string, float>();
        public static bool Has(string id) { return Resources.Load<TextAsset>("Parts/" + id); }
        /// <summary>How far the top of the model is above its middle; models are about 2.3 wide.</summary>
        public static float Top(string id) { return Get(id) && tops.TryGetValue(id, out float t) ? t : 1; }
        public static Mesh Get(string id)
        {
            if (cache.TryGetValue(id, out var m) && m) return m; var file = Resources.Load<TextAsset>("Parts/" + id); if (!file) return id == "lucky" ? null : Get("lucky"); var b = file.bytes; int nv = BitConverter.ToInt32(b, 0), ni = BitConverter.ToInt32(b, 4); tops[id] = BitConverter.ToSingle(b, 8);
            m = new Mesh { name = "Part " + id, hideFlags = HideFlags.DontSave }; m.SetVertexBufferParams(nv, new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm8, 4));
            m.SetVertexBufferData(b, 12, 0, nv * 24); var idx = new int[ni]; Buffer.BlockCopy(b, 12 + nv * 24, idx, 0, ni * 4); m.indexFormat = IndexFormat.UInt32; m.SetIndices(idx, MeshTopology.Triangles, 0, false); m.bounds = new Bounds(Vector3.zero, Vector3.one * 3); m.UploadMeshData(true); Resources.UnloadAsset(file); return cache[id] = m;
        }
    }

    /// <summary>Draws one part into its own small picture every frame, without a camera.</summary>
    [RequireComponent(typeof(RawImage)), ExecuteAlways] /* also outside Play mode, so previews give their pictures back */
    public class PartView : MonoBehaviour
    {
        const float Eye = 7, Half = 1.5f; static Material mat; public string id; public float yaw, pitch = -11, roll, lit = 1; /* 0: chosen from the size on the page */ public int px; RenderTexture rt; CommandBuffer cb; MaterialPropertyBlock block;
        public static PartView Make(Transform p, string id, Vector2 pos, float size) { var r = Kit.Rect(p, "Part", Kit.CC, pos, Vector2.one * size); var raw = r.gameObject.AddComponent<RawImage>(); var v = r.gameObject.AddComponent<PartView>(); v.id = id; v.Draw(); return v; }
        /// <summary>Half the height of the picture, in the units of the model.</summary>
        public static float Reach { get { return Half; } }
        Vector4 drawn = Vector4.one * 1e9f; string drew;
        /// <summary>Draws only when something about it changed, so a part at rest costs nothing.</summary>
        void LateUpdate() { if (rt && rt.IsCreated() && drew == id && drawn == new Vector4(yaw, pitch, roll, lit)) return; Draw(); }
        public void Draw()
        {
            var mesh = PartMesh.Get(id); if (!mesh) return; if (!mat) mat = new Material(Resources.Load<Shader>("Shaders/MenuPart")) { hideFlags = HideFlags.DontSave }; if (px == 0) px = Perf.Low || ((RectTransform)transform).rect.width < 200 ? 256 : 512; if (rt && rt.width != px) { rt.Release(); if (Application.isPlaying) Destroy(rt); else DestroyImmediate(rt); rt = null; if (cb != null) cb.Release(); }
            if (!rt) { rt = new RenderTexture(px, px, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4, name = "Part " + id, hideFlags = HideFlags.DontSave }; GetComponent<RawImage>().texture = rt; cb = new CommandBuffer { name = "Menu part" }; block = new MaterialPropertyBlock(); }
            cb.Clear(); cb.SetRenderTarget(rt); cb.ClearRenderTarget(true, true, Color.clear); cb.SetViewProjectionMatrices(Matrix4x4.Scale(new Vector3(1, 1, -1)) * Matrix4x4.Translate(new Vector3(0, 0, Eye)), Matrix4x4.Perspective(2 * Mathf.Atan(Half / Eye) * Mathf.Rad2Deg, 1, 3, 12));
            block.SetFloat("_Lit", lit); block.SetVector("_Eye", new Vector4(0, 0, -Eye, 1)); cb.DrawMesh(mesh, Matrix4x4.Rotate(Quaternion.Euler(0, 0, roll) * Quaternion.Euler(pitch, 0, 0) * Quaternion.Euler(0, yaw, 0)), mat, 0, 0, block); Graphics.ExecuteCommandBuffer(cb); drawn = new Vector4(yaw, pitch, roll, lit); drew = id;
        }
        void OnDestroy() { if (cb != null) cb.Release(); cb = null; if (rt) { rt.Release(); if (Application.isPlaying) Destroy(rt); else DestroyImmediate(rt); } }
    }

    /// <summary>A small simulated flame, for parts that burn.</summary>
    public class FlameLick : MonoBehaviour { RawImage i; float t0; void Awake() { i = GetComponent<RawImage>(); t0 = UnityEngine.Random.value * 64; Step(); } void Update() { Step(); } void Step() { int f = (int)(t0 + Time.unscaledTime * 32) % 64; i.uvRect = new Rect(f % 8 / 8f, 1 - (f / 8 + 1) / 8f, .125f, .125f); } }

    /// <summary>Hot metal sparks thrown across the page, drawn as one mesh.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class SparkShower : MaskableGraphic
    {
        struct Bit { public Vector2 p, v; public float t, life; } readonly List<Bit> bits = new List<Bit>(); static SparkShower on; public override Texture mainTexture { get { return Assets.Tex("fx_glow"); } }
        protected override void OnEnable() { base.OnEnable(); on = this; }
        /// <summary>n sparks from a point on the page. speed is in page units a second.</summary>
        public static void Burst(Transform at, Vector2 off, int n, float speed)
        {
            if (!on || !Application.isPlaying) return; Vector2 c = on.transform.InverseTransformPoint(at.TransformPoint(off)); for (int i = 0; i < n; i++) { float a = UnityEngine.Random.Range(-.25f, Mathf.PI + .25f), s = speed * UnityEngine.Random.Range(.3f, 1f); on.bits.Add(new Bit { p = c + UnityEngine.Random.insideUnitCircle * 26, v = new Vector2(Mathf.Cos(a) * 1.25f, Mathf.Sin(a)) * s, life = UnityEngine.Random.Range(.45f, 1.05f) }); }
        }
        void Update()
        {
            if (bits.Count == 0) return; float dt = Mathf.Min(.04f, Time.unscaledDeltaTime); for (int i = bits.Count - 1; i >= 0; i--) { var b = bits[i]; b.t += dt; if (b.t > b.life) { bits.RemoveAt(i); continue; } b.v.y -= 1500 * dt; b.v *= 1 - .9f * dt; b.p += b.v * dt; bits[i] = b; } SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); foreach (var b in bits)
            {
                float k = 1 - b.t / b.life; Vector2 d = b.v.normalized, along = d * (8 + b.v.magnitude * .03f) * (.4f + .6f * k), side = new Vector2(-d.y, d.x) * (3 + 4 * k); Color32 c = Color.Lerp(new Color(1, .32f, .06f, k * 2), new Color(1, .93f, .62f, 1), k); int n = vh.currentVertCount;
                vh.AddVert(b.p - along - side, c, Vector2.zero); vh.AddVert(b.p - along + side, c, Vector2.up); vh.AddVert(b.p + along + side, c, Vector2.one); vh.AddVert(b.p + along - side, c, Vector2.right); vh.AddTriangle(n, n + 1, n + 2); vh.AddTriangle(n + 2, n + 3, n);
            }
        }
    }

    /// <summary>One upgrade on its crane chain: the part and a torn car panel swing from a hook as two pendulums. Lights up and comes closer when selected.</summary>
    public class Hang : MonoBehaviour, IPointerMoveHandler, IPointerDownHandler, ISelectHandler, IDeselectHandler
    {
        public RectTransform swing, sling, panel; public PartView part; public RawImage fire; public Image face; public Graphic[] steel; public Text call; public bool callAlways, blocked; public Color callIdle; /* how bright it is when not selected, and how much the part turns */ public float idle = .66f, partIdle = .76f, calm = 1, shine = 1; Button button; RawImage glow;
        float th, om, t2, o2, near, drop, fall = -1, phase, spin, haul = -1; Vector2 homeSling; bool lit, landed = true, falling; Vector2 v; float turn;
        public void Init(Button b, int index, RawImage g) { button = b; glow = g; phase = index * 1.9f; homeSling = sling ? sling.anchoredPosition : Vector2.zero; spin = Mathf.Sin(phase) * 22; Pose(0); }
        /// <summary>Let down on the crane, after a wait in seconds.</summary>
        public void Drop(float wait) { drop = 780; fall = -wait; landed = false; Pose(0); }
        /// <summary>Only a mouse that moves selects: a panel that swings under a resting one must not take the selection from the keys or the pad.</summary>
        public void OnPointerMove(PointerEventData e) { if (!lit && button && button.interactable && button.IsInteractable() && EventSystem.current) EventSystem.current.SetSelectedGameObject(gameObject); }
        public void OnPointerDown(PointerEventData e) { o2 += .25f; }
        public void OnSelect(BaseEventData e) { if (!lit) { AudioMan.UI("ui_move", .3f); om += phase % 2 > 1 ? -.05f : .05f; o2 += phase % 2 > 1 ? -.16f : .16f; } lit = true; }
        public void OnDeselect(BaseEventData e) { if (lit) o2 -= .06f; lit = false; }
        /// <summary>A shove, in radians a second.</summary>
        public void Shove(float a, float b) { om += a; o2 += b; }
        /// <summary>For previews outside Play mode: draws it lit (1) or not (0).</summary>
        public void Show(float n) { near = n; Pose(0); }
        /// <summary>The hook lets go and everything on it falls out of the page.</summary>
        public void Break() { if (falling) return; falling = true; v = new Vector2(phase % 2 > 1 ? -90 : 90, 210); turn = 0; }
        /// <summary>The crane takes it away again.</summary>
        public void Haul(float wait) { haul = -wait; }

        void Update()
        {
            float dt = Mathf.Min(.04f, Time.unscaledDeltaTime); fall += dt;
            if (haul == -1 && (drop > 0 || !landed)) if (fall > 0) { float s = Mathf.Max(260, drop * 5.5f); drop -= s * dt; if (drop <= 0) { drop = 0; landed = true; float k = phase % 2 > 1 ? -1 : 1; om += .1f * k; o2 -= .36f * k; AudioMan.UI("clang", .22f); SparkShower.Burst(swing, new Vector2(0, -8), 16, 460); } }
            if (haul > -1 && (haul += dt) > 0) drop += (420 + drop * 6) * dt;
            if (falling) { v.y -= 2300 * dt; if (sling) { sling.anchoredPosition += v * dt; turn += dt * (phase % 2 > 1 ? 95 : -95); } }
            float want = lit && button && button.interactable && !falling ? 1 : 0; near = Mathf.MoveTowards(near, want, dt * 6 * (.25f + Mathf.Abs(want - near))); Pose(dt);
        }
        void Pose(float dt)
        {
            for (int i = 0; i < 3 && dt > 0; i++) { float h = dt / 3, a = -4.6f * Mathf.Sin(th) - .75f * om; om += a * h; th = Mathf.Clamp(th + om * h, -.09f, .09f); o2 += (-13 * t2 - 2.1f * o2 - a * .4f) * h; t2 = Mathf.Clamp(t2 + o2 * h, -.11f, .11f); }
            float now = Application.isPlaying ? Time.unscaledTime : 0, k = Mathf.SmoothStep(0, 1, near), light = Mathf.Lerp(blocked ? .42f : idle, 1, k); swing.localRotation = Quaternion.Euler(0, 0, (th + .011f * Mathf.Sin(now * 1.55f + phase)) * Mathf.Rad2Deg); swing.localScale = Vector3.one * (1 + .055f * k); swing.anchoredPosition = new Vector2(0, drop);
            if (!sling) return; sling.localRotation = Quaternion.Euler(0, 0, (t2 + .013f * Mathf.Sin(now * 1.1f + phase * 1.7f)) * Mathf.Rad2Deg + turn);
            foreach (var g in steel) if (g) g.color = new Color(light, light, light, 1); if (glow) { var c = glow.color; c.a = .5f * k * shine; glow.color = c; }
            if (part) { if (k > .02f) spin += dt * 58 * k; else spin = Mathf.MoveTowardsAngle(spin, Mathf.Sin(phase) * 22, dt * 80); part.yaw = (spin + 24 * Mathf.Sin(now * .9f + phase) * (1 - k)) * calm; part.roll = falling ? turn * 1.4f : 0; part.lit = Mathf.Lerp(blocked ? .4f : partIdle, Mathf.Max(partIdle, 1.12f), k); if (dt == 0) part.Draw(); }
            if (fire) fire.color = new Color(1, 1, 1, falling ? 0 : Mathf.Lerp(.75f, 1, k)); if (call) { var c = callAlways ? Color.Lerp(callIdle, blocked ? callIdle : Color.white, k * .55f) : callIdle; if (!callAlways) c.a *= falling ? 0 : k; else if (falling) c.a = 0; call.color = c; }
        }
    }

    /// <summary>Bottle caps hanging one below the other, or a single one, each swinging a little behind the last.</summary>
    public class CapChain : MonoBehaviour
    {
        public readonly List<RectTransform> links = new List<RectTransform>(); float[] t, o;
        void Update()
        {
            if (t == null) { t = new float[links.Count]; o = new float[links.Count]; for (int i = 0; i < o.Length; i++) o[i] = .35f; } float dt = Mathf.Min(.04f, Time.unscaledDeltaTime), now = Time.unscaledTime;
            for (int i = 0; i < t.Length; i++) { o[i] += (-(9 + 4 * i) * t[i] - .8f * o[i] - (i > 0 ? .8f * o[i - 1] : 0)) * dt; t[i] = Mathf.Clamp(t[i] + o[i] * dt, -.2f, .2f); links[i].localRotation = Quaternion.Euler(0, 0, (t[i] + .02f * Mathf.Sin(now * 1.7f + i * 1.1f)) * Mathf.Rad2Deg); }
        }
        public void Shove(float a) { if (o != null) for (int i = 0; i < o.Length; i++) o[i] += a / (1 + i); }
    }

    /// <summary>The needle of the armor dial: swings to its value from wherever it last stood, and trembles.</summary>
    public class NeedleSwing : MonoBehaviour
    {
        static float stood; public float want; float at, v; bool on;
        void Start() { at = stood; on = true; } void Update() { if (!on) return; float dt = Mathf.Min(.03f, Time.unscaledDeltaTime); v += ((want - at) * 70 - v * 9) * dt; at += v * dt; stood = at; Set(at + .004f * Mathf.Sin(Time.unscaledTime * 31) * Mathf.Max(0, Mathf.Sin(Time.unscaledTime * .9f))); }
        public void Set(float f) { transform.localRotation = Quaternion.Euler(0, 0, 135 - 270 * Mathf.Clamp(f, -.03f, 1.05f)); }
    }

    public partial class Menu
    {
        const float HangW = 452, HangH = 782, BeamH = 96; bool breaking;
        static readonly string[] Burning = { "trail", "core" };

        /// <summary>The page has a crane beam along the top with the heading painted on it. Call it after the parts, so their chains go behind it.</summary>
        void Beam(RectTransform p, string s, string sub, float right = 40)
        {
            float w = p.rect.width + 700; var b = Kit.Rect(p, "Beam", Kit.TC, new Vector2(0, 0), new Vector2(w, BeamH)).gameObject.AddComponent<RawImage>(); b.texture = Assets.Tex("menu_beam"); b.uvRect = new Rect(.13f, 0, w / 1024, 1); b.raycastTarget = false; var under = Kit.Img(b.transform, null, new Color(0, 0, 0, .35f), Kit.BC, new Vector2(0, -7), new Vector2(w, 7)); under.transform.SetAsFirstSibling();
            var ink = District.Rgb(0x17110B); var a = Steel.Line(p, s, 62, ink, Kit.TL, new Vector2(44, -12), new Vector2(p.rect.width * .45f, 72)); if (!string.IsNullOrEmpty(sub)) { float x = 44 + Mathf.Min(a.preferredWidth, p.rect.width * .45f) + 44; Steel.Line(p, sub.ToUpper(), 34, ink, Kit.TL, new Vector2(x, -14), new Vector2(p.rect.width - x - right, 72)); }
            var top = Deck.Layer(p, "Spark shower"); top.gameObject.AddComponent<SparkShower>().raycastTarget = false;
        }

        /// <summary>Room for n parts under the beam at the largest size that fits; gap is how far apart they hang. caps: leave space for the bottle caps at the right.</summary>
        RectTransform HangRow(RectTransform body, int n, bool caps, out float gap)
        {
            float wide = view.x - (caps ? 176 : 0) - 24, tall = view.y - BeamH - 172, step = wide / n, k = Mathf.Min(1.14f, step / (HangW + 8), (tall - 26) / HangH); gap = Mathf.Min(step / k, HangW * 1.3f);
            float slack = tall - HangH * k; var r = Kit.Rect(body, "Parts", Kit.TL, Vector2.zero, new Vector2(10, HangH)); r.pivot = Kit.TC; r.anchoredPosition = new Vector2(12 + wide / 2, -BeamH - 14 - Mathf.Max(0, slack - 14) * .42f); r.localScale = new Vector3(k, k, 1); return r;
        }
        bool CapColumn(int n) { return (view.x - 200) / n / (HangW + 8) >= .87f; }
        static Vector2 HangAt(int i, int n, float gap) { return new Vector2((i - (n - 1) / 2f) * gap, 0); }
        static RawImage Chain(Transform p, Vector2 a, Vector2 b, float wide = 40)
        {
            var d = b - a; var r = Kit.Rect(p, "Chain", Kit.CC, (a + b) / 2, new Vector2(wide, d.magnitude)); r.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + 90); var i = r.gameObject.AddComponent<RawImage>(); i.texture = Assets.Tex("menu_chain"); i.raycastTarget = false; i.uvRect = new Rect(0, 0, 1, d.magnitude / (56 * wide / 40)); return i;
        }

        /// <summary>An upgrade or a gun hanging from the crane: the part itself, and what it does painted on a torn car panel.
        /// fitted: it is already on the car, so its build count includes it. blocked: why it can't be taken. sold: only the empty hook is left. label: painted below the panel.</summary>
        Button Card(Transform p, string name, Offer o, Vector2 pos, Action act, string label, bool fitted = false, string blocked = null, bool sold = false)
        {
            var run = G.run; var up = o.up; var tint = up != null ? Upgrade.Tint(up.rarity) : Kit.Green; int index = name[name.Length - 1] - '0', look = (index + (run != null ? run.fights * 2 + run.act : 0)) % 6; string id = up != null ? up.id : "gun" + o.weapon;
            var root = Kit.Rect(p, name, Kit.CC, pos, new Vector2(HangW - 10, HangH)); var h = root.gameObject.AddComponent<Hang>(); var sw = h.swing = Kit.Rect(root, "Swing", Kit.TC, Vector2.zero, new Vector2(10, 10)); sw.pivot = Kit.CC; var main = Chain(sw, new Vector2(0, 1500), new Vector2(0, -8), 46); var parts = new List<Graphic> { main };
            if (sold) { parts.Add(Kit.Img(sw, "Tex/menu_hook", Color.white, Kit.CC, new Vector2(0, -26), new Vector2(64, 80))); h.steel = parts.ToArray(); h.Init(null, index, null); foreach (var g in parts) g.color = new Color(.7f, .7f, .7f, 1); Steel.Line(sw, "SOLD", 44, Steel.A(Steel.Dust, .75f), Kit.CC, new Vector2(0, -110), new Vector2(200, 60), TextAnchor.MiddleCenter); return null; }
            var sl = h.sling = Kit.Rect(sw, "Sling", Kit.CC, new Vector2(0, -38), new Vector2(10, 10)); const float Face = -486, Part = -182, Big = 352;
            var glow = Kit.Rect(sl, "Light", Kit.CC, new Vector2(0, -330), new Vector2(760, 860)).gameObject.AddComponent<RawImage>(); glow.texture = Assets.Tex("fx_glow"); glow.raycastTarget = false; glow.color = new Color(1, .62f, .24f, 0);
            var face = h.face = Kit.Img(sl, "Tex/menu_panel" + look, Color.white, Kit.CC, new Vector2(0, Face), new Vector2(516, 424)); face.raycastTarget = true; face.raycastPadding = new Vector4(60, 40, 60, 40); parts.Add(face); h.panel = face.rectTransform;
            if (Array.IndexOf(Burning, id) >= 0) { var f = Kit.Rect(sl, "Fire", Kit.CC, new Vector2(8, Part + 74), new Vector2(330, 400)); h.fire = f.gameObject.AddComponent<RawImage>(); h.fire.texture = Assets.Tex("menu_fire"); h.fire.raycastTarget = false; f.gameObject.AddComponent<FlameLick>(); }
            foreach (int s in new[] { -1, 1 }) parts.Add(Chain(sl, new Vector2(s * 9, -16), new Vector2(s * 134, Face + 132), 30)); float top = Part + PartMesh.Top(id) / PartView.Reach * Big / 2; if (top < -44) parts.Add(Chain(sl, new Vector2(0, -16), new Vector2(0, top - 14), 26));
            h.part = PartView.Make(sl, id, new Vector2(0, Part), Big); h.part.GetComponent<RawImage>().raycastTarget = true; parts.Add(Kit.Img(sl, "Tex/menu_hook", Color.white, Kit.CC, new Vector2(0, 12), new Vector2(64, 80))); h.steel = parts.ToArray();

            // painted on the panel
            var t = face.transform; float dim = blocked != null ? .6f : 1; Color C(Color c) { return new Color(c.r * dim, c.g * dim, c.b * dim, c.a); } Text T(string s, int size, Color c, float x, float y, float w, float hh, TextAnchor al = TextAnchor.MiddleCenter) { return Steel.Line(t, s, size, C(c), Kit.CC, new Vector2(x, y), new Vector2(w, hh), al); }
            int have = up != null ? run.Count(up.id) : run.weapons[o.weapon]; string rank = up != null ? up.rarity.ToString().ToUpper() : "WEAPON", got = have == 0 ? "" : up == null ? "LEVEL " + have : fitted && have == 1 ? "FITTED" : "GOT " + have; T("<color=#" + ColorUtility.ToHtmlStringRGB(C(tint)) + ">" + rank + "</color>" + (got == "" ? "" : "   " + got), 23, District.Rgb(0xCFC5B4), 0, 131, 220, 30); T(o.Name, 48, Kit.Paper, 0, 90, 356, 56); const float Low = -150; float y = Low;
            void Tally(string s, Color c, int lit, int add, int of, float at)
            {   // strokes, as if counted off with a brush
                var l = T(s, 23, c, 0, at, 230, 28, TextAnchor.MiddleLeft); float w = Mathf.Min(230, l.preferredWidth), all = w + 16 + of * 11 + (of > 3 && of != 4 ? 6 : 0), x0 = -all / 2; l.rectTransform.anchoredPosition = new Vector2(x0 + 115, at); x0 += w + 20;
                for (int i = 0; i < of; i++) { bool on = i < lit + add, fresh = i >= lit && on; var m = Kit.Img(t, null, C(on ? fresh ? Color.white : c : new Color(.42f, .39f, .35f)), Kit.CC, new Vector2(x0 + i * 11 + (i >= 3 && of == 6 ? 6 : 0), at), new Vector2(5, 21)); m.rectTransform.localRotation = Quaternion.Euler(0, 0, -10 + (i * 37 % 7 - 3) * 1.4f); if (fresh) m.gameObject.AddComponent<Blink>(); }
            }
            if (up == null) { int lv = Mathf.Min(4, have + (fitted ? 0 : 1)); Tally("LEVEL " + lv, Kit.Green, have, lv - have, 4, y + 12); y += 32; }
            else
            {
                var sets = BuildSet.Of(up.id); int add = fitted ? 0 : 1; string next = BuildSet.NextBonus(up.id, run, add, out bool now); if (o.bad != null) next = ""; /* the bad part needs the room */
                if (sets.Count > 0)
                {
                    if (next != "") { var q = Steel.Para(t, next.Replace("UNLOCKED:", "UNLOCKS:"), 21, 18, C(now ? Kit.Gold : District.Rgb(0xB9AF9F)), Kit.CC, Vector2.zero, new Vector2(336, 50), TextAnchor.MiddleCenter); float nh = Mathf.Min(50, q.preferredHeight); q.rectTransform.anchoredPosition = new Vector2(0, y + nh / 2 - 4); y += nh; }
                    for (int i = sets.Count - 1; i >= 0; i--) { int n = sets[i].Count(run) + add; Tally(sets[i].name, sets[i].tint, Mathf.Min(BuildSet.Second, n - add), n > BuildSet.Second ? 0 : add, BuildSet.Second, y + 12); y += 27; }
                }
            }
            float room = 58 - y - 8; Steel.Para(t, o.Text(run).Replace("+1 ", "+1\u00A0"), 29, 18, C(District.Rgb(0xE9E2D4)), Kit.CC, new Vector2(0, y + 8 + room / 2), new Vector2(368, room), TextAnchor.UpperCenter);

            // what to do about it
            h.blocked = blocked != null; h.callAlways = h.blocked || label.EndsWith("SCRAP"); h.callIdle = h.blocked ? Kit.Red : Kit.Gold; h.call = Steel.Line(sl, blocked ?? label, h.blocked ? 34 : 42, h.callIdle, Kit.CC, new Vector2(0, Face - 200), new Vector2(400, 50), TextAnchor.MiddleCenter); var sh = h.call.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, .9f); sh.effectDistance = new Vector2(3, -3);
            var b = root.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.interactable = blocked == null; b.onClick.AddListener(() => { if (!breaking) act(); }); h.Init(b, index, glow); return b;
        }

        /// <summary>The part comes loose in a shower of sparks, then what happens next. alone: the others are taken away too. Nothing can be pressed meanwhile.</summary>
        void Break(string card, bool alone, Action then)
        {
            relayout = null; if (!Application.isPlaying) { then(); return; } breaking = true; var g = page.gameObject.AddComponent<CanvasGroup>(); g.interactable = false; Hang hit = null;
            foreach (var h in page.GetComponentsInChildren<Hang>()) if (h.name == card) hit = h; else { float s = h.transform.localPosition.x < 0 ? -1 : 1; h.Shove(.12f * s, .5f * s); if (alone) h.Haul(.24f); }
            if (hit) { hit.transform.SetAsLastSibling(); hit.Break(); SparkShower.Burst(hit.swing, new Vector2(0, -60), 150, 1200); SparkShower.Burst(hit.swing, new Vector2(0, -380), 70, 850); } foreach (var c in page.GetComponentsInChildren<CapChain>()) c.Shove(.9f); AudioMan.UI("smash", .5f); AudioMan.UI("wrench", .6f); StartCoroutine(After(page, .85f, then));
        }
        IEnumerator After(RectTransform on, float wait, Action then) { while (wait > 0) { wait -= Mathf.Min(.05f, Time.unscaledDeltaTime); yield return null; } breaking = false; if (page == on) then(); }

        /// <summary>The builds under way as bottle caps, the fullest first: hanging down the right side, or in a row along the bottom.</summary>
        void Caps(RectTransform p, bool column, float x = 0, float w = 0)
        {
            var r = G.run; var l = new List<BuildSet>(BuildSet.All); l.RemoveAll(s => s.Count(r) < 1); l.Sort((a, b) => { int d = b.Count(r) - a.Count(r); return d != 0 ? d : a.kin - b.kin; }); int n = Mathf.Min(column ? 4 : Mathf.FloorToInt(w / 100), Mathf.Min(4, l.Count)); if (n <= 0) return;
            Transform on = p; Vector2 at = new Vector2(-92, -BeamH - 16); float k = column ? Mathf.Min(1.06f, (view.y - BeamH - 200) / (n * 146f + 20)) : .8f; CapChain ch = null;
            for (int i = 0; i < n; i++)
            {
                if (ch == null || !column) { ch = Kit.Rect(p, "Caps", column ? Kit.TR : Kit.BL, Vector2.zero, Vector2.zero).gameObject.AddComponent<CapChain>(); on = ch.transform; at = column ? new Vector2(-92, -BeamH - 22) : new Vector2(x + 52 + i * 104, 146); }
                var s = l[i]; var c = Kit.Rect(on, "Cap", Kit.CC, at, new Vector2(1, 1)); ch.links.Add(c); if (i == 0 || !column) { c.localScale = new Vector3(k, k, 1); Chain(c, new Vector2(0, column ? 60 : 30), new Vector2(0, -4), 26); }
                Kit.Img(c, "Tex/menu_cap" + (int)s.kin, Color.white, Kit.CC, new Vector2(0, -66), new Vector2(132, 144)); int have = s.Count(r); var words = s.name.Split(' '); bool two = words.Length > 1; var ink = c;
                void W(string q, int size, float y) { var tx = Steel.Line(ink, q, size, Kit.Paper, Kit.CC, new Vector2(0, y), new Vector2(92, 50), TextAnchor.MiddleCenter); var sh = tx.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, .7f); sh.effectDistance = new Vector2(2, -2); }
                W(words[0], 19, two ? -40 : -47); if (two) W(words[1], 19, -59); W(have >= BuildSet.Second ? "DONE" : BuildSet.Mark(have), have >= BuildSet.Second ? 32 : 38, two ? -91 : -83); on = c; at = new Vector2(0, -134);
            }
        }
        /// <summary>The dashboard along the bottom of every run screen: an armor dial, a scrap counter and the guns on the roof. keys: space to leave for buttons at the right. caps: the builds as well, when there is room.</summary>
        void RunStrip(RectTransform p = null, float keys = 0, bool caps = true, bool roof = true)
        {
            if (!p) p = page; var r = G.run; float W = p.rect.width, max = r.MaxHealth; var d = Kit.Rect(p, "Dashboard", Kit.BC, Vector2.zero, new Vector2(W, 190)); var shade = Kit.Rect(d, "Shade", Kit.BC, new Vector2(0, -80), new Vector2(W + 700, 330)); if (roof) Deck.Fade(shade, true, .92f, Vector2.zero, Vector2.one); const float S = 172;

            // armor, on a dial like the one in a fight
            var a = Steel.Dial(d, Kit.BL, new Vector2(22, 6), S, "menu_bezel"); var hot = r.hp > .5f ? Kit.Green : r.hp > .25f ? Kit.Amber : Kit.Red; for (int i = 0; i <= 20; i++) { float ang = (225 - 270 * i / 20f) * Mathf.Deg2Rad; bool big = i % 5 == 0; var m = Kit.Img(a, null, i <= 5 ? Kit.Red : r.hp * 20 >= i - .01f ? hot : new Color(1, 1, 1, .32f), Kit.CC, new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (big ? 57 : 60), new Vector2(big ? 14 : 8, big ? 4 : 2.5f)); m.rectTransform.localRotation = Quaternion.Euler(0, 0, ang * Mathf.Rad2Deg); }
            Steel.Line(a, r.coop > 0 ? "SWAT VAN" : GameTuning.I.vehicles[r.car].name, 17, Steel.Dust, Kit.CC, new Vector2(0, 28), new Vector2(82, 24), TextAnchor.MiddleCenter); var nd = Kit.Rect(a, "Needle", Kit.CC, Vector2.zero, Vector2.zero); var stick = Kit.Img(nd, null, Kit.Amber, Kit.CC, new Vector2(0, 21), new Vector2(4, 62)); var ns = nd.gameObject.AddComponent<NeedleSwing>(); ns.want = r.hp; ns.Set(r.hp); Kit.Img(a, "Tex/ui_disc", District.Rgb(0x5A534A), Kit.CC, Vector2.zero, new Vector2(20, 20));
            Steel.Line(a, Mathf.CeilToInt(max * r.hp).ToString(), 34, Kit.Paper, Kit.CC, new Vector2(0, -28), new Vector2(80, 36), TextAnchor.MiddleCenter); Steel.Line(a, r.FlatCount > 0 ? r.FlatCount + " FLAT" : "ARMOR", 17, r.FlatCount > 0 ? Kit.Red : Steel.Dust, Kit.CC, new Vector2(0, -55), new Vector2(60, 20), TextAnchor.MiddleCenter);

            // scrap, on the same drums as in a fight
            var s = Steel.Dial(d, Kit.BL, new Vector2(204, 6), S, "menu_bezel"); Steel.Line(s, "SCRAP", 22, Kit.Gold, Kit.CC, new Vector2(0, 38), new Vector2(100, 26), TextAnchor.MiddleCenter); var roll = s.gameObject.AddComponent<ScrapRoll>(); roll.drum = new Text[4]; roll.want = r.scrap;
            for (int i = 0; i < 4; i++) { var q = Kit.Img(s, "Tex/hud_drum", Color.white, Kit.CC, new Vector2(-43.5f + i * 29, -4), new Vector2(27, 48)); roll.drum[i] = Kit.Txt(q.transform, "0", 35, Kit.Gold, Kit.CC, Vector2.zero, new Vector2(40, 46), TextAnchor.MiddleCenter, true); } roll.Begin(r); if (!roof) return;

            // the roof guns, and a mark for each mount that is still free
            int bays = Mathf.Max(RunState.MaxWeapons, r.WeaponCount), had = 0; float x = 396, end = W - keys - 20, step = Mathf.Min(124, (end - x) / bays), g = Mathf.Min(1, step / 124);
            for (int i = 0; i <= GameTuning.Guns; i++)
            {
                bool gun = i < GameTuning.Guns; if (gun && r.weapons[i] == 0) continue; if (!gun) { while (had < bays) { Steel.Line(d, "EMPTY\nMOUNT", 18, Steel.A(Steel.Dust, .4f), Kit.BL, new Vector2(x + had * step, 40), new Vector2(116 * g, 70), TextAnchor.MiddleCenter); had++; } break; }
                var pv = PartView.Make(d, "gun" + i, Vector2.zero, 152 * g); var pr = (RectTransform)pv.transform; pr.anchorMin = pr.anchorMax = Kit.BL; pr.anchoredPosition = new Vector2(x + had * step + 58 * g, 92); pv.yaw = -14; pv.lit = .95f; pv.Draw(); for (int q = 0; q < 4; q++) { var m = Kit.Img(d, null, q < r.weapons[i] ? Kit.Green : new Color(1, 1, 1, .2f), Kit.BL, new Vector2(x + had * step + (34 + q * 13) * g, 24), new Vector2(5, 18)); m.rectTransform.localRotation = Quaternion.Euler(0, 0, -10); } had++;
            }
            x += bays * step + 14; if (caps || end - x < 330) BadLine(d, 396, end - 396); else BadSide(d, x + 12, end - x - 20); if (caps) Caps(d, false, x, end - x);
        }
    }

    public static partial class Steel
    {
        /// <summary>A round instrument: a dark face in a bolted ring. Returns the face, to put things on.</summary>
        public static RectTransform Dial(Transform p, Vector2 a, Vector2 pos, float size, string ring)
        {
            var r = Kit.Rect(p, "Dial", a, pos, new Vector2(size, size)); Kit.Img(r, "Tex/ui_disc", District.Rgb(0x14110F), Kit.CC, Vector2.zero, Vector2.one * size * .86f); Kit.Img(r, "Tex/" + ring, Color.white, Kit.CC, Vector2.zero, Vector2.one * size * 1.03f); return Kit.Rect(r, "Face", Kit.CC, Vector2.zero, Vector2.zero);
        }
        /// <summary>A big round push button. The label may have two lines; price is a smaller gold line below it.</summary>
        public static Button Key(Transform p, string label, Vector2 a, Vector2 pos, float size, Action act, bool primary = false, string price = null)
        {
            var glow = Kit.Img(p, "Tex/fx_glow", A(Kit.Gold, 0), a, pos + (a - Kit.CC) * 2 * size * .32f, Vector2.one * size * 1.64f); var face = Kit.Img(p, "Tex/ui_disc", Color.white, a, pos + (Kit.CC - a) * 2 * size * .06f, Vector2.one * size * .88f); face.name = label.Replace('\n', ' '); face.raycastTarget = true; Deck.Center(face.rectTransform); var t = face.transform;
            var mesh = face.gameObject.AddComponent<PlateMesh>(); mesh.lean = 0; var b = face.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.onClick.AddListener(() => { AudioMan.UI("ui_ok", .5f); act(); }); Kit.Img(t, "Tex/menu_bezel2", Color.white, Kit.CC, Vector2.zero, Vector2.one * size * 1.03f); var fx = face.gameObject.AddComponent<PlateFx>(); fx.grow = .05f; fx.top = primary ? GoTop : District.Rgb(0x35302A); fx.bottom = primary ? GoBottom : District.Rgb(0x191613); fx.Init();
            var rows = label.Split('\n'); float line = size * .2f, all = rows.Length * line + (price != null ? line * .9f : 0), y = all / 2; foreach (var q in rows) { float w = size * .82f * Mathf.Sqrt(Mathf.Max(.3f, 1 - Mathf.Pow((Mathf.Abs(y - line / 2) + line * .35f) / (size * .43f), 2))); fx.Ink(Line(t, q, Mathf.RoundToInt(size * .195f), Kit.Paper, Kit.CC, new Vector2(0, y - line / 2), new Vector2(w, line + 6), TextAnchor.MiddleCenter)); y -= line; }
            if (price != null) { float w = size * .82f * Mathf.Sqrt(Mathf.Max(.3f, 1 - Mathf.Pow((Mathf.Abs(y - line / 2) + line * .3f) / (size * .43f), 2))); fx.Ink(Line(t, price, Mathf.RoundToInt(size * .14f), Kit.Gold, Kit.CC, new Vector2(0, y - line / 2), new Vector2(w, line + 4), TextAnchor.MiddleCenter)); } fx.Ink(glow, A(Kit.Gold, .8f)); return b;
        }
    }
}
