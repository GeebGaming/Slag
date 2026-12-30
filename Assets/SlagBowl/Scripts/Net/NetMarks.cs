using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SlagBowl
{
    public partial class Net
    {
        /// <summary>Everybody online has a colour of their own, the same on every screen: outline, name, radar and lobby. None of them is the red of the rivals or the pink of a boss.</summary>
        public static readonly Color[] Seat = { new Color(.25f, .8f, 1), new Color(.4f, 1, .45f), new Color(1, .8f, .15f), new Color(.72f, .55f, 1) };
        public static Color SeatColor(int slot) { return Seat[Mathf.Clamp(slot, 0, Seat.Length - 1)]; }
        /// <summary>A car another person drives in this online fight.</summary>
        public static bool Person(Vehicle v) { return Fight && v && !v.isPlayer && (v.human || Villains && v.pilot >= 0); }
        /// <summary>On your side, whatever the kind of game.</summary>
        public static bool Mate(Vehicle v) { var G = GameManager.I; return Person(v) && G && v.team == G.myTeam; }
        /// <summary>The flames and roof piece somebody else picked in their garage.</summary>
        public void Dressed(Vehicle v, int s) { var p = players.Find(x => x.slot == s); if (p != null && (!v.isPlayer || Crew && Me != Driver)) Loot.Dress(v.rig, p.flame, p.topper); }
    }

    /// <summary>Who is who in an online fight: a name tag over every other player, an arrow to teammates out of view, and a list of the team with its armor.</summary>
    public partial class HUD
    {
        class NameTag { public RectTransform r; public Image arrow, back, fill; public Text name; public float seen; public bool clear; }
        readonly List<NameTag> plates = new List<NameTag>(); class Crew { public RectTransform r; public Image chip, back, fill; public Text name; } readonly List<Crew> crew = new List<Crew>(); RectTransform crewBox;

        NameTag NewTag()
        {
            var r = Kit.Rect(root, "Player tag", Kit.CC, Vector2.zero, new Vector2(10, 10)); r.pivot = Kit.CC; r.SetAsFirstSibling(); var q = new NameTag { r = r }; q.arrow = Rimmed(Kit.Img(r, "Tex/ui_arrow", Color.white, Kit.CC, Vector2.zero, new Vector2(40, 40)));
            q.back = Kit.Img(r, null, new Color(0, 0, 0, .7f), Kit.CC, new Vector2(0, 32), new Vector2(136, 14)); q.fill = Kit.Img(q.back.transform, null, Color.white, Kit.LC, new Vector2(2, 0), new Vector2(132, 10)); q.name = Kit.Txt(r, "", 32, Color.white, Kit.CC, new Vector2(0, 62), new Vector2(440, 40), TextAnchor.MiddleCenter, true, true); q.name.supportRichText = false; return q;
        }
        /// <summary>rot turns the world so that up on the screen is ahead.</summary>
        void People(GameManager gm, Quaternion rot, float dt)
        {
            int n = 0; bool on = Net.Fight && !Sight.On && ChaseCamera.I && ChaseCamera.I.Cine < .05f; float h = full.rect.height * .5f, wide = full.rect.width * .5f; var eye = p.Alive || !gm.cam.target ? p : gm.cam.target;
            if (on) foreach (var v in gm.vehicles)
            {
                if (!Net.Person(v) || !v.Alive || v.boss) continue; /* a boss has a tag of his own */ bool mate = Net.Mate(v), ahead = ToUI(v.transform.position + Vector3.up * (v.rig.bounds.max.y + 1.3f), out var at) && Mathf.Abs(at.x) < wide - 40 && Mathf.Abs(at.y) < h - 30; float d = Vector3.Distance(v.Center, eye.Center);
                if (n >= plates.Count) plates.Add(NewTag()); var q = plates[n];
                if (!mate)
                {   // an opponent is only named while you can see them
                    if ((q.seen -= dt) <= 0) { q.seen = .15f; var c = ChaseCamera.I.cam.transform.position; q.clear = !Physics.Linecast(c, v.Center + Vector3.up * .6f, Layers.World, QueryTriggerInteraction.Ignore); } if (!ahead || !q.clear || d > 140) continue;
                }
                n++; var col = Net.SeatColor(v.owner); q.r.gameObject.SetActive(true); q.arrow.color = col; q.name.color = Color.Lerp(col, Color.white, .25f); float hp = Mathf.Clamp01(v.health / v.maxHealth); q.fill.color = mate ? hp < .3f ? Kit.Red : col : Kit.Red; W(q.fill, 132 * hp);
                if (ahead)
                {
                    at.y = Mathf.Min(at.y + (v == locked ? 30 : 14), h - 250); q.r.anchoredPosition = at; q.r.localScale = Vector3.one * Mathf.Lerp(1, .74f, Mathf.InverseLerp(25, 120, d)); q.arrow.rectTransform.anchoredPosition = Vector2.zero; q.arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, 180); q.back.enabled = q.fill.enabled = true; q.name.rectTransform.anchoredPosition = new Vector2(0, 62); q.name.text = mate && d > 40 ? v.driver + "  " + Mathf.RoundToInt(d) + " m" : v.driver;
                }
                else
                {
                    float rx = Mathf.Min(760, wide - 170) - 40; Edge(q.arrow.rectTransform, rot * (v.transform.position - eye.transform.position), rx, 262, out var e); q.r.anchoredPosition = Vector2.zero; q.r.localScale = Vector3.one; q.back.enabled = q.fill.enabled = false; q.name.rectTransform.anchoredPosition = e * .87f + Vector2.down * 4; q.name.text = v.driver;
                }
            }
            for (int i = n; i < plates.Count; i++) plates[i].r.gameObject.SetActive(false); Team(gm, on);
        }
        /// <summary>Left of the screen: your teammates, and whether they are still driving.</summary>
        void Team(GameManager gm, bool on)
        {
            int n = 0; if (on) foreach (var v in gm.vehicles)
            {
                if (!Net.Mate(v)) continue; if (!crewBox) { crewBox = Kit.Rect(root, "Team", Kit.LC, new Vector2(26, 120), new Vector2(10, 10)); crewBox.SetAsFirstSibling(); }
                if (n >= crew.Count) { var r = Kit.Rect(crewBox, "Mate", Kit.TL, new Vector2(0, -n * 66), new Vector2(270, 58)); var c = new Crew { r = r }; Kit.Img(r, null, new Color(.05f, .045f, .04f, .72f), Kit.TL, Vector2.zero, new Vector2(270, 58)); c.chip = Kit.Img(r, null, Color.white, Kit.TL, Vector2.zero, new Vector2(8, 58)); c.name = Kit.Txt(r, "", 27, Kit.Paper, Kit.TL, new Vector2(22, -3), new Vector2(240, 34), TextAnchor.MiddleLeft, true, true); c.name.supportRichText = false; c.back = Kit.Img(r, null, new Color(1, 1, 1, .16f), Kit.TL, new Vector2(22, -40), new Vector2(232, 9)); c.fill = Kit.Img(c.back.transform, null, Color.white, Kit.LC, Vector2.zero, new Vector2(232, 9)); crew.Add(c); }
                var q = crew[n++]; q.r.gameObject.SetActive(true); var col = Net.SeatColor(v.owner); float hp = v.Alive ? Mathf.Clamp01(v.health / v.maxHealth) : 0; q.chip.color = v.Alive ? col : Kit.Red; q.name.text = v.Alive ? v.driver : v.driver + "  WRECKED"; q.name.color = v.Alive ? Color.Lerp(col, Color.white, .25f) : Kit.Red; q.fill.color = hp < .3f ? Kit.Red : col; W(q.fill, 232 * hp);
            }
            for (int i = n; i < crew.Count; i++) crew[i].r.gameObject.SetActive(false);
        }
    }
}
