using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace CrashCrew
{
    /// <summary>
    /// Big LED screens on poles around the arena, all showing one live feed: a camera circling your car, cuts to the latest
    /// big explosion, and the crowd going wild (Kenney fans cheering in a small grandstand hidden far below the arena).
    /// One shared low-resolution camera draws the feed a few times a second, so it costs little even on phones.
    /// </summary>
    public class Jumbotron : MonoBehaviour
    {
        static Jumbotron I; const int ScreenLayer = 1; // TransparentFX: the feed camera skips it, so screens never film themselves
        enum Mode { Player, Action, Crowd }
        Camera cam; RenderTexture feed; Material screenMat, textMat; Font font; Transform stands; readonly List<Transform> screens = new List<Transform>(); readonly List<TextMesh> tags = new List<TextMesh>();
        readonly List<(GameObject go, AnimationClip clip, float phase, float hop, float baseY)> fans = new List<(GameObject, AnimationClip, float, float, float)>();
        Mode mode; float modeT, tick, orbit, wild, hotAt = -99; Vector3 hot; int frame; bool shot;
        static readonly Vector3 StandsAt = new Vector3(0, -3000, 0);
        float Fps { get { return Perf.Low ? 6 : 12; } }

        public static void Create()
        {
            if (I) return; I = new GameObject("Jumbotron feed").AddComponent<Jumbotron>(); DontDestroyOnLoad(I.gameObject); I.Setup();
        }
        void Setup()
        {
            int w = Perf.Low ? 160 : 256, h = Perf.Low ? 90 : 144; feed = new RenderTexture(w, h, 16) { name = "Jumbotron feed" };
            var cgo = new GameObject("Feed camera"); cgo.transform.SetParent(transform, false); cam = cgo.AddComponent<Camera>(); /* its own object: the stands hang off this root and must not move with it */ cam.enabled = false; cam.targetTexture = feed; cam.fieldOfView = 50; cam.nearClipPlane = .3f; cam.farClipPlane = 500; cam.cullingMask = ~(1 << ScreenLayer);
            var d = cam.GetUniversalAdditionalCameraData(); d.renderPostProcessing = false; d.renderShadows = false; d.requiresDepthOption = CameraOverrideOption.Off; d.requiresColorOption = CameraOverrideOption.Off;
            screenMat = new Material(Resources.Load<Shader>("Shaders/Screen")) { name = "Jumbotron screen" }; screenMat.SetTexture("_MainTex", feed); screenMat.SetVector("_Grid", new Vector4(w, h));
            font = Resources.Load<Font>("Fonts/Anton"); if (font) { textMat = new Material(Resources.Load<Shader>("Shaders/SignText")) { name = "Jumbotron text" }; textMat.mainTexture = font.material.mainTexture; }
            BuildStands();
        }

        /// <summary>A big explosion or a wreck somewhere: the screens cut to it, then to the crowd losing its mind.</summary>
        public static void Hot(Vector3 p, float r) { if (!I || r < 5 || I.screens.Count == 0) return; I.hot = p; I.hotAt = Time.time; if (I.mode != Mode.Action) { I.mode = Mode.Action; I.modeT = 2.6f; } I.wild = 1; }

        /// <summary>Puts the screens up around a fight arena (they go when the arena does).</summary>
        public static void Build(Arena a)
        {
            if (!I || !a) return; I.screens.Clear(); I.tags.Clear(); int n = Perf.Low ? 2 : 4; float r = a.half * .9f, off = Random.Range(0, 360f);
            var frame = Assets.Flat(0x15181d, 0, .3f); var pole = Assets.Flat(0x3a3f47, 0, .4f); var box = Geo.Box(Vector3.one);
            for (int i = 0; i < n; i++)
            {
                float ang = (off + i * 360f / n) * Mathf.Deg2Rad; var p = new Vector3(Mathf.Cos(ang) * r, 0, Mathf.Sin(ang) * r);
                float ground = Physics.Raycast(p + Vector3.up * 200, Vector3.down, out var hit, 400, 1) ? hit.point.y : 0; p.y = ground;
                var root = new GameObject("Jumbotron " + (i + 1)).transform; root.SetParent(a.transform, false); root.position = p; root.rotation = Quaternion.LookRotation(new Vector3(-p.x, 0, -p.z));
                float W = Perf.Low ? 15 : 13, H = W * 9 / 16, lift = 9;
                for (int s = -1; s <= 1; s += 2) { var pl = Geo.Obj("Pole", box, pole, root, new Vector3(s * W * .3f, (lift + H * .5f) * .5f, -.6f), Quaternion.identity); pl.transform.localScale = new Vector3(.6f, lift + H * .5f, .6f); pl.AddComponent<BoxCollider>(); }
                var back = Geo.Obj("Frame", box, frame, root, new Vector3(0, lift + H * .5f, -.35f), Quaternion.identity); back.transform.localScale = new Vector3(W + .8f, H + .8f, .6f);
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(q.GetComponent<Collider>()); q.name = "Screen"; q.layer = ScreenLayer; q.transform.SetParent(root, false); q.transform.localPosition = new Vector3(0, lift + H * .5f, 0); q.transform.localRotation = Quaternion.Euler(0, 180, 0); q.transform.localScale = new Vector3(W, H, 1);
                var mr = q.GetComponent<MeshRenderer>(); mr.sharedMaterial = I.screenMat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                I.screens.Add(q.transform);
                if (I.textMat) { I.Label(root, "● CRASH CREW LIVE", new Vector3(W * .5f - .5f, lift + H - .55f, .05f), .55f, TextAnchor.UpperLeft, Color.white); I.tags.Add(I.Label(root, "", new Vector3(W * .5f - .5f, lift + .45f, .05f), .5f, TextAnchor.LowerLeft, new Color(1, .75f, .2f))); }
            }
            I.mode = Mode.Player; I.modeT = 5; I.orbit = Random.Range(0, 360f);
        }
        TextMesh Label(Transform root, string s, Vector3 at, float size, TextAnchor anchor, Color c)
        {
            var go = new GameObject("Label"); go.layer = ScreenLayer; go.transform.SetParent(root, false); go.transform.localPosition = at; go.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var tm = go.AddComponent<TextMesh>(); tm.text = s; tm.font = font; tm.fontSize = 64; tm.characterSize = size * .12f; tm.anchor = anchor; tm.color = c; go.GetComponent<MeshRenderer>().sharedMaterial = textMat; return tm;
        }

        /// <summary>The grandstand the crowd shots come from: three tiers of benches, a banner, and cheering fans.</summary>
        void BuildStands()
        {
            stands = new GameObject("Crowd stands").transform; stands.SetParent(transform, false); stands.position = StandsAt; var box = Geo.Box(Vector3.one);
            var concrete = Assets.Flat(0x6b6e73, 0, .2f); var seat = Assets.Flat(0xc0392b, 0, .3f); var wall = Assets.Flat(0x1b2a3f, 0, .2f);
            var floor = Geo.Obj("Floor", box, concrete, stands, new Vector3(0, -.5f, 4), Quaternion.identity); floor.transform.localScale = new Vector3(40, 1, 20);
            for (int row = 0; row < 3; row++) { var b = Geo.Obj("Tier", box, concrete, stands, new Vector3(0, row * 1.1f + .5f, row * 2.2f + 1.1f), Quaternion.identity); b.transform.localScale = new Vector3(30, row * 1.1f + 1, 2.2f); var s = Geo.Obj("Seat", box, seat, stands, new Vector3(0, row * 1.1f + 1.05f, row * 2.2f + 1.6f), Quaternion.identity); s.transform.localScale = new Vector3(30, .15f, .6f); }
            var w = Geo.Obj("Back wall", box, wall, stands, new Vector3(0, 5, 8.2f), Quaternion.identity); w.transform.localScale = new Vector3(32, 10, .5f);
            if (textMat) { var t = Label(stands, "CRASH CREW", new Vector3(0, 7.6f, 7.9f), 2.4f, TextAnchor.MiddleCenter, new Color(1, .45f, .15f)); t.gameObject.layer = 0; t.transform.localRotation = Quaternion.identity; }
            var lamp = new GameObject("Stand light").AddComponent<Light>(); lamp.transform.SetParent(stands, false); lamp.transform.localPosition = new Vector3(0, 9, -8); lamp.type = LightType.Point; lamp.range = 30; lamp.intensity = 40; lamp.color = new Color(1, .93f, .82f);
            var humanMat = new Material(Assets.Lit) { name = "Fan" }; humanMat.SetTexture("_BaseMap", Resources.Load<Texture2D>("Humans/colormap")); humanMat.SetColor("_BaseColor", Color.white); humanMat.SetFloat("_Grain", 0); humanMat.SetFloat("_Smoothness", .25f);
            string[] who = { "male-a", "female-b", "male-b", "female-c", "male-d", "female-d", "male-e", "female-f", "male-f", "worker", "male-g", "raider" }; string[] cheer = { "emote-yes", "jump", "emote-yes", "attack-melee-right", "interact-right" };
            int per = Perf.Low ? 4 : 7; var rnd = new System.Random(7);
            for (int row = 0; row < 3; row++) for (int i = 0; i < per; i++)
                {
                    var prefab = Resources.Load<GameObject>("Humans/character-" + who[rnd.Next(who.Length)]); if (!prefab) continue; var go = Instantiate(prefab, stands); go.name = "Fan";
                    float x = (i - (per - 1) * .5f) * (26f / per) + (float)(rnd.NextDouble() - .5) * 1.2f; float y = row * 1.1f + 1.1f; go.transform.localPosition = new Vector3(x, y, row * 2.2f + 1.3f); go.transform.localRotation = Quaternion.Euler(0, 180 + (float)(rnd.NextDouble() - .5) * 30, 0); go.transform.localScale = Vector3.one * 2.2f;
                    foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { r.sharedMaterial = humanMat; if (r is SkinnedMeshRenderer sk) sk.updateWhenOffscreen = true; }
                    var an = prefab.GetComponent<Animation>(); AnimationClip clip = null; if (an) { string want = cheer[rnd.Next(cheer.Length)]; foreach (AnimationState st in an) { if (st.name == want) clip = st.clip; if (clip == null && st.name == "emote-yes") clip = st.clip; } }
                    var mine = go.GetComponent<Animation>(); if (mine) mine.enabled = false;
                    if (rnd.NextDouble() < .35) { var sign = Geo.Obj("Sign", box, Assets.Flat(rnd.NextDouble() < .5 ? 0xffd23f : 0x5fe0ff, .4f, .2f), go.transform, new Vector3(0, 1.05f, .05f), Quaternion.identity); sign.transform.localScale = new Vector3(.55f, .32f, .03f); }
                    fans.Add((go, clip, (float)rnd.NextDouble() * 3, .2f + (float)rnd.NextDouble() * .35f, y));
                }
            stands.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            if (frame > 0) { cam.enabled = false; frame = 0; }
            var G = GameManager.I; screens.RemoveAll(s => !s); if (!G || screens.Count == 0) return;
            bool live = G.phase == GameManager.Phase.Fight || G.phase == GameManager.Phase.Intro || G.phase == GameManager.Phase.Cleared; if (!live || G.paused) return;
            float dt = Time.deltaTime; modeT -= dt; wild = Mathf.MoveTowards(wild, 0, dt * .15f); orbit += dt * 14;
            if (modeT <= 0)
            {   // after the action, the crowd; otherwise back and forth between you and the stands
                mode = mode == Mode.Action ? Mode.Crowd : mode == Mode.Crowd ? Mode.Player : (Random.value < .3f ? Mode.Crowd : Mode.Player); modeT = mode == Mode.Crowd ? (wild > .3f ? 3.2f : 2.6f) : Random.Range(5f, 8f); if (mode == Mode.Player) orbit = Random.Range(0, 360f);
            }
            if (mode == Mode.Action && Time.time - hotAt > 3) { mode = Mode.Crowd; modeT = 3.2f; }
            if (mode == Mode.Player && (!G.player || !G.player.Alive)) mode = Mode.Crowd;
            foreach (var t in tags) if (t) t.text = mode == Mode.Player ? (G.player ? G.player.driver : "") + "  CAM" : mode == Mode.Action ? "ACTION CAM" : wild > .3f ? "THE CROWD GOES WILD" : "CROWD CAM";
            tick -= dt; if (tick > 0) return; tick = 1 / Fps;
            stands.gameObject.SetActive(mode == Mode.Crowd);
            if (mode == Mode.Player)
            {
                var p = G.player.Center; var o = Quaternion.Euler(0, orbit, 0) * new Vector3(0, 4.5f, -13); cam.transform.SetPositionAndRotation(p + o, Quaternion.LookRotation(p + Vector3.up * .5f - (p + o))); cam.fieldOfView = 48;
            }
            else if (mode == Mode.Action)
            {
                var d = G.player ? (G.player.Center - hot) : Vector3.back; d.y = 0; d = d.sqrMagnitude < 1 ? Vector3.back : d.normalized; var e = hot + d * 24 + Vector3.up * 11; cam.transform.SetPositionAndRotation(e, Quaternion.LookRotation(hot - e)); cam.fieldOfView = 46;
            }
            else
            {
                float pan = Mathf.Sin(Time.time * .35f) * 9; var e = StandsAt + new Vector3(pan, 3.4f, -6.2f); cam.transform.SetPositionAndRotation(e, Quaternion.LookRotation(StandsAt + new Vector3(pan * .7f, 2.9f, 3) - e)); cam.fieldOfView = 42;
                float pace = 1 + wild * 1.2f; foreach (var f in fans) { if (!f.go) continue; float t = Time.time * pace + f.phase; if (f.clip) f.clip.SampleAnimation(f.go, Mathf.Repeat(t, f.clip.length)); var lp = f.go.transform.localPosition; lp.y = f.baseY + Mathf.Abs(Mathf.Sin(t * 5)) * f.hop * (.3f + wild); f.go.transform.localPosition = lp; }
            }
            cam.enabled = true; frame = 1; // drawn this frame, switched off again next frame
        }
    }
}
