using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SlagBowl
{
    /// <summary>The scrap that holds the fight display: torn signs on chains, dials in rusty rings bolted to body panels, and the guns themselves on a rail.
    /// It is the same set as the hanging menus (MenuHang.cs). The art comes from Tools/Hud/scrap_tex.py and scrap.py. Positions are on a 1920 x 1080 picture, measured from the corner or edge a piece is held to.</summary>
    public partial class HUD
    {
        const float TrayRight = 340, BayMax = 104, BayMin = 60, BaysWide = 624, RailTop = 58, TagWide = 296, TubeWide = 96, LeftZone = 392;
        static readonly Color Lamp = District.Rgb(0xF2C98A), Soot = District.Rgb(0x14110F);

        /// <summary>Something on chains: hangs at the angle the car's cornering gives it, and swings on a little after.</summary>
        class Swing
        {
            public RectTransform r; public float most, stiff = 26, damp = 3.4f, turn; float a, v;
            public void Step(float dt, float lean, float kick, float ss) { v += kick * most * 5; for (int i = 0; i < 2; i++) { float h = Mathf.Min(dt, .05f) / 2; v += ((lean * most - a) * stiff - v * damp) * h; a = Mathf.Clamp(a + v * h, -most, most); } r.localRotation = Quaternion.Euler(0, 0, a * ss + turn); }
            public void Still() { a = v = 0; }
        }
        class Row { public RectTransform r; public Image led, key; public Text t, k; }
        /// <summary>A roof gun on the rail: the 3D part, its number key, and a painted stroke for every shot it holds.</summary>
        class Gun { public RectTransform r; public PartView part; public Image glow; public Text key, num; public readonly List<Image> strokes = new List<Image>(); public float up, top; }

        readonly Gun[] guns = new Gun[GameTuning.Guns]; readonly Row[] rows = new Row[4]; readonly Image[] drums = new Image[4]; readonly Text[] drumT = new Text[4]; readonly List<Swing> swings = new List<Swing>();
        readonly List<Graphic> metal = new List<Graphic>(); readonly List<string> lines_ = new List<string>(); RectTransform tray, tag, rail, tubeBox, bossTrack, nameR; RawImage railI; Text scrapLabel; Image crack, bossGhost, nameSmear; Swing sign, purse, bossSwing, mirrorSwing; float baysW = -1, statusFit = 1, swingKick, bossDrop, bossV, bossHeld, day = 1; bool bossUp, bossLoose;

        Image Metal(Transform p, string art, Vector2 a, Vector2 pos, Vector2 size) { var i = Kit.Img(p, "Tex/" + art, Color.white, a, pos, size); i.rectTransform.pivot = Kit.CC; metal.Add(i); return i; }
        void Links(Transform p, Vector2 from, Vector2 to, float wide = 26)
        {
            var d = to - from; var r = Kit.Rect(p, "Chain", Kit.CC, (from + to) / 2, new Vector2(wide, d.magnitude)); r.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + 90); var i = r.gameObject.AddComponent<RawImage>(); i.texture = Assets.Tex("menu_chain"); i.raycastTarget = false; i.uvRect = new Rect(0, 0, 1, d.magnitude / (56 * wide / 40)); metal.Add(i);
        }
        /// <summary>A pivot on the top edge of the screen for something that hangs there.</summary>
        Swing Hook(Transform p, string n, Vector2 a, float x, float most) { var r = Kit.Rect(p, n, a, new Vector2(x, 30), Vector2.one * 10); r.pivot = Kit.CC; var s = new Swing { r = r, most = most }; swings.Add(s); return s; }
        /// <summary>A line painted on metal: a thin dark edge keeps it readable over rust.</summary>
        static Text Paint(Transform p, string s, int size, Color c, Vector2 a, Vector2 pos, Vector2 box, TextAnchor al = TextAnchor.MiddleCenter) { var t = Kit.Txt(p, s, size, c, a, pos, box, al, true); t.horizontalOverflow = HorizontalWrapMode.Overflow; var o = t.gameObject.AddComponent<Shadow>(); o.effectColor = new Color(0, 0, 0, .7f); o.effectDistance = new Vector2(2, -2); return t; }
        /// <summary>Shrinks a line of text sideways and down until it fits its place.</summary>
        static float Fit(Text t, float width) { t.horizontalOverflow = HorizontalWrapMode.Overflow; return Mathf.Min(1, width / Mathf.Max(1, t.preferredWidth)); }
        /// <summary>Scratched, greasy glass over a dial, and the rusty ring that holds it.</summary>
        void Bezel(Transform p, float size, float dirt) { Kit.Img(p, "Tex/hud_dirt", new Color(1, 1, 1, dirt), Kit.CC, Vector2.zero, Vector2.one * size * .82f); Metal(p, "hud_bezel", Kit.CC, Vector2.zero, Vector2.one * size); }

        // ---- less at once: the corners are smaller than they were drawn, and a piece that has nothing new to say gets out of the way
        RectTransform tl, tr, bl, br; CanvasGroup tagG, nameG; float small = .82f, railT, railOpen, tagT, tagA, signT, signA = 1, purseT, purseA, nameA; string tagKey = "", signKey = ""; int ownHad = -1, purseHad = -1;
        RectTransform Corner(Vector2 a) { var r = Kit.Fill(dash, "Corner"); r.pivot = a; r.gameObject.AddComponent<Canvas>(); return r; } /* a canvas each, so a turning radar does not rebuild the guns */
        /// <summary>A little larger on a small screen, so it can still be read on a Steam Deck.</summary>
        void Corners() { small = Mathf.Lerp(.92f, .82f, Mathf.InverseLerp(800, 1080, Screen.height)); foreach (var r in new[] { tl, tr, bl, br }) r.localScale = Vector3.one * small; }
        static float Ease(float a, bool on, float dt, float speed = 5) { return Mathf.MoveTowards(a, on ? 1 : 0, dt * speed); }
        /// <summary>Everything is out at the start of a fight, for a look round.</summary>
        void ShowAll() { railT = tagT = 5; signT = 6; purseT = 5; railOpen = tagA = signA = purseA = nameA = 1; ownHad = purseHad = -1; tagKey = signKey = ""; }
        static void Group(CanvasGroup g, float a) { bool on = a > .01f; if (g.gameObject.activeSelf != on) g.gameObject.SetActive(on); if (on) g.alpha = a; }

        void BuildCorners()
        {
            tr = Corner(Kit.TR); bl = Corner(Kit.BL); br = Corner(Kit.BR); tl = Corner(Kit.TL); Metal(tr, "hud_scrap_tr", Kit.TR, new Vector2(-144, -142), Vector2.one * 372); Metal(bl, "hud_scrap_bl", Kit.BL, new Vector2(152, 150), Vector2.one * 376); tray = Kit.Fill(br, "Tray"); Metal(tray, "hud_scrap_br", Kit.BR, new Vector2(-166, 164), Vector2.one * 418);
        }

        /// <summary>The rail with the guns on it, the tag for mines and trails at its end, and the trail tank in its clamps.</summary>
        void BuildTray()
        {
            rail = Kit.Rect(tray, "Rail", Kit.BR, new Vector2(-TrayRight + 24, 10), new Vector2(600, 50)); rail.pivot = Kit.BR; railI = rail.gameObject.AddComponent<RawImage>(); railI.texture = Assets.Tex("hud_rail"); railI.raycastTarget = false; metal.Add(railI);
            tubeBox = Metal(tray, "hud_clamp", Kit.BR, Vector2.zero, new Vector2(94, 208)).rectTransform; trailTank = new GooTube(tray);
            tag = Metal(tray, "hud_tag", Kit.BR, Vector2.zero, new Vector2(TagWide, 152)).rectTransform; tag.localRotation = Quaternion.Euler(0, 0, 1.4f); tagG = tag.gameObject.AddComponent<CanvasGroup>();
            for (int i = 0; i < rows.Length; i++)
            {
                var q = Kit.Rect(tag, "Row", Kit.CC, Vector2.zero, new Vector2(236, 28)); var r = rows[i] = new Row { r = q }; r.led = Kit.Img(q, "Tex/ui_disc", Kit.Gold, Kit.LC, new Vector2(2, 0), new Vector2(11, 11)); r.t = Paint(q, "", 21, Kit.Paper, Kit.LC, new Vector2(22, 0), new Vector2(200, 30), TextAnchor.MiddleLeft);
                r.key = Kit.Img(q, "Tex/hud_key", Color.white, new Vector2(1, .5f), Vector2.zero, new Vector2(24, 23)); r.key.sprite = null; r.key.sprite = Assets.Spr("Tex/hud_key", 16); r.key.type = Image.Type.Sliced; r.key.pixelsPerUnitMultiplier = 2; r.k = Paint(q, "", 22, Kit.Gold, new Vector2(1, .5f), Vector2.zero, new Vector2(120, 30), TextAnchor.MiddleRight);
            }
            nameR = Kit.Rect(tray, "Gun name", Kit.BR, Vector2.zero, new Vector2(10, 10)); nameR.pivot = Kit.CC; nameG = nameR.gameObject.AddComponent<CanvasGroup>(); nameSmear = Kit.Img(nameR, "Tex/hud_smear", new Color(1, 1, 1, .8f), new Vector2(1, .5f), Vector2.zero, new Vector2(300, 44)); weapT = Paint(nameR, "", 27, Kit.Paper, new Vector2(1, .5f), Vector2.zero, new Vector2(300, 34), TextAnchor.MiddleRight); weapB = Kit.Txt(nameR, "", 21, Steel.Dust, new Vector2(1, .5f), Vector2.zero, new Vector2(300, 30), TextAnchor.MiddleRight, false, true); weapB.horizontalOverflow = HorizontalWrapMode.Overflow;
        }
        Gun Fit(int i)
        {
            var g = guns[i]; if (g != null) return g; var r = Kit.Rect(tray, "Gun " + i, Kit.BR, Vector2.zero, new Vector2(BayMax, 120)); r.pivot = Kit.BC; g = guns[i] = new Gun { r = r, top = PartMesh.Top("gun" + i) };
            g.glow = Kit.Img(r, "Tex/fx_glow", A(Kit.Amber, 0), Kit.BC, Vector2.zero, new Vector2(190, 170)); g.glow.rectTransform.pivot = Kit.CC; g.part = PartView.Make(r, "gun" + i, Vector2.zero, 156); g.part.yaw = -22; var q = (RectTransform)g.part.transform; q.anchorMin = q.anchorMax = Kit.BC;
            g.key = Paint(r, "", 21, Steel.Dust, Kit.BC, Vector2.zero, new Vector2(30, 26)); g.num = Paint(r, "", 25, Kit.Paper, Kit.BC, Vector2.zero, new Vector2(60, 28)); g.key.rectTransform.pivot = g.num.rectTransform.pivot = Kit.CC; return g;
        }

        void BuildStatus()
        {
            sign = Hook(tl, "Sign", Kit.TL, 226, 2.6f); foreach (int s in new[] { -1, 1 }) Links(sign.r, new Vector2(s * 146, 60), new Vector2(s * 153, -100)); var b = Metal(sign.r, "hud_sign", Kit.CC, new Vector2(0, -148), new Vector2(422, 176)).transform;
            left = Paint(b, "", 44, Kit.Paper, Kit.CC, new Vector2(0, 17), new Vector2(350, 70)); sub = Paint(b, "", 23, Kit.Paper, Kit.CC, new Vector2(0, -35), new Vector2(340, 34));
            purse = Hook(tl, "Scrap", Kit.TL, 512, 4.5f); Links(purse.r, new Vector2(0, 60), new Vector2(0, -62)); var d = Kit.Rect(purse.r, "Dial", Kit.CC, new Vector2(0, -124), Vector2.zero); Kit.Img(d, "Tex/hud_face", Color.white, Kit.CC, Vector2.zero, Vector2.one * 128); scrapLabel = Paint(d, "SCRAP", 18, Steel.Dust, Kit.CC, new Vector2(0, 33), new Vector2(120, 22));
            for (int i = 0; i < 4; i++) { drums[i] = Kit.Img(d, "Tex/hud_drum", Color.white, Kit.CC, new Vector2(-37.5f + i * 25, -3), new Vector2(24, 42)); drumT[i] = Kit.Txt(drums[i].transform, "0", 31, Kit.Gold, Kit.CC, Vector2.zero, new Vector2(40, 40), TextAnchor.MiddleCenter, true); } scrapT = Kit.Txt(d, "", 32, Kit.Gold, Kit.CC, new Vector2(0, -3), new Vector2(120, 42), TextAnchor.MiddleCenter, true); Bezel(d, 146, .5f);
            scrapAdd = Paint(purse.r, "", 34, Kit.Gold, Kit.CC, new Vector2(0, -218), new Vector2(200, 50));
        }

        void BuildBoss()
        {
            bossSwing = Hook(dash, "Boss", Kit.TC, 0, 1.3f); foreach (int s in new[] { -1, 1 }) Links(bossSwing.r, new Vector2(s * 322, 420), new Vector2(s * 330, -66)); bossBar = Metal(bossSwing.r, "hud_boss", Kit.CC, new Vector2(0, -92), new Vector2(760, 110)); bossT = Paint(bossBar.transform, "", 30, Kit.Paper, Kit.CC, new Vector2(0, 13), new Vector2(600, 36));
            bossTrack = Kit.Img(bossBar.transform, null, new Color(.06f, .035f, .03f, .95f), Kit.CC, new Vector2(0, -19), new Vector2(608, 18)).rectTransform; bossGhost = Kit.Img(bossTrack, null, new Color(1, .86f, .62f), Kit.LC, new Vector2(3, 0), new Vector2(602, 12)); bossFill = Kit.Img(bossTrack, null, Kit.Red, Kit.LC, new Vector2(3, 0), new Vector2(602, 12)); bossSwing.r.gameObject.SetActive(false);
        }

        /// <summary>The boss's sign shrinks on a squarer screen so it stays clear of the top left corner.</summary>
        float BossFit { get { return Mathf.Clamp((full.rect.width - 875) / 752, .5f, 1); } }
        /// <summary>On squarer screens it hangs right of the middle, between the scrap dial and the radar, so it can stay big.</summary>
        float BossSide { get { return Mathf.Clamp(976 - full.rect.width / 2, 0, 162); } }
        /// <summary>Let down on its chains when a boss arrives; torn loose when he is wrecked.</summary>
        void Boss(Vehicle bo, float dt)
        {
            bool on = bo != null && bo.Alive; float fit = BossFit; if (on && !bossUp) { bossUp = true; bossLoose = false; bossDrop = 330; bossV = 0; bossHeld = bo.health / bo.maxHealth; bossSwing.turn = 0; bossSwing.r.gameObject.SetActive(true); if (boot <= 0) AudioMan.UI("clang", .3f); }
            if (!on && bossUp) { bossUp = false; bossLoose = bo != null; bossV = 0; if (!bossLoose) bossSwing.r.gameObject.SetActive(false); }
            if (on) { bossT.text = bo.driver.ToUpper(); bossT.transform.localScale = Vector3.one * Fit(bossT, 600); float h = Mathf.Clamp01(bo.health / bo.maxHealth); bossHeld = Mathf.Max(h, Mathf.MoveTowards(bossHeld, h, dt * .22f)); W(bossFill, 602 * h); W(bossGhost, 602 * bossHeld); float s = Mathf.Min(dt, .04f); bossV += (-bossDrop * 60 - bossV * 9) * s; bossDrop += bossV * s; }
            else if (bossLoose) { bossV += 1500 * dt; bossDrop -= bossV * dt; bossSwing.turn -= dt * 40; bossFill.enabled = false; if (bossDrop < -1500) { bossLoose = false; bossSwing.turn = 0; bossSwing.r.gameObject.SetActive(false); } }
            if (on) bossFill.enabled = true; bossSwing.r.localScale = Vector3.one * fit * .88f; bossSwing.r.anchoredPosition = new Vector2(BossSide, 30 + bossDrop);
        }

        /// <summary>Guns, tank, and the lines for mines and trails. The rail gets longer to the left as more is fitted.</summary>
        void Tray(float dt, int own)
        {
            // what is out: every gun after a switch or a new gun, the tag when a count on it changes, the name with the guns or when the player needs telling
            if (own != ownHad) { ownHad = own; railT = Mathf.Max(railT, 3); } string tk = p.mines + "/" + p.predators + "/" + (p.slick ? 1 : 0); if (tk != tagKey) { tagKey = tk; tagT = Mathf.Max(tagT, 3.5f); }
            railT -= dt; tagT -= dt; railOpen = Ease(railOpen, railT > 0 && own > 1, dt); tagA = Ease(tagA, tagT > 0 || railT > 0, dt); bool dry = p.current >= 0 && p.manned && p.Charges(p.current) <= 0; nameA = Ease(nameA, railT > 0 || dry || manned < 2 && weapB.text != "", dt); Group(tagG, tagA); Group(nameG, nameA); float open = Mathf.SmoothStep(0, 1, railOpen);

            // painted lines: what it is on the left, the button or the count on the right
            lines_.Clear(); lines_.Add("MINES|" + p.mines); if (p.predators > 0) lines_.Add(GameInput.GamepadActive ? "PREDATOR [D-pad down]" : "PREDATOR [G]"); else if (p.mods.predator > 0) lines_.Add("PREDATOR|SPENT"); if (p.slick) lines_.AddRange(p.slick.Hint(GameInput.GamepadActive).Split('\n'));
            int n = Mathf.Min(rows.Length, lines_.Count); float tall = n == 1 ? 60 : n == 2 ? 42 : n == 3 ? 33 : 26;
            for (int i = 0; i < rows.Length; i++)
            {
                var r = rows[i]; bool on = i < n; if (r.r.gameObject.activeSelf != on) r.r.gameObject.SetActive(on); if (!on) continue; string s = lines_[i], end = ""; int b = s.IndexOf('['), c = s.IndexOf('|'); bool key = b >= 0; if (key) { end = s.Substring(b + 1).TrimEnd(']', ' '); s = s.Substring(0, b).TrimEnd(); } else if (c >= 0) { end = s.Substring(c + 1); s = s.Substring(0, c); }
                int size = n == 1 ? 34 : n == 2 ? 28 : n == 3 ? 24 : 21; r.r.anchoredPosition = new Vector2(0, ((n - 1) / 2f - i) * tall); r.t.fontSize = size; r.t.text = s; bool spent = end == "0" || end == "SPENT"; r.k.fontSize = key ? 17 : n == 1 ? 46 : size + 4; r.k.text = end; r.k.color = key ? Kit.Paper : spent ? Kit.Red : Kit.Gold; r.key.enabled = key; float kw = r.k.preferredWidth;
                if (key) { kw = Mathf.Max(24, kw + 14); r.key.color = new Color(.36f, .33f, .3f); r.key.rectTransform.sizeDelta = r.k.rectTransform.sizeDelta = new Vector2(kw, 25); r.k.alignment = TextAnchor.MiddleCenter; } else { r.k.alignment = TextAnchor.MiddleRight; r.k.rectTransform.sizeDelta = new Vector2(120, 30); }
                bool trail = p.slick && i >= n - (p.slick.CanLight ? 2 : 1), fire = trail && s.StartsWith("LIGHT"), idle = trail && !key; r.led.color = A(spent ? Kit.Red : fire ? Kit.Amber : trail ? new Color(.47f, .94f, .24f) : Kit.Gold, idle ? .35f + .3f * Mathf.Sin(Time.unscaledTime * 6) : 1); r.t.transform.localScale = Vector3.one * Fit(r.t, 236 - 22 - (end == "" ? 0 : kw + 10));
            }
            // the rail eases to its new length when something is fitted, and jumps at the start of a fight
            int bays = Mathf.Max(3, own); bool tank = p.slick; float free = full.rect.width / small - LeftZone - TrayRight - TagWide - (tank ? TubeWide : 0) + 10, wide = Mathf.Min(bays * BayMax, Mathf.Max(BaysWide, bays * BayMin)); /* on a squarer screen the guns stand closer before they reach the armor dial */ wide = Mathf.Min(wide, Mathf.Max(free, bays * 34)); bool jump = baysW < 0 || boot > Boot * .9f; baysW = jump ? wide : Mathf.Lerp(baysW, wide, 1 - Mathf.Exp(-dt * 12)); float shut = BayMax + 26, bayOpen = baysW / bays, run_ = Mathf.Lerp(shut, baysW, open);
            float slots = -TrayRight - run_, end_ = slots - (tank ? TubeWide : 0), full_ = -end_ - TrayRight + 24 + Mathf.Lerp(34, 130, tagA); rail.sizeDelta = new Vector2(full_, 50); railI.uvRect = new Rect(0, 0, full_ / 800, 1); tag.anchoredPosition = new Vector2(end_ - TagWide / 2 + 14, 82);
            if (tubeBox.gameObject.activeSelf != tank) tubeBox.gameObject.SetActive(tank); tubeBox.anchoredPosition = new Vector2(slots - TubeWide / 2 + 6, 112); trailTank.Show(p, tubeBox.anchoredPosition - new Vector2(0, 5), dt);

            int at = 0; for (int i = 0; i < GameTuning.Guns; i++)
            {
                bool has = p.level[i] > 0; if (!has) { if (guns[i] != null && guns[i].r.gameObject.activeSelf) guns[i].r.gameObject.SetActive(false); continue; } var g = Fit(i); if (!g.r.gameObject.activeSelf) g.r.gameObject.SetActive(true);
                int left_ = p.Charges(i), most = p.MaxCharge(i); bool sel = i == p.current; float bay = sel ? Mathf.Lerp(shut, bayOpen, open) : bayOpen, near = sel ? 1 : open; int slot = at; if (left_ > slotHad[i]) slotPop[i] = 1; slotHad[i] = left_; slotPop[i] = Mathf.MoveTowards(slotPop[i], 0, dt * 3); g.up = jump ? sel ? 1 : 0 : Mathf.MoveTowards(g.up, sel ? 1 : 0, dt * 6); float k = Mathf.SmoothStep(0, 1, g.up), pop = slotPop[i], z = Mathf.Min(1, bay / BayMax);
                if (near < .02f) { at++; if (g.r.gameObject.activeSelf) g.r.gameObject.SetActive(false); continue; } g.r.anchoredPosition = new Vector2(slots + Mathf.Lerp(shut / 2, (at + .5f) * bayOpen, open), 0); g.r.localScale = Vector3.one * near; float big = 156 * z * (1 + .2f * k + .06f * pop); var pr = (RectTransform)g.part.transform; pr.localScale = Vector3.one * big / 156; pr.anchoredPosition = new Vector2(0, RailTop - 4 + g.top / PartView.Reach * big / 2 + 9 * k); g.part.yaw = -22 + 26 * k * Mathf.Sin(Time.unscaledTime * 1.3f); g.part.lit = Mathf.Round((left_ > 0 ? Mathf.Lerp(.8f, 1.15f, k) * Mathf.Lerp(.8f, 1, day) + pop * .4f : .3f) * 40) / 40;
                g.glow.rectTransform.anchoredPosition = pr.anchoredPosition; g.glow.color = A(left_ > 0 ? Kit.Amber : Kit.Dim, k * .55f + pop * .4f); if (sel && g.r.GetSiblingIndex() < nameR.GetSiblingIndex() - 1) { g.r.SetSiblingIndex(nameR.GetSiblingIndex()); }

                // on the rail below it: its key, then a stroke for each shot
                bool count = most > 6 || bay < 48; float room = bay - 30, step = Mathf.Min(11, room / Mathf.Max(1, most)), w = count ? 24 : most * step, x0 = -(20 + w) / 2, lift = own > 1 ? 7 * (1 - open) : 0; g.key.text = (++at).ToString(); g.key.color = sel ? Kit.Gold : Steel.Dust; g.key.rectTransform.anchoredPosition = new Vector2(x0 + 7, 35 + lift); g.num.enabled = count; if (count) { g.num.text = left_.ToString(); g.num.color = left_ <= 0 ? Kit.Red : sel ? Kit.Gold : Kit.Paper; g.num.rectTransform.anchoredPosition = new Vector2(bay < 48 ? 0 : x0 + 32, 35 + lift); } g.key.enabled = bay >= 48; /* no room for both: what is left to fire matters more */
                while (g.strokes.Count < most && !count) { var m = Kit.Img(g.r, null, Color.white, Kit.BC, Vector2.zero, new Vector2(6, 24)); m.rectTransform.pivot = Kit.BC; m.rectTransform.localRotation = Quaternion.Euler(0, 0, -9 + (g.strokes.Count * 37 % 7 - 3) * 1.4f); g.strokes.Add(m); }
                for (int s = 0; s < g.strokes.Count; s++) { var m = g.strokes[s]; bool on = !count && s < most; if (m.enabled != on) m.enabled = on; if (!on) continue; bool lit = s < left_; float part = lit ? 1 : s == left_ ? p.charge[i] % 1 : 0; m.rectTransform.anchoredPosition = new Vector2(x0 + 24 + s * step, 23 + lift); m.rectTransform.sizeDelta = new Vector2(Mathf.Min(6, step * .6f), Mathf.Max(3, 24 * part)); m.color = lit ? Color.Lerp(sel ? Kit.Gold : Kit.Paper, Color.white, pop) : A(left_ == 0 ? Kit.Red : Kit.Amber, .85f); }
            }
            Lamps(own, slots, 1 - open);
            float name = weapT.preferredWidth, hint = weapB.text == "" ? 0 : weapB.preferredWidth + 18; nameR.anchoredPosition = new Vector2(-TrayRight - 24, RailTop + 152); weapB.rectTransform.anchoredPosition = new Vector2(0, -1); weapT.rectTransform.anchoredPosition = new Vector2(-hint, 0); nameSmear.rectTransform.anchoredPosition = new Vector2(24, 0); nameSmear.rectTransform.sizeDelta = new Vector2(name + hint + 58, 46); nameSmear.enabled = weapT.text != "";
        }

        readonly List<Image> lamps = new List<Image>();
        /// <summary>With the other guns put away, a small lamp for each gun stays on the rail: bright if it can fire, dark if it is recharging.</summary>
        void Lamps(int own, float slots, float a)
        {
            int n = own > 1 && a > .02f ? own : 0, k = 0; float w = BayMax + 26, step = Mathf.Min(15, (w - 14) / Mathf.Max(1, own));
            for (int i = 0; i < GameTuning.Guns && k < n; i++) { if (p.level[i] <= 0) continue; if (k >= lamps.Count) { var m = Kit.Img(tray, "Tex/ui_disc", Color.white, Kit.BR, Vector2.zero, Vector2.one * 9); m.rectTransform.pivot = Kit.CC; lamps.Add(m); } var l = lamps[k]; l.enabled = true; bool sel = i == p.current; l.rectTransform.anchoredPosition = new Vector2(slots + w / 2 + (k - (own - 1) / 2f) * step, 19); l.rectTransform.sizeDelta = Vector2.one * Mathf.Min(sel ? 10 : 8, step); l.color = p.Charges(i) > 0 ? A(sel ? Kit.Gold : Kit.Paper, a) : A(new Color(.3f, .09f, .06f), a); k++; }
            for (; k < lamps.Count; k++) lamps[k].enabled = false;
        }

        /// <summary>The sign is large with news and small between; it is pulled up while the boss's own sign says the same. The scrap dial comes down when the count changes.</summary>
        void TopLeft(float dt, int count, bool match, bool boss)
        {
            if (GameManager.I.phase != GameManager.Phase.Fight) { railT = tagT = purseT = 4; signT = 5; } /* the look round starts when the fight does, not during the countdown */
            string s = status; if (s.StartsWith("SURVIVE") || s.StartsWith("TARGETS")) s = s.Substring(0, 7); /* a clock is not news */ if (s != signKey) { signKey = s; signT = Mathf.Max(signT, 3); } if (count != purseHad) { if (purseHad >= 0) purseT = Mathf.Max(purseT, 3); purseHad = count; }
            signT -= dt; purseT -= dt; bool news = signT > 0; signA = Ease(signA, news, dt, 3); purseA = Ease(purseA, purseT > 0, dt, 3); signUp = Ease(signUp, boss && !news, dt, 2.5f);
            float k = Mathf.SmoothStep(0, 1, signA), up = Mathf.SmoothStep(0, 1, signUp), q = Mathf.SmoothStep(0, 1, purseA); sign.r.localScale = Vector3.one * Mathf.Lerp(.74f, 1, k); sign.r.anchoredPosition = new Vector2(Mathf.Lerp(172, 226, k), 30 + up * 300); Off(sign, up > .99f); purse.r.anchoredPosition = new Vector2(512, 30 + (1 - q) * 300); Off(purse, q < .01f);
            float line = match ? 1 : k; float ink = Mathf.Clamp01(line * 3 - 2); sub.enabled = ink > .01f; sub.canvasRenderer.SetAlpha(ink); /* gone before the main line moves into its place; the color tags in it ignore the text's own alpha */ left.rectTransform.anchoredPosition = new Vector2(0, Mathf.Lerp(-2, 17, line));
        }
        float signUp; static void Off(Swing s, bool off) { if (s.r.gameObject.activeSelf == off) s.r.gameObject.SetActive(!off); }

        /// <summary>The scrap counter turns like an odometer; in a deathmatch it counts wrecks.</summary>
        void Counter(int n, bool wrecks)
        {
            scrapLabel.text = wrecks ? "WRECKS" : "SCRAP"; bool wide = n > 9999; scrapT.text = wide ? n.ToString() : ""; var hot = Color.Lerp(Kit.Gold, Color.white, scrapP * .7f); scrapT.color = hot; int tens = 1000;
            for (int i = 0; i < 4; i++) { drums[i].enabled = drumT[i].enabled = !wide; drumT[i].text = (n / tens % 10).ToString(); drumT[i].color = n >= tens || i == 3 ? hot : new Color(.44f, .36f, .235f); tens = Mathf.Max(1, tens / 10); }
        }

        /// <summary>Chains swing with the car. A hit sets them all going.</summary>
        void Swings(float dt, float ss) { float lean = Mathf.Clamp(sway.x / 13, -1, 1); for (int i = 0; i < swings.Count; i++) swings[i].Step(dt, lean, swingKick * (i % 2 == 0 ? 1 : -1), ss); swingKick = 0; }

        Color shone = Color.clear;
        /// <summary>Metal shows the light around it: darker at night, with a little of the dial lamps in it.</summary>
        void Shine()
        {
            var G = GameManager.I; bool rig = G && G.arena && G.arena.rig != null; day = rig && G.arena.rig.Night ? .6f : rig && G.arena.rig.headlights ? .8f : 1; var c = Color.Lerp(Color.white * day, neonC, neonG * .1f + neon * .03f); c.a = 1; if (Mathf.Abs(c.r - shone.r) + Mathf.Abs(c.g - shone.g) + Mathf.Abs(c.b - shone.b) < .012f) return; shone = c; /* recoloring rebuilds every piece, so skip changes nobody can see */ foreach (var i in metal) i.color = c;
        }
    }
}
