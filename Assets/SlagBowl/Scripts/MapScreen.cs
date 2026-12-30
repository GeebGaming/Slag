using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SlagBowl
{
    /// <summary>What the map says about one kind of stop. icon is Resources/Tex/ui_node_(icon), a white 128 x 128 picture.</summary>
    public class StopLook { public string icon, name, text; public Color tint; }

    /// <summary>The road map: a thin line on black. The stops you can drive to are bottle caps, the road behind you is gold, and what is still ahead stays small.
    /// It reads RunState.Rows and Cols, so the road can be any length: when it is too long for the screen it slides along with you.</summary>
    public partial class Menu
    {
        static StopLook L(string icon, string name, string text, int hex) { return new StopLook { icon = icon, name = name, text = text, tint = District.Rgb(hex) }; }
        /// <summary>One line for each NodeType, in the same order. A type without a line shows as unknown.</summary>
        static readonly StopLook[] Stops =
        {
            L("fight", "FIGHT", "Wreck every rival. The winner bolts on an upgrade.", 0xC9BEAA),
            L("elite", "ELITE FIGHT", "Tougher rivals, better upgrades.", 0xC24A9C),
            L("event", "UNKNOWN", "Could be anything. Even an ambush.", 0x4A90C4),
            L("shop", "SCRAPYARD SHOP", "Spend scrap on parts and repairs.", 0xE09A2B),
            L("repair", "REPAIR BAY", "Patch the armor before the next fight.", 0x57A85A),
            L("crate", "SUPPLY CRATE", "A free upgrade and a little scrap.", 0xD9713A),
            L("boss", "BOSS", "The end of this road.", 0xD23A32),
            L("range", "TARGET RANGE", "Smash every target in time for a rare prize.", 0x3DB8AC),
            L("market", "BLACK MARKET", "Strong parts, but each one comes with a bad part.", 0x8FA83A),
            L("convoy", "CONVOY", "Wreck the hauler before it gets away for a rare part.", 0xE07B2A),
        };
        static readonly StopLook Strange = L("event", "UNKNOWN", "Nobody has been there yet.", 0x8C8579);
        /// <summary>The bad parts on the car, for a red line under the act. Null: none.</summary>
        static string BadParts(RunState r) { return r.curses.Count == 0 ? null : r.BadNames; }
        static StopLook Look(NodeType t) { return (int)t < Stops.Length ? Stops[(int)t] : Strange; }

        class Way { public MapNode a, b; public Image line; } readonly List<Way> ways = new List<Way>(); readonly Dictionary<MapNode, Image> ahead = new Dictionary<MapNode, Image>();
        /// <summary>Every stop that can still be reached from here.</summary>
        HashSet<MapNode> From(IEnumerable<MapNode> start) { var s = new HashSet<MapNode>(start); var q = new Queue<MapNode>(s); while (q.Count > 0) { var n = q.Dequeue(); if (n.row + 1 >= RunState.Rows) continue; foreach (int k in n.next) { var m = G.map[n.row + 1, k]; if (m != null && s.Add(m)) q.Enqueue(m); } } return s; }

        public void Map()
        {
            breaking = false; New(null); var body = Body(Map); var r = G.run; float w = view.x, h = view.y; int rows = RunState.Rows, cols = RunState.Cols; ways.Clear(); ahead.Clear(); bool guest = Net.On && (Net.Villains ? Net.Foes : !Net.Hosting); /* the hero picks the road in Friends Are the Gang */
            var can = new List<MapNode>(); foreach (var n in G.map) if (n != null && G.CanEnter(n)) can.Add(n); var open = From(can);

            // where everything goes: the car starts one step before the first stop, the boss hangs at the right
            float top = BeamH + 74, low = 232, mid = (low - top) / 2, x0 = 104, last = 232 /* room for the car next to the boss */, step = (w - 190 - x0 - last) / (rows - 1), need = 122, lane = Mathf.Min(132, (h - top - low - 96) / (cols - 1)); bool slide = step < need; if (slide) step = need;
            var road = Kit.Rect(body, "Road", Kit.LC, new Vector2(0, mid), new Vector2(10, 10)); road.pivot = Kit.CC; if (slide) { float all = x0 + (rows - 1) * step + last + 190, back = Mathf.Clamp((r.row + 1) * step + x0 - w * .3f, 0, all - w); road.anchoredPosition -= new Vector2(back, 0); }
            float Off(int row, int col, int salt) { unchecked { uint q = (uint)(r.seed * 31 + r.act * 97 + row * 1009 + col * 9176 + salt * 6151); q ^= q >> 13; q *= 1540483477; q ^= q >> 15; return q % 1000 / 500f - 1; } } /* a road, not a grid */
            Vector2 At(int row, int col) { return row < 0 ? new Vector2(x0, 0) : row >= rows - 1 ? new Vector2(x0 + (rows - 1) * step + last, 0) : new Vector2(x0 + (row + 1) * step + Off(row, col, 1) * step * .07f, ((cols - 1) / 2f - col) * lane + Off(row, col, 2) * lane * .1f); }
            float cap = Mathf.Clamp(Mathf.Min(step * .5f, lane * .74f), 66, 100), small = Mathf.Clamp(step * .24f, 34, 46); bool boss = can.Count > 0 && can[0].type == NodeType.Boss; var here = r.row < 0 ? At(-1, 0) : At(r.row, r.col);

            Image Line(Vector2 a, Vector2 b, float ra, float rb, Color c, float thick) { var d = b - a; var u = d.normalized; a += u * ra; b -= u * rb; var i = Kit.Img(road, null, c, Kit.CC, (a + b) / 2, new Vector2((b - a).magnitude, thick)); i.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg); return i; }
            float Size(MapNode n) { return n.type == NodeType.Boss ? 104 : can.Contains(n) ? cap * .5f + 8 : small * .5f + 9; }

            // the road behind you
            var was = At(-1, 0); for (int i = 0; i < r.path.Count && i <= r.row; i++) { var to = At(i, r.path[i]); Line(was, to, i == 0 ? 8 : 13, i == r.row ? 46 : 13, Kit.Gold, 5); if (i < r.row) { Kit.Img(road, "Tex/ui_disc", Kit.Gold, Kit.CC, to, Vector2.one * 15); } was = to; }
            // and the road ahead
            foreach (var n in can) ways.Add(new Way { b = n, line = Line(here, At(n.row, n.col), 46, Size(n), Color.white, 5) });
            foreach (var n in G.map) if (n != null && n.row > r.row) foreach (int k in n.next) { var m = G.map[n.row + 1, k]; if (m != null) ways.Add(new Way { a = n, b = m, line = Line(At(n.row, n.col), At(m.row, m.col), Size(n), Size(m), Color.white, 3) }); }

            // what the picked stop is, in the middle at the bottom
            var said = Kit.Rect(body, "About", Kit.BC, new Vector2(0, 26), new Vector2(760, 170)); var title = Steel.Line(said, "", 58, Kit.Paper, Kit.TC, Vector2.zero, new Vector2(760, 68), TextAnchor.MiddleCenter); var about = Kit.Txt(said, "", 28, Steel.Dust, Kit.TC, new Vector2(0, -70), new Vector2(760, 38), TextAnchor.MiddleCenter); var then = Kit.Txt(said, "", 24, Steel.A(Steel.Dust, .7f), Kit.TC, new Vector2(0, -114), new Vector2(760, 34), TextAnchor.MiddleCenter);
            void Say(MapNode n)
            {
                var l = Look(n.type); title.text = n.type == NodeType.Boss ? EnemyKind.BossName[Mathf.Min(r.act, EnemyKind.BossName.Length - 1)] : l.name; title.color = Color.Lerp(l.tint, Color.white, .25f); about.text = l.text; var next = new List<string>(); if (n.row + 1 < rows) foreach (int k in n.next) { var m = G.map[n.row + 1, k]; if (m == null) continue; string s = Look(m.type).name.ToLower(); if (!next.Contains(s)) next.Add(s); }
                then.text = next.Count == 0 ? "" : "Then  " + string.Join("  or  ", next);
            }
            MapNode picked = null;
            void Pick(MapNode n)
            {
                if (breaking) return; picked = n; Say(n); var on = From(new[] { n }); foreach (var q in ways) { bool first = q.a == null, lit = first ? q.b == n : on.Contains(q.a), dead = !first && !open.Contains(q.a); q.line.color = first ? lit ? Kit.Gold : Steel.A(Kit.Paper, .4f) : Steel.A(Kit.Paper, dead ? .06f : lit ? .42f : .13f); }
                foreach (var q in ahead) q.Value.color = Steel.A(Color.Lerp(Look(q.Key.type).tint, Color.white, .15f), !open.Contains(q.Key) ? .12f : on.Contains(q.Key) ? .95f : .34f);
            }

            // your car, and the drive to the next stop
            var car = Kit.Img(road, "Tex/hud_stencil", Kit.Gold, Kit.CC, here, Vector2.one * 84); car.rectTransform.pivot = Kit.CC; car.rectTransform.localRotation = Quaternion.Euler(0, 0, -90); car.name = "You";
            void Go(MapNode n)
            {
                if (breaking) return; if (guest || !Application.isPlaying) { G.Enter(n); return; } breaking = true; var g = car.gameObject.AddComponent<RoadTrip>(); g.to = At(n.row, n.col); if (n.type == NodeType.Boss) g.to -= new Vector2(96, 0); AudioMan.UI("go", .5f); StartCoroutine(After(page, .5f, () => G.Enter(n)));
            }

            Button f = null;
            foreach (var n in G.map)
            {
                if (n == null || n.row <= r.row || n.type == NodeType.Boss) continue; var l = Look(n.type); var at = At(n.row, n.col); var stop = n;
                if (!can.Contains(n)) { var i = Kit.Img(road, "Tex/ui_node_" + l.icon, l.tint, Kit.CC, at, Vector2.one * small); i.name = "Ahead"; ahead[n] = i; if (open.Contains(n)) { i.raycastTarget = true; i.raycastPadding = Vector4.one * -14; i.gameObject.AddComponent<Peek>().act = on => { if (breaking) return; if (on) Say(stop); else if (picked != null) Say(picked); }; } continue; }
                var c = Kit.Rect(road, "Node" + n.col, Kit.CC, at, Vector2.one * cap); var hit = c.gameObject.AddComponent<Image>(); hit.color = Color.clear; var glow = Kit.Img(c, "Tex/fx_glow", Steel.A(Kit.Gold, 0), Kit.CC, Vector2.zero, Vector2.one * cap * 2.1f); var ring = Kit.Img(c, "Tex/menu_capring", new Color(.8f, .8f, .8f), Kit.CC, Vector2.zero, Vector2.one * cap * 1.12f); Kit.Img(c, "Tex/menu_capw", l.tint, Kit.CC, Vector2.zero, Vector2.one * cap * 1.12f); Kit.Img(c, "Tex/ui_node_" + l.icon, Steel.Mark, Kit.CC, Vector2.zero, Vector2.one * cap * .56f);
                var b = c.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.onClick.AddListener(() => { AudioMan.UI("ui_ok", .5f); Go(stop); }); var up = c.gameObject.AddComponent<Lift>(); up.glow = glow; up.tilt = 5; up.Ink(ring, Color.white); c.gameObject.AddComponent<OnPick>().act = () => Pick(stop); if (f == null || Mathf.Abs(n.col - r.col) < Mathf.Abs(int.Parse(f.name.Substring(4)) - r.col)) f = b;
            }

            // the boss hangs at the end of the road
            {
                var n = G.map[rows - 1, cols / 2]; var end = At(rows - 1, 0); float drop = h / 2 - mid - 24; var hook = Kit.Rect(road, "End", Kit.CC, end + new Vector2(0, drop), new Vector2(10, 10)); var t = Thing(hook, "Node" + cols / 2, 7, Vector2.zero, new Vector2(230, drop + 170), "skull", 210, new Vector2(0, -drop + 52), "menu_tag0", new Vector2(236, 104), new Vector2(0, -drop - 96), boss ? () => Go(n) : (Action)null);
                Steel.Paint(t.panel, EnemyKind.BossName[Mathf.Min(r.act, EnemyKind.BossName.Length - 1)], 26, Kit.Paper, Kit.CC, Vector2.zero, new Vector2(204, 48)); if (boss) { t.gameObject.AddComponent<OnPick>().act = () => Pick(n); f = t.GetComponent<Button>(); }
            }

            // the edges: how you are doing at the left, the ways out at the right, and the heading on the beam
            RunStrip(body, 0, false, false); Steel.Key(body, Net.On ? "LEAVE" : "SAVE\nQUIT", Kit.BR, new Vector2(-22, 10), 138, G.ShowMenu).name = "QUIT"; Steel.Key(body, "BUILDS", Kit.BR, new Vector2(-168, 10), 138, () => BuildsPage(Map)); said.SetAsLastSibling();
            if (r.FlatCount > 0) { int tc = GameTuning.I.tirePrice; var tb = Steel.Strip(body, "TIRE", "FIT A TIRE", tc + " SCRAP", Kit.BL, new Vector2(24, 196), new Vector2(350, 58), () => { r.scrap -= tc; r.flats &= r.flats - 1; r.Save(); AudioMan.UI("wrench"); Again(Map, "TIRE"); }); tb.interactable = r.scrap >= tc; if (!tb.interactable) tb.gameObject.AddComponent<CanvasGroup>().alpha = .45f; }
            string bad = BadParts(r), note = ""; void Note(string s) { note += (note == "" ? "" : "     ") + s; } if (r.daily) Note("DAILY RUN"); if (Net.On) Note(Net.Villains ? guest ? Net.Hero + " IS THE HERO AND PICKS THE ROAD" : "YOU ARE THE HERO, PICK THE ROAD" : guest ? "THE HOST PICKS THE ROAD" : "YOU PICK THE ROAD FOR EVERYONE"); if (r.heat > 0) Note("HEAT " + r.heat); if (r.bet) Note("<color=#FF6630>BET PLACED: THE NEXT FIGHT PAYS DOUBLE</color>"); if (!string.IsNullOrEmpty(bad)) Note("<color=#FF4A3D>BAD PARTS: " + bad.ToUpper() + "</color>");
            Beam(body, Arena.Names[r.act], "Act " + (r.act + 1) + " of " + RunState.Acts, 320); Steel.Line(body, "SEED " + r.seed, 24, Steel.A(Steel.Mark, .75f), Kit.TR, new Vector2(-34, -14), new Vector2(280, 66), TextAnchor.MiddleRight); if (note != "") Steel.Line(body, note, 26, Steel.Dust, Kit.TL, new Vector2(46, -BeamH - 18), new Vector2(w - 90, 36));
            if (can.Count > 0) Pick(can[0]); if (f) Focus(f);
        }
    }

    /// <summary>Tells the map when the pointer is over a stop further on.</summary>
    public class Peek : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler { public Action<bool> act; public void OnPointerEnter(PointerEventData e) { act(true); } public void OnPointerExit(PointerEventData e) { act(false); } }

    /// <summary>The car on the map turns toward the next stop and drives there.</summary>
    public class RoadTrip : MonoBehaviour
    {
        public Vector2 to; Vector2 from; float t;
        void Start() { from = ((RectTransform)transform).anchoredPosition; }
        void Update() { t = Mathf.Min(1, t + Mathf.Min(.05f, Time.unscaledDeltaTime) / .46f); var r = (RectTransform)transform; var d = to - from; float a = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90; r.localRotation = Quaternion.Euler(0, 0, Mathf.LerpAngle(-90, a, Mathf.Clamp01(t * 4))); r.anchoredPosition = Vector2.Lerp(from, to, Mathf.SmoothStep(0, 1, t)); }
    }
}
