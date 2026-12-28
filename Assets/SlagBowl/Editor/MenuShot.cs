using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SlagBowl.EditorTools
{
    /// <summary>Photographs the running menu at any screen size, during Play mode. Dev bridge: call SlagBowl.EditorTools.MenuShot.Take file.jpg,1920,1080
    /// The page is laid out for that size first, as a real screen of that shape would do it, and drawn after the world's bloom and blur like the real overlay.</summary>
    public static class MenuShot
    {
        public static string Take(string a)
        {
            if (!Application.isPlaying) return "not playing"; var s = a.Split(','); int w = int.Parse(s[1]), h = int.Parse(s[2]), left = s.Length > 3 ? int.Parse(s[3]) : 40; var cam = GameManager.I.cam.cam; var c = Menu.I.canvas; var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); cam.targetTexture = rt;
            var both = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); var ui = new GameObject("Shot UI camera").AddComponent<Camera>(); ui.cullingMask = 1 << 5; ui.clearFlags = CameraClearFlags.SolidColor; ui.backgroundColor = Color.black; ui.nearClipPlane = .1f; ui.farClipPlane = 5; ui.targetTexture = both; c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = ui; c.planeDistance = 1;
            var world = Kit.Fill(c.transform, "Shot world").gameObject.AddComponent<UnityEngine.UI.RawImage>(); world.texture = rt; world.raycastTarget = false; world.transform.SetAsFirstSibling();
            void Tick()
            {
                if (Application.isPlaying) foreach (var t0 in c.GetComponentsInChildren<Transform>(true)) t0.gameObject.layer = 5; if (Application.isPlaying && --left > 0) return; EditorApplication.update -= Tick; if (!Application.isPlaying) return;
                RenderTexture.active = both; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = null; File.WriteAllBytes("DevBridge/" + s[0], t.EncodeToJPG(90)); Object.Destroy(t);
                Object.Destroy(world.gameObject); cam.targetTexture = null; c.renderMode = RenderMode.ScreenSpaceOverlay; Object.Destroy(ui.gameObject); rt.Release(); both.Release(); Debug.Log("SHOT " + s[0]);
            }
            EditorApplication.update += Tick; return "taking " + s[0];
        }
        /// <summary>The game window exactly as the player sees it.</summary>
        public static string Real(string file) { ScreenCapture.CaptureScreenshot("DevBridge/" + file); return UnityEngine.Screen.width + "x" + UnityEngine.Screen.height; }
        /// <summary>Menu text that spills out of its box, and buttons that overlap or leave the screen.</summary>
        public static string Check()
        {
            var b = new System.Text.StringBuilder(); var page = Page; var view = Screen(page); var bs = page.GetComponentsInChildren<UnityEngine.UI.Button>();
            for (int i = 0; i < bs.Length; i++) { var r = Screen((RectTransform)bs[i].transform); if (r.xMin < view.xMin || r.xMax > view.xMax || r.yMin < view.yMin || r.yMax > view.yMax) b.AppendLine("off screen: " + bs[i].name); for (int j = i + 1; j < bs.Length; j++) { var q = Screen((RectTransform)bs[j].transform); float ox = Mathf.Min(r.xMax, q.xMax) - Mathf.Max(r.xMin, q.xMin), oy = Mathf.Min(r.yMax, q.yMax) - Mathf.Max(r.yMin, q.yMin); if (ox > 6 && oy > 6) b.AppendLine("overlap: " + bs[i].name + " / " + bs[j].name); } }
            foreach (var t in page.GetComponentsInChildren<UnityEngine.UI.Text>()) { if (t.GetComponentInParent<Ticker>()) continue; var z = t.rectTransform.rect.size; float need = t.cachedTextGeneratorForLayout.GetPreferredHeight(t.text, t.GetGenerationSettings(new Vector2(z.x, 0))) / t.pixelsPerUnit; if (need > z.y * 1.25f && need > t.fontSize * 1.7f || t.horizontalOverflow == HorizontalWrapMode.Overflow && t.preferredWidth > z.x) b.AppendLine("text too big: " + t.text + " needs " + need.ToString("0") + " has " + z.y.ToString("0")); }
            return bs.Length + " buttons, view " + view.size + "\n" + (b.Length == 0 ? "layout clean" : b.ToString());
        }
        static RectTransform Page { get { return (RectTransform)typeof(Menu).GetField("page", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(Menu.I); } }
        static bool Press(string n) { foreach (var b in Page.GetComponentsInChildren<UnityEngine.UI.Button>()) if (b.name == n && b.interactable) { b.onClick.Invoke(); return true; } return false; }
        static bool Shows(string t) { foreach (var x in Page.GetComponentsInChildren<UnityEngine.UI.Text>()) if (x.text.Contains(t)) return true; return false; }
        /// <summary>Presses everything on the main menu and in the garage and checks what happened. Puts chrome, cars, paint, bodies and guns back afterwards.</summary>
        public static string Walk()
        {
            var G = GameManager.I; var b = new System.Text.StringBuilder(); int bad = 0; void Ok(string what, bool good) { if (!good) { bad++; b.AppendLine("FAIL " + what); } else b.Append(what + " ok, "); } var keep = new System.Collections.Generic.Dictionary<string, int?>(); foreach (var k in new[] { "chrome", "maxheat", "lastCar" }) keep[k] = null; for (int i = 0; i < GameTuning.Cars; i++) foreach (var k in new[] { "car", "paint", "kit", "gun" }) keep[k + i] = null; foreach (var k in new System.Collections.Generic.List<string>(keep.Keys)) if (PlayerPrefs.HasKey(k)) keep[k] = PlayerPrefs.GetInt(k); int car0 = G.car;
            try
            {
                Menu.I.Main(); foreach (var p in new[] { ("DEATHMATCH", "DEATHMATCH", "BACK"), ("CO-OP RUN", "CO-OP RUN", ""), ("ARSENAL", "Guns you earn", "BACK"), ("CONTROLS", "Drive / steer", "BACK"), ("SETTINGS", "Master volume", "BACK") }) { Ok(p.Item1, Press(p.Item1) && Shows(p.Item2)); if (p.Item3 != "") Press(p.Item3); else Menu.I.Main(); Ok("back", Shows("Last car rolling wins")); }
                PlayerPrefs.SetInt("maxheat", 5); PlayerPrefs.SetInt("chrome", 500); PlayerPrefs.DeleteKey("car9"); Press("NEW RUN"); Ok("garage opens", Menu.I.garage && Menu.I.showroom);
                for (int i = 0; i < GameTuning.Cars; i++) { Ok("car " + i, Press("CAR" + i) && G.car == i && Shows(GameTuning.I.vehicles[i].name)); var c = Check(); if (!c.Contains("layout clean")) { bad++; b.AppendLine("LAYOUT car " + i + ": " + c); } }
                Press("CAR9"); PlayerPrefs.SetInt("chrome", 10); Press("NEXT CAR"); Press("PREVIOUS CAR"); Ok("too poor", G.car == 9 && !Press("UNLOCK") && Shows("390 more chrome")); Press("BACK"); Ok("locked car not kept", G.car != 9); Press("NEW RUN"); PlayerPrefs.SetInt("chrome", 500); Press("CAR9"); Ok("unlock", Press("UNLOCK") && GameManager.Unlocked(9) && GameManager.Chrome == 100 && System.Array.Exists(Page.GetComponentsInChildren<UnityEngine.UI.Button>(), x => x.name == "START RUN"));
                Press("NEXT CAR"); Press("NEXT CAR"); Ok("wraps round", G.car == 0); Press("PREVIOUS CAR"); Ok("wraps back", G.car == GameTuning.Cars - 1); Press("CAR1"); Press("PAINT4"); Ok("paint", G.paint == 4 && PlayerPrefs.GetInt("paint1") == 4); int kit = GameManager.MyKit(1); Press("BODY"); Ok("body", GameManager.MyKit(1) != kit); int gun = Career.Starter(1); Press("SWAP GUN"); Ok("gun", Career.Starter(1) != gun); G.heat = 0; Press("HEAT+"); Press("HEAT+"); Press("HEAT-"); Ok("heat", G.heat == 1 && Shows("+20% chrome"));
            }
            finally { foreach (var k in keep) if (k.Value.HasValue) PlayerPrefs.SetInt(k.Key, k.Value.Value); else PlayerPrefs.DeleteKey(k.Key); PlayerPrefs.Save(); G.heat = 0; G.car = car0; G.paint = PlayerPrefs.GetInt("paint" + car0, GameTuning.StartPaint(car0)); G.ShowMenu(); }
            return (bad == 0 ? "ALL PASSED: " : bad + " FAILED: ") + b;
        }
        /// <summary>Where the arrow keys or D-pad go from every button on the page.</summary>
        public static string Paths()
        {
            var b = new System.Text.StringBuilder(); var seen = new System.Collections.Generic.HashSet<UnityEngine.UI.Selectable>(); var todo = new System.Collections.Generic.Queue<UnityEngine.UI.Selectable>(); var all = Page.GetComponentsInChildren<UnityEngine.UI.Button>(); string N(UnityEngine.UI.Selectable x) { return x ? x.name : "-"; } todo.Enqueue(UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject.GetComponent<UnityEngine.UI.Selectable>());
            while (todo.Count > 0) { var x = todo.Dequeue(); if (!x || !seen.Add(x)) continue; var l = x.FindSelectableOnLeft(); var r = x.FindSelectableOnRight(); var u = x.FindSelectableOnUp(); var d = x.FindSelectableOnDown(); b.AppendLine(N(x) + ": left " + N(l) + ", right " + N(r) + ", up " + N(u) + ", down " + N(d)); foreach (var q in new[] { l, r, u, d }) todo.Enqueue(q); }
            foreach (var x in all) if (x.interactable && !seen.Contains(x)) b.AppendLine("UNREACHABLE " + x.name); return b.ToString();
        }
        /// <summary>Which car and which button are selected, for keyboard and controller checks.</summary>
        public static string Where() { var s = UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject; return "car " + GameManager.I.car + ", selected " + (s ? s.name : "nothing") + ", garage " + Menu.I.garage + ", chrome " + GameManager.Chrome; }
        /// <summary>Writes a made-up saved run so the CONTINUE button can be photographed. FinaleTest.Keep and Restore look after the real one.</summary>
        public static string FakeRun() { if (!File.Exists("DevBridge/finale_prefs.txt")) return "call FinaleTest.Keep first"; new RunState { seed = 7, car = 7, act = 1, row = 2, hp = .64f, scrap = 60, weapons = new int[GameTuning.Guns] }.Save(); GameManager.I.ShowMenu(); return "ok"; }
        static Rect Screen(RectTransform r) { var c = new Vector3[4]; r.GetWorldCorners(c); var root = Menu.I.canvas.transform; for (int i = 0; i < 4; i++) c[i] = root.InverseTransformPoint(c[i]); return Rect.MinMaxRect(Mathf.Min(c[0].x, c[2].x), Mathf.Min(c[0].y, c[2].y), Mathf.Max(c[0].x, c[2].x), Mathf.Max(c[0].y, c[2].y)); }
    }
}
