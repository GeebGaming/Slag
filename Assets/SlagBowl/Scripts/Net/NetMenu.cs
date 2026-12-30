using System;
using System.Collections.Generic;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using UnityEngine;
using UnityEngine.UI;

namespace SlagBowl
{
    /// <summary>Runs something a few times a second for as long as a page is up.</summary>
    public class PageTick : MonoBehaviour { public Action act; float t; void Update() { if ((t -= Time.unscaledDeltaTime) > 0) return; t = .2f; act(); } }

    /// <summary>The online pages: host or join, the lobby, and the buttons under the results.</summary>
    public partial class Menu
    {
        /// <summary>One kind of online game. rule is its place in the list, and what GameManager.onlineRule and the lobby message carry.</summary>
        public class OnlineMode { public string name, text, part; public bool run; /* a road with bosses instead of one fight */ }
        /// <summary>Everything the host can pick. A new mode goes at the end; how it starts is decided in GameManager.HostOnline.</summary>
        public static readonly OnlineMode[] OnlineModes =
        {
            new OnlineMode { name = "FREE FOR ALL", part = "gatling", text = "Everybody against everybody, friends too. Get wrecked, change your car, come back. The host sets lives, score and guns." },
            new OnlineMode { name = "TWO TEAMS", part = "plate", text = "Players are split over two teams, rivals fill the empty places, and every wreck counts for your side." },
            new OnlineMode { name = "US AGAINST THEM", part = "ram", text = "All the players on one team against a gang of rivals, with the same match settings." },
            new OnlineMode { name = "CO-OP RUN", part = "skull", run = true, text = "The whole road together, each with your own car and upgrades. Three bosses, then the mech." },
            new OnlineMode { name = "SAME CAR", part = "drone", run = true, text = "The whole road in one car. The host drives, friends fire the roof gun and the two side guns." },
            new OnlineMode { name = "FRIENDS ARE THE GANG", part = "flail", run = true, text = "One of you is the hero, the rest are the gang and its traps. Wreck the hero and you take over. Beat the mech as the hero to win." },
        };
        readonly Text[] nameT = new Text[Net.MaxPlayers]; readonly Image[] nameBar = new Image[Net.MaxPlayers]; string joinTo, joinWhy;

        /// <summary>why: what went wrong, when that is what brings you here.</summary>
        public void OnlinePage(string why = null)
        {
            if (Net.On && Net.I.Joined) Lobby(); else Door(why);
        }
        void LeaveOnline() { Net.Leave(); Main(); }

        InputField Field(string label, float y, string text, string hint, int most, Action<string> set)
        {
            Kit.Txt(page, label, 34, Kit.Paper, Kit.TL, new Vector2(114, y), new Vector2(260, 70), TextAnchor.MiddleLeft, false, true); var g = Steel.Glass(page, Kit.TL, new Vector2(390, y), new Vector2(560, 70)); g.raycastTarget = true; g.name = label;
            var t = Kit.Txt(g.transform, "", 34, Kit.Paper, Kit.CC, Vector2.zero, new Vector2(510, 56), TextAnchor.MiddleLeft); t.supportRichText = false; var h = Kit.Txt(g.transform, hint, 30, Steel.Dust, Kit.CC, Vector2.zero, new Vector2(510, 56), TextAnchor.MiddleLeft);
            var f = g.gameObject.AddComponent<InputField>(); f.textComponent = t; f.placeholder = h; f.characterLimit = most; f.text = text; f.customCaretColor = true; f.caretColor = Kit.Gold; f.caretWidth = 3; f.selectionColor = new Color(1, .62f, .2f, .4f); f.targetGraphic = g; f.onValueChanged.AddListener(s => set(s)); return f;
        }

