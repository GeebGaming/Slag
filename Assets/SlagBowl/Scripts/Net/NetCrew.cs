using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Random = UnityEngine.Random;
using Place = SlagBowl.Seat; /* Net.Seat is the list of player colours */

namespace SlagBowl
{
    /// <summary>
    /// The online run with everybody in one car. The host drives; up to three friends work the guns, each looking down their own barrels on their own screen.
    /// The car belongs to the driver's machine like any other car. A gunner's machine decides what the gunner hits, because that is what the gunner sees, and says so;
    /// the driver's machine then deals the damage in the car's name, so burning, leeching, double damage and kills work as if the driver had fired.
    /// The roof gun is fired by the driver's machine, with the gunner's aim and trigger.
    /// </summary>
    public partial class Net
    {
        /// <summary>Everybody rides in the host's car.</summary>
        public static bool Crew { get { return Road && I.mode == 1; } }
        int mode; /* 0 a car each, 1 one car, 2 friends are the bad guys */ float crewHp = 1; readonly Dictionary<string, int> mates = new Dictionary<string, int>(); public readonly Place[] seats = new Place[MaxPlayers];
        public const int Driver = 0;
        /// <summary>Copies of an upgrade the rest of the crew has bolted on.</summary>
        public static int CrewHas(string id) { return Crew && I.mates.TryGetValue(id, out int n) ? n : 0; }
        /// <summary>More people aboard, more armor: they are one target instead of several.</summary>
        public static float CrewArmor { get { return Crew ? 1 + .5f * (I.players.Count - 1) : 1; } }

        /// <summary>Everything everybody owns, on one car. Repairs and damage since the last fight add up.</summary>
        List<NetRig> OneCar(List<NetRig> all)
        {
            var g = all.Find(x => x.slot == Driver) ?? all[0]; var m = new NetRig { slot = Driver, name = g.name, car = g.car, kit = g.kit, paint = g.paint, flats = 255, panels = 255 }; float hp = crewHp;
            foreach (var r in all) { hp += r.hp - crewHp; m.flats &= r.flats; m.panels &= r.panels; m.ups.AddRange(r.ups); foreach (var b in r.bad) if (!m.bad.Contains(b) && m.bad.Count < RunState.MaxBad) m.bad.Add(b); for (int i = 0; i < GameTuning.Guns; i++) m.weapons[i] = Mathf.Min(4, m.weapons[i] + r.weapons[i]); }
            m.hp = Mathf.Clamp(hp, .02f, 1); return new List<NetRig> { m };
        }
        /// <summary>From the finished car, work out which parts are the others'.</summary>
        public void KnowCrew(List<string> ups) { mates.Clear(); foreach (var u in ups) { mates.TryGetValue(u, out int n); mates[u] = n + 1; } foreach (var u in GameManager.I.run.ups) if (mates.TryGetValue(u, out int n)) mates[u] = n - 1; }

        // ---- seats
        public bool Taken(Place s) { foreach (var p in players) if (p.slot != Driver && seats[p.slot] == s) return true; return false; }
        /// <summary>Everyone works out the same seats; the host's word settles it.</summary>
        public void DealSeats()
        {
            var l = new List<int>(); foreach (var p in players) if (p.slot != Driver) l.Add(p.slot); l.Sort(); seats[Driver] = Place.Driver; Place[] order = { Place.Roof, Place.Left, Place.Right }; for (int i = 0; i < l.Count; i++) seats[l[i]] = order[i % 3]; if (host) TellSeats();
        }
        void TellSeats() { Begin(M.Seats); for (int i = 0; i < MaxPlayers; i++) w.Byte((int)seats[i]); All(); }
        public void AskSeat() { if (host) return; Begin(M.SeatAsk); All(); }
        void NextSeat(int s)
        {
            if (s <= 0 || s >= MaxPlayers) return; Place[] order = { Place.Roof, Place.Left, Place.Right }; int at = Array.IndexOf(order, seats[s]); for (int i = 1; i < 3; i++) { var t = order[(Mathf.Max(0, at) + i) % 3]; if (Taken(t)) continue; seats[s] = t; TellSeats(); return; }
        }

