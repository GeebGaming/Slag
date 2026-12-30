using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SlagBowl
{
    /// <summary>The black market, and the pages about bad parts.</summary>
    public partial class Menu
    {
        List<Offer> contraband;
        public void Market() { contraband = G.run.Contraband(); MarketPage(true); }
        void MarketPage(bool fresh = false)
        {
            New(null, .5f); var body = Body(() => MarketPage()); var r = G.run; int n = contraband.Count; bool side = CapColumn(n), pay = n > 0 && contraband[0].bad == null; var row = HangRow(body, n, side, out float gap); Button f = null;
            for (int i = 0; i < n; i++)
            {
                var o = contraband[i]; string me = "CARD" + i, no = r.scrap < o.price ? o.price + " SCRAP: " + (o.price - r.scrap) + " SHORT" : null;
                var b = Card(row, me, o, HangAt(i, n, gap), () => { r.scrap -= o.price; r.Take(o); AudioMan.UI("pickup"); Break(me, true, G.Leave); }, o.bad != null ? "TAKE BOTH" : o.price + " SCRAP", false, no); if (b && b.interactable && (f == null || i == n / 2)) f = b; if (b && fresh && !still && Application.isPlaying) b.GetComponent<Hang>().Drop(.05f + i * .14f);
            }
            RunStrip(body, 190, !side); if (side) Caps(body, true); Beam(body, "BLACK MARKET", pay ? "No room for more junk on that car, so pay in scrap" : "Pick one. The bad part comes with it"); var go = Steel.Key(body, "WALK\nAWAY", Kit.BR, new Vector2(-18, 6), 172, G.Leave, true); Focus(f ? f : go);
        }

        /// <summary>The shop's workbench: pick which bad part to have pulled off.</summary>
        void PullPage(Action back)
        {
            New(back, .8f); var r = G.run; SteelHeader(page, "PULL A BAD PART", "Which one bothers you most?"); RunStrip(); Follow(() => PullPage(back)); float y = -270; Button f = null; int cost = r.PullPrice;
            foreach (var id in r.curses) { var p = BadPart.Get(id); if (p == null) continue; var b = Steel.Btn(page, p.name + ": " + cost + " SCRAP", Kit.TL, new Vector2(110, y), new Vector2(560, 78), () => { r.scrap -= cost; r.PullBad(p.id); AudioMan.UI("wrench"); back(); }, false, 34, TextAnchor.MiddleLeft); b.interactable = r.scrap >= cost; Kit.Txt(page, p.text, 32, Kit.Paper, Kit.TL, new Vector2(700, y), new Vector2(760, 78), TextAnchor.MiddleLeft); if (b.interactable && f == null) f = b; y -= 96; }
            var x = Steel.Btn(page, "BACK", Kit.TL, new Vector2(110, y - 20), new Vector2(300, 78), back, f == null); Focus(f ? f : x);
        }

        /// <summary>One red line above the dashboard, naming what is wrong with the car.</summary>
        /// <summary>The same list beside the guns, for pages whose parts hang low enough to touch the line above them.</summary>
        void BadSide(Transform dash, float x, float w) { string s = G.run != null ? G.run.BadNames : ""; if (s != "") Kit.Txt(dash, "BAD PARTS\n" + s, 24, Kit.Red, Kit.BL, new Vector2(x, 24), new Vector2(w, 130), TextAnchor.MiddleLeft, true); }
        void BadLine(Transform dash, float x, float w) { string s = G.run != null ? G.run.BadNames : ""; if (s == "") return; var t = Steel.Line(dash, "BAD PARTS:  " + s, 24, Kit.Red, Kit.BL, new Vector2(x, 168), new Vector2(w, 32)); var sh = t.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, .9f); sh.effectDistance = new Vector2(2, -2); }
        /// <summary>The pause screen spells them out.</summary>
        void BadList(float x, float y) { if (G.match || G.run == null || G.run.curses.Count == 0) return; Kit.Txt(page, "BAD PARTS", 32, Kit.Red, Kit.TL, new Vector2(x, y), new Vector2(600, 44), TextAnchor.MiddleLeft, true); foreach (var id in G.run.curses) { var p = BadPart.Get(id); if (p == null) continue; y -= 52; Kit.Txt(page, "<color=#FFAE39>" + p.name + "</color>   " + p.text, 30, Kit.Paper, Kit.TL, new Vector2(x, y), new Vector2(900, 48), TextAnchor.MiddleLeft); } }
    }
}