        /// <summary>Not connected yet: your name, host, or join.</summary>
        void Door(string why)
        {
            bool wait = Net.On; New(LeaveOnline); showroom = true; Header("ONLINE", "Up to four players, each at their own PC."); if (why != null) joinWhy = why; if (joinTo == null) joinTo = PlayerPrefs.GetString("netjoin", "");
            Field("Your name", -270, Net.MyName, "NAME", 16, s => Net.MyName = s); var host = Steel.Btn(page, "HOST A GAME", Kit.TL, new Vector2(390, -370), new Vector2(560, 78), () => { joinWhy = null; Net.Host(DirectLink.Host(Net.Port)); if (Net.I.status != "") { string s = Net.I.status; Net.Leave(); OnlinePage(s); } else OnlinePage(); }, true, 38);
            Field("Friend's address", -510, joinTo, "like 192.168.1.20", 40, s => joinTo = s.Trim()); var join = Steel.Btn(page, wait ? "CONNECTING..." : "JOIN", Kit.TL, new Vector2(390, -610), new Vector2(560, 78), Knock, false, 38); if (wait) join.interactable = host.interactable = false;
            var note = Kit.Txt(page, joinWhy ?? "", 30, Kit.Red, Kit.TL, new Vector2(114, -716), new Vector2(840, 80), TextAnchor.UpperLeft); note.horizontalOverflow = HorizontalWrapMode.Wrap; Steel.Btn(page, "BACK", Kit.TL, new Vector2(110, -820), new Vector2(260, 78), LeaveOnline); Focus(wait ? first ? first : host : host);
            page.gameObject.AddComponent<PageTick>().act = () => { if (Net.On && Net.I.Joined) OnlinePage(); };
        }
        void Knock()
        {
            joinWhy = null; string ip = joinTo ?? ""; ushort port = Net.Port; int c = ip.LastIndexOf(':'); if (c > 0 && ip.IndexOf(':') == c) { if (!ushort.TryParse(ip.Substring(c + 1), out port)) { OnlinePage("That is not an address."); return; } ip = ip.Substring(0, c); }
            var l = DirectLink.Join(ip, port); if (l.Failed != null) { string s = l.Failed; l.Close(); OnlinePage(s); return; } PlayerPrefs.SetString("netjoin", joinTo); Net.Join(l); OnlinePage();
        }