        // ---- messages
        static readonly CrewAim[] aims = { new CrewAim(), new CrewAim(), new CrewAim(), new CrewAim() }; public static CrewAim AimOf(int s) { return aims[s]; }
        public static int GunHits; /* a number a test can read */
        public void SendAim(CrewAim a, Vehicle car, bool sure)
        {
            Begin(M.Aim); w.Byte(slot); w.Byte(a.on ? a.on.netId : 255); w.H3(a.off); w.Byte(a.lk ? a.lk.netId : 255); w.Byte((a.fire ? 1 : 0) | (a.big ? 2 : 0)); if (sure) All(); else Quick();
        }
        public void SendGunHit(Vehicle v, Vector3 at, Destructible d) { int t = d ? things.IndexOf(d) : -1; if (!v && t < 0) return; Begin(M.GunHit); w.Byte(slot); Id(v); w.H3(v ? at - v.Center : Vector3.zero); w.Short(t < 0 ? 65535 : t); All(); }
        public void SendSwap(int dir, int pick) { Begin(M.Swap); w.Byte(slot); w.SByte(dir); w.SByte(pick); All(); }
        /// <summary>The driver's machine tells the crew what their gauges should say.</summary>
        public void SendGauges(Vehicle v) { Begin(M.Gauges); w.Half(v.car.turbo); w.Byte(v.mines); for (int i = 0; i < GameTuning.Guns; i++) w.Half(v.charge[i]); Quick(); }
        bool Speaks(int s) { return s > 0 && s < MaxPlayers && (!host || s == from); }
        /// <summary>Messages of the shared car. False: not one of them.</summary>
        bool OnCrew(M m)
        {
            switch (m)
            {
                case M.Seats: for (int i = 0; i < MaxPlayers; i++) { int s = Mathf.Min(r.RByte(), 3); if (fromHost) seats[i] = (Place)s; } return true;
                case M.SeatAsk: if (host && Crew) NextSeat(from); return true;
                case M.Aim:
                {
                    int s = r.RByte(); var on = Car(); var off = r.RH3(); var lk = Car(); int f = r.RByte(); if (!Crew || !Speaks(s) || s == slot) return true; var a = aims[s]; a.on = on; a.off = off; a.lk = lk; a.fire = (f & 1) != 0; a.big = (f & 2) != 0; a.heard = Time.unscaledTime; return true;
                }
                case M.GunHit:
                {
                    int s = r.RByte(); var v = Car(); var off = r.RH3(); int t = r.RShort(); var car = GameManager.I.player; if (!Crew || !Speaks(s) || !car || !car.Ours || !car.Alive) return true; GunHits++;
                    if (v) car.CrewShot(v, v.Center + Vector3.ClampMagnitude(off, 12)); else if (t < things.Count && things[t]) things[t].Hit(GameTuning.I.mgDamage, car); return true;
                }
                case M.Swap: { int s = r.RByte(), dir = r.RSByte(), pick = r.RSByte(); var car = GameManager.I.player; if (!Crew || !Speaks(s) || seats[s] != Place.Roof || !car || !car.Ours) return true; if (dir != 0) car.Cycle(dir > 0 ? 1 : -1); else if (pick >= 0 && pick < GameTuning.Guns) car.Select(pick); return true; }
                case M.Gauges: { float turbo = r.RHalf(); int mines = r.RByte(); var c = new float[GameTuning.Guns]; for (int i = 0; i < c.Length; i++) c[i] = r.RHalf(); var car = GameManager.I.player; if (!fromHost || !Crew || !car || car.Ours) return true; car.car.turbo = turbo; car.mines = mines; Array.Copy(c, car.charge, c.Length); return true; }
            }
            return false;
        }
    }

