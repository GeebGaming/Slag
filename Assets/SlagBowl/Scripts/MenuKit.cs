using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SlagBowl
{
    /// <summary>Building blocks for the poster-style menus: slanted steel plates, hazard stripes, sparks and slide-ins.</summary>
    public static class Deck
    {
        public static readonly Color SteelTop = Hex(0x22334C, .95f), SteelBottom = Hex(0x0C1422, .95f), HotTop = Hex(0xFFC24A), HotBottom = Hex(0xFF6A2A), FireTop = Hex(0xFF7A35), FireBottom = Hex(0xC9341A), Track = Hex(0x05080F, .72f);
        public const float Lean = .14f;
        static Color Hex(int c, float a = 1) { var q = District.Rgb(c); q.a = a; return q; }

        /// <summary>A slanted block with a top-to-bottom gradient. Never blocks clicks by itself.</summary>
        public static Image Plate(Transform p, Color top, Color bottom, Vector2 a, Vector2 pos, Vector2 size, float lean = Lean)
        {
            var i = Kit.Img(p, "Tex/ui_plate", Color.white, a, pos, size); i.sprite = Assets.Spr("Tex/ui_plate", 8); i.type = Image.Type.Sliced; i.name = "Plate";
            var m = i.gameObject.AddComponent<PlateMesh>(); m.lean = lean; m.Paint(top, bottom); return i;
        }

        /// <summary>A clickable plate. Mouse hover and gamepad selection share one lit state; add labels and icons to flip through PlateFx.Ink.</summary>
        public static Button Button(Transform p, string name, Vector2 a, Vector2 pos, Vector2 size, Action act, bool primary = false, float lean = Lean)
        {
            var shade = Plate(p, new Color(0, 0, 0, .5f), new Color(0, 0, 0, .5f), a, pos + new Vector2(7, -8), size, lean); shade.name = "Shade";
            var i = Plate(p, SteelTop, SteelBottom, a, pos, size, lean); i.name = name; i.raycastTarget = true; Center(i.rectTransform);
            var b = i.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.onClick.AddListener(() => { AudioMan.UI("ui_ok", .5f); act(); });
            var fx = i.gameObject.AddComponent<PlateFx>(); fx.top = primary ? FireTop : SteelTop; fx.bottom = primary ? FireBottom : SteelBottom; fx.Init(); return b;
        }

        /// <summary>A small one-word button.</summary>
        public static Button Small(Transform p, string name, string label, Vector2 a, Vector2 pos, Vector2 size, Action act, int font = 28)
        {
            var b = Button(p, name, a, pos, size, act); var t = Kit.Txt(b.transform, label, font, Kit.Paper, Kit.CC, Vector2.zero, size - new Vector2(16, 0), TextAnchor.MiddleCenter, true); t.name = "Label"; Fx(b).Ink(t); return b;
        }
        public static PlateFx Fx(Button b) { return b.GetComponent<PlateFx>(); }

        /// <summary>Moves the pivot to the middle without moving the box, so it grows evenly when lit.</summary>
        public static void Center(RectTransform r) { r.anchoredPosition += Vector2.Scale(Kit.CC - r.pivot, r.sizeDelta); r.pivot = Kit.CC; }

        /// <summary>Big display lettering: leaning, two colors, with a hard drop shadow.</summary>
        public static Text Title(Transform p, string s, int size, Color top, Color bottom, Vector2 a, Vector2 pos, Vector2 box, float drop = 5, TextAnchor al = TextAnchor.MiddleLeft)
        {
            var t = Kit.Txt(p, s, size, Color.white, a, pos, box, al, true); t.horizontalOverflow = HorizontalWrapMode.Overflow; var m = t.gameObject.AddComponent<PlateMesh>(); m.Paint(top, bottom);
            if (drop > 0) { var o = t.gameObject.AddComponent<Shadow>(); o.effectColor = new Color(.02f, .03f, .06f, .9f); o.effectDistance = new Vector2(drop, -drop); } return t;
        }

        /// <summary>A strip of black and yellow warning tape, optionally crawling sideways.</summary>
        public static RawImage Tape(Transform p, Vector2 a, Vector2 pos, Vector2 size, float speed = 0)
        {
            var r = Kit.Rect(p, "Tape", a, pos, size).gameObject.AddComponent<RawImage>(); r.texture = Assets.Tex("hazard"); r.raycastTarget = false; r.uvRect = new Rect(0, .1f, size.x / 110, size.y / 110); if (speed != 0) r.gameObject.AddComponent<TapeCrawl>().speed = speed; return r;
        }

        static Sprite fadeX, fadeY;
        /// <summary>One smooth fade: solid at the left (or bottom) edge and gone by the other. A single filtered texture, so it has no visible strips.</summary>
        public static Image Fade(Transform p, bool up, float alpha, Vector2 min, Vector2 max, bool flip = false)
        {
            var s = up ? fadeY : fadeX;
            if (!s)
            {
                const int W = 256; var t = new Texture2D(up ? 1 : W, up ? W : 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Menu fade" }; var px = new Color32[W];
                for (int x = 0; x < W; x++) px[x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt((1 - Mathf.SmoothStep(0, 1, x / (W - 1f))) * 255)); t.SetPixels32(px); t.Apply(false, true);
                s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), Kit.CC, 100); if (up) fadeY = s; else fadeX = s;
            }
            var r = Kit.Fill(p, "Fade"); r.anchorMin = min; r.anchorMax = max; if (flip) r.localScale = new Vector3(-1, 1, 1); var i = r.gameObject.AddComponent<Image>(); i.sprite = s; i.color = new Color(.012f, .02f, .04f, alpha); i.raycastTarget = false; return i;
        }

        /// <summary>Redraws in its own batch, so moving bits don't rebuild the whole menu every frame.</summary>
        public static RectTransform Layer(Transform p, string name) { var r = Kit.Fill(p, name); r.gameObject.AddComponent<Canvas>(); return r; }
        public static T Slide<T>(T c, Vector2 from, float delay, bool still) where T : Component { if (!still) c.gameObject.AddComponent<SlideIn>().Begin(from, delay); return c; }
    }

    /// <summary>Leans an Image or Text sideways and colors it from top to bottom.</summary>
    public class PlateMesh : BaseMeshEffect
    {
        public float lean = Deck.Lean; Color top = Color.white, bottom = Color.white;
        public void Paint(Color t, Color b) { if (t == top && b == bottom) return; top = t; bottom = b; if (graphic) graphic.SetVerticesDirty(); }
        public override void ModifyMesh(VertexHelper vh)
        {
            int n = vh.currentVertCount; if (!IsActive() || n == 0) return; var v = default(UIVertex); float lo = float.MaxValue, hi = float.MinValue, mid = graphic.rectTransform.rect.center.y;
            for (int i = 0; i < n; i++) { vh.PopulateUIVertex(ref v, i); lo = Mathf.Min(lo, v.position.y); hi = Mathf.Max(hi, v.position.y); }
            for (int i = 0; i < n; i++) { vh.PopulateUIVertex(ref v, i); Color c = v.color; v.color = c * Color.Lerp(bottom, top, Mathf.InverseLerp(lo, hi, v.position.y)); v.position.x += (v.position.y - mid) * lean; vh.SetUIVertex(v, i); }
        }
    }

    /// <summary>Lights a plate up when it is selected and presses it in when it is clicked.</summary>
    public class PlateFx : MonoBehaviour, IPointerEnterHandler, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        public Color top, bottom, hotTop = Deck.HotTop, hotBottom = Deck.HotBottom; public float grow = .03f;
        struct Inked { public Graphic g; public Color idle, hot; }
        readonly List<Inked> inks = new List<Inked>(); PlateMesh mesh; Button button; bool lit, held; float t = -1, press;
        public void Init(PlateMesh face = null) { mesh = face ? face : GetComponent<PlateMesh>(); button = GetComponent<Button>(); }
        public PlateFx Ink(Graphic g, Color? hot = null) { inks.Add(new Inked { g = g, idle = g.color, hot = hot ?? Kit.Deep }); return this; }
        public PlateFx Tint(Color a, Color b) { top = a; bottom = b; t = -1; return this; }

        public void OnPointerEnter(PointerEventData e) { if (button.interactable && EventSystem.current) EventSystem.current.SetSelectedGameObject(gameObject); }
        public void OnPointerDown(PointerEventData e) { held = button.interactable; }
        public void OnPointerUp(PointerEventData e) { held = false; }
        public void OnPointerExit(PointerEventData e) { held = false; }
        public void OnSelect(BaseEventData e) { if (!lit) AudioMan.UI("ui_move", .3f); lit = true; }
        public void OnDeselect(BaseEventData e) { lit = held = false; }
        void OnEnable() { t = -1; }
        void Start() { Look(0, 0); }
        /// <summary>For previews outside Play mode: draws it lit (1) or not (0).</summary>
        public void Show(float n) { Look(n, 0); }
        void Update()
        {
            float dt = Mathf.Min(.05f, Time.unscaledDeltaTime), want = lit && button.interactable ? 1 : 0, p = Mathf.MoveTowards(press, held ? 1 : 0, dt * 14);
            float n = t < 0 ? want : Mathf.MoveTowards(t, want, dt * 9); if (n != t || p != press) Look(n, p);
        }
        void Look(float n, float p)
        {
            t = n; press = p; float k = Mathf.SmoothStep(0, 1, n), off = button.interactable ? 1 : .45f; Color a = Color.Lerp(top, hotTop, k), b = Color.Lerp(bottom, hotBottom, k); if (off < 1) { a = Color.Lerp(a, Deck.SteelBottom, .6f); b = Color.Lerp(b, Deck.SteelBottom, .6f); } mesh.Paint(a, b);
            transform.localScale = Vector3.one * (1 + grow * k - .04f * p); foreach (var i in inks) if (i.g) { var c = Color.Lerp(i.idle, i.hot, k); c.a *= off; i.g.color = c; }
        }
    }

    /// <summary>Slides and fades a piece of the page in once. Runs on real time, and a slow first frame can't skip it.</summary>
    public class SlideIn : MonoBehaviour
    {
        Vector2 from, home; float t; CanvasGroup g; RectTransform r;
        public void Begin(Vector2 offset, float delay) { r = (RectTransform)transform; home = r.anchoredPosition; from = home + offset; t = -delay; g = gameObject.AddComponent<CanvasGroup>(); g.alpha = 0; r.anchoredPosition = from; }
        void Update()
        {
            t += Mathf.Min(.04f, Time.unscaledDeltaTime); float u = Mathf.Clamp01(t / .34f), k = 1 - Mathf.Pow(1 - u, 4); r.anchoredPosition = Vector2.LerpUnclamped(from, home, k); g.alpha = Mathf.Clamp01(u * 2.2f); if (u >= 1) { Destroy(g); Destroy(this); }
        }
    }

    public class TapeCrawl : MonoBehaviour { public float speed; RawImage r; void Update() { if (!r) r = GetComponent<RawImage>(); var u = r.uvRect; u.x = Mathf.Repeat(u.x - speed * Time.unscaledDeltaTime, 1); r.uvRect = u; } }

    /// <summary>Hot sparks drifting up the screen, drawn as one mesh.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class Embers : MaskableGraphic
    {
        public int count = 34; Vector4[] p; public override Texture mainTexture { get { return Assets.Tex("fx_glow"); } }
        void Update() { SetVerticesDirty(); }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); var r = rectTransform.rect; if (r.width < 1) return; if (p == null) { p = new Vector4[count]; for (int i = 0; i < count; i++) p[i] = new Vector4(UnityEngine.Random.value, UnityEngine.Random.value, UnityEngine.Random.Range(.04f, .13f), UnityEngine.Random.Range(4f, 13f)); }
            float now = Time.unscaledTime;
            for (int i = 0; i < p.Length; i++)
            {
                var q = p[i]; float life = Mathf.Repeat(q.y + now * q.z, 1), x = r.xMin + r.width * Mathf.Repeat(q.x + life * .09f + Mathf.Sin(now * q.z * 9 + i) * .012f, 1), y = r.yMin + r.height * life * .95f, s = q.w * (1 - life * .5f), a = Mathf.Clamp01(life * 8) * (1 - life) * (.55f + .45f * Mathf.Sin(now * (5 + i % 7) + i));
                Color32 c = Color.Lerp(new Color(1, .35f, .1f, a), new Color(1, .82f, .4f, a), q.x); int k = vh.currentVertCount; Vector2 up = new Vector2(.35f, 1) * s, sd = new Vector2(1, -.35f) * s * .5f, o = new Vector2(x, y);
                vh.AddVert(o - up - sd, c, Vector2.zero); vh.AddVert(o + up - sd, c, Vector2.up); vh.AddVert(o + up + sd, c, Vector2.one); vh.AddVert(o - up + sd, c, Vector2.right); vh.AddTriangle(k, k + 1, k + 2); vh.AddTriangle(k + 2, k + 3, k);
            }
        }
    }

    /// <summary>One line of text that scrolls past forever, like the strip under a sports broadcast.</summary>
    public class Ticker : MonoBehaviour
    {
        RectTransform a, b; float w, x;
        public static void Create(Transform p, string s, int font)
        {
            var t = p.gameObject.AddComponent<Ticker>(); p.gameObject.AddComponent<RectMask2D>(); RectTransform One() { var q = Kit.Txt(p, s, font, Kit.Paper, Kit.LC, Vector2.zero, new Vector2(100, 60), TextAnchor.MiddleLeft, true); q.horizontalOverflow = HorizontalWrapMode.Overflow; t.w = Mathf.Max(400, q.preferredWidth); q.rectTransform.sizeDelta = new Vector2(t.w, 60); return q.rectTransform; }
            t.a = One(); t.b = One(); t.Place();
        }
        void Place() { a.anchoredPosition = new Vector2(24 - x, 0); b.anchoredPosition = new Vector2(24 - x + w, 0); }
        void Update() { x = Mathf.Repeat(x + 62 * Mathf.Min(.05f, Time.unscaledDeltaTime), w); Place(); }
    }

    /// <summary>A stat shown as twelve brush strokes. Changing cars slides from the old value to the new one.</summary>
    public class StatBar : MonoBehaviour
    {
        const int N = 12; static readonly float[] shown = new float[8]; readonly Image[] seg = new Image[N]; int id; float want; bool drawn;
        public static void Create(Transform p, int id, float v, Vector2 pos, float width)
        {
            var r = Kit.Rect(p, "Stat", Kit.CC, pos + new Vector2(width / 2, 0), new Vector2(width, 24)); var s = r.gameObject.AddComponent<StatBar>(); s.id = id; s.want = Mathf.Clamp(v, .06f, 1) * N; float w = width / N;
            for (int i = 0; i < N; i++) { s.seg[i] = Kit.Img(r, null, Color.white, Kit.LC, new Vector2(i * w, 0), new Vector2(9, 25)); s.seg[i].rectTransform.localRotation = Quaternion.Euler(0, 0, -10 + (i * 37 % 7 - 3) * 1.4f); } s.Draw();
        }
        void Update() { if (drawn && shown[id] == want) return; shown[id] = Mathf.MoveTowards(shown[id], want, Mathf.Min(.05f, Time.unscaledDeltaTime) * 26); Draw(); }
        void Draw() { drawn = true; for (int i = 0; i < N; i++) seg[i].color = Color.Lerp(new Color(.62f, .56f, .48f, .28f), Color.Lerp(Kit.Amber, Kit.Gold, i / (N - 1f)), Mathf.Clamp01(shown[id] - i)); }
    }

    /// <summary>Drag anywhere empty to turn the car on its stand.</summary>
    public class DragSpin : MonoBehaviour, IDragHandler { public void OnDrag(PointerEventData e) { Showroom.Turn(-e.delta.x / Mathf.Max(1, Screen.height) * 260); } }

    /// <summary>The stand the chosen car turns on: stage lights, a darker blurred yard behind it, and the camera.</summary>
    public class Showroom : MonoBehaviour
    {
        static float yaw = 205, push; static int last = -1; Transform spin; float drop; GameObject set; UnityEngine.Rendering.VolumeProfile look;
        /// <summary>Turns the stand to an angle: about 205 shows the front, 40 the back.</summary>
        public static void Face(float degrees) { yaw = degrees; push = 0; }
        public static void Turn(float degrees) { yaw += degrees; push = Mathf.Clamp(degrees * 14, -240, 240); }

        public static void Dress(Transform root, Transform spin, int car)
        {
            var s = root.gameObject.AddComponent<Showroom>(); s.spin = spin; if (car != last) { s.drop = 1; last = car; } s.set = new GameObject("Stage set"); s.set.transform.SetParent(root, false);
            void Lamp(Vector3 at, Color c, float power, float angle, bool shadow) { var l = new GameObject("Lamp").AddComponent<Light>(); l.transform.SetParent(s.set.transform, false); l.transform.localPosition = at; l.transform.localRotation = Quaternion.LookRotation(new Vector3(0, 1.1f, 0) - at); l.type = LightType.Spot; l.color = c; l.intensity = power; l.range = 26; l.spotAngle = angle; l.innerSpotAngle = angle * .6f; l.shadows = shadow && !Perf.Low ? LightShadows.Soft : LightShadows.None; }
            Lamp(new Vector3(-5, 7, -8), new Color(1, .9f, .76f), 230, 50, true); Lamp(new Vector3(8, 4.5f, 5), new Color(1, .42f, .14f), 480, 56, false); Lamp(new Vector3(-8, 4.5f, 5), new Color(.3f, .6f, 1), 420, 56, false);
            var v = s.set.AddComponent<UnityEngine.Rendering.Volume>(); v.isGlobal = true; v.priority = 20; var p = s.look = ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>(); v.sharedProfile = p;
            var g = p.Add<UnityEngine.Rendering.Universal.Vignette>(); g.intensity.Override(.4f); g.smoothness.Override(.6f);
            if (!Perf.Low) { var d = p.Add<UnityEngine.Rendering.Universal.DepthOfField>(); d.mode.Override(UnityEngine.Rendering.Universal.DepthOfFieldMode.Gaussian); d.gaussianStart.Override(15); d.gaussianEnd.Override(48); d.gaussianMaxRadius.Override(1.1f); }
            s.set.SetActive(false); s.Pose();
        }
        void OnDestroy() { if (look) Destroy(look); }
        void Update()
        {
            bool on = Menu.I && Menu.I.showroom && !Attract.On; if (set.activeSelf != on) set.SetActive(on); float dt = Mathf.Min(.05f, Time.unscaledDeltaTime);
            push = Mathf.MoveTowards(push, 0, dt * (60 + Mathf.Abs(push) * 2)); yaw += (14 + push) * dt; drop = Mathf.MoveTowards(drop, 0, dt * 2.6f); Pose();
        }
        void Pose() { float u = 1 - drop, y = drop * drop * 1.3f + Mathf.Abs(Mathf.Sin(u * u * Mathf.PI * 2)) * .16f * drop; spin.localPosition = Vector3.up * (.5f + y); spin.localRotation = Quaternion.Euler(0, yaw, 0); }

        /// <summary>Garage: car in the middle, between the panels. Other pages: car to the right of a left-hand panel.</summary>
        public static void Frame(Camera cam, Vector3 stage)
        {
            float sway = Mathf.Sin(Time.time * .13f); Vector3 look, at;
            if (Menu.I && Menu.I.garage) { float back = Mathf.Max(1, 1.78f / Mathf.Max(.4f, cam.aspect)); look = new Vector3(-.55f * back, 1.05f, 0); at = look + new Vector3(sway * .8f, 1.15f, -10.2f * back); var turn = Quaternion.Euler(0, -18, 0); look = turn * look; at = turn * at; }
            else { look = new Vector3(-2.7f, 1.7f, 0); at = new Vector3(-1.6f + sway * .8f, 3.1f, -10.4f); }
            cam.transform.SetPositionAndRotation(stage + at, Quaternion.LookRotation(look - at)); cam.fieldOfView = 46;
        }
    }
}