        /// <summary>Connected: who is here, your car, and what will be played. The host changes it, everyone can read it.</summary>
        void Lobby()
        {
            joinWhy = null; bool host = Net.Hosting; New(LeaveOnline); showroom = true; Header("ONLINE", host ? "You are the host. Start when everybody is here." : "The host picks the game and starts it."); int Wrap(int v, int n) { return (v % n + n) % n; } void Tell(Action a) { a(); Net.I.SendLobby(); }
            float w = page.rect.width; for (int i = 0; i < Net.MaxPlayers; i++) { float y = -200 - i * 54; nameBar[i] = Kit.Img(page, null, Color.white, Kit.TL, new Vector2(110, y), new Vector2(840, 50)); nameChip[i] = Kit.Img(page, null, Color.white, Kit.TL, new Vector2(110, y), new Vector2(12, 50)); nameT[i] = Kit.Txt(page, "", 30, Kit.Paper, Kit.TL, new Vector2(142, y), new Vector2(796, 50), TextAnchor.MiddleLeft, true); }
            var ride = Steel.Strip(page, "CUSTOMIZE", "YOUR CAR", "CUSTOMIZE", Kit.TL, new Vector2(114, -432), new Vector2(832, 64), CarSelect, 1, false, 34); float at = -512; Button f = ride;
            if (host)
            {
                var m = OnlineModes[G.onlineRule]; Steel.Strip(page, "GAME MODE", "GAME", m.name, Kit.TL, new Vector2(114, at), new Vector2(832, 64), ModePage, 2, false, 34); at -= 80; void Row(string l, Func<string> val, Action<int> step) { Option(at, l, val, step, 56); at -= 64; }
                if (m.run) { Row("Difficulty", () => Net.GritName[G.onlineGrit], s => Tell(() => { G.onlineGrit = Wrap(G.onlineGrit + s, 3); PlayerPrefs.SetInt("netgrit", G.onlineGrit); })); if (GameManager.MaxHeat > 0) Row("Heat", () => Mathf.Min(G.heat, GameManager.MaxHeat).ToString(), s => Tell(() => G.heat = Wrap(G.heat + s, GameManager.MaxHeat + 1))); }
                else { Steel.Strip(page, "MATCH SETTINGS", "MATCH SETTINGS", G.netRules.Short, Kit.TL, new Vector2(114, at), new Vector2(832, 64), MatchPage, 0, false, 34); at -= 80; Row("Arena", () => Arena.Names[G.matchArena], s => Tell(() => G.matchArena = Wrap(G.matchArena + s, Arena.ValeFound ? 5 : 4))); Row("Computer cars", () => G.netRules.Say(NetRules.Cars), s => Tell(() => G.netRules.Step(NetRules.Cars, s))); }
                f = Steel.Btn(page, "START", Kit.TL, new Vector2(110, -846), new Vector2(402, 78), G.HostOnline, true, 38); Steel.Btn(page, "LEAVE", Kit.TL, new Vector2(524, -846), new Vector2(200, 78), LeaveOnline); float gw = Mathf.Min(860, w - 1010 - 40);
                if (gw > 380) { var a = Steel.Glass(page, Kit.TL, new Vector2(w - gw - 40, -838), new Vector2(gw, 150)); var say = Kit.Txt(a.transform, "Friends at home join with  <color=#FFAE39>" + Address() + "</color>\nOver the internet they need your internet address, and your router has to send port " + Net.Port + " (UDP) to this PC.", 25, Kit.Paper, Kit.CC, Vector2.zero, new Vector2(gw - 48, 134), TextAnchor.MiddleLeft); say.resizeTextForBestFit = true; say.resizeTextMinSize = 15; say.resizeTextMaxSize = 25; }
            }
            else { Steel.Btn(page, "LEAVE", Kit.TL, new Vector2(110, -846), new Vector2(260, 78), LeaveOnline); }

            // what is played hangs on the right, with what it means written on it, for the host and the guests alike
            float k = Mathf.Clamp((w - 1000) / 900, .62f, 1); int shown = Net.I.host_ ? G.onlineRule : Net.I.rule; var side = Kit.Rect(page, "Side", Kit.TR, new Vector2(-30 - 430 * k, -BeamH), new Vector2(10, 10)); side.pivot = Kit.TL; side.localScale = new Vector3(k, k, 1); var sign = ModeSign(side, shown, new Vector2(215, 0), host ? (Action)ModePage : null); if (Fresh) sign.Drop(.05f);
            var rules = Kit.Txt(page, "", 32, Kit.Paper, Kit.TL, new Vector2(114, -530), new Vector2(840, 270), TextAnchor.UpperLeft); rules.horizontalOverflow = HorizontalWrapMode.Wrap; rules.resizeTextForBestFit = true; rules.resizeTextMinSize = 20; rules.resizeTextMaxSize = 32; Focus(f);
            void Say()
            {
                if (!Net.On) return; var N = Net.I; if (!host && N.rule != shown) { Again(Lobby, null); return; }
                for (int i = 0; i < Net.MaxPlayers; i++)
                {
                    var p = i < N.players.Count ? N.players[i] : null; bool me = p != null && p.slot == Net.Me; nameBar[i].color = me ? new Color(.976f, .675f, .075f, .26f) : new Color(1, 1, 1, i % 2 == 0 ? .08f : .04f); nameChip[i].color = p == null ? Color.clear : Net.SeatColor(p.slot); nameT[i].color = p != null ? Color.Lerp(Net.SeatColor(p.slot), Color.white, .3f) : Steel.Dust;
                    nameT[i].text = p == null ? "OPEN SEAT" : p.name + "   <color=#BDB4A4>" + GameTuning.I.vehicles[p.car].name + ", " + GameTuning.I.weapons[p.gun].name + (p.slot == 0 ? "   HOST" : "") + (me ? "   YOU" : "") + "</color>";
                }
                if (!host) rules.text = (OnlineModes[N.rule].run ? "Difficulty: " + Net.GritName[N.grit] + (N.roadHeat > 0 ? ", heat " + N.roadHeat : "") : Arena.Names[N.arena] + ". " + N.set.Long + " Computer cars: " + N.set.Say(NetRules.Cars).ToLower() + ", " + GameManager.Skill[N.skill].ToLower() + ".") + "\n<color=#BDB4A4>Waiting for the host to start. Ping " + Mathf.RoundToInt(N.rtt * 1000) + " ms</color>";
            }
            Say(); page.gameObject.AddComponent<PageTick>().act = Say;
        }
        readonly Image[] nameChip = new Image[Net.MaxPlayers];

