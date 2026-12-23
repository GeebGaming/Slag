using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CrashCrew
{
    /// <summary>Phone and tablet graphics: picks the "Mobile" quality level on phones (also phone browsers), "PC" everywhere else.</summary>
    public static class Perf
    {
        /// <summary>True on phones and tablets: fewer mirror frames, shorter shadows, less debris.</summary>
        public static bool Low;
        public static void Setup()
        {
            Low = Application.isMobilePlatform; if (Application.isEditor) return; // leave the editor's own quality level alone
            int want = Low ? 0 : QualitySettings.names.Length - 1; if (QualitySettings.GetQualityLevel() != want) QualitySettings.SetQualityLevel(want, true);
            if (Low) Application.targetFrameRate = 60;
        }
    }

    /// <summary>
    /// On-screen controls for phones: a floating stick on the left (steer, and push to drive / pull back to brake) and buttons on the
    /// right. They feed GameInput, so the cars don't know or care where the input came from. They show on phones, or as soon as the
    /// screen is touched, and only while fighting. On a phone held upright a "turn your phone sideways" card covers the screen.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public class TouchControls : MonoBehaviour
    {
        public enum Btn { Fire, Turbo, Drift, Jump, Roof, Missile, Mine, Swap, Pause, Count }
        public static TouchControls I; public static bool On { get { return I && I.shown; } }
        public static bool Held(Btn b) { return On && I.held[(int)b]; }
        public static bool Down(Btn b) { return On && I.held[(int)b] && !I.was[(int)b]; }
        /// <summary>Stick: x steers; pushing it anywhere but backward drives, pulling it back brakes and reverses.</summary>
        public static float Throttle { get { if (!On) return 0; var s = I.stick; return s.y > -.3f ? Mathf.Max(s.magnitude, s.y) : s.y; } }
        public static float Steer { get { return On ? I.stick.x : 0; } }

        // where the buttons sit, in 1920x1080 units from a corner of the safe area: anchor, centre, diameter
        static readonly (Btn b, string label, Vector2 anchor, Vector2 pos, float size)[] Layout =
        {
            (Btn.Fire, "FIRE", Kit.BR, new Vector2(-250, 490), 240), (Btn.Turbo, "TURBO", Kit.BR, new Vector2(-580, 615), 150), (Btn.Drift, "DRIFT", Kit.BR, new Vector2(-560, 400), 160), (Btn.Jump, "JUMP", Kit.BR, new Vector2(-680, 190), 140),
            (Btn.Roof, "ROOF", Kit.TR, new Vector2(-110, -370), 120), (Btn.Missile, "MISSILE", Kit.TR, new Vector2(-250, -370), 110), (Btn.Mine, "MINE", Kit.TR, new Vector2(-385, -370), 110), (Btn.Swap, "SWAP", Kit.TR, new Vector2(-110, -510), 110),
            (Btn.Pause, "II", Kit.TL, new Vector2(80, -80), 90),
        };
        const float StickRadius = 120;

        readonly bool[] held = new bool[(int)Btn.Count], was = new bool[(int)Btn.Count]; Vector2 stick, origin; int stickId = -1; bool shown, touched;
        Canvas canvas; RectTransform safe, stickBase, stickKnob; readonly RectTransform[] rects = new RectTransform[(int)Btn.Count]; readonly Image[] pads = new Image[(int)Btn.Count]; GameObject turn; Rect lastSafe;
        static Sprite dot;

        public static void Create() { if (!I) { I = new GameObject("Touch controls").AddComponent<TouchControls>(); DontDestroyOnLoad(I.gameObject); } }
        void Awake()
        {
            canvas = Kit.MakeCanvas("Touch canvas", 40, transform); safe = Kit.Fill(canvas.transform, "Safe area"); var spr = Dot();
            stickBase = Kit.Img(safe, null, new Color(1, 1, 1, .12f), Kit.BL, Vector2.zero, Vector2.one * StickRadius * 2).rectTransform; stickBase.GetComponent<Image>().sprite = spr; stickBase.pivot = new Vector2(.5f, .5f);
            stickKnob = Kit.Img(stickBase, null, new Color(1, 1, 1, .45f), Kit.CC, Vector2.zero, Vector2.one * 110).rectTransform; stickKnob.GetComponent<Image>().sprite = spr; stickKnob.pivot = new Vector2(.5f, .5f);
            foreach (var l in Layout)
            {
                var img = Kit.Img(safe, null, new Color(.08f, .1f, .14f, .45f), l.anchor, l.pos, Vector2.one * l.size); img.sprite = spr; var r = img.rectTransform; r.pivot = new Vector2(.5f, .5f); r.anchoredPosition = l.pos;
                var ring = Kit.Img(r, null, l.b == Btn.Fire ? new Color(1, .4f, .2f, .8f) : new Color(1, 1, 1, .5f), Kit.CC, Vector2.zero, Vector2.one * (l.size - 8)); ring.sprite = Ring(); ring.rectTransform.pivot = new Vector2(.5f, .5f); ring.rectTransform.anchoredPosition = Vector2.zero;
                Kit.Txt(r, l.label, Mathf.RoundToInt(Mathf.Clamp(l.size * .2f, 22, 44)), Kit.Paper, Kit.CC, Vector2.zero, Vector2.one * l.size, TextAnchor.MiddleCenter, true).rectTransform.pivot = new Vector2(.5f, .5f);
                rects[(int)l.b] = r; pads[(int)l.b] = img;
            }
            // the "turn your phone sideways" card has its own canvas so it can cover menus too
            var tc = Kit.MakeCanvas("Turn phone", 500, transform); turn = tc.gameObject; var bg = Kit.Fill(tc.transform, "Black").gameObject.AddComponent<Image>(); bg.color = Color.black;
            Kit.Txt(tc.transform, "TURN YOUR PHONE SIDEWAYS", 90, Kit.Paper, Kit.CC, Vector2.zero, new Vector2(1600, 300), TextAnchor.MiddleCenter, true).rectTransform.pivot = new Vector2(.5f, .5f); turn.SetActive(false);
            stickBase.gameObject.SetActive(false); Show(false);
        }

        void Update()
        {
            System.Array.Copy(held, was, held.Length); for (int i = 0; i < held.Length; i++) held[i] = false;
            var ts = Touchscreen.current; bool any = false;
            if (ts != null) foreach (var t in ts.touches) if (t.press.isPressed) { any = true; break; }
            if (any) touched = true; else if (!Application.isMobilePlatform && (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame || Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && ts == null)) touched = false;
            var G = GameManager.I; bool want = (Application.isMobilePlatform || touched) && !GameInput.GamepadActive && G && G.Fighting && !G.paused && !Coop.Active && Time.timeScale > 0;
            turn.SetActive(Application.isMobilePlatform && Screen.height > Screen.width);
            if (want != shown) Show(want); if (!shown) { stickId = -1; stick = Vector2.zero; return; }
            if (Screen.safeArea != lastSafe) { lastSafe = Screen.safeArea; var a = lastSafe; safe.anchorMin = new Vector2(a.xMin / Screen.width, a.yMin / Screen.height); safe.anchorMax = new Vector2(a.xMax / Screen.width, a.yMax / Screen.height); }
            float k = canvas.scaleFactor; bool stickSeen = false;
            if (ts != null) foreach (var t in ts.touches)
                {
                    if (!t.press.isPressed) continue; int id = t.touchId.ReadValue(); var p = t.position.ReadValue(); bool hit = false;
                    for (int i = 0; i < rects.Length; i++) { var r = rects[i]; if (!r) continue; float rad = r.rect.width * .5f * k * 1.15f; if (((Vector2)r.position - p).sqrMagnitude < rad * rad) { held[i] = true; hit = true; } }
                    if (id == stickId) { stickSeen = true; stick = Vector2.ClampMagnitude((p - origin) / (StickRadius * k), 1); continue; }
                    if (!hit && stickId < 0 && p.x < Screen.width * .45f && p.y < Screen.height * .8f && t.press.wasPressedThisFrame) { stickId = id; origin = p; stick = Vector2.zero; stickSeen = true; }
                }
            if (!stickSeen) { stickId = -1; stick = Vector2.zero; }
            stickBase.gameObject.SetActive(stickId >= 0); if (stickId >= 0) { stickBase.position = origin; stickKnob.anchoredPosition = stick * StickRadius; }
            for (int i = 0; i < pads.Length; i++) if (pads[i]) pads[i].color = held[i] ? new Color(1, .45f, .2f, .6f) : new Color(.08f, .1f, .14f, .45f);
        }
        void Show(bool on) { shown = on; safe.gameObject.SetActive(on); if (!on) for (int i = 0; i < held.Length; i++) held[i] = was[i] = false; }

        static Sprite Dot() { if (dot) return dot; dot = Disc(false); return dot; }
        static Sprite ring; static Sprite Ring() { if (ring) return ring; ring = Disc(true); return ring; }
        static Sprite Disc(bool hollow)
        {
            const int N = 128; var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; var px = new Color32[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float d = new Vector2(x - N / 2f + .5f, y - N / 2f + .5f).magnitude; float a = Mathf.Clamp01(N / 2f - 1 - d); if (hollow) a *= Mathf.Clamp01(d - (N / 2f - 7)); px[y * N + x] = new Color32(255, 255, 255, (byte)(a * 255)); }
            t.SetPixels32(px); t.Apply(); return Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(.5f, .5f), 100);
        }
    }
}
