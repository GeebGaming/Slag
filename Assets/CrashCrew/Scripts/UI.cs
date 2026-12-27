using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CrashCrew
{
    public static class Kit
    {
        public static readonly Color Ink = new Color(.025f, .051f, .09f, .91f), Panel = Rgb(0x1B2A3F), Paper = Rgb(0xF5F1E6), Dim = Rgb(0xAFC0D1), Amber = Rgb(0xFF6630), Gold = Rgb(0xFFAE39), Red = Rgb(0xFF3B45), Green = Rgb(0x60DFBB), Blue = Rgb(0x5FE0FF), Deep = Rgb(0x0B121E);
        static Color Rgb(int c) { return District.Rgb(c); }
        public static readonly Vector2 BL = Vector2.zero, BR = new Vector2(1, 0), TL = new Vector2(0, 1), TR = Vector2.one, CC = new Vector2(.5f, .5f), TC = new Vector2(.5f, 1), BC = new Vector2(.5f, 0), LC = new Vector2(0, .5f);

        public static Canvas MakeCanvas(string n, int order, Transform parent)
        {
            var go = new GameObject(n); go.transform.SetParent(parent, false); var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = order;
            var s = go.AddComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920, 1080); s.matchWidthOrHeight = .5f; go.AddComponent<GraphicRaycaster>(); return c;
        }
        /// <summary>Anchor and pivot share a corner, so pos is the offset from that corner.</summary>
        public static RectTransform Rect(Transform p, string n, Vector2 a, Vector2 pos, Vector2 size)
        { var go = new GameObject(n, typeof(RectTransform)); var r = (RectTransform)go.transform; r.SetParent(p, false); r.anchorMin = r.anchorMax = r.pivot = a; r.anchoredPosition = pos; r.sizeDelta = size; return r; }
        public static RectTransform Fill(Transform p, string n) { var r = Rect(p, n, CC, Vector2.zero, Vector2.zero); r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.sizeDelta = Vector2.zero; return r; }
        public static Image Img(Transform p, string spr, Color c, Vector2 a, Vector2 pos, Vector2 size)
        { var i = Rect(p, "Img", a, pos, size).gameObject.AddComponent<Image>(); i.color = c; i.raycastTarget = false; if (spr != null) { bool panel = spr == "Tex/ui_panel"; i.sprite = Assets.Spr(spr, panel ? 20 : 0); if (panel) { i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 1.4f; } } return i; }
        public static Text Txt(Transform p, string s, int size, Color c, Vector2 a, Vector2 pos, Vector2 box, TextAnchor al = TextAnchor.MiddleLeft, bool display = false, bool shadow = false)
        { var t = Rect(p, "Txt", a, pos, box).gameObject.AddComponent<Text>(); t.text = s; t.font = display ? Assets.Display : Assets.Body; t.fontSize = size; t.color = c; t.alignment = al; t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; if (shadow) { var o = t.gameObject.AddComponent<Shadow>(); o.effectColor = new Color(0, 0, 0, .75f); o.effectDistance = new Vector2(2, -2); } return t; }

        public static Button Btn(Transform p, string label, Vector2 a, Vector2 pos, Vector2 size, Action act, bool primary = false, int font = 34, TextAnchor al = TextAnchor.MiddleCenter)
        {
            var i = Img(p, "Tex/ui_panel", Color.white, a, pos, size); i.raycastTarget = true; i.name = label; var b = i.gameObject.AddComponent<Button>(); var cb = b.colors; cb.normalColor = primary ? Rgb(0x8A3A28) : Panel; cb.highlightedColor = cb.selectedColor = Amber; cb.pressedColor = Paper; cb.disabledColor = new Color(.1f, .16f, .25f, .5f); cb.fadeDuration = .06f; b.colors = cb;
            var t = Txt(i.transform, label, font, Paper, CC, Vector2.zero, size - new Vector2(44, 0), al, true); t.name = "Label"; b.onClick.AddListener(() => { AudioMan.UI("ui_ok", .5f); act(); }); i.gameObject.AddComponent<HoverSelect>().label = t; return b;
        }
    }

    /// <summary>Mouse hover and gamepad selection share one highlighted state.</summary>
    public class HoverSelect : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IDeselectHandler
    {
        public Text label, tip; public Image icon; public Color iconTint; public string tipText;
        public void OnPointerEnter(PointerEventData e) { var b = GetComponent<Button>(); if (b.interactable) EventSystem.current.SetSelectedGameObject(gameObject); }
        public void OnSelect(BaseEventData e) { if (label) label.color = Kit.Deep; if (icon) icon.color = Kit.Deep; if (tip) tip.text = tipText; AudioMan.UI("ui_move", .3f); }
        public void OnDeselect(BaseEventData e) { if (label) label.color = Kit.Paper; if (icon) icon.color = iconTint; }
        void OnDisable() { if (label) label.color = Kit.Paper; }
    }

    /// <summary>Two-color gradient over an Image or Text, blended over its normal color by amount. Black drop shadows stay black.</summary>
    public class HeatTint : BaseMeshEffect
    {
        public static readonly Color Yellow = new Color(1, .86f, .12f), Red = new Color(1, .13f, .05f); public Color from = Yellow, to = Red; public bool down; float amount;
        public float Amount { set { if (Mathf.Abs(value - amount) < .002f) return; amount = value; if (graphic) graphic.SetVerticesDirty(); } }
        public static HeatTint On(Graphic g, bool down = false) { var h = g.gameObject.AddComponent<HeatTint>(); h.down = down; return h; }
        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || amount <= 0 || vh.currentVertCount == 0) return; var r = graphic.rectTransform; Vector2 dir = Quaternion.Inverse(r.localRotation) * (down ? Vector3.down : Vector3.right); var v = default(UIVertex); float lo = float.MaxValue, hi = float.MinValue;
            if (graphic is Text) for (int i = 0; i < vh.currentVertCount; i++) { vh.PopulateUIVertex(ref v, i); float d = Vector2.Dot(v.position, dir); lo = Mathf.Min(lo, d); hi = Mathf.Max(hi, d); } else { float c = Vector2.Dot(r.rect.center, dir), h = (Mathf.Abs(dir.x) > Mathf.Abs(dir.y) * 1.01f || !down ? r.rect.width : r.rect.height) * .5f; lo = c - h; hi = c + h; }
            for (int i = 0; i < vh.currentVertCount; i++) { vh.PopulateUIVertex(ref v, i); Color o = v.color; if (o.r + o.g + o.b < .02f) continue; var q = Color.LerpUnclamped(from, to, Mathf.InverseLerp(lo, hi, Vector2.Dot(v.position, dir))); q = Color.Lerp(o, q, amount); q.a = o.a; v.color = q; vh.SetUIVertex(v, i); }
        }
    }

    public partial class HUD : MonoBehaviour
    {
        public static HUD I; public Canvas canvas; RectTransform root, full; Vehicle p;
        Image armor, armorGhost, turbo, heat, hurt, reticle, lockBox, lockHp, radar, sweep; RectTransform streets; Arena mapped; Image mirrorBox; RawImage mirror; RectTransform dial, needle; Image tickGlow, redGlow, needleGlow, halo, turboGlow; Text mph; float shown, neon; readonly Image[] tireI = new Image[6]; Image barTop, barBottom; Text moment, momentSub; float momentT; Text armorT, left, sub, lockT, weapT, weapB, mineT, scrapT, bossT, big, title, subtitle, toast; float bigT, titleT, toastT, hurtA, scrapP; Image bossBar, bossFill, shield; class Mark { public Image bg, fill; public Destructible d; } readonly List<Mark> marks = new List<Mark>(); Destructible hotDepot; float hotT;
        RectTransform dash, gauge, mirrorR, radarR; Image armorGlow, rim, rimGlow, carTop, radarRim, radarGlow, mirrorLine, mirrorGlow, bossLine, bossGlow, hitMark, streakA, streakB, wreckBar; Text wreck, wreckSub, scrapAdd; readonly Image[] slotLine = new Image[GameTuning.Guns], slotGlow = new Image[GameTuning.Guns]; readonly float[] slotPop = new float[GameTuning.Guns], slotSize = new float[GameTuning.Guns]; readonly int[] slotHad = new int[GameTuning.Guns];
        float boot, gaugeHit, jolt, leftPop, sweepA, hitT, wreckT, addT, scrapShown = -1, killAt = -99, ghost = 1; int addN, kills, lastGun = -1; bool hitBig; Vector3 hitAt; Vector2 sway; float lastSpeed; string status = ""; Vehicle locked; Color neonC = Kit.Blue; float neonG; const float Boot = 1.25f;
        const float EngineAt = .35f; RectTransform engine; Image engineI, engineGlow; Text engineT; bool engineOn; int manned; bool wasManned;
        static Color A(Color c, float a) { c.a = a; return c; }
        /// <summary>A frame with cut corners: "" is the glass, "_line" the tube and "_glow" its light.</summary>
        static Image Box(Transform p, string part, Color c, Vector2 a, Vector2 pos, Vector2 size) { bool g = part == "_glow"; var i = Kit.Img(p, null, c, a, pos, g ? size + Vector2.one * 80 / 3 : size); i.sprite = Assets.Spr("Tex/ui_box" + part, g ? 100 : 60); i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 3; return i; }
        readonly Image[] slot = new Image[GameTuning.Guns], slotIcon = new Image[GameTuning.Guns], slotFill = new Image[GameTuning.Guns]; readonly Text[] slotN = new Text[GameTuning.Guns], slotKey = new Text[GameTuning.Guns]; readonly List<Image> blips = new List<Image>(), picks = new List<Image>();
        class Bar { public RectTransform r; public Image fill; public Text name; } readonly List<Bar> bars = new List<Bar>();
        class Num { public Text t; public float life, val; public bool crit; public Vehicle v; public Vector3 w; } readonly List<Num> nums = new List<Num>();
        class Dir { public Image i; public float a; public Vector3 from; } readonly List<Dir> dirs = new List<Dir>(); class Line { public RectTransform r; public Text t; public CanvasGroup g; public float life; } readonly List<Line> feed = new List<Line>();

        public static void Create() { if (I != null) return; var go = new GameObject("HUD"); I = go.AddComponent<HUD>(); I.Build(); }
        public static void Show(bool on) { if (I) I.canvas.gameObject.SetActive(on); }

        void Build()
        {
            canvas = Kit.MakeCanvas("HudCanvas", 5, transform); full = (RectTransform)canvas.transform; root = Kit.Fill(full, "Root");
            hurt = Kit.Img(root, "Tex/ui_vignette", new Color(.8f, .05f, .03f, 0), Kit.CC, Vector2.zero, Vector2.zero); hurt.rectTransform.anchorMin = Vector2.zero; hurt.rectTransform.anchorMax = Vector2.one;
            // everything bolted to the dashboard sways together
            Image Streaks() { var q = Kit.Img(root, "Tex/ui_speed", Color.clear, Kit.CC, Vector2.zero, Vector2.zero); q.rectTransform.anchorMin = Vector2.zero; q.rectTransform.anchorMax = Vector2.one; return q; } streakA = Streaks(); streakB = Streaks();
            dash = Kit.Fill(root, "Dash"); dash.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            // armor gauge: ten chunks around the car, which shows its tires
            const float GS = 258; gauge = Kit.Rect(dash, "Armor", Kit.BL, new Vector2(28, 24), new Vector2(GS, GS)); gauge.pivot = Kit.CC; gauge.anchoredPosition += Vector2.one * GS / 2;
            Image Ring(string n, Color c, float k = 1) { return Kit.Img(gauge, "Tex/" + n, c, Kit.CC, Vector2.zero, Vector2.one * GS * k); } Image RingArc(string n, Color c, float k = 1, bool turn = true) { var r = Ring(n, c, k); r.type = Image.Type.Filled; r.fillMethod = Image.FillMethod.Radial360; r.fillOrigin = (int)Image.Origin360.Bottom; r.fillClockwise = true; r.rectTransform.localRotation = Quaternion.Euler(0, 0, turn ? -45 : 0); return r; } /* the segment art already starts at the lower left, 45 degrees round from the bottom, so it is not turned and fills from .125 */
            Ring("ui_dial_face", Color.white); rimGlow = Ring("ui_gauge_rim_glow", Kit.Blue); rim = Ring("ui_gauge_rim", Kit.Blue); Ring("ui_gauge_seg", new Color(1, 1, 1, .09f)); armorGhost = RingArc("ui_gauge_seg", new Color(1, 1, 1, .6f), 1, false); armorGlow = RingArc("ui_gauge_seg_glow", Kit.Green, 1, false); armor = RingArc("ui_gauge_seg", Kit.Green, 1, false); shield = RingArc("ui_dial_thin", new Color(.45f, .75f, 1), 1.06f);
            carTop = Kit.Img(gauge, "Tex/ui_car_top", Kit.Blue, Kit.CC, new Vector2(0, 16), new Vector2(104, 104)); for (int i = 0; i < 6; i++) tireI[i] = Kit.Img(carTop.transform, null, Kit.Paper, Kit.CC, Vector2.zero, new Vector2(8, 18));
            armorT = Kit.Txt(gauge, "", 46, Kit.Paper, Kit.CC, new Vector2(0, -68), new Vector2(150, 52), TextAnchor.MiddleCenter, true, true); engine = Kit.Rect(dash, "Check engine", Kit.BL, new Vector2(300, 44), new Vector2(150, 120)); engineGlow = Kit.Img(engine, "Tex/ui_engine_glow", Kit.Gold, Kit.CC, new Vector2(0, 14), new Vector2(150, 150)); engineI = Kit.Img(engine, "Tex/ui_engine", Kit.Gold, Kit.CC, new Vector2(0, 14), new Vector2(100, 100)); engineT = Kit.Txt(engine, "CHECK ENGINE", 23, Kit.Gold, Kit.CC, new Vector2(0, -50), new Vector2(170, 28), TextAnchor.MiddleCenter, true, true); manned = PlayerPrefs.GetInt("gun_seen", 0);
            Kit.Txt(gauge, "ARMOR", 17, Kit.Dim, Kit.CC, new Vector2(0, -99), new Vector2(100, 22), TextAnchor.MiddleCenter, true);
// speedometer: needle for speed, outer arc for turbo, thin inner arc for gun heat
            dial = Kit.Rect(dash, "Speedometer", Kit.BR, new Vector2(-28, 24), new Vector2(286, 286)); Image Layer(Transform p, string n, Color c, float k = 1) { return Kit.Img(p, "Tex/" + n, c, Kit.CC, Vector2.zero, Vector2.one * 286 * k); }
            halo = Layer(dial, "ui_halo", Kit.Blue, 1.22f); Layer(dial, "ui_dial_face", Color.white); tickGlow = Layer(dial, "ui_dial_ticks_glow", Kit.Blue); redGlow = Layer(dial, "ui_dial_red_glow", Kit.Red); Layer(dial, "ui_dial_ticks", new Color(.86f, .98f, 1)); Layer(dial, "ui_dial_red", new Color(1, .5f, .5f));
            Image Arc(string n, Color c) { var r = Layer(dial, n, c); r.type = Image.Type.Filled; r.fillMethod = Image.FillMethod.Radial360; r.fillOrigin = (int)Image.Origin360.Bottom; r.fillClockwise = true; r.rectTransform.localRotation = Quaternion.Euler(0, 0, -45); return r; }
            Arc("ui_dial_arc", new Color(1, 1, 1, .08f)).fillAmount = .75f; turboGlow = Arc("ui_dial_arc_glow", Kit.Blue); turbo = Arc("ui_dial_arc", Kit.Blue); heat = Arc("ui_dial_thin", Kit.Amber);
            for (int i = 0; i <= 7; i++) { float an = (-135 + 270 * i / 7f) * Mathf.Deg2Rad; Kit.Txt(dial, (i * 20).ToString(), i >= 5 ? 16 : 18, i >= 6 ? new Color(1, .55f, .55f) : Kit.Paper, Kit.CC, new Vector2(Mathf.Sin(an), Mathf.Cos(an)) * 66, new Vector2(44, 24), TextAnchor.MiddleCenter, true); }
            mph = Kit.Txt(dial, "0", 50, Kit.Paper, Kit.CC, new Vector2(0, -64), new Vector2(150, 56), TextAnchor.MiddleCenter, true, true); Kit.Txt(dial, "MPH", 19, Kit.Dim, Kit.CC, new Vector2(0, -98), new Vector2(100, 24), TextAnchor.MiddleCenter, true);
            needle = Kit.Rect(dial, "Needle", Kit.CC, Vector2.zero, Vector2.zero); needleGlow = Layer(needle, "ui_needle_glow", Kit.Amber); Layer(needle, "ui_needle", new Color(1, .8f, .68f));
            // mirror
            mirrorR = Kit.Rect(dash, "Mirror", Kit.TC, new Vector2(0, -22), new Vector2(524, 170)); mirrorGlow = Box(mirrorR, "_glow", Kit.Blue, Kit.CC, Vector2.zero, new Vector2(524, 170)); mirrorBox = Box(mirrorR, "", Kit.Deep, Kit.CC, Vector2.zero, new Vector2(522, 168)); mirrorBox.gameObject.AddComponent<Mask>(); var mg = new GameObject("View", typeof(RectTransform), typeof(RawImage)); mg.transform.SetParent(mirrorBox.transform, false); mirror = mg.GetComponent<RawImage>(); mirror.raycastTarget = false; mirror.rectTransform.sizeDelta = new Vector2(524, 170); mirror.uvRect = new Rect(1, 0, -1, 1); mirrorLine = Box(mirrorR, "_line", Kit.Blue, Kit.CC, Vector2.zero, new Vector2(524, 170));
            // weapons
            var w = Kit.Rect(dash, "Weapons", Kit.BR, new Vector2(-336, 40), new Vector2(760, 170));
            for (int i = 0; i < GameTuning.Guns; i++)
            {
                slot[i] = Kit.Img(w, null, Color.clear, Kit.BR, Vector2.zero, new Vector2(104, 96)); slot[i].enabled = false; var sl = slot[i].transform; slotGlow[i] = Kit.Img(sl, "Tex/ui_tile_glow", Kit.Amber, Kit.CC, Vector2.zero, new Vector2(144, 136)); Kit.Img(sl, "Tex/ui_tile", Kit.Ink, Kit.CC, Vector2.zero, new Vector2(104, 96)); slotFill[i] = Kit.Img(sl, "Tex/ui_tile", Kit.Blue, Kit.CC, Vector2.zero, new Vector2(104, 96)); slotFill[i].type = Image.Type.Filled; slotFill[i].fillMethod = Image.FillMethod.Vertical; slotFill[i].fillOrigin = 0;
                slotLine[i] = Kit.Img(sl, "Tex/ui_tile_line", Kit.Blue, Kit.CC, Vector2.zero, new Vector2(104, 96)); slotIcon[i] = Kit.Img(sl, "Icons/weapon_" + i, Color.white, Kit.CC, new Vector2(0, 6), new Vector2(84, 63)); slotN[i] = Kit.Txt(sl, "", 28, Kit.Paper, Kit.BR, new Vector2(-20, 3), new Vector2(60, 34), TextAnchor.MiddleRight, true, true); slotKey[i] = Kit.Txt(sl, "", 18, Kit.Dim, Kit.TR, new Vector2(-9, -5), new Vector2(60, 22), TextAnchor.MiddleRight); slotSize[i] = 1;
            }
            weapT = Kit.Txt(w, "", 36, Kit.Paper, Kit.BR, new Vector2(0, 148), new Vector2(600, 44), TextAnchor.MiddleRight, true, true); weapB = Kit.Txt(w, "", 24, Kit.Paper, Kit.BR, new Vector2(0, 121), new Vector2(600, 28), TextAnchor.MiddleRight, false, true); mineT = Kit.Txt(w, "", 28, Kit.Paper, Kit.BR, new Vector2(0, 4), new Vector2(170, 34), TextAnchor.MiddleRight, true, true);
            // status
            left = Kit.Txt(dash, "", 46, Kit.Paper, Kit.TL, new Vector2(40, -24), new Vector2(700, 76), TextAnchor.MiddleLeft, true, true); sub = Kit.Txt(dash, "", 28, Kit.Paper, Kit.TL, new Vector2(42, -100), new Vector2(700, 34), TextAnchor.MiddleLeft, false, true);
            radarR = Kit.Rect(dash, "Radar", Kit.TR, new Vector2(-34, -28), new Vector2(250, 250)); radarGlow = Kit.Img(radarR, "Tex/ui_radar_rim_glow", Kit.Blue, Kit.CC, Vector2.zero, new Vector2(250, 250)); radar = Kit.Img(radarR, "Tex/ui_disc", new Color(.02f, .045f, .085f, .88f), Kit.CC, Vector2.zero, new Vector2(230, 230)); radar.gameObject.AddComponent<Mask>(); Kit.Img(radar.transform, "Tex/ui_radar_grid", A(Kit.Blue, .16f), Kit.CC, Vector2.zero, new Vector2(230, 230)); sweep = Kit.Img(radar.transform, "Tex/ui_sweep", A(Kit.Blue, .3f), Kit.CC, Vector2.zero, new Vector2(230, 230)); streets = Kit.Rect(radar.transform, "Streets", Kit.CC, Vector2.zero, Vector2.zero); Kit.Img(radar.transform, "Tex/ui_arrow", Kit.Paper, Kit.CC, Vector2.zero, new Vector2(22, 22)); radarRim = Kit.Img(radarR, "Tex/ui_radar_rim", Kit.Blue, Kit.CC, Vector2.zero, new Vector2(250, 250));
            scrapT = Kit.Txt(dash, "", 40, Kit.Gold, Kit.TL, new Vector2(42, -140), new Vector2(500, 50), TextAnchor.MiddleLeft, true, true); scrapAdd = Kit.Txt(dash, "", 32, Kit.Gold, Kit.TL, new Vector2(42, -140), new Vector2(200, 50), TextAnchor.MiddleLeft, true, true);
            bossBar = Box(dash, "", Kit.Ink, Kit.TC, new Vector2(0, -34), new Vector2(760, 74)); bossGlow = Box(bossBar.transform, "_glow", Kit.Red, Kit.CC, Vector2.zero, new Vector2(760, 74)); bossLine = Box(bossBar.transform, "_line", Kit.Red, Kit.CC, Vector2.zero, new Vector2(760, 74)); bossT = Kit.Txt(bossBar.transform, "", 30, Kit.Paper, Kit.TC, new Vector2(0, -4), new Vector2(720, 38), TextAnchor.MiddleCenter, true); var bb = Kit.Img(bossBar.transform, null, new Color(1, 1, 1, .1f), Kit.BC, new Vector2(0, 12), new Vector2(716, 16)); bossFill = Kit.Img(bb.transform, null, Kit.Red, Kit.LC, Vector2.zero, new Vector2(716, 16));
            // centre
            reticle = Kit.Img(root, "Tex/ui_reticle", new Color(1, 1, 1, .8f), Kit.CC, Vector2.zero, new Vector2(54, 54)); lockBox = Kit.Img(root, "Tex/ui_lock", Kit.Red, Kit.CC, Vector2.zero, new Vector2(110, 110)); var lb = Kit.Img(lockBox.transform, null, new Color(0, 0, 0, .6f), Kit.TC, new Vector2(0, 22), new Vector2(150, 10)); lockHp = Kit.Img(lb.transform, null, Kit.Red, Kit.LC, Vector2.zero, new Vector2(150, 10)); lockT = Kit.Txt(lockBox.transform, "", 25, Kit.Paper, Kit.TC, new Vector2(0, 54), new Vector2(340, 30), TextAnchor.MiddleCenter, false, true);
            big = Kit.Txt(root, "", 170, Kit.Paper, Kit.CC, new Vector2(0, 150), new Vector2(1700, 220), TextAnchor.MiddleCenter, true, true); title = Kit.Txt(root, "", 100, Kit.Amber, Kit.CC, new Vector2(0, 300), new Vector2(1700, 130), TextAnchor.MiddleCenter, true, true); subtitle = Kit.Txt(root, "", 42, Kit.Paper, Kit.CC, new Vector2(0, 222), new Vector2(1700, 60), TextAnchor.MiddleCenter, false, true);
            toast = Kit.Txt(root, "", 44, Kit.Paper, Kit.BC, new Vector2(0, 220), new Vector2(1200, 56), TextAnchor.MiddleCenter, true, true); barTop = Kit.Img(full, null, Color.black, Kit.TC, Vector2.zero, new Vector2(4000, 0)); barBottom = Kit.Img(full, null, Color.black, Kit.BC, Vector2.zero, new Vector2(4000, 0));
            moment = Kit.Txt(root, "", 118, Kit.Amber, Kit.CC, new Vector2(0, 372), new Vector2(1600, 140), TextAnchor.MiddleCenter, true, true); momentSub = Kit.Txt(root, "", 46, Kit.Paper, Kit.CC, new Vector2(0, 290), new Vector2(1600, 60), TextAnchor.MiddleCenter, true, true); 
            hitMark = Kit.Img(root, "Tex/ui_hit", Color.clear, Kit.CC, Vector2.zero, new Vector2(78, 78)); wreck = Kit.Txt(root, "", 84, Kit.Blue, Kit.CC, new Vector2(0, 286), new Vector2(1400, 100), TextAnchor.MiddleCenter, true, true); wreckBar = Kit.Img(root, "Tex/ui_wirebar", Kit.Blue, Kit.CC, new Vector2(0, 240), new Vector2(0, 5)); wreckSub = Kit.Txt(root, "", 34, Kit.Paper, Kit.CC, new Vector2(0, 215), new Vector2(1200, 44), TextAnchor.MiddleCenter, true, true); BuildTerminal(); wreckHeat = HeatTint.On(wreck, true); rimHeat = HeatTint.On(rim); rimGlowHeat = HeatTint.On(rimGlow); heats = Array.ConvertAll(new Graphic[] { halo, tickGlow, turboGlow, turbo, radarRim, radarGlow, mirrorLine, mirrorGlow, streakA, streakB }, g => HeatTint.On(g)); canvas.gameObject.SetActive(false);
        }
        /// <summary>Headline for a slow-motion moment.</summary>
        public static void Moment(string a, string b, Color c) { if (!I) return; I.moment.text = a; I.momentSub.text = b; I.moment.color = c; I.momentT = 1.5f; }

        public void Bind(Vehicle v)
        {
            p = v; boot = Boot; engineOn = wasOn = false; cut = 0; term.gameObject.SetActive(false); scrapShown = -1; status = ""; kills = 0; killAt = -99; wreckT = hitT = addT = gaugeHit = jolt = 0; addN = 0; sway = Vector2.zero; ghost = v.health / v.maxHealth; lastGun = v.current; locked = null; wreck.text = wreckSub.text = scrapAdd.text = ""; for (int i = 0; i < GameTuning.Guns; i++) { slotPop[i] = 0; slotSize[i] = 1; slotHad[i] = 99; } for (int i = 0; i < 6; i++) { tireI[i].enabled = i < v.TireCount; if (i < v.TireCount) { var pv = v.rig.pivots[i]; tireI[i].rectTransform.anchoredPosition = new Vector2(Mathf.Sign(pv.x) * 25, pv.z * 18); } } momentT = 0; big.text = title.text = subtitle.text = toast.text = ""; hurtA = 0; foreach (var n in nums) n.t.gameObject.SetActive(false); foreach (var f in feed) { f.life = 0; f.r.gameObject.SetActive(false); } foreach (var d in dirs) d.a = 0;
        }
        public static void Big(string s, float t) { if (!I) return; I.big.text = s; I.bigT = t; }
        public static void Title(string s, string b) { if (!I) return; I.title.text = s; I.subtitle.text = b; I.titleT = 3.4f; }
        public static void Toast(string s, Color c) { if (!I) return; I.toast.text = s; I.toast.color = c; I.toastT = 1.8f; }
        public static void Hurt(float d, Vector3 from)
        {
            if (!I || !I.canvas.isActiveAndEnabled) return; I.hurtA = Mathf.Min(.5f, I.hurtA + d * .015f); if (d >= 1) I.Pop(-d); I.gaugeHit = 1; I.jolt = Mathf.Min(1, I.jolt + d * .03f); Dir x = null; foreach (var q in I.dirs) if (q.a <= 0) x = q; if (x == null) { if (I.dirs.Count > 5) return; x = new Dir { i = Kit.Img(I.root, "Tex/ui_arrow", Kit.Red, Kit.CC, Vector2.zero, new Vector2(46, 46)) }; I.dirs.Add(x); } x.from = from; x.a = 1;
        }
        /// <summary>Armor changes shown on the dial: red "-N" when hit, green "+N" and a green pulse when repaired.</summary>
        public static void Healed(float n) { if (!I || !I.canvas.isActiveAndEnabled) return; I.healP = 1; I.Pop(n); AudioMan.UI("ui_move", .3f); }
        Text hpPop; float hpPopT, hpPopN, healP;
        void Pop(float n)
        {
            if (!hpPop) { hpPop = Kit.Txt(gauge, "", 50, Kit.Paper, Kit.CC, new Vector2(0, 170), new Vector2(240, 60), TextAnchor.MiddleCenter, true, true); hpPop.rectTransform.pivot = new Vector2(.5f, .5f); }
            if (hpPopT <= 0 || Mathf.Sign(n) != Mathf.Sign(hpPopN)) hpPopN = 0; hpPopN += n; hpPopT = 1.1f; int v = Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(hpPopN)));
            hpPop.text = (hpPopN > 0 ? "+" : "-") + v; hpPop.color = hpPopN > 0 ? Kit.Green : Kit.Red; hpPop.fontSize = (int)Mathf.Lerp(40, 66, Mathf.Abs(hpPopN) / 60);
        }
        void PopTick(float dt)
        {
            healP = Mathf.MoveTowards(healP, 0, dt * 1.6f); if (healP > 0) { armorGlow.color = A(Kit.Green, Mathf.Clamp01(.5f + healP)); rim.color = A(Color.Lerp(rim.color, Kit.Green, healP), .95f); rimGlow.color = A(Kit.Green, healP); gauge.localScale = Vector3.one * (1 + healP * .09f); }
            if (!hpPop) return; hpPopT -= dt; hpPop.gameObject.SetActive(hpPopT > 0); if (hpPopT <= 0) return; float k = 1 - hpPopT / 1.1f; hpPop.rectTransform.anchoredPosition = new Vector2(0, 160 + k * 60); var c = hpPop.color; c.a = Mathf.Clamp01(hpPopT * 2.5f); hpPop.color = c; hpPop.rectTransform.localScale = Vector3.one * (1 + Mathf.Clamp01(.25f - k) * 1.6f);
        }
        public static void ScrapTick(int n = 0) { if (I) { I.scrapP = 1; if (n > 0) { I.addN = (I.addT > 0 ? I.addN : 0) + n; I.addT = 1.3f; } } AudioMan.UI("ui_move", .25f); }
        public static void Depot(Destructible d) { if (I) { I.hotDepot = d; I.hotT = 2; } }
        public static void DamageDealt(Vehicle v, float d, Vector3 at, bool crit = false)
        {
            if (!I || d <= 0) return; if (d >= 2) { I.hitT = Mathf.Max(I.hitT, .26f); I.hitBig = crit; I.hitAt = at; } Num n = null; foreach (var q in I.nums) if (q.life > .35f && q.v == v) { n = q; break; }
            if (n == null) { foreach (var q in I.nums) if (q.life <= 0) { n = q; break; } if (n == null) { if (I.nums.Count > 12) return; n = new Num { t = Kit.Txt(I.root, "", 40, Kit.Amber, Kit.CC, Vector2.zero, new Vector2(200, 50), TextAnchor.MiddleCenter, true, true) }; I.nums.Add(n); } n.val = 0; n.v = v; }
            n.val += d; n.life = .9f; if (n.life > 0) n.crit = crit || n.crit && n.val > d; n.w = v.Center + Vector3.up * 3.9f; n.t.text = Mathf.Max(1, Mathf.RoundToInt(n.val)).ToString(); n.t.fontSize = (int)Mathf.Lerp(34, 64, n.val / 60); n.t.gameObject.SetActive(true);
        }
        /// <summary>The player wrecked someone. Wrecks close together climb the ladder.</summary>
        public static void Kill(Vehicle v)
        {
            if (!I) return; I.kills = Time.time - I.killAt < 9 ? I.kills + 1 : 1; I.killAt = Time.time; int k = I.kills; I.wreck.text = k == 1 ? "WRECKED" : k == 2 ? "DOUBLE WRECK" : k == 3 ? "TRIPLE WRECK" : "PILE-UP x" + k; I.wreckSub.text = v.driver.ToUpper(); I.wreck.color = I.wreckBar.color = k == 1 ? Kit.Blue : k == 2 ? Kit.Gold : k == 3 ? Kit.Amber : Kit.Red; I.wreckHeat.from = k < 4 ? HeatTint.Yellow : new Color(1, .62f, .1f); I.wreckHeat.to = k == 2 ? new Color(1, .42f, .06f) : HeatTint.Red; I.wreckHeat.Amount = k > 1 ? 1 : 0; I.wreck.SetVerticesDirty(); I.wreckT = 1.6f; I.hitT = .5f; I.hitBig = true; I.hitAt = v.Center; if (k > 1) AudioMan.UI("win", .4f);
        }
        static readonly Color Hot = new Color(1, .56f, .1f); HeatTint[] heats; HeatTint rimHeat, rimGlowHeat, wreckHeat;
        public static void Feed(string a, string how, string b, bool mine, bool me)
        {
            if (!I) return; Line l = null; foreach (var q in I.feed) if (q.life <= 0) { l = q; break; }
            if (l == null) { if (I.feed.Count > 5) { l = I.feed[0]; } else { var im = Box(I.dash, "", Kit.Ink, Kit.TR, Vector2.zero, new Vector2(560, 42)); l = new Line { r = im.rectTransform, g = im.gameObject.AddComponent<CanvasGroup>(), t = Kit.Txt(im.transform, "", 26, Kit.Paper, Kit.CC, Vector2.zero, new Vector2(530, 40), TextAnchor.MiddleRight) }; I.feed.Add(l); } }
            I.feed.Remove(l); I.feed.Add(l); l.life = 5; l.r.gameObject.SetActive(true); string ca = mine ? "5FE0FF" : "F5F1E6", cb = me ? "FF3B45" : "F5F1E6"; l.t.text = "<color=#" + ca + ">" + a + "</color>  <color=#AFC0D1>" + how + "</color>  <color=#" + cb + ">" + b + "</color>";
        }

        bool ToUI(Vector3 world, out Vector2 ui)
        {
            var c = ChaseCamera.I.cam; var s = c.WorldToViewportPoint(world); ui = new Vector2((s.x - .5f) * full.rect.width, (s.y - .5f) * full.rect.height); return s.z > .5f && s.x > -.05f && s.x < 1.05f && s.y > -.05f && s.y < 1.05f;
        }
        static void W(Image i, float w) { var s = i.rectTransform.sizeDelta; s.x = w; i.rectTransform.sizeDelta = s; }

        void LateUpdate()
        {
            if (!canvas.gameObject.activeSelf || p == null) return; float dt = Time.unscaledDeltaTime; var gm = GameManager.I; var T = GameTuning.I; float hp = p.health / p.maxHealth;
            boot = Mathf.Max(0, boot - dt); float up = 1 - boot / Boot, grow = Mathf.SmoothStep(0, 1, up); Dial(dt); Dash(dt, up);
            ghost = Mathf.Max(hp, Mathf.MoveTowards(ghost, hp, dt * .3f)); gaugeHit = Mathf.MoveTowards(gaugeHit, 0, dt * 3.5f); var ac = hp > .45f ? Color.Lerp(Kit.Gold, Kit.Green, (hp - .5f) * 10) : Color.Lerp(Kit.Red, Kit.Gold, (hp - .25f) * 8); bool low = hp < .3f && p.Alive; float beat = low ? Mathf.Pow(Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3.4f)), 6) : 0;
            armor.fillAmount = armorGlow.fillAmount = .125f + .75f * hp * grow; armorGhost.fillAmount = .125f + .75f * ghost * grow; armor.color = Color.Lerp(ac, Color.white, gaugeHit * .85f); armorGlow.color = A(ac, Mathf.Clamp01(neonG * .8f + gaugeHit * .6f + beat * .6f)); var rc = Color.Lerp(neonC, Kit.Red, Mathf.Max(gaugeHit, low ? .6f + .4f * beat : 0)); rim.color = A(rc, .9f); rimGlow.color = A(rc, Mathf.Clamp01(neonG + gaugeHit * .7f + beat * .6f)); carTop.color = A(Color.Lerp(rc, Color.white, .25f), .95f); gauge.localScale = Vector3.one * (1 + gaugeHit * .07f + beat * .035f); armorT.horizontalOverflow = HorizontalWrapMode.Overflow; armorT.text = Mathf.CeilToInt(p.health * grow) + "<size=24><color=#8A93A0>/" + Mathf.CeilToInt(p.maxHealth) + "</color></size>"; /* current armor out of the maximum, so the number agrees with the ring */ armorT.color = low ? Color.Lerp(Kit.Paper, Kit.Red, .4f + .6f * beat) : Kit.Paper;
            { float am = SlowMo.Amount; barTop.rectTransform.sizeDelta = barBottom.rectTransform.sizeDelta = new Vector2(4000, 30 * am); momentT -= dt; float k = Mathf.Clamp01(momentT * 3), pop = 1 + Mathf.Clamp01((momentT - 1.32f) * 5) * .5f; var mc = moment.color; mc.a = k; moment.color = mc; moment.transform.localScale = Vector3.one * pop; momentSub.color = new Color(Kit.Paper.r, Kit.Paper.g, Kit.Paper.b, k); }
            // check engine: steady when hurt, flashing when nearly gone, and a bulb test as the dash powers up
            { bool hurtNow = hp < EngineAt && p.Alive, bad = hp < EngineAt * .5f; if (hurtNow && !engineOn && boot <= 0) AudioMan.UI("chime", .7f); if (boot <= 0) engineOn = hurtNow; float lit = boot > 0 ? Mathf.Clamp01(Mathf.Sin(up * Mathf.PI) * 2) : !hurtNow ? 0 : bad ? .3f + .7f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5)) : .92f; engine.gameObject.SetActive(lit > .01f); var ec = bad && boot <= 0 ? Kit.Amber : Kit.Gold; engineI.color = A(Color.Lerp(ec, Color.white, .15f), lit); engineT.color = A(ec, lit); engineGlow.color = A(ec, lit * (.45f + .5f * neonG)); }
            if (p.manned != wasManned) { wasManned = p.manned; if (wasManned && manned < 3) PlayerPrefs.SetInt("gun_seen", ++manned); }
            Terminal(dt); PopTick(dt);
            bool mir = Mirror.I && Mirror.Fitted(p) && momentT <= 0 && ChaseCamera.I.Cine < .05f && !ChaseCamera.I.lookBack; mirrorR.gameObject.SetActive(mir); if (mir) { mirror.texture = Mirror.I.view; mirrorR.anchoredPosition = new Vector2(0, bossBar.gameObject.activeSelf ? -118 : -22); bool wn = Mirror.I.Warn; float wb = wn ? Mathf.PingPong(Time.unscaledTime * 5, 1) : 0; mirrorLine.color = A(wn ? Color.Lerp(Kit.Red, Color.white, wb * .4f) : neonC, wn ? 1 : .8f); mirrorGlow.color = A(wn ? Kit.Red : neonC, wn ? .5f + .5f * wb : neonG * .75f); }
            for (int i = 0; i < p.TireCount; i++) { bool fl = p.IsFlat(i); tireI[i].color = fl ? Color.Lerp(Kit.Red, new Color(.3f, .05f, .04f), Mathf.PingPong(Time.unscaledTime * 2.4f, 1)) : p.TireWear(i) > .55f ? Kit.Amber : Kit.Paper; tireI[i].rectTransform.sizeDelta = new Vector2(fl ? 5 : 9, fl ? 13 : 20); }
            int own = 0; for (int i = 0; i < GameTuning.Guns; i++) if (p.level[i] > 0) own++; if (p.current != lastGun) { lastGun = p.current; if (lastGun >= 0) slotPop[lastGun] = 1; } float sx = 0; int at = own;
            for (int i = GameTuning.Guns - 1; i >= 0; i--)
            {
                bool has = p.level[i] > 0; slot[i].gameObject.SetActive(has); if (!has) continue; int n = p.Charges(i); bool sel = i == p.current; if (n > slotHad[i]) slotPop[i] = 1; slotHad[i] = n; slotPop[i] = Mathf.MoveTowards(slotPop[i], 0, dt * 3); slotSize[i] = Mathf.Lerp(slotSize[i], sel ? 1.16f : .94f, 1 - Mathf.Exp(-dt * 16)); float z = slotSize[i] + slotPop[i] * .1f; slot[i].rectTransform.localScale = Vector3.one * z; slot[i].rectTransform.anchoredPosition = new Vector2(-sx, 0); sx += 104 * slotSize[i] + 10; slotKey[i].text = at-- + (p.level[i] > 1 ? "  L" + p.level[i] : "");
                var idle = Color.Lerp(Kit.Blue, HeatTint.Yellow, neon); var hue = n <= 0 ? Kit.Dim : sel ? Kit.Amber : idle; float pop = slotPop[i]; slotLine[i].color = A(Color.Lerp(hue, Color.white, pop * .7f), n <= 0 ? .4f : sel ? 1 : .65f); slotGlow[i].color = A(hue, Mathf.Clamp01((sel && n > 0 ? .35f + .65f * neonG : 0) + pop * .8f)); slotIcon[i].color = new Color(1, 1, 1, n > 0 ? 1 : .35f); slotN[i].text = n.ToString(); slotN[i].color = n > 0 ? Kit.Paper : Kit.Red; slotFill[i].fillAmount = p.charge[i] >= p.MaxCharge(i) ? 0 : p.charge[i] % 1; slotFill[i].color = A(sel ? Kit.Amber : idle, .28f);
            }
            if (p.current >= 0) { var w = T.weapons[p.current]; weapT.text = w.name; string how = GameInput.GamepadActive ? (GameInput.ToggleTurret ? "Press LB" : "Hold LB") : GameInput.ToggleTurret ? "Right click" : "Hold right click"; if (!p.manned && (gm.match || T.quickFireInRuns)) how = (GameInput.GamepadActive ? "D-pad up to fire, LB" : "V to fire, right click"); weapT.rectTransform.anchoredPosition = new Vector2(0, weapB.text == "" ? 122 : 148); weapB.text = p.Charges(p.current) <= 0 ? (p.Scavenged(p.current) ? "Empty: find a weapon pad" : "Recharging") : manned >= 2 ? "" : p.manned ? (GameInput.GamepadActive ? "RB to fire" : "Left click to fire") : how + (gm.match || T.quickFireInRuns ? " to aim" : " to man the gun"); } mineT.text = "MINES  " + p.mines + (p.predators > 0 ? (GameInput.GamepadActive ? "     PREDATOR READY  [D-pad down]" : "     PREDATOR READY  [G]") : p.mods.predator > 0 ? "     PREDATOR SPENT" : ""); mineT.rectTransform.anchoredPosition = new Vector2(-sx - 10, 4);
            var run = gm.run; var enc = gm.enc; if (run == null || enc == null) return; Status(enc.Status, dt); sub.text = gm.match ? Arena.Names[gm.arena.id] + "   ·   " + run.kills + (run.kills == 1 ? " wreck" : " wrecks") + "   ·   " + Mathf.FloorToInt(gm.matchTime / 60) + ":" + Mathf.FloorToInt(gm.matchTime % 60).ToString("00") : Arena.Names[gm.arena.id] + (run.finale ? "   ·   Final boss" : "   ·   Act " + (run.act + 1) + " of " + RunState.Acts + "   ·   Stop " + (run.row + 1) + " of " + RunState.Rows); scrapP = Mathf.MoveTowards(scrapP, 0, dt * 5); if (scrapShown < 0) scrapShown = run.scrap; scrapShown = Mathf.MoveTowards(scrapShown, run.scrap, dt * Mathf.Max(30, Mathf.Abs(run.scrap - scrapShown) * 5)); scrapT.text = gm.match ? "" : "SCRAP  " + Mathf.RoundToInt(scrapShown); scrapT.color = Color.Lerp(Kit.Gold, Color.white, scrapP * .7f); addT -= dt; scrapAdd.text = !gm.match && addT > 0 ? "+" + addN : ""; scrapAdd.color = A(Kit.Gold, Mathf.Clamp01(addT * 3)); scrapAdd.rectTransform.anchoredPosition = new Vector2(62 + scrapT.preferredWidth + 14 * Mathf.Clamp01(addT - .9f), -140);
            shield.fillAmount = p.mods.barrier > 0 ? .75f * p.barrier / p.mods.barrier : 0; var bo = enc.boss; bool bs = bo != null && bo.Alive; bossBar.gameObject.SetActive(bs); if (bs) { bossT.text = bo.driver; bossLine.color = Kit.Red; bossGlow.color = A(Kit.Red, .3f + .6f * neonG); W(bossFill, 716 * bo.health / bo.maxHealth); }
            for (int i = 0; i < Mathf.Max(marks.Count, enc.depots.Count); i++)
            {
                if (i >= marks.Count) { var bg = Kit.Img(root, null, new Color(0, 0, 0, .6f), Kit.CC, Vector2.zero, new Vector2(120, 12)); marks.Add(new Mark { bg = bg, fill = Kit.Img(bg.transform, null, new Color(1, .55f, .15f), Kit.LC, Vector2.zero, new Vector2(120, 12)) }); Kit.Txt(bg.transform, "DEPOT", 24, Kit.Paper, Kit.CC, new Vector2(0, 22), new Vector2(200, 28), TextAnchor.MiddleCenter, true, true); }
                bool on = i < enc.depots.Count && enc.depots[i]; Vector2 dp = Vector2.zero; on = on && ToUI(enc.depots[i].transform.position + Vector3.up * 6.4f, out dp); marks[i].bg.gameObject.SetActive(on); if (on) { marks[i].bg.rectTransform.anchoredPosition = dp; W(marks[i].fill, 120 * Mathf.Clamp01(enc.depots[i].hp / enc.depots[i].maxHp)); }
            }

            // aim point and lock
            var t = p.target; bool live = p.Alive; reticle.enabled = live && !Sight.On && !ChaseCamera.I.lookBack && ChaseCamera.I.Cine < .05f; bool gun = p.manned, tube = Sight.On; lockBox.color = lockHp.color = tube ? Phos : Kit.Red; lockT.color = tube ? Phos : Kit.Paper; if (gun) { t = p.lockOn; float ease = 1 - Mathf.Exp(-dt * 22); reticle.rectTransform.anchoredPosition = Vector2.Lerp(reticle.rectTransform.anchoredPosition, Vector2.zero, ease); reticle.rectTransform.sizeDelta = Vector2.Lerp(reticle.rectTransform.sizeDelta, Vector2.one * (74 + p.kick * 9 - 34 * p.RailCharge), ease); reticle.color = p.Charges(p.current) > 0 ? Kit.Amber : new Color(1, 1, 1, .35f); } else { reticle.rectTransform.sizeDelta = Vector2.one * 54; reticle.color = new Color(1, 1, 1, .8f); }
            if (!gun && ToUI(p.Center + p.transform.forward * 42, out var rp)) reticle.rectTransform.anchoredPosition = Vector2.Lerp(reticle.rectTransform.anchoredPosition, rp, dt * 18);
            bool lk = live && !tube && t != null && t.Alive && ToUI(t.Center, out var lp) && ChaseCamera.I.Cine < .05f; lockBox.gameObject.SetActive(lk);
            if (!lk) locked = null; if (lk) { ToUI(t.Center, out lp); if (t != locked) { locked = t; lockBox.rectTransform.sizeDelta *= 1.8f; } float d = Vector3.Distance(t.Center, p.Center), sz = Mathf.Clamp(2600 / Mathf.Max(d, 6), 64, 230); lockBox.rectTransform.anchoredPosition = lp; lockBox.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(lockBox.rectTransform.sizeDelta.x, sz, dt * 14); W(lockHp, 150 * t.health / t.maxHealth); lockT.text = t.driver + "   " + Mathf.RoundToInt(d) + " m"; }
            int bi = 0, ri = 0; Vector3 fwd = Vector3.ProjectOnPlane(ChaseCamera.I.heading, Vector3.up).normalized; if (ChaseCamera.I.lookBack) fwd = -fwd; var rot = Quaternion.Inverse(Quaternion.LookRotation(fwd == Vector3.zero ? Vector3.forward : fwd));
            MapStreets(gm.arena, p.transform.position, fwd);
            foreach (var v in gm.vehicles)
            {
                if (!v || v == p || !v.Alive) continue; float d = Vector3.Distance(v.Center, p.Center);
                if ((v != t || tube) && d < (Sight.XRay ? 180 : 70) && ToUI(v.Center + Vector3.up * 2.1f, out var bp)) { if (bi >= bars.Count) { var bg = Kit.Img(root, null, new Color(0, 0, 0, .55f), Kit.CC, Vector2.zero, new Vector2(94, 8)); bars.Add(new Bar { r = bg.rectTransform, fill = Kit.Img(bg.transform, null, Kit.Red, Kit.LC, Vector2.zero, new Vector2(94, 8)) }); } var b = bars[bi++]; b.r.gameObject.SetActive(true); b.r.anchoredPosition = bp; b.fill.color = tube ? v.team == p.team ? PhosDim : Phos : v.team == p.team ? Kit.Green : Kit.Red; W(b.fill, 94 * v.health / v.maxHealth); }
                Blip(blips, ri++, rot * (v.transform.position - p.transform.position), v.team == p.team ? Kit.Green : v.boss || v.elite ? new Color(1, .3f, .9f) : Kit.Red, v.boss ? 22 : 15, true);
            }
            for (int i = bi; i < bars.Count; i++) bars[i].r.gameObject.SetActive(false); for (int i = ri; i < blips.Count; i++) blips[i].enabled = false;
            foreach (var d in enc.depots) if (d) Blip(blips, ri++, rot * (d.transform.position - p.transform.position), new Color(1, .55f, .15f), 18, true); if (WreckingBall.I && WreckingBall.I.Hunting) Blip(blips, ri++, rot * (WreckingBall.I.BallAt - p.transform.position), Color.Lerp(Kit.Red, Kit.Paper, Mathf.PingPong(Time.time * 5, 1)), 20, false); for (int i = ri; i < blips.Count; i++) blips[i].enabled = false;
            int pi = 0; foreach (var k in Pickup.All) if (k.Ready) Blip(picks, pi++, rot * (k.transform.position - p.transform.position), k.kind == PickupKind.Health ? Kit.Green : k.kind == PickupKind.Tire ? Kit.Paper : k.kind == PickupKind.Weapon ? Kit.Amber : Kit.Blue, k.kind == PickupKind.Health || k.kind == PickupKind.Tire && p.Flats > 0 ? 11 : 7, false); for (int i = pi; i < picks.Count; i++) picks[i].enabled = false;
            Hits(dt); foreach (var n in nums) { if (n.life <= 0) continue; n.life -= dt; if (n.life <= 0 || !ToUI(n.w + Vector3.up * (1 - n.life) * 1.5f, out var np)) { if (n.life <= 0) n.t.gameObject.SetActive(false); else n.t.color = Color.clear; continue; } n.t.rectTransform.anchoredPosition = np; var c = tube ? Color.Lerp(Phos, Color.white, n.crit ? .7f : .2f) : n.crit ? Kit.Red : Kit.Amber; c.a = Mathf.Clamp01(n.life * 3); n.t.color = c; n.t.transform.localScale = Vector3.one * (1 + Mathf.Max(0, n.life - .76f) * 5); }
            foreach (var d in dirs) { d.a -= dt * 1.1f; d.i.enabled = d.a > 0; if (d.a <= 0) continue; var l = rot * (d.from - p.transform.position); float an = Mathf.Atan2(l.x, l.z); d.i.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(an), Mathf.Cos(an)) * 250; d.i.rectTransform.localRotation = Quaternion.Euler(0, 0, -an * Mathf.Rad2Deg); d.i.color = new Color(.905f, .2f, .16f, d.a); }
            float y = -306; for (int i = feed.Count - 1; i >= 0; i--) { var l = feed[i]; if (l.life <= 0) continue; l.life -= dt; l.g.alpha = Mathf.Clamp01(l.life * 2); l.r.anchoredPosition = new Vector2(-40, y); y -= 48; if (l.life <= 0) l.r.gameObject.SetActive(false); }
            hurtA = Mathf.MoveTowards(hurtA, hp < .25f && p.Alive ? .2f + Mathf.Sin(Time.time * 6) * .07f : 0, dt * 1.1f); hurt.color = new Color(.8f, .05f, .03f, hurtA);
            bigT -= dt; big.color = new Color(Kit.Paper.r, Kit.Paper.g, Kit.Paper.b, Mathf.Clamp01(bigT * 5)); big.transform.localScale = Vector3.one * (1 + Mathf.Max(0, .12f - Mathf.Abs(bigT - .68f) * .1f)); titleT -= dt; title.color = new Color(Kit.Blue.r, Kit.Blue.g, Kit.Blue.b, Mathf.Clamp01(titleT * 2)); subtitle.color = new Color(1, 1, 1, Mathf.Clamp01(titleT * 2)); toastT -= dt; var tc = toast.color; tc.a = Mathf.Clamp01(toastT * 3); toast.color = tc;
        }
        /// <summary>The whole dashboard leans with the car, jolts when hit and boots up at the start of a fight.</summary>
        void Dash(float dt, float up)
        {
            var b = p.car.Body; float ss = Mathf.Min(1, ChaseCamera.ShakeScale), fwdV = Vector3.Dot(b.linearVelocity, p.transform.forward), acc = dt > .0001f ? (fwdV - lastSpeed) / dt : 0; lastSpeed = fwdV; var want = p.Alive ? new Vector2(Mathf.Clamp(-b.angularVelocity.y * Mathf.Abs(fwdV) * .3f, -13, 13), Mathf.Clamp(-b.linearVelocity.y * .9f - acc * .12f, -11, 11)) : Vector2.zero; sway = Vector2.Lerp(sway, want, 1 - Mathf.Exp(-dt * 5));
            jolt = Mathf.MoveTowards(jolt, 0, dt * 2.6f); float t = Time.unscaledTime * 24, j = jolt * jolt * 20; dash.anchoredPosition = (sway + new Vector2(Mathf.PerlinNoise(t, 1) - .5f, Mathf.PerlinNoise(2, t) - .5f) * 2 * j) * ss; dash.localRotation = Quaternion.Euler(0, 0, (sway.x * .025f + (Mathf.PerlinNoise(t, 7) - .5f) * j * .07f) * ss); dash.GetComponent<CanvasGroup>().alpha = Sight.On ? 0 : Mathf.Clamp01(up * 4 - (up > .28f && up < .34f ? .5f : 0));
            radarRim.color = A(neonC, .9f); radarGlow.color = A(neonC, neonG); sweepA = Mathf.Repeat(sweepA + dt * 150, 360); sweep.rectTransform.localRotation = Quaternion.Euler(0, 0, -sweepA); sweep.color = A(neonC, .16f + .22f * neonG);
            // streaks rush past the edges on turbo and near top speed
            float st = Sight.On || ChaseCamera.I.Cine > .05f || !p.Alive ? 0 : (neon * .42f + Mathf.Clamp01((shown - 95) / 40) * .16f) * Mathf.Lerp(.35f, 1, ss); void S(Image i, float o) { float k = Mathf.Repeat(Time.unscaledTime * 1.7f + o, 1); i.enabled = st > .01f; i.color = A(Color.Lerp(neonC, Color.white, .35f), st * Mathf.Sin(k * Mathf.PI)); i.rectTransform.localScale = new Vector3(o > 0 ? -1 : 1, 1, 1) * (1 + k * .45f); } S(streakA, 0); S(streakB, .5f);
        }
        void Status(string s, float dt)
        {
            leftPop = Mathf.MoveTowards(leftPop, 0, dt * 3); left.transform.localScale = Vector3.one * (1 + leftPop * .16f); left.color = Color.Lerp(Kit.Paper, Color.white, leftPop); if (s == status) return; if (status != "") leftPop = 1; status = s; int a = 0; while (a < s.Length && !char.IsDigit(s[a])) a++; int b = a; while (b < s.Length && char.IsDigit(s[b])) b++; left.text = a == b ? s : s.Substring(0, a) + "<size=76><color=#5FE0FF>" + s.Substring(a, b - a) + "</color></size>" + s.Substring(b);
        }
        /// <summary>Hit marker on the gunsight or on the car that was hit, and the wreck call-out.</summary>
        void Hits(float dt)
        {
            hitT -= dt; Vector2 hp = reticle.rectTransform.anchoredPosition; bool on = hitT > 0 && ChaseCamera.I.Cine < .05f && (p.manned || ToUI(hitAt, out hp)); hitMark.enabled = on; if (on) { float k = Mathf.Clamp01(hitT / .26f); hitMark.rectTransform.anchoredPosition = p.manned ? Vector2.zero : hp; hitMark.rectTransform.sizeDelta = Vector2.one * (hitBig ? 76 : 58) * (.85f + .4f * k); hitMark.color = A(Sight.On ? Color.Lerp(Phos, Color.white, .6f) : hitBig ? Kit.Red : Color.white, k); }
            wreckT -= dt; float w = momentT > 0 || titleT > 0 ? 0 : Mathf.Clamp01(wreckT * 4), slam = Mathf.Clamp01((wreckT - 1.42f) / .18f), open = 1 - Mathf.Pow(1 - Mathf.Clamp01((1.6f - wreckT) * 3.5f), 3); wreck.color = A(wreck.color, w); wreckSub.color = A(Kit.Paper, w); wreckBar.color = A(wreck.color, w); wreck.transform.localScale = Vector3.one * (1 + slam * .8f); wreckBar.rectTransform.sizeDelta = new Vector2(620 * open, 6);
        }
        /// <summary>Real miles per hour. The neon is dim by day and blazes at night, and harder still on turbo.</summary>
        void Dial(float dt)
        {
            float v = p.Alive ? p.car.Body.linearVelocity.magnitude * 2.237f : 0; shown = Mathf.Lerp(shown, v, 1 - Mathf.Exp(-dt * 9)); bool boost = p.car.Boosting; float shake = Mathf.Clamp01((shown - 95) / 40) * (Mathf.PerlinNoise(Time.unscaledTime * 22, 0) - .5f) * 5; needle.localRotation = Quaternion.Euler(0, 0, 135 - 270 * Mathf.Clamp01(shown / 140) + shake); mph.text = Mathf.RoundToInt(shown).ToString();
            var G = GameManager.I; float dark = G && G.arena && G.arena.rig != null ? (G.arena.rig.Night ? 1 : G.arena.rig.headlights ? .55f : .22f) : .22f; float hum = .93f + .07f * Mathf.PerlinNoise(Time.unscaledTime * 7, 3), rush = Mathf.Clamp01(shown / 110); neon = Mathf.Lerp(neon, boost ? 1 : 0, 1 - Mathf.Exp(-dt * 8)); if (boot > 0) needle.localRotation = Quaternion.Euler(0, 0, 135 - 270 * Mathf.Sin(Mathf.PI * Mathf.Clamp01((1 - boot / Boot - .12f) / .8f))); float g = Mathf.Min(1, dark * (.62f + .38f * rush) * hum + neon * .4f);
            var main = Color.Lerp(Kit.Blue, Hot, neon); foreach (var h in heats) h.Amount = neon; float calm = neon * (1 - Mathf.Max(gaugeHit, p.health < p.maxHealth * .3f ? 1 : 0)); rimHeat.Amount = rimGlowHeat.Amount = calm; neonC = main; neonG = g; tickGlow.color = A(main, g); halo.color = A(main, g * (.35f + .5f * neon) * (dark > .5f ? 1 : .4f)); redGlow.color = A(Kit.Red, g * Mathf.Lerp(.45f, 1, Mathf.Clamp01((shown - 90) / 25))); needleGlow.color = A(Kit.Amber, Mathf.Min(1, g * 1.15f));
            float f = p.car.turbo / 100 * .75f; turbo.fillAmount = turboGlow.fillAmount = f; turbo.color = Color.Lerp(main, Color.white, .25f); turboGlow.color = A(main, g * .9f); heat.fillAmount = p.heat * .75f; heat.color = p.overheated ? (Mathf.Repeat(Time.unscaledTime, .2f) < .1f ? Kit.Red : Kit.Paper) : Kit.Amber;
        }
        const float MapScale = 112f / 105f;
        /// <summary>Building outlines slide and turn under the player, so the radar doubles as a street map.</summary>
        void MapStreets(Arena a, Vector3 me, Vector3 fwd)
        {
            if (mapped != a) { mapped = a; foreach (Transform c in streets) Destroy(c.gameObject); foreach (var (at, size, yaw) in a.art.plan) { var i = Kit.Img(streets, null, District.Rgb(0x4B5664), Kit.CC, at * MapScale, size * MapScale); i.rectTransform.localRotation = Quaternion.Euler(0, 0, -yaw); } foreach (int s in new[] { -1, 1 }) { float h = a.half * MapScale; Kit.Img(streets, null, A(Kit.Blue, .6f), Kit.CC, new Vector2(s * h, 0), new Vector2(3, h * 2)); Kit.Img(streets, null, A(Kit.Blue, .6f), Kit.CC, new Vector2(0, s * h), new Vector2(h * 2, 3)); } }
            float yawDeg = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg; var q = Quaternion.Euler(0, 0, yawDeg); streets.localRotation = q; streets.anchoredPosition = q * new Vector2(-me.x, -me.z) * MapScale;
        }

        void Blip(List<Image> l, int i, Vector3 d, Color c, float s, bool clamp)
        {
            if (i >= l.Count) l.Add(Kit.Img(radar.transform, "Tex/ui_disc", c, Kit.CC, Vector2.zero, Vector2.one * s)); var b = l[i]; var q = new Vector2(d.x, d.z) * MapScale; bool far = q.magnitude > 104; b.enabled = clamp || !far; if (far) q *= 104 / q.magnitude; if (clamp) { float ping = Mathf.Exp(-Mathf.Repeat(sweepA - Mathf.Atan2(q.x, q.y) * Mathf.Rad2Deg, 360) / 55); s *= 1 + .5f * ping; c = Color.Lerp(c, Color.white, ping * .45f); c.a = .72f + .28f * ping; } b.rectTransform.anchoredPosition = q; b.rectTransform.sizeDelta = Vector2.one * s; b.color = c;
        }
    }
}