    /// <summary>Where one gunner is aiming, as an offset from what the crosshair is on, so it stays true on a machine that sees that car a little further along.</summary>
    public class CrewAim
    {
        public Vehicle on, lk; public Vector3 off; public bool fire, big; public float heard, heat, next; public bool hot;
        public Vector3 At(Vehicle car) { return (on ? on.Center : car.Center) + off; }
        public void Clear() { on = lk = null; off = Vector3.forward * 40; fire = big = hot = false; heat = next = heard = 0; }
    }

    public partial class Vehicle
    {
        /// <summary>A person on this machine is looking through this car's gun. Not so for a driver whose friend has the roof gun.</summary>
        public bool InSeat { get { return manned && (remote || !CrewGuns.RoofTaken(this)); } }
        /// <summary>A gunner's bullet, dealt by the driver's machine.</summary>
        public void CrewShot(Vehicle o, Vector3 at) { if (!o.Alive || o.team == team) return; float d = GameTuning.I.mgDamage * mods.mg * mods.damage; o.Damage(d, this, at, "Side gun"); if (o.Alive) Proc(o, d); }
    }

    /// <summary>The gun seats of a shared car, on every machine: two side guns, whoever sits at them, and for a gunner the input, the view and the seat list.</summary>
    public class CrewGuns : MonoBehaviour
    {
        /// <summary>A test sits in the seat: aim at the nearest rival and hold everything.</summary>
        public static bool Test; public static CrewGuns I;
        Vehicle v; readonly Transform[] pivots = new Transform[2]; Place was = Place.Driver; float sendT, gaugeT; bool fired; RectTransform ui; readonly Text[] rows = new Text[Net.MaxPlayers]; Image heat; int barrel;
        static Net N { get { return Net.I; } }
        static bool Aboard(Vehicle v) { return Net.Crew && v && v.isPlayer; }
        /// <summary>This machine rides in the car and does not drive it.</summary>
        public static bool Rider(Vehicle v) { return Aboard(v) && v.remote; }
        public static bool RoofTaken(Vehicle v) { return Aboard(v) && N.Taken(Place.Roof); }
        static Place Mine { get { return N.seats[Mathf.Clamp(Net.Me, 0, Net.MaxPlayers - 1)]; } }
        static bool Side(Vehicle v) { return Rider(v) && Mine != Place.Roof && I; }
        /// <summary>The roof gunner's own aim must not be overwritten by the driver's older report of it.</summary>
        public static bool OwnAim(Vehicle v) { return Rider(v) && Mine == Place.Roof; }
        public static bool Scope(Vehicle v) { return !Side(v); }
        public static Transform Keep(Vehicle v) { return Side(v) ? I.pivots[Mine == Place.Left ? 0 : 1] : null; }
        public static bool Eye(Vehicle v, out Vector3 at) { at = default; if (!Side(v)) return false; var p = Keep(v); at = p.position + v.AimRotation * new Vector3(0, .5f, -1.05f); return true; }
        /// <summary>A gunner looks out all fight long, so the view is wider than a driver's quick aim.</summary>
        public static float Fov(Vehicle v, float usual) { return Rider(v) ? 64 : usual; }