        /// <summary>A mode on its chain: a part, its name, and what it is.</summary>
        Hang ModeSign(Transform p, int i, Vector2 hook, Action act)
        {
            var m = OnlineModes[i]; var h = Thing(p, m.name, i + 2, hook, new Vector2(400, 610), m.part, 250, new Vector2(0, -126), "menu_tag" + new[] { 0, 1, 3, 2 }[i % 4], new Vector2(430, 330), new Vector2(0, -396), act);
            Steel.Paint(h.panel, m.name, 42, Kit.Gold, Kit.CC, new Vector2(0, 70), new Vector2(320, 48)); Steel.Para(h.panel, m.text, 30, 17, District.Rgb(0xE9E2D4), Kit.CC, new Vector2(0, -30), new Vector2(338, 150), TextAnchor.MiddleCenter); return h;
        }
        /// <summary>Host only: every kind of game side by side, each with what it is.</summary>
        void ModePage()
        {
            New(Lobby); Deck.Fade(page, true, .75f, Vector2.zero, new Vector2(1, .5f)); var body = Body(ModePage); float w = view.x; int n = OnlineModes.Length; bool two = w / n < 330; int cols = two ? (n + 1) / 2 : n; float step = Mathf.Min(470, (w - 40) / cols), k = Mathf.Min(step / 450, (view.y - BeamH - 60) / (two ? 1250 : 700)); k = Mathf.Min(k, 1.15f); if (two) step = Mathf.Min(step, 450 * k + 60);
            var row = Kit.Rect(body, "Modes", Kit.TL, new Vector2((w - step * cols) / 2, -BeamH), new Vector2(10, 10)); row.localScale = new Vector3(k, k, 1); Button now = null;
            for (int i = 0; i < n; i++)
            {
                int q = i; var h = ModeSign(row, i, new Vector2((i % cols + .5f) * step / k, -(two && i >= cols ? 610 : 0) - (i % cols % 2 == 0 ? 0 : 34)), () => { G.onlineRule = q; PlayerPrefs.SetInt("netrule", q); Net.I.SendLobby(); Lobby(); }); if (Fresh) h.Drop(.03f + i * .07f); if (two && i >= cols) h.transform.SetAsFirstSibling(); /* the lower chains pass behind the upper signs */ var b = h.GetComponent<Button>();
                if (q == G.onlineRule) { now = b; Steel.Paint(h.panel, "PICKED NOW", 24, Kit.Paper, Kit.CC, new Vector2(0, -120), new Vector2(300, 30)); }
            }
            Beam(body, "PICK A GAME", "Everyone in the lobby sees your choice", 520); BeamEnd(body, Lobby, false); Focus(now);
        }
        /// <summary>The garage opened from the lobby: back to the others, with the car they now see.</summary>
        void FromGarage() { G.KeepOwn(); G.ShowCar(); if (Net.On) OnlinePage(); else Main(); }
        /// <summary>This PC's address on the home network.</summary>
        static string Address()
        {
            try { foreach (var n in NetworkInterface.GetAllNetworkInterfaces()) { if (n.OperationalStatus != OperationalStatus.Up || n.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue; var p = n.GetIPProperties(); bool way = false; foreach (var g in p.GatewayAddresses) way |= g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(System.Net.IPAddress.Any); if (!way) continue; foreach (var a in p.UnicastAddresses) if (a.Address.AddressFamily == AddressFamily.InterNetwork) return a.Address.ToString(); } } catch (Exception e) { Debug.LogWarning("No address: " + e.Message); } return "this PC's network address";
        }
        void OnlineButtons()
        {
            back = G.OnlineLobby; if (Net.Hosting) { Focus(Steel.Btn(page, "REMATCH", Kit.TL, new Vector2(110, -790), new Vector2(360, 78), G.HostOnline, true)); Steel.Btn(page, "LOBBY", Kit.TL, new Vector2(486, -790), new Vector2(360, 78), G.OnlineLobby); } else { Focus(Steel.Btn(page, "LOBBY", Kit.TL, new Vector2(110, -790), new Vector2(360, 78), G.OnlineLobby, true)); Kit.Txt(page, "The host can start a rematch.", 30, Steel.Dust, Kit.TL, new Vector2(500, -790), new Vector2(500, 78), TextAnchor.MiddleLeft); }
            Steel.Btn(page, "LEAVE", Kit.TL, new Vector2(Net.Hosting ? 862 : 1010, -790), new Vector2(360, 78), G.ShowMenu);
        }
    }
}
