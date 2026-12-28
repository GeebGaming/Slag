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
        static readonly string[] OnlineRule = { "FREE FOR ALL", "TWO TEAMS", "US AGAINST THEM", "CO-OP RUN" }; static readonly string[] RuleText = { "Everybody against everybody. Last one rolling wins.", "Two teams, players and rivals mixed.", "All players on one team against the rivals.", "The whole run together, everybody in their own car. Three bosses, then the mech." };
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

        /// <summary>Connected: who is here, your car, and for the host the rules of the fight.</summary>
        void Lobby()
        {
            joinWhy = null; bool host = Net.Hosting; New(LeaveOnline); showroom = true; Header("ONLINE", host ? "You are the host. Start when everybody is here." : "The host picks the fight and starts it."); int Wrap(int v, int n) { return (v % n + n) % n; } void Tell(Action a) { a(); Net.I.SendLobby(); }
            for (int i = 0; i < Net.MaxPlayers; i++) { float y = -216 - i * 58; nameBar[i] = Kit.Img(page, null, Color.white, Kit.TL, new Vector2(110, y), new Vector2(860, 54)); nameT[i] = Kit.Txt(page, "", 32, Kit.Paper, Kit.TL, new Vector2(132, y), new Vector2(820, 54), TextAnchor.MiddleLeft, true); }
            var f = Option(-466, "Your car", () => GameTuning.I.vehicles[G.car].name, s => { do G.car = Wrap(G.car + s, GameTuning.I.vehicles.Length); while (!GameManager.Unlocked(G.car)); G.paint = PlayerPrefs.GetInt("paint" + G.car, GameTuning.StartPaint(G.car)); G.ShowCar(); Net.I.Changed(); }, 62); Text rules = null;
            if (host) { Option(-538, "Game", () => OnlineRule[G.onlineRule], s => { bool was = G.onlineRule == 3; Tell(() => G.onlineRule = Wrap(G.onlineRule + s, 4)); if (was || G.onlineRule == 3) Lobby(); }, 62); if (G.onlineRule == 3) { Option(-610, "Heat", () => Mathf.Min(G.heat, GameManager.MaxHeat).ToString(), s => Tell(() => G.heat = Wrap(G.heat + s, GameManager.MaxHeat + 1)), 62); var say = Kit.Txt(page, RuleText[3], 32, Kit.Paper, Kit.TL, new Vector2(114, -690), new Vector2(850, 120), TextAnchor.UpperLeft); say.horizontalOverflow = HorizontalWrapMode.Wrap; } else { Option(-610, "Arena", () => Arena.Names[G.matchArena], s => Tell(() => G.matchArena = Wrap(G.matchArena + s, Arena.ValeFound ? 5 : 4)), 62); Option(-682, "Cars", () => G.matchCars.ToString(), s => Tell(() => G.matchCars = 4 + Wrap((G.matchCars - 4) / 2 + s, 3) * 2), 62); Option(-754, "Rivals", () => GameManager.Skill[G.matchSkill], s => Tell(() => G.matchSkill = Wrap(G.matchSkill + s, 3)), 62); } }
            else rules = Kit.Txt(page, "", 34, Kit.Paper, Kit.TL, new Vector2(114, -556), new Vector2(850, 240), TextAnchor.UpperLeft);
            if (host) { var go = Steel.Btn(page, "START", Kit.TL, new Vector2(110, -846), new Vector2(402, 78), G.HostOnline, true, 38); Steel.Btn(page, "LEAVE", Kit.TL, new Vector2(524, -846), new Vector2(200, 78), LeaveOnline); var a = Steel.Glass(page, Kit.TL, new Vector2(1010, -846), new Vector2(860, 128)); Kit.Txt(a.transform, "Friends at home join with  <color=#FFAE39>" + Address() + "</color>\nOver the internet they need your internet address, and your router has to send port " + Net.Port + " (UDP) to this PC.", 25, Kit.Paper, Kit.CC, Vector2.zero, new Vector2(812, 112), TextAnchor.MiddleLeft); Focus(go); }
            else { Steel.Btn(page, "LEAVE", Kit.TL, new Vector2(110, -846), new Vector2(260, 78), LeaveOnline); Focus(f); }
            void Say()
            {
                if (!Net.On) return; var N = Net.I; for (int i = 0; i < Net.MaxPlayers; i++) { var p = i < N.players.Count ? N.players[i] : null; bool me = p != null && p.slot == Net.Me; nameBar[i].color = me ? new Color(.976f, .675f, .075f, .28f) : new Color(1, 1, 1, i % 2 == 0 ? .08f : .04f); nameT[i].color = p != null ? Kit.Paper : Steel.Dust; nameT[i].text = p == null ? "OPEN SEAT" : p.name + "   <color=#BDB4A4>" + GameTuning.I.vehicles[p.car].name + (p.slot == 0 ? "   HOST" : "") + (me ? "   YOU" : "") + "</color>"; }
                if (rules) rules.text = "<color=#FFAE39>" + OnlineRule[N.rule] + "</color>\n" + RuleText[N.rule] + "\n" + (N.rule == 3 ? N.roadHeat > 0 ? "Heat " + N.roadHeat : "" : Arena.Names[N.arena] + ", " + N.carCount + " cars, " + GameManager.Skill[N.skill] + " rivals") + "\n<color=#BDB4A4>Waiting for the host to start. Ping " + Mathf.RoundToInt(N.rtt * 1000) + " ms</color>";
            }
            Say(); page.gameObject.AddComponent<PageTick>().act = Say;
        }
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
