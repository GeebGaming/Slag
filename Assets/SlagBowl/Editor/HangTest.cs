using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace SlagBowl.EditorTools
{
    /// <summary>Plays the hanging menus for real: virtual keys, mouse and pad press things and the result is checked. Needs Play mode. It changes the run in progress, so use a copy of the project, never the player's own.
    /// Go w,h[,film]: every check at that screen size; film also writes each frame to DevBridge/film.</summary>
    public static class HangTest
    {
        public static string Open() { EditorSceneManager.OpenScene(EditorBuildSettings.scenes[0].path); return EditorSceneManager.GetActiveScene().name; }
        public static string Go(string a)
        {
            if (!Application.isPlaying) return "not playing"; if (Application.productName != "Slag Menu Test") return "only in the test copy"; var s = a.Split(','); var r = new GameObject("Hang test").AddComponent<HangRunner>(); r.w = int.Parse(s[0]); r.h = int.Parse(s[1]); r.film = s.Length > 2 && s[2] == "film"; r.tag = s[0] + "x" + s[1]; return "running";
        }
    }
    public class HangRunner : MonoBehaviour
    {
        public int w, h; public bool film; public string tag; readonly System.Text.StringBuilder log = new System.Text.StringBuilder(); int bad, shot; RenderTexture rt; Camera ui; Texture2D t; Gamepad pad; Mouse mouse; Keyboard kb; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        void Ok(string what, bool good) { log.AppendLine((good ? "ok    " : "FAIL  ") + what); if (!good) bad++; }
        static T Get<T>(string f) { return (T)typeof(Menu).GetField(f, F).GetValue(Menu.I); }
        static string On { get { var o = EventSystem.current.currentSelectedGameObject; return o ? o.name : "nothing"; } }
        IEnumerator Start()
        {
            Application.logMessageReceived += Seen; InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; kb = InputSystem.AddDevice<Keyboard>(); mouse = InputSystem.AddDevice<Mouse>(); pad = InputSystem.AddDevice<Gamepad>();
            var it = Body(); while (true) { bool more; try { more = it.MoveNext(); } catch (System.Exception e) { Ok("no exception: " + e, false); more = false; } if (!more) break; yield return it.Current; }
            Application.logMessageReceived -= Seen; foreach (InputDevice d in new InputDevice[] { kb, mouse, pad }) InputSystem.RemoveDevice(d); File.WriteAllText("DevBridge/hang_" + tag + ".txt", (bad == 0 ? "ALL PASSED" : bad + " FAILED") + "\n" + log); Debug.Log("HANGTEST done " + tag + " " + bad); Destroy(gameObject);
        }
        void Seen(string m, string s, LogType k) { if (k == LogType.Exception || k == LogType.Error) { bad++; log.AppendLine("LOGGED " + m + "\n" + s); } }
        IEnumerator Wait(float sec) { float e = 0; while (e < sec) { yield return null; e += film ? 1 / 30f : Mathf.Min(.05f, Time.unscaledDeltaTime); if (film) { Shoot("film/f" + (shot++).ToString("0000")); while (Time.realtimeSinceStartupAsDouble < next) System.Threading.Thread.Sleep(1); next = Time.realtimeSinceStartupAsDouble + 1 / 30.0; } } }
        void Shoot(string n)
        {
            foreach (var q in Menu.I.canvas.GetComponentsInChildren<Transform>(true)) q.gameObject.layer = 5; var cam = GameManager.I.cam.cam; cam.targetTexture = rt; ui.Render(); RenderTexture.active = both; t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = null; File.WriteAllBytes("DevBridge/" + n + ".jpg", t.EncodeToJPG(92));
        }
        RenderTexture both; double next;
        IEnumerator Key(Key k) { var st = new KeyboardState(); st.Set(k, true); InputSystem.QueueStateEvent(kb, st); yield return Wait(.1f); InputSystem.QueueStateEvent(kb, new KeyboardState()); yield return Wait(.1f); }
        IEnumerator Pad(GamepadButton b) { InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(b)); yield return Wait(.1f); InputSystem.QueueStateEvent(pad, new GamepadState()); yield return Wait(.1f); }
        Vector2 At(string n, float dy) { foreach (var b in Menu.I.canvas.GetComponentsInChildren<Button>()) if (b.name == n) { var r = (RectTransform)b.transform; return RectTransformUtility.WorldToScreenPoint(ui, r.TransformPoint(r.rect.center + new Vector2(0, dy))); } return -Vector2.one; }
        IEnumerator Point(string n, float dy, bool click) { var p = At(n, dy); InputSystem.QueueStateEvent(mouse, new MouseState { position = p, delta = Vector2.one }); yield return Wait(.12f); if (!click) yield break; InputSystem.QueueStateEvent(mouse, new MouseState { position = p }.WithButton(MouseButton.Left)); yield return Wait(.08f); InputSystem.QueueStateEvent(mouse, new MouseState { position = p }); yield return Wait(.08f); }
        void Fresh(int scrap) { var G = GameManager.I; G.run = new RunState { seed = 4242, scrap = scrap, hp = .68f, row = 2, col = 2, fights = 3 }; G.run.weapons[0] = 2; G.run.weapons[2] = 1; G.run.ups.AddRange(new[] { "hot", "hot", "shock", "plate", "drone", "oil", "oil" }); G.map = G.run.Map(); for (int c = 0; c < 5; c++) if (G.map[2, c] != null) { G.run.col = c; break; } G.run.path.AddRange(new[] { 2, 2, G.run.col }); G.node = new MapNode { type = NodeType.Fight }; G.phase = GameManager.Phase.Choice; }
        IEnumerator Body()
        {
            var G = GameManager.I; int Left() { int n = 0; foreach (var x in Resources.FindObjectsOfTypeAll<RenderTexture>()) if (x.name.StartsWith("Part ")) n++; return n; } int old = Left(); yield return null; rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); both = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; t = new Texture2D(w, h, TextureFormat.RGB24, false); Directory.CreateDirectory("DevBridge/film"); if (film) Time.captureDeltaTime = 1 / 30f;
            ui = new GameObject("Shot UI camera").AddComponent<Camera>(); ui.cullingMask = 1 << 5; ui.clearFlags = CameraClearFlags.SolidColor; ui.backgroundColor = Color.black; ui.nearClipPlane = .1f; ui.farClipPlane = 5; ui.targetTexture = both; ui.enabled = false; var c = Menu.I.canvas; c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = ui; c.planeDistance = 1; G.cam.cam.targetTexture = rt; var world = Kit.Fill(c.transform, "Shot world").gameObject.AddComponent<RawImage>(); world.texture = rt; world.raycastTarget = false; world.transform.SetAsFirstSibling(); yield return null; yield return null;

            bool Clear() { foreach (var h in Menu.I.canvas.GetComponentsInChildren<Hang>()) if (h.call && h.call.color.a > .1f) { var a = Box(h.call.rectTransform); foreach (var q in Menu.I.canvas.GetComponentsInChildren<RectTransform>()) if (q.name == "Dial" && Box(q).Overlaps(a)) return false; } return true; }
            Rect Box(RectTransform r) { var k = new Vector3[4]; r.GetWorldCorners(k); Vector2 lo = Vector2.one * 1e9f, hi = -lo; var x = r.GetComponent<Text>(); foreach (var v in k) { Vector2 q = c.transform.InverseTransformPoint(v); lo = Vector2.Min(lo, q); hi = Vector2.Max(hi, q); } float in_ = x ? Mathf.Max(0, (hi.x - lo.x - x.preferredWidth) / 2) : 10; return Rect.MinMaxRect(lo.x + in_, lo.y + 10, hi.x - in_, hi.y - 10); }
            // the upgrade pick, by keyboard
            Fresh(145); if (film) for (int sd = 1; sd < 9000; sd++) { G.run.seed = sd; var of = G.run.Offers(3, 100, .2f, false); if (of.Count == 3 && of[0].up != null && of[0].up.id == "trail" && of[1].up != null && of[2].up == null) break; } Menu.I.Reward("FIGHT WON", "Field repair: +8% armor. Now bolt on one upgrade.", .2f); yield return Wait(2.6f); Ok("pick opens on the middle part: " + On, On == "CARD1"); Ok("layout: " + MenuShot.Check().Replace("\n", " "), MenuShot.Check().Contains("layout clean")); Shoot("pick_" + tag);
            yield return Key(UnityEngine.InputSystem.Key.RightArrow); Ok("right arrow: " + On, On == "CARD2"); yield return Wait(.7f); yield return Key(UnityEngine.InputSystem.Key.LeftArrow); yield return Key(UnityEngine.InputSystem.Key.LeftArrow); Ok("left twice: " + On, On == "CARD0"); yield return Wait(.9f); Ok("its label is clear of the dials", Clear()); int had = G.run.ups.Count + G.run.weapons[0] + G.run.weapons[1] + G.run.WeaponCount * 100, scrap = G.run.scrap; int Kitted() { int n = G.run.ups.Count; foreach (int x in G.run.weapons) n += x; return n; } int before = Kitted();
            yield return Key(UnityEngine.InputSystem.Key.Enter); yield return Key(UnityEngine.InputSystem.Key.Enter); /* pressed twice: must count once */ Ok("one part bolted on: " + before + " to " + Kitted(), Kitted() == before + 1); yield return Wait(.12f); if (!film) Shoot("break_" + tag); yield return Wait(.16f); float far = 0; foreach (var x in Menu.I.canvas.GetComponentsInChildren<Hang>()) if (x.name != "CARD0") far = Mathf.Max(far, x.swing.anchoredPosition.y); Ok("the crane takes the others away: " + far.ToString("0"), far > 60); yield return Wait(film ? .5f : 1f); Ok("then the map opens: " + G.phase, G.phase == GameManager.Phase.Map); yield return Wait(film ? .3f : .1f);

            // reroll and skip, by mouse
            Fresh(145); G.phase = GameManager.Phase.Choice; Menu.I.Reward("FIGHT WON", "Field repair: +8% armor. Now bolt on one upgrade.", .2f); if (!film) { yield return Wait(1.6f); yield return Point("CARD2", 180, false); Ok("mouse over the hanging part itself: " + On, On == "CARD2"); yield return Point("CARD0", -140, false); Ok("mouse over the panel: " + On, On == "CARD0"); yield return Point("REROLL", 0, true); Ok("reroll takes 15: " + G.run.scrap + ", rerolls " + G.run.rerolls, G.run.scrap == 130 && G.run.rerolls == 1); yield return Wait(1.4f); before = Kitted(); yield return Point("SKIP", 0, true); yield return Wait(.2f); Ok("skip pays 20 and fits nothing: " + G.run.scrap, G.run.scrap == 150 && Kitted() == before && G.phase == GameManager.Phase.Map); }

            // the shop, by controller
            InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(w / 2f, h - 4) }); yield return Wait(.1f);
            Fresh(400); Menu.I.Shop(); yield return Wait(2.4f); Ok("shop opens on the first part, with the mouse resting in the way: " + On, On == "CARD0"); Ok("layout: " + MenuShot.Check().Replace("\n", " "), MenuShot.Check().Contains("layout clean")); Shoot("shop_" + tag); Ok("prices are clear of the dials", Clear()); while (On != "CARD0" && shot < 9999 && On.StartsWith("CARD")) { string was = On; yield return Pad(GamepadButton.DpadLeft); if (On == was) break; }
            yield return Pad(GamepadButton.DpadRight); Ok("pad right: " + On, On == "CARD1"); yield return Wait(.7f); var stock = Get<List<Offer>>("stock"); before = Kitted(); scrap = G.run.scrap; yield return Pad(GamepadButton.South); yield return Wait(1.3f); Ok("bought for " + stock[1].price + ": " + scrap + " to " + G.run.scrap, G.run.scrap == scrap - stock[1].price && Kitted() == before + 1); Ok("its hook is empty", At("CARD1", 0).x < 0 && Menu.I.canvas.GetComponentsInChildren<Hang>().Length == 4); Ok("something is selected: " + On, On != "nothing"); Ok("layout: " + MenuShot.Check().Replace("\n", " "), MenuShot.Check().Contains("layout clean")); Shoot("bought_" + tag); yield return Wait(film ? .8f : .1f);
            if (film) yield break; var sel = On; float hp = G.run.hp; yield return Point("REPAIR 35%", 0, true); yield return Wait(.3f); Ok("repair: " + hp.ToString("0.00") + " to " + G.run.hp.ToString("0.00"), G.run.hp > hp + .3f); foreach (var b in Menu.I.canvas.GetComponentsInChildren<Button>()) if (b.name == "DRIVE ON") EventSystem.current.SetSelectedGameObject(b.gameObject); yield return Pad(GamepadButton.South); yield return Wait(.2f); Ok("drive on: " + G.phase, G.phase == GameManager.Phase.Map);

            // a prize, a poor man's shop, and leftovers
            Fresh(20); Menu.I.Shop(); yield return Wait(2.2f); Ok("too poor: starts on " + On, !On.StartsWith("CARD")); Shoot("poor_" + tag); Fresh(145); G.run.Take(new Offer { up = Upgrade.Get("predator") }); before = Kitted(); Menu.I.Prize("RANGE CLEARED", "Every target down.", new Offer { up = Upgrade.Get("predator") }); yield return Wait(1.6f); Shoot("prize_" + tag); yield return Key(UnityEngine.InputSystem.Key.Enter); yield return Wait(1.4f); Ok("prize counts once and drives on: " + G.phase, Kitted() == before && G.phase == GameManager.Phase.Map); Shoot("map_" + tag);
            int live = Left() - old; Ok("part pictures left in memory on the map: " + live + ", guns on the strip: " + G.run.WeaponCount, live <= G.run.WeaponCount);
            c.renderMode = RenderMode.ScreenSpaceOverlay; Destroy(world.gameObject); G.cam.cam.targetTexture = null; Destroy(ui.gameObject);
        }
        void OnDestroy() { Time.captureDeltaTime = 0; }
    }
}
