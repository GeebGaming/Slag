using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SlagBowl
{
    /// <summary>Rusty scrap metal and dirty glass for the menus of a run, bolted together from old car panels. The art comes from Tools/Menu/make_menu_art.py.
    /// Sizes given here are those of the glass or the button face; the metal goes round the outside.</summary>
    public static partial class Steel
    {
        public static readonly Color Dust = District.Rgb(0xBDB4A4), KeyTop = District.Rgb(0x4B463F), KeyBottom = District.Rgb(0x25211D), GoTop = District.Rgb(0x9C4526), GoBottom = District.Rgb(0x57210F);
        public static Color A(Color c, float a) { c.a = a; return c; }
        /// <summary>The same, with the rust along the edges repeated instead of stretched.</summary>
        static Image Tiled(Transform p, string art, float border, float margin, Vector2 a, Vector2 pos, Vector2 size) { var i = Sliced(p, art, border, margin, Color.white, a, pos, size); i.type = Image.Type.Tiled; return i; }
        /// <summary>The scuffed face of a button; its color comes from a PlateMesh.</summary>
        public static Image Face(Transform p, Vector2 a, Vector2 pos, Vector2 size) { return Tiled(p, "Tex/menu_face", 20, 0, a, pos, size); }
        /// <summary>Art that keeps its corners when stretched, pushed out by a margin on every side. Border is in pixels of the picture, which is drawn at twice its size on screen.</summary>
        static Image Sliced(Transform p, string art, float border, float margin, Color c, Vector2 a, Vector2 pos, Vector2 size)
        {
            var i = Kit.Img(p, null, c, a, pos + (a - Kit.CC) * 2 * margin, size + Vector2.one * margin * 2); i.sprite = Assets.Spr(art, border); i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 2; return i;
        }
        /// <summary>A dark window with a thin rusty rim.</summary>
        public static Image Glass(Transform p, Vector2 a, Vector2 pos, Vector2 size) { return Tiled(p, "Tex/menu_win", 40, 11, a, pos, size); }
        /// <summary>A dark window in a heavy, dented frame.</summary>
        public static Image Frame(Transform p, Vector2 a, Vector2 pos, Vector2 size) { return Tiled(p, "Tex/menu_frame", 92, 32, a, pos, size); }
        public static Image Fill(Transform p, Color c, Vector2 a, Vector2 pos, Vector2 size) { return Sliced(p, "Tex/menu_fill", 18, 0, c, a, pos, size); }
        /// <summary>Light round the edge of whatever is selected.</summary>
        public static Image Glow(Transform p, Vector2 size) { return Sliced(p, "Tex/menu_glow", 96, 30, A(Kit.Gold, 0), Kit.CC, Vector2.zero, size); }
        /// <summary>One line of text, made smaller when it would not fit its box.</summary>
        public static Text Line(Transform p, string s, int size, Color c, Vector2 a, Vector2 pos, Vector2 box, TextAnchor al = TextAnchor.MiddleLeft, bool display = true)
        {
            var t = Kit.Txt(p, s, size, c, a, pos, box, al, display); t.horizontalOverflow = HorizontalWrapMode.Overflow; float w = t.preferredWidth; if (w > box.x) t.fontSize = Mathf.Max(10, Mathf.FloorToInt(size * box.x / w)); return t;
        }
        /// <summary>A paragraph, made smaller until it fits its box.</summary>
        public static Text Para(Transform p, string s, int size, int least, Color c, Vector2 a, Vector2 pos, Vector2 box, TextAnchor al = TextAnchor.UpperLeft)
        {
            var t = Kit.Txt(p, s, size, c, a, pos, box, al); while (t.fontSize > least && t.preferredHeight > box.y) t.fontSize--; return t;
        }

        /// <summary>A metal key. price is a second, gold word after the label. Lights up when selected, sinks in when pressed.</summary>
        public static Button Btn(Transform p, string label, Vector2 a, Vector2 pos, Vector2 size, Action act, bool primary = false, int font = 32, TextAnchor al = TextAnchor.MiddleCenter, string price = null)
        {
            var face = Face(p, a, pos, size); face.name = label; face.raycastTarget = true; Deck.Center(face.rectTransform); var t = face.transform; var glow = Glow(t, size + Vector2.one * 10); Tiled(t, "Tex/menu_rim", 48, 15, Kit.CC, Vector2.zero, size).fillCenter = false;
            var mesh = face.gameObject.AddComponent<PlateMesh>(); mesh.lean = 0; var b = face.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.onClick.AddListener(() => { AudioMan.UI("ui_ok", .5f); act(); });
            var fx = face.gameObject.AddComponent<PlateFx>(); fx.top = primary ? GoTop : KeyTop; fx.bottom = primary ? GoBottom : KeyBottom; fx.Init(); bool left = al == TextAnchor.MiddleLeft; float room = size.x - (left ? 52 : 36);
            if (price == null) fx.Ink(Named(Line(t, label, font, Kit.Paper, Kit.CC, Vector2.zero, new Vector2(room, size.y), al)));
            else
            {
                var l = Named(Line(t, label, font, Kit.Paper, Kit.LC, Vector2.zero, new Vector2(room, size.y))); var q = Line(t, price, font, Kit.Gold, Kit.LC, Vector2.zero, new Vector2(room, size.y)); float wide = l.preferredWidth + 14 + q.preferredWidth; if (wide > room) { l.fontSize = q.fontSize = Mathf.FloorToInt(Mathf.Min(l.fontSize, q.fontSize) * room / wide); wide = l.preferredWidth + 14 + q.preferredWidth; }
                float x = left ? 26 : (size.x - wide) / 2; l.rectTransform.anchoredPosition = new Vector2(x, 0); q.rectTransform.anchoredPosition = new Vector2(x + l.preferredWidth + 14, 0); fx.Ink(l).Ink(q);
            }
            fx.Ink(glow, A(Kit.Gold, .85f)); return b;
        }
        static Text Named(Text t) { t.name = "Label"; return t; }

        /// <summary>A row of small lamps: lit ones, then the ones this card would add, then dark ones. A gap after every third shows where a bonus is.</summary>
        public static float Lamps(Transform p, Vector2 a, Vector2 pos, Vector2 one, int lit, int add, int of, Color c, int group = 3)
        {
            float x = 0; for (int i = 0; i < of; i++)
            {
                if (i > 0) x += one.x + 4 + (i % group == 0 ? 6 : 0); var r = Kit.Rect(p, "Lamp", a, pos + new Vector2(x, 0), one); bool on = i < lit + add, fresh = i >= lit && on;
                Deck.Plate(r, on ? fresh ? Color.white : Color.Lerp(c, Color.white, .25f) : new Color(1, 1, 1, .13f), on ? fresh ? Kit.Paper : c : new Color(1, 1, 1, .09f), Kit.CC, Vector2.zero, one, .3f); if (fresh) r.gameObject.AddComponent<Blink>();
            }
            return x + one.x;
        }
    }

    /// <summary>A lamp that breathes, for what a card would add.</summary>
    public class Blink : MonoBehaviour { CanvasGroup g; void Awake() { g = gameObject.AddComponent<CanvasGroup>(); } void Update() { g.alpha = .62f + .38f * Mathf.Sin(Time.unscaledTime * 5); } }
    /// <summary>Counts the scrap drums from the old amount to the new one.</summary>
    public class ScrapRoll : MonoBehaviour
    {
        static float shown = -1; static RunState whose; public Text[] drum; public int want; int drawn = -1;
        public void Begin(RunState r) { if (whose != r || !Application.isPlaying) shown = want; whose = r; Draw(); }
        void Update() { if (shown == want) return; shown = Mathf.MoveTowards(shown, want, Mathf.Min(.05f, Time.unscaledDeltaTime) * Mathf.Max(60, Mathf.Abs(want - shown) * 7)); Draw(); }
        void Draw() { int n = Mathf.Clamp(Mathf.RoundToInt(shown), 0, 9999); if (n == drawn) return; drawn = n; int tens = 1000; for (int i = 0; i < 4; i++) { drum[i].text = (n / tens % 10).ToString(); drum[i].color = n >= tens || i == 3 ? Kit.Gold : new Color(.44f, .36f, .235f); tens = Mathf.Max(1, tens / 10); } }
    }

    public partial class Menu
    {
        /// <summary>Lays the page out again when the screen changes shape.</summary>
        void Follow(Action again) { relayout = again; laid = CanvasSize; laidSafe = Screen.safeArea; }

        /// <summary>The heading: a chrome-framed window grown out of the top left corner, as wide as its text. right is the space to leave free for buttons.</summary>
        void SteelHeader(RectTransform p, string s, string sub = null, float right = 90)
        {
            float most = Mathf.Max(400, p.rect.width - 100 - right), tall = string.IsNullOrEmpty(sub) ? 100 : 138; var box = Steel.Frame(p, Kit.TL, new Vector2(-60, 60), new Vector2(100, 60 + tall)); var r = box.rectTransform; Deck.Tape(p, Kit.TL, new Vector2(38, -20), new Vector2(16, tall - 34));
            var a = Steel.Line(p, s, 66, Kit.Paper, Kit.TL, new Vector2(70, -10), new Vector2(most, 80)); float w = a.preferredWidth; if (!string.IsNullOrEmpty(sub)) w = Mathf.Max(w, Steel.Line(p, sub, 27, Steel.Dust, Kit.TL, new Vector2(72, -90), new Vector2(most, 36), TextAnchor.MiddleLeft, false).preferredWidth); r.sizeDelta += new Vector2(Mathf.Min(w, most) + 60, 0);
        }
    }
}