        public static void Fit(Vehicle v) { for (int i = 0; i < Net.MaxPlayers; i++) Net.AimOf(i).Clear(); N.DealSeats(); var c = I = v.gameObject.AddComponent<CrewGuns>(); c.v = v; c.Build(); }
        void Build()
        {
            var b = v.rig.bounds; var steel = Assets.Surface("metal", new Color(.13f, .14f, .16f), .45f, .7f); var trim = Assets.Surface("metal", new Color(.95f, .62f, .15f), .4f, .2f); float y = Mathf.Lerp(b.min.y, b.max.y, .72f), z = b.center.z - .25f;
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1 : 1; var mount = new GameObject(s == 0 ? "Left gun" : "Right gun").transform; mount.SetParent(v.rig.body, false); mount.localPosition = new Vector3(b.center.x + side * (b.extents.x * .92f), y, z); Geo.Obj("Ring", Geo.Cylinder(.3f, .2f, 20), steel, mount, Vector3.zero, Quaternion.Euler(0, 0, side * 90)); Geo.Obj("Arm", Geo.Box(new Vector3(.34f, .1f, .1f)), trim, mount, new Vector3(side * .16f, .04f, 0), Quaternion.identity);
                var p = new GameObject("Pivot").transform; p.SetParent(mount, false); p.localPosition = new Vector3(side * .32f, .16f, 0); p.localRotation = Quaternion.Euler(0, side * 90, 0); pivots[s] = p;
                Geo.Obj("Breech", Soft.Box(new Vector3(.32f, .28f, .56f), .05f), steel, p, Vector3.zero, Quaternion.identity); Geo.Obj("Band", Geo.Box(new Vector3(.35f, .31f, .1f)), trim, p, new Vector3(0, 0, .12f), Quaternion.identity); Geo.Obj("Shield", Soft.Box(new Vector3(.62f, .4f, .06f), .02f), steel, p, new Vector3(0, .02f, .34f), Quaternion.identity);
                for (int k = -1; k <= 1; k += 2) { Geo.Obj("Barrel", Geo.Cylinder(.05f, .95f, 16), steel, p, new Vector3(k * .1f, .02f, .8f), Quaternion.Euler(90, 0, 0)); Geo.Obj("Tip", Geo.Cylinder(.075f, .16f, 16), steel, p, new Vector3(k * .1f, .02f, 1.26f), Quaternion.Euler(90, 0, 0)); }
            }
            foreach (var c in v.rig.body.GetComponentsInChildren<Collider>()) if (c.transform.IsChildOf(pivots[0].parent) || c.transform.IsChildOf(pivots[1].parent)) Destroy(c); v.rig.renderers = v.rig.root.GetComponentsInChildren<Renderer>(true);
        }
        void OnDestroy() { if (I == this) I = null; if (ui) Destroy(ui.gameObject); }

        // ---- a gunner's buttons
        static bool Held(Key k) { return Keyboard.current != null && Keyboard.current[k].isPressed; }
        static bool Gun { get { var p = Gamepad.current; return GameInput.Gun || p != null && p.rightTrigger.ReadValue() > .3f; } }
        static bool Big { get { var p = Gamepad.current; return Mouse.current != null && Mouse.current.rightButton.isPressed || Held(Key.V) || p != null && (p.leftTrigger.ReadValue() > .3f || p.leftShoulder.isPressed); } }
        static bool SeatDown { get { return Keyboard.current != null && Keyboard.current[Key.Tab].wasPressedThisFrame || Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame; } }

        void Update()
        {
            if (!v || !Net.Fight || !Net.Crew) return; var G = GameManager.I; bool live = G.Fighting && v.Alive; float dt = Time.deltaTime; if (!ui) Panel(); if (v.remote) Mind(live, dt); else { if ((gaugeT -= dt) <= 0) { gaugeT = .1f; N.SendGauges(v); } }
            foreach (var p in N.players)
            {
                if (p.slot == Net.Driver) continue; var a = Net.AimOf(p.slot); var seat = N.seats[p.slot]; bool me = p.slot == Net.Me; if (!me && Time.unscaledTime - a.heard > 1) a.fire = a.big = false; /* he went quiet: let go of the triggers */
                if (seat == Place.Roof && !v.remote) { v.manned = live; v.aimHit = a.At(v); v.lockOn = a.lk; v.Trigger(live && a.big); }
                if (seat == Place.Left || seat == Place.Right) { var piv = pivots[seat == Place.Left ? 0 : 1]; var to = a.At(v) - piv.position; if (to.sqrMagnitude > .1f) piv.rotation = Quaternion.RotateTowards(piv.rotation, Quaternion.LookRotation(to, v.transform.up), 720 * dt); }
                a.heat = Mathf.MoveTowards(a.heat, 0, dt * GameTuning.I.mgCool); if (a.hot && a.heat <= .35f) a.hot = false; if (live && a.fire && !a.hot && Time.time >= a.next) Shoot(p.slot, a, seat, me);
            }
            if (!v.remote && !N.Taken(Place.Roof)) { if (fired) { v.lockOn = null; v.manned = false; v.Trigger(false); } fired = false; } else fired = true; Say();
        }

