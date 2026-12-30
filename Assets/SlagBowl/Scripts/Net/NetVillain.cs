using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace SlagBowl
{
    /// <summary>
    /// The online run with friends on the other side, after the game Crawl. One player is the hero and plays the road; everybody else is the gang. Whoever wrecks the hero is the hero from
    /// then on (NetSwap.cs), and whoever is the hero when the mech falls wins. A friend of the gang looks down on the arena and sets off its dangers,
    /// or drops in at the wheel of a gang car or a boss. The host's machine makes every rival as usual and then hands the car over: from that moment it belongs to the friend's machine.
    /// A friend's car is a rival like the others and is paid for by the gang's budget, so fights still end.
    /// </summary>
    public partial class Net
    {
        /// <summary>One hero against the gang and his friends.</summary>
        public static bool Villains { get { return Road && I.mode == 2; } }
        /// <summary>This machine plays for the gang.</summary>
        public static bool Foes { get { return Villains && I.hero != I.slot; } }
        public static string Hero { get { var p = On ? I.players.Find(x => x.slot == I.hero) : null; return p != null ? p.name : "THE HERO"; } }
        public static float HeroArmor { get { return Villains ? 1 + .25f * (I.players.Count - 1) : 1; } }
        public const float PilotArmor = 2, PilotDamage = 1.5f; public const int Shells = 0, Crane = 1, Fire = 2; public static readonly float[] Every = { 5, 14, 4 };
        /// <summary>Set right before a drop: the friend who gets the car.</summary>
        public static int Pilot = -1; public static int Traps, Handed; /* numbers a test can read */
        readonly bool[] coming = new bool[MaxPlayers]; readonly float[,] trapAt = new float[MaxPlayers, 3]; readonly Dictionary<Vehicle, EnemyKind> kinds = new Dictionary<Vehicle, EnemyKind>(); float craneBy = -99; readonly Dictionary<Vehicle, double> since = new Dictionary<Vehicle, double>();
        /// <summary>A friend has been working the crane lately, so it does not also pick cars by itself.</summary>
        public static bool CraneTaken { get { return Villains && Time.time - I.craneBy < 25; } }
        void GangFresh() { Array.Clear(coming, 0, coming.Length); Array.Clear(trapAt, 0, trapAt.Length); kinds.Clear(); since.Clear(); craneBy = -99; Pilot = -1; SwapFresh(); }
        public Vehicle CarOf(int s) { foreach (var v in cars) if (v && v.Alive && !v.human && v.pilot == s) return v; return null; }

        // ---- cars change hands
        /// <summary>Host: this rival is now driven by a friend.</summary>
        public void Hand(Vehicle v, EnemyKind k, int s)
        {
            if (!host) return; coming[Mathf.Clamp(s, 0, MaxPlayers - 1)] = false; kinds[v] = k; if (s == hero || !players.Exists(p => p.slot == s)) { Robot(v); return; }
            foreach (var ai in v.GetComponents<AIDriver>()) { ai.enabled = false; Destroy(ai); } v.owner = s; v.pilot = s; v.fireMg = false; v.driver = players.Find(p => p.slot == s).name; Handed++; TellHand(v); if (s == slot) { if (SlagBowl.Gang.I) SlagBowl.Gang.I.Take(v); else TakeBack(v); return; } v.remote = true; v.ghost.t = 0; since[v] = Now; v.car.Ghost();
        }
        void TellHand(Vehicle v) { Begin(M.Give); Id(v); w.Byte(v.owner); w.SByte(v.pilot); w.Str(v.driver); All(); }
        /// <summary>Host: the computer drives it again.</summary>
        void TakeBack(Vehicle v) { if (!v) return; v.owner = 0; v.pilot = -1; v.remote = false; v.manned = v.fireMg = false; if (!v.Alive) return; v.car.Unghost(); v.driver = kinds.TryGetValue(v, out var k) ? (v.boss ? EnemyKind.BossName[GameManager.I.run.Boss] : k.name) : "Scrapper"; Robot(v); TellHand(v); }
        /// <summary>Host: a friend who has gone quiet does not leave a car standing around. The computer takes it.</summary>
        public void MindGang() { if (!Villains) return; foreach (var v in cars) if (v && v.Alive && !v.human && v.remote && Now - Math.Max(v.ghost.t, since.TryGetValue(v, out var t) ? t : 0) > 2.5) TakeBack(v); }
        void Robot(Vehicle v) { kinds.TryGetValue(v, out var k); k = k ?? EnemyKind.All[0]; foreach (var old in v.GetComponents<AIDriver>()) { old.enabled = false; Destroy(old); } var ai = v.gameObject.AddComponent<AIDriver>(); ai.Init(v, k); ai.style = k.near <= 0 ? Style.Rammer : k.near > 25 ? Style.Sniper : Style.Balanced; }
        /// <summary>Host: a boss has arrived. Friends take turns, one boss each. Magnus drives his own mech.</summary>
        public static void BossUp(Vehicle b, bool mech) { if (!Villains || !I.host || mech) return; var l = new List<int>(); foreach (var p in I.players) if (p.slot != I.hero) l.Add(p.slot); if (l.Count > 0) I.Hand(b, new EnemyKind { name = "Boss", near = 15, gun = true }, l[GameManager.I.run.act % l.Count]); }

        // ---- what friends ask for
        public void Want(int kind) { if (host) { Wanted(slot, kind); return; } Begin(M.Want); w.Byte(kind); All(); }
        public void GiveUp(Vehicle v) { if (host) { TakeBack(v); return; } Begin(M.Back); Id(v); All(); }
        public void Trap(int what, Vector3 at, Vector3 along) { if (host) { Trapped(slot, what, at, along); return; } Begin(M.Trap); w.Byte(what); w.V3(at); w.V3(along); All(); }
        public static bool Fits(EnemyKind k, int depth) { return k.role == Role.None && !k.bomb && !k.harpoon && k.heli == 0 && k.minDepth <= depth; }
        void Wanted(int s, int kind)
        {
            var e = GameManager.I.enc; if (!GameManager.I.Fighting || !e || s < 0 || s == hero || swapping || coming[s] || CarOf(s) || kind >= EnemyKind.All.Length || !Fits(EnemyKind.All[kind], GameManager.I.run.Depth)) return;
            if (e.Pay(EnemyKind.All[kind])) { coming[s] = true; Pilot = s; e.StartCoroutine(e.Drop(EnemyKind.All[kind], false)); return; }
            /* nothing left to pay with: take over a car that is already out there */ if (e.goal != Goal.Range) foreach (var v in cars) if (v && v.Alive && !v.human && v.Ours && !v.boss && !v.flying && v.role == Role.None && !v.GetComponent<HarpoonGun>() && !v.car.walker) { var ai = v.GetComponent<AIDriver>(); if (!ai || ai.Kind == null || ai.Kind.bomb) continue; Hand(v, ai.Kind, s); return; }
            if (s == slot) { if (SlagBowl.Gang.I) SlagBowl.Gang.I.Refused(); return; } foreach (var kv in slotOf) if (kv.Value == s) { Begin(M.NoCar); To(kv.Key); }
        }
        void Trapped(int s, int what, Vector3 at, Vector3 along)
        {
            var G = GameManager.I; if (!G.Fighting || s < 0 || s == hero || swapping || what > 2 || CarOf(s) || Time.time < trapAt[s, what] || float.IsNaN(at.x + at.y + at.z) || at.magnitude > 600) return; string by = players.Find(p => p.slot == s)?.name ?? "";
            if (what == Shells) { Trapper(what, s); Begin(M.Shell); w.Byte(s); w.V3(at); All(); G.enc.StartCoroutine(Shell(at)); }
            else if (what == Crane) { craneBy = Time.time; if (!WreckingBall.I || !WreckingBall.I.Order(at, along)) return; Trapper(what, s); Begin(M.Swing); w.Byte(s); All(); HUD.Toast(by + " HAS THE WRECKING BALL", Kit.Red); }
            else { var v = Vent.Near(at, 14); if (!v || !v.Erupt()) return; Trapper(what, s); Begin(M.VentUp); w.Byte(s); w.V3(v.transform.position); All(); }
            trapAt[s, what] = Time.time + Every[what] - .4f; Traps++;
        }
        /// <summary>One shell from above. Everybody sees it; the machine that owns the hero's car takes the armor off.</summary>
        IEnumerator Shell(Vector3 p)
        {
            const float R = 6, Warn = 1.35f; var G = GameManager.I; if (Physics.Raycast(p + Vector3.up * 40, Vector3.down, out var h, 90, Layers.World, QueryTriggerInteraction.Ignore)) p = h.point; var disc = Geo.Obj("Shell", Geo.Cylinder(R, .06f, 28), Assets.Beam(new Color(1, .12f, .05f)), null, p + Vector3.up * .12f, Quaternion.identity); AudioMan.Play("lock", p, .7f, .7f, 90);
            for (float t = 0; t < Warn; t += Time.deltaTime) { disc.transform.localScale = new Vector3(t / Warn, 1, t / Warn); yield return null; } Destroy(disc); if (!G.Fighting) yield break; FX.Explosion(p + Vector3.up * .5f, R * 1.1f);
            foreach (var v in G.Humans()) { if (!v || !v.human || !v.Alive || !v.Ours) continue; var to = v.Center - p; if (to.magnitude > R + 1.5f) continue; float near = 1 - Mathf.Clamp01(to.magnitude / (R + 1.5f)) * .6f; v.car.Body.AddForce((to.normalized + Vector3.up) * 5 * near * v.car.Brace(6), ForceMode.VelocityChange); v.Damage(v.maxHealth * .11f * near, null, p, Hazards.Shell); }
        }

        /// <summary>Messages of the gang mode. False: not one of them.</summary>
        bool OnGang(M m)
        {
            switch (m)
            {
                case M.Give:
                {
                    var v = Car(); int s = r.RByte(), who = r.RSByte(); string name = Plain(r.RStr()); if (!fromHost || !Villains || !v || !v.Alive) return true; bool mine = who == slot; if (mine && !SlagBowl.Gang.I) { GiveUp(v); return true; } /* no longer in the gang */ v.driver = name; v.owner = s; v.pilot = who; if (mine == v.Ours) return true; if (!mine && SlagBowl.Gang.I) SlagBowl.Gang.I.Lost(v);
                    v.remote = !mine; if (mine) v.car.Unghost(); else v.car.Ghost(); if (mine && SlagBowl.Gang.I) SlagBowl.Gang.I.Take(v); return true;
                }
                case M.Back: { var v = Car(); if (host && Villains && v && !v.human && v.owner == from) TakeBack(v); return true; }
                case M.Want: { int k = r.RByte(); if (host && Villains) Wanted(from, k); return true; }
                case M.Trap: { int k = r.RByte(); var at = r.RV3(); var along = r.RV3(); if (host && Villains) Trapped(from, k, at, along); return true; }
                case M.Swing: { int s = r.RByte(); if (fromHost && Villains) Trapper(Crane, s); return true; }
                case M.Shell: { int s = r.RByte(); var p = r.RV3(); if (fromHost && Villains) Trapper(Shells, s); if (fromHost && Villains) GameManager.I.enc.StartCoroutine(Shell(p)); return true; }
                case M.VentUp: { int s = r.RByte(); var p = r.RV3(); if (fromHost && Villains) { Trapper(Fire, s); var v = Vent.Near(p, 2); if (v) v.Erupt(); } return true; }
                case M.NoCar: if (fromHost && SlagBowl.Gang.I) SlagBowl.Gang.I.Refused(); return true;
            }
            return false;
        }
    }

    public partial class AIDriver { public EnemyKind Kind { get { return kind; } } }
    public partial class Encounter
    {
        /// <summary>A friend's car comes out of what the gang can spend. False: the gang is broke.</summary>
        public bool Pay(EnemyKind k) { if (done || goal == Goal.Range) return false; if (goal != Goal.WipeOut) return true; if (budget <= 0) return false; budget -= k.cost; return true; }
    }
    public partial class WreckingBall
    {
        Vector3? order; Vector3 orderAlong; public float Range { get { return reach; } } public bool Reaches(Vector3 p) { p -= transform.position; p.y = 0; return p.magnitude < reach + 4 && p.magnitude > 6; }
        /// <summary>The nearest spot to p, up to 9 m off, where the ball has a clear lane to swing through. False: there is none.</summary>
        public bool Room(ref Vector3 p)
        {
            for (int i = 0; i < 19; i++) { var q = i == 0 ? p : p + Quaternion.Euler(0, i * 60 + (i > 6 ? 30 : 0), 0) * Vector3.forward * (i < 7 ? 3 : i < 13 ? 6 : 9); if (!Reaches(q)) continue; if (Physics.Raycast(new Vector3(q.x, H - 2, q.z), Vector3.down, out var g, H + 10, Layers.World, QueryTriggerInteraction.Ignore) && FindLane(g.point, Vector3.zero, out _)) { p = g.point; return true; } } return false;
        }
        /// <summary>A friend of the gang wants it there. False: it is busy or can't get there.</summary>
        public bool Order(Vector3 p, Vector3 along) { if (Danger || state == S.Recover || order.HasValue || !Reaches(p)) return false; order = p; orderAlong = along; return true; }
    }
    public partial class Vent
    {
        public static Vent Near(Vector3 p, float within) { Vent b = null; foreach (var v in All) { var d = v.transform.position - p; d.y = 0; if (d.magnitude < within) { within = d.magnitude; b = v; } } return b; }
        public bool Erupt() { if (state != 0) return false; state = 1; t = 0; AudioMan.Play("vent", transform.position, .8f, 1, 70); return true; }
    }

    /// <summary>A friend of the gang, on his own machine: the view from above with the arena's dangers under his fingers, and getting in and out of cars.</summary>
    public partial class Gang : MonoBehaviour
    {
        /// <summary>A test plays: it keeps asking for cars and sets off everything near the hero.</summary>
        public static bool Test, TestStay, TestHop; public static Gang I; public Vehicle Mine; public const float Wait = 6;
        Vehicle hero; Vector3 focus; float yaw, high = 46, next, asked, note; bool above, over; readonly float[] cool = new float[3]; readonly List<int> picks = new List<int>(); int pick;
        float took; Canvas canvas; public Canvas Face { get { return above ? canvas : null; } } Text say, list, armor, head; readonly Text[] slots = new Text[3]; readonly Image[] fills = new Image[3]; Image bar; GameObject ring, beam;
        static GameManager G { get { return GameManager.I; } } static Net N { get { return Net.I; } }

        public static void Fit(GameObject on, Vehicle hero, float wait = 0)
        {
            var g = I = on.AddComponent<Gang>(); g.hero = hero; G.myTeam = 1; for (int i = 0; i < EnemyKind.All.Length; i++) if (Net.Fits(EnemyKind.All[i], G.run.Depth)) g.picks.Add(i); while (g.picks.Count > 6) g.picks.RemoveAt(0); g.pick = g.picks.Count - 1; g.focus = hero.transform.position; g.yaw = hero.transform.eulerAngles.y; g.next = Time.time + wait; g.Panel(); g.Rise();
        }
        void OnDestroy() { if (I == this) I = null; if (canvas) Destroy(canvas.gameObject); if (ring) Destroy(ring); if (beam) Destroy(beam); }

        // ---- in and out of a car
        public void Take(Vehicle v)
        {
            Mine = v; above = false; asked = 0; took = Time.time; v.isPlayer = true; v.manned = v.fireMg = false; if (!v.boss) v.mines = 3; foreach (var ai in v.GetComponents<AIDriver>()) { ai.enabled = false; Destroy(ai); } G.player = v; if (Test) { var ai = v.gameObject.AddComponent<AIDriver>(); ai.Init(v, new EnemyKind { name = "Test", near = 13, gun = true }); } else v.gameObject.AddComponent<PlayerDriver>();
            G.cam.target = v; G.cam.Snap(); HUD.Show(true); HUD.I.Bind(v); Shown(false); HUD.Title(v.boss ? "YOU ARE " + EnemyKind.BossName[G.run.Boss] : "WRECK " + Net.Hero, "Do it and you are the hero. Tab: leave the car and take the hazards"); AudioMan.UI("go");
        }
        void Drop() { if (!Mine) return; Mine.isPlayer = false; Mine.manned = Mine.fireMg = false; Mine.car.cmd = default; foreach (var d in Mine.GetComponents<PlayerDriver>()) { d.enabled = false; Destroy(d); } foreach (var a in Mine.GetComponents<AIDriver>()) { a.enabled = false; Destroy(a); } Mine = null; if (hero) G.player = hero; }
        /// <summary>Out of the car on purpose: the computer drives it on.</summary>
        void StepOut() { var v = Mine; if (!v) return; LetGo(); next = Time.time + Wait; focus = v.transform.position; Rise(); }
        void LetGo() { var v = Mine; if (!v) return; v.Trigger(false); Drop(); if (!N.host_) { v.owner = 0; v.pilot = -1; v.remote = true; v.ghost.t = 0; v.car.Ghost(); } N.GiveUp(v); }
        /// <summary>We are the next hero: out of the gang's car, and look at the wreck until our own car lands.</summary>
        public void Leave() { if (over) return; over = true; StopAllCoroutines(); if (Mine) LetGo(); above = false; Shown(false); if (hero) { G.player = hero; HUD.I.Bind(hero); G.cam.target = hero; G.cam.Snap(); } HUD.Show(true); }
        /// <summary>Somebody else is the hero now.</summary>
        public void NewHero(Vehicle v) { if (over) return; hero = v; if (head) head.text = "WRECK " + Net.Hero; if (!Mine) G.player = v; if (!Mine && above) Note(Net.Hero + " IS THE HERO NOW"); }
        /// <summary>Our car was wrecked.</summary>
        public void Down() { var at = Mine ? Mine.transform.position : focus; Drop(); next = Time.time + Wait; focus = at; if (G.Fighting) StartCoroutine(Later()); }
        IEnumerator Later() { yield return new WaitForSeconds(2); if (!Mine && !over) Rise(); }
        /// <summary>The host gave our car to the computer because it lost touch with us.</summary>
        public void Lost(Vehicle v) { if (Mine != v || over) return; Drop(); next = Time.time + 2; focus = v.transform.position; Rise(); Note("The connection dropped. The computer has your car."); }
        public void Refused() { asked = 0; next = Time.time + 3; Note("No gang cars left. Use the hazards."); }
        void Rise() { above = true; G.cam.target = null; HUD.Show(false); Shown(true); }
        void Shown(bool on) { if (canvas) canvas.gameObject.SetActive(on); if (head) head.text = "WRECK " + Net.Hero; if (ring) ring.SetActive(on); if (beam) beam.SetActive(on); }
        void Note(string s) { if (say) say.text = s; note = Time.time + 2.5f; }

        void Update()
        {
            if (over || !hero) return; if (G.phase == GameManager.Phase.Cleared || G.phase == GameManager.Phase.Over) { Finish(); return; }
            if (Mine) { if (G.Fighting && !G.paused && Pressed(Key.Tab, Gamepad.current?.selectButton) && !Test || TestHop && Time.time - took > 4) StepOut(); return; }
            if (!above) return; bool live = G.Fighting && !G.paused; if (asked > 0 && Time.time - asked > 6) asked = 0; Look(live); if (live) Hands(); Say();
        }
        void Finish() { over = true; StopAllCoroutines(); var v = Mine; Drop(); if (v && v.Alive && G.phase == GameManager.Phase.Cleared) v.SelfDestruct(); above = false; Shown(false); G.player = hero; HUD.I.Bind(hero); HUD.Show(true); G.cam.target = hero; G.cam.Snap(); HUD.Big(G.phase == GameManager.Phase.Over ? Net.Hero + " IS WRECKED" : Net.Hero + " GOT AWAY", 2.4f); }

        static bool Pressed(Key k, UnityEngine.InputSystem.Controls.ButtonControl b) { return Keyboard.current != null && Keyboard.current[k].wasPressedThisFrame || b != null && b.wasPressedThisFrame; }
        static float Axis(Key a, Key b) { var k = Keyboard.current; return k == null ? 0 : (k[b].isPressed ? 1 : 0) - (k[a].isPressed ? 1 : 0); }
        /// <summary>The crosshair stays in the middle; the ground moves under it.</summary>
        void Look(bool live)
        {
            float dt = Time.unscaledDeltaTime; var p = Gamepad.current;
            if (!G.paused)
            {
                var turn = Quaternion.Euler(0, yaw, 0); var go = new Vector2(Axis(Key.A, Key.D), Axis(Key.S, Key.W)); if (p != null) go += p.leftStick.ReadValue(); var d = Vector2.ClampMagnitude(go, 1) * (high * 1.3f * dt) + GameInput.Aim * (high * .012f); focus += turn * new Vector3(d.x, 0, d.y); yaw += (Axis(Key.Q, Key.E) + (p != null ? p.rightShoulder.ReadValue() - p.leftShoulder.ReadValue() : 0)) * 90 * dt;
                if (Mouse.current != null) { float s = Mouse.current.scroll.y.ReadValue(); if (Mathf.Abs(s) > .1f) high = Mathf.Clamp(high - Mathf.Sign(s) * 5, 26, 75); }
                if (!live || Test || Keyboard.current != null && Keyboard.current[Key.Space].isPressed || p != null && p.leftStickButton.isPressed) focus = Vector3.Lerp(focus, hero.transform.position + (Test ? hero.car.Body.linearVelocity * 1.3f : Vector3.zero), 1 - Mathf.Exp(-dt * 7));
            }
            float half = G.arena.half; focus.x = Mathf.Clamp(focus.x, -half, half); focus.z = Mathf.Clamp(focus.z, -half, half); focus.y = Mathf.Lerp(focus.y, Physics.Raycast(new Vector3(focus.x, 60, focus.z), Vector3.down, out var h, 90, Layers.World, QueryTriggerInteraction.Ignore) ? h.point.y : 0, 1 - Mathf.Exp(-dt * 10));
            var t = G.cam.transform; var back = Quaternion.Euler(0, yaw, 0) * Vector3.back; t.position = focus + Vector3.up * high + back * (high * .42f); t.rotation = Quaternion.LookRotation(focus - t.position); G.cam.cam.fieldOfView = 58;
            ring.transform.position = focus + Vector3.up * .2f; beam.transform.position = hero.transform.position + Vector3.up * 9;
        }
        void Hands()
        {
            var p = Gamepad.current; var m = Mouse.current; bool shell = m != null && m.leftButton.isPressed || p != null && p.rightTrigger.ReadValue() > .4f, ball = m != null && m.rightButton.isPressed || p != null && p.leftTrigger.ReadValue() > .4f, vent = Keyboard.current != null && Keyboard.current[Key.F].isPressed || p != null && p.buttonWest.isPressed;
            if (Test) { shell = vent = true; ball = false; var c = WreckingBall.I; if (c && Time.time >= cool[1]) { var was = focus; var d = focus - c.transform.position; d.y = 0; focus = c.transform.position + Vector3.ClampMagnitude(d, c.Range * .8f); Try(Net.Crane); focus = was; } } if (shell) Try(Net.Shells); if (ball) Try(Net.Crane); if (vent) Try(Net.Fire);
            if (p != null) { if (p.dpad.right.wasPressedThisFrame) pick = (pick + 1) % picks.Count; if (p.dpad.left.wasPressedThisFrame) pick = (pick + picks.Count - 1) % picks.Count; } bool drop = Test && !TestStay || Pressed(Key.Enter, p?.buttonSouth); if (Keyboard.current != null) for (int i = 0; i < picks.Count; i++) if (Keyboard.current[Key.Digit1 + i].wasPressedThisFrame) { pick = i; drop = true; }
            if (drop && asked == 0 && picks.Count > 0) { if (Time.time < next) { if (!Test) Note("Your next car is not ready yet."); } else if (G.enc.goal == Goal.Range) { if (!Test) Note("No gang cars on the range. Use the hazards."); } else { asked = Time.time; N.Want(picks[pick]); } }
        }
        void Try(int k)
        {
            if (Time.time < cool[k]) return; if (k == Net.Crane && (!WreckingBall.I || !WreckingBall.I.Reaches(focus))) { if (!Test) Note("The crane can't reach that spot."); return; } if (k == Net.Crane && WreckingBall.I.Danger) return; if (k == Net.Crane && !WreckingBall.I.Room(ref focus)) { if (!Test) Note("No room for the ball to swing there."); return; } if (k == Net.Fire && !Vent.Near(focus, 14)) { if (!Test) Note("No fire vent near the crosshair."); return; }
            cool[k] = Time.time + Net.Every[k]; N.Trap(k, focus, Quaternion.Euler(0, yaw, 0) * Vector3.forward); AudioMan.UI("ui_move", .6f);
        }

        // ---- what he reads
        static readonly string[] Names = { "ARTILLERY", "WRECKING BALL", "FIRE VENT" }, Keys = { "LEFT CLICK", "RIGHT CLICK", "F" };
        void Panel()
        {
            canvas = Kit.MakeCanvas("GangCanvas", 6, null); var c = canvas.transform; Vector2 low = new Vector2(.5f, 0), top = new Vector2(.5f, 1);
            head = Kit.Txt(c, "WRECK " + Net.Hero, 54, Kit.Paper, top, new Vector2(0, -24), new Vector2(1100, 64), TextAnchor.MiddleCenter, true, true); Kit.Img(c, null, new Color(0, 0, 0, .6f), top, new Vector2(0, -96), new Vector2(520, 62)); bar = Kit.Img(c, null, Kit.Red, top, new Vector2(0, -98), new Vector2(516, 18)); armor = Kit.Txt(c, "", 26, Kit.Paper, top, new Vector2(0, -122), new Vector2(900, 34), TextAnchor.MiddleCenter, false, true);
            Kit.Img(c, null, Kit.Amber, Kit.CC, Vector2.zero, new Vector2(34, 3)); Kit.Img(c, null, Kit.Amber, Kit.CC, Vector2.zero, new Vector2(3, 34)); say = Kit.Txt(c, "", 34, Kit.Amber, Kit.CC, new Vector2(0, -130), new Vector2(1100, 50), TextAnchor.MiddleCenter, true, true);
            for (int i = 0; i < 3; i++) { float x = (i - 1) * 330; Kit.Img(c, null, new Color(0, 0, 0, .75f), low, new Vector2(x, 60), new Vector2(310, 84)); fills[i] = Kit.Img(c, null, Kit.Amber, low, new Vector2(x, 60), new Vector2(310, 8)); slots[i] = Kit.Txt(c, "", 28, Kit.Paper, low, new Vector2(x, 70), new Vector2(300, 70), TextAnchor.MiddleCenter, true, true); }
            Kit.Img(c, null, new Color(0, 0, 0, .6f), Kit.LC, new Vector2(20, 0), new Vector2(330, 60 + picks.Count * 38)); Kit.Img(c, null, new Color(0, 0, 0, .6f), low, new Vector2(0, 14), new Vector2(970, 40)); list = Kit.Txt(c, "", 28, Kit.Paper, Kit.LC, new Vector2(40, 0), new Vector2(620, 420), TextAnchor.MiddleLeft, false, true); Kit.Txt(c, "Mouse or WASD: move.  Q and E: turn.  Wheel: height.  Space: find the hero", 24, Kit.Paper, low, new Vector2(0, 18), new Vector2(1300, 32), TextAnchor.MiddleCenter, false, true);
            ring = Geo.Obj("Aim", Geo.Cylinder(6, .05f, 32), Assets.Beam(new Color(1, .6f, .15f)), null, Vector3.zero, Quaternion.identity); beam = Geo.Obj("Hero", Geo.Cylinder(.35f, 14, 12), Assets.Beam(new Color(.35f, .75f, 1)), null, Vector3.zero, Quaternion.identity);
        }
        void Say()
        {
            float hp = Mathf.Clamp01(hero.health / hero.maxHealth); bar.rectTransform.sizeDelta = new Vector2(516 * hp, 18); armor.text = Mathf.CeilToInt(hp * 100) + "% ARMOR"; if (Time.time > note) say.text = G.phase == GameManager.Phase.Intro ? "GET READY" : asked > 0 ? "YOUR CAR IS ON ITS WAY" : "";
            for (int i = 0; i < 3; i++) { float left = Mathf.Max(0, cool[i] - Time.time); fills[i].rectTransform.sizeDelta = new Vector2(310 * (1 - left / Net.Every[i]), 8); bool can = i == Net.Shells || (i == Net.Crane ? WreckingBall.I && WreckingBall.I.Reaches(focus) : Vent.Near(focus, 14)); slots[i].color = left > 0 || !can ? Steel.Dust : Kit.Paper; slots[i].text = Names[i] + "\n<size=22>" + (left > 0 ? Mathf.CeilToInt(left) + " s" : can ? Keys[i] : i == Net.Crane ? "OUT OF REACH" : "NONE NEAR") + "</size>"; }
            var b = new System.Text.StringBuilder(Time.time < next ? "NEXT CAR IN " + Mathf.CeilToInt(next - Time.time) + "\n" : "DROP IN AS\n"); for (int i = 0; i < picks.Count; i++) b.Append(i + 1).Append("   ").Append(i == pick ? "<color=#FFB02E>" + EnemyKind.All[picks[i]].name + "</color>" : EnemyKind.All[picks[i]].name).Append('\n'); list.text = b.ToString();
        }
    }
}