        /// <summary>The gunner on this machine: look, aim, triggers, seat.</summary>
        void Mind(bool live, float dt)
        {
            var a = Net.AimOf(Net.Me); var seat = Mine; bool free = live && !GameManager.I.paused;
            if (seat != was) { was = seat; float y = v.transform.eulerAngles.y; v.aimYaw = seat == Place.Left ? y - 90 : seat == Place.Right ? y + 90 : y; v.aimPitch = 2; v.ShowSelf(true); AudioMan.UI("lock", .4f); }
            v.manned = v.Alive; if (ChaseCamera.I) ChaseCamera.I.lookBack = false; bool f0 = a.fire, b0 = a.big;
            if (free) { var d = GameInput.Aim * (ChaseCamera.I.cam.fieldOfView / 62); v.aimYaw += d.x; v.aimPitch = Mathf.Clamp(v.aimPitch - d.y, -55, 32); if (Test) Bot(); }
            if (seat != Place.Roof) { float car = v.transform.eulerAngles.y, rel = Mathf.DeltaAngle(car, v.aimYaw); rel = seat == Place.Left ? (rel > 90 ? -172 : Mathf.Clamp(rel, -172, -8)) : (rel < -90 ? 172 : Mathf.Clamp(rel, 8, 172)); v.aimYaw = car + rel; }
            Look(a, seat); a.fire = free && (Test || Gun); a.big = free && seat == Place.Roof && (Test ? Mathf.Repeat(Time.time, 1) < .5f : Big);
            if (free && SeatDown) N.AskSeat(); if (free && seat == Place.Roof) { int c = GameInput.Cycle, s = GameInput.Slot; if (c != 0) N.SendSwap(c, -1); else if (s >= 0) for (int i = 0; i < GameTuning.Guns; i++) if (v.level[i] > 0 && s-- == 0) { N.SendSwap(0, i); break; } }
            bool edge = f0 != a.fire || b0 != a.big; if (edge || (sendT -= Time.unscaledDeltaTime) <= 0) { sendT = 1 / 30f; N.SendAim(a, v, edge); }
        }
        void Look(CrewAim a, Place seat)
        {
            Vector3 eye = v.Eye, dir = v.AimRotation * Vector3.forward; var w = GameTuning.I.weapons[Mathf.Max(0, v.current)]; float max = seat == Place.Roof && w.gravity > 0 ? 72 : 210; a.on = a.lk = null; var at = eye + dir * max;
            if (Vehicle.Trace(eye, dir, max, 0, v, out var h)) { at = h.point; var o = h.rigidbody ? h.rigidbody.GetComponent<Vehicle>() : null; if (o && o.Alive && o.netId < Net.MaxCars) a.on = o; } if ((at - eye).magnitude < 3) at = eye + dir * 3; a.off = at - (a.on ? a.on.Center : v.Center); if (seat != Place.Roof) return; v.aimHit = at;
            float best = w.homing > 60 ? 14 : 7; if (w.homing > 0 && v.mods.Scoped) foreach (var o in GameManager.I.vehicles) { if (!o || !o.Alive || o.team == v.team) continue; var to = o.Center - eye; float an = Vector3.Angle(dir, to); if (an < best && to.magnitude < 170 && !Physics.Linecast(eye, o.Center + Vector3.up * .5f, Layers.World, QueryTriggerInteraction.Ignore)) { best = an; a.lk = o; } } v.lockOn = a.lk;
        }
        void Bot()
        {
            Vehicle t = null; float bd = 90; foreach (var o in GameManager.I.vehicles) { if (!o || !o.Alive || o.team == v.team) continue; float d = Vector3.Distance(o.Center, v.Center); if (d < bd) { bd = d; t = o; } } if (!t) return; var to = t.Center - v.Eye; v.aimYaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; v.aimPitch = -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
        }

        /// <summary>One bullet. On the gunner's own machine it runs down the middle of the picture and counts; everywhere else it only looks.</summary>
        void Shoot(int slot, CrewAim a, Place seat, bool me)
        {
            var T = GameTuning.I; a.next = Time.time + T.mgInterval * 1.05f; a.heat += T.mgHeat * .9f; if (a.heat >= 1) { a.heat = 1; a.hot = true; if (me) AudioMan.UI("empty"); return; }
            var at = a.At(v); barrel = -barrel; if (barrel == 0) barrel = 1; Vector3 m; if (seat == Place.Roof) { var root = v.rig.socket.position; var r0 = Quaternion.LookRotation(at - root); m = root + r0 * new Vector3(barrel * .3f, .35f, .9f); } else m = pivots[seat == Place.Left ? 0 : 1].TransformPoint(new Vector3(barrel * .1f, .02f, 1.4f));
            var eye = me ? v.Eye : m; var dir = Quaternion.Euler(Random.insideUnitSphere * .8f) * (at - eye).normalized; var end = eye + dir * T.mgRange;
            if (Vehicle.Trace(eye, dir, T.mgRange, me ? .2f : 0, v, out var h)) { end = h.point; FX.Sparks(h.point, h.normal, 2); if (me) { var o = h.rigidbody ? h.rigidbody.GetComponent<Vehicle>() : null; if (o) { if (o.Alive && o.team != v.team) N.SendGunHit(o, h.point, null); } else { var d = h.collider.GetComponentInParent<Destructible>(); if (d) N.SendGunHit(null, h.point, d); } } }
            FX.Tracer(m, end, Color.Lerp(Net.SeatColor(slot), Color.white, .4f)); FX.Muzzle(m, (end - m).normalized, me ? .5f : .8f); AudioMan.Play("mg", m, me ? .3f : .24f, Random.Range(.98f, 1.1f), 70); if (me) Haptics.Tick(.2f);
        }

        // ---- who sits where
        void Panel()
        {
            if (!HUD.I || !HUD.I.canvas) return; ui = Kit.Fill(HUD.I.canvas.transform, "Crew"); ui.SetAsFirstSibling(); for (int i = 0; i < Net.MaxPlayers; i++) { var row = Kit.Rect(ui, "Row", Kit.LC, new Vector2(30, 150 - i * 44), new Vector2(420, 40)); row.gameObject.AddComponent<Image>().color = new Color(.05f, .045f, .04f, .6f); rows[i] = Kit.Txt(row, "", 26, Kit.Paper, Kit.LC, new Vector2(10, 0), new Vector2(400, 36), TextAnchor.MiddleLeft, true, true); }
            if (v.remote) { heat = Kit.Img(ui, null, Kit.Amber, Kit.CC, new Vector2(0, -70), new Vector2(0, 5)); Kit.Img(ui, null, new Color(0, 0, 0, .6f), Kit.LC, new Vector2(20, 148 - Net.MaxPlayers * 44), new Vector2(610, 36)); Kit.Txt(ui, "Left click: machine gun.  Right click: roof gun.  Tab: change seat", 22, Kit.Paper, Kit.LC, new Vector2(30, 150 - Net.MaxPlayers * 44), new Vector2(760, 30), TextAnchor.MiddleLeft, false, true); }
        }
        void Say()
        {
            if (!ui) return; ui.gameObject.SetActive(HUD.I && !Sight.On); for (int i = 0; i < Net.MaxPlayers; i++) { var p = i < N.players.Count ? N.players[i] : null; rows[i].text = p == null ? "" : p.name + "  <color=#BDB4A4>" + Coop.SeatName[(int)N.seats[p.slot]] + (p.slot == Net.Driver && !N.Taken(Place.Roof) ? " + ROOF" : "") + "</color>"; rows[i].transform.parent.GetComponent<Image>().enabled = p != null; if (p != null) rows[i].color = Net.SeatColor(p.slot); }
            if (heat) { var a = Net.AimOf(Net.Me); heat.rectTransform.sizeDelta = new Vector2(120 * a.heat, 5); heat.color = a.hot ? Kit.Red : Kit.Amber; }
        }
    }
}
