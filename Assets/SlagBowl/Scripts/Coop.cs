using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SlagBowl
{
    public enum Seat { Driver, Left, Right, Roof }

    /// <summary>One person in a couch co-op run, with the controller they joined on (or the keyboard and mouse).</summary>
    public class CoopPlayer
    {
        public int index; public Gamepad pad; public bool keys; public Seat home, seat; public Vector2 cross; public float heat; public bool hot, test;
        public Color Color { get { return Coop.Colors[index]; } }
        public string Name { get { return "P" + (index + 1); } }
        bool K(Key k) { return keys && Keyboard.current != null && Keyboard.current[k].isPressed; }
        bool KD(Key k) { return keys && Keyboard.current != null && Keyboard.current[k].wasPressedThisFrame; }
        public bool Fire { get { return test || (pad != null ? pad.rightTrigger.ReadValue() > .3f || pad.rightShoulder.isPressed : keys && Mouse.current != null && Mouse.current.leftButton.isPressed); } }
        public bool SwapDown { get { return pad != null ? pad.buttonNorth.wasPressedThisFrame : KD(Key.Tab); } }
        public int Cycle { get { int c = 0; if (pad != null) { if (pad.dpad.right.wasPressedThisFrame) c++; if (pad.dpad.left.wasPressedThisFrame) c--; } if (KD(Key.E)) c++; if (KD(Key.Q)) c--; return c; } }
        /// <summary>Crosshair movement in canvas units this frame.</summary>
        public Vector2 Move(float dt)
        {
            var a = Vector2.zero; if (pad != null) { var s = pad.rightStick.ReadValue(); if (s.magnitude < .12f) s = pad.leftStick.ReadValue(); float m = s.magnitude; if (m > .12f) a += s * Mathf.Pow(m, 1.4f) * 1500 * dt; }
            if (keys && Mouse.current != null) a += Mouse.current.delta.ReadValue() * 1.1f; return a;
        }
    }

    /// <summary>Couch co-op: up to four people share one SWAT van. P1 drives, the others work the side guns and the roof gun.</summary>
    public static class Coop
    {
        public static bool Starting;
        public static readonly List<CoopPlayer> Players = new List<CoopPlayer>();
        public static readonly Color[] Colors = { new Color(.37f, .88f, 1), new Color(1, .76f, .2f), new Color(.45f, 1, .55f), new Color(1, .4f, .85f) };
        public static readonly Seat[] Order = { Seat.Driver, Seat.Left, Seat.Right, Seat.Roof };
        public static readonly string[] SeatName = { "DRIVER", "LEFT GUN", "RIGHT GUN", "ROOF GUN" };
        /// <summary>True during a co-op run; input is then split between the players' own controllers.</summary>
        public static bool Active { get { var G = GameManager.I; return G && !G.match && G.run != null && G.run.coop > 0 && Players.Count > 0; } }
        public static CoopPlayer Driver { get { return Players.Count > 0 ? Players[0] : null; } }
        public static bool DriverKeys { get { return !Active || Driver.keys; } }
        public static Gamepad DriverPad { get { return Active ? Driver.pad : Gamepad.current; } }
        /// <summary>A gunner holding the roof gun, if anyone is; otherwise the driver fires it on auto-aim.</summary>
        public static CoopPlayer Roof { get { if (!Active) return null; foreach (var p in Players) if (p.seat == Seat.Roof) return p; return null; } }

        public static bool Joined(Gamepad g) { foreach (var p in Players) if (g != null && p.pad == g) return true; return false; }
        public static bool KeysJoined { get { foreach (var p in Players) if (p.keys) return true; return false; } }
        public static CoopPlayer Join(Gamepad g, bool keys)
        {
            if (Players.Count >= 4) return null; var p = new CoopPlayer { index = Players.Count, pad = g, keys = keys }; p.home = p.seat = Order[p.index]; p.cross = new Vector2(p.home == Seat.Left ? -380 : p.home == Seat.Right ? 380 : 0, 60); Players.Add(p); return p;
        }
        public static void Leave() { Players.Clear(); }

        /// <summary>The van: a Mastodon chassis with twice the armor, slower and heavier.</summary>
        public static VehicleDef VanDef
        {
            get
            {
                if (van != null) return van; var b = GameTuning.I.vehicles[5]; van = JsonUtility.FromJson<VehicleDef>(JsonUtility.ToJson(b)); van.armor = b.armor * 2; van.topSpeed = b.topSpeed - 2.5f; van.accel = b.accel - 2; van.turn = b.turn * .92f; van.mass = b.mass * 1.3f; return van;
            }
        }
        static VehicleDef van;
        /// <summary>Enemy toughness for the number of people playing.</summary>
        public static float EnemyArmor { get { return Active ? 1 + .25f * (Players.Count - 1) : Net.Tough(.25f); } }
        public static float EnemyDamage { get { return Active ? 1 + .1f * (Players.Count - 1) : Net.Tough(.1f); } }
    }

    /// <summary>The SWAT van body, its two side guns, and each gunner's crosshair. Lives on the player's Vehicle in co-op runs.</summary>
    public class SwatVan : MonoBehaviour
    {
        Vehicle v; Transform[] guns = new Transform[2], pivots = new Transform[2]; float[] next = new float[2]; float clock; Light[] bar = new Light[2]; Renderer[] lamps = new Renderer[2];
        RectTransform ui; readonly Dictionary<CoopPlayer, (Image ring, Text tag)> marks = new Dictionary<CoopPlayer, (Image, Text)>(); readonly List<(CoopPlayer p, Text t, Image heat)> rows = new List<(CoopPlayer, Text, Image)>();

        public static SwatVan Fit(Vehicle v) { var s = v.gameObject.AddComponent<SwatVan>(); s.v = v; s.Build(); return s; }

        void Build()
        {
            var b = v.rig.bounds; var body = v.rig.body; float socketZ = v.rig.socket.localPosition.z; var navy = Assets.Surface("metal", new Color(.07f, .1f, .17f), .35f, .55f); var white = Assets.Surface("", new Color(.88f, .9f, .92f), .3f); var dark = Assets.Surface("metal", new Color(.12f, .12f, .13f), .3f, .7f);
            float z0 = b.min.z + .15f, z1 = Mathf.Min(socketZ - .9f, b.max.z - 1.2f), y0 = Mathf.Lerp(b.min.y, b.max.y, .42f), y1 = b.max.y + .35f, w = b.size.x * .98f, zc = (z0 + z1) / 2, len = z1 - z0;
            void Box(string n, Material m, Vector3 at, Vector3 s) { var g = Geo.Obj(n, Geo.Box(s), m, body, at, Quaternion.identity); g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; }
            Box("Armor box", navy, new Vector3(0, (y0 + y1) / 2, zc), new Vector3(w, y1 - y0, len)); Box("Stripe L", white, new Vector3(-w / 2 - .02f, y0 + (y1 - y0) * .55f, zc), new Vector3(.04f, .28f, len * .92f)); Box("Stripe R", white, new Vector3(w / 2 + .02f, y0 + (y1 - y0) * .55f, zc), new Vector3(.04f, .28f, len * .92f));
            Box("Roof rail", dark, new Vector3(0, y1 + .06f, zc), new Vector3(w * .9f, .12f, len * .9f)); Box("Rear door", dark, new Vector3(0, (y0 + y1) / 2, z0 - .03f), new Vector3(w * .82f, (y1 - y0) * .85f, .06f));
            for (int s = 0; s < 2; s++)
            {   // light bar on the cab roof, red one side, blue the other
                var c = s == 0 ? new Color(1, .1f, .08f) : new Color(.15f, .35f, 1); var lamp = Geo.Obj("Lamp", Geo.Box(new Vector3(.55f, .16f, .3f)), Assets.Surface("", c, .5f, 0, 3), body, new Vector3((s * 2 - 1) * .35f, b.max.y + .12f, z1 + .4f), Quaternion.identity); lamps[s] = lamp.GetComponent<Renderer>();
                var l = new GameObject("Bar light").AddComponent<Light>(); l.transform.SetParent(lamp.transform, false); l.type = LightType.Point; l.color = c; l.range = 9; l.intensity = 0; l.shadows = LightShadows.None; bar[s] = l;
            }
            for (int s = 0; s < 2; s++)
            {   // side guns: a ring mount on each flank with twin barrels
                float side = s == 0 ? -1 : 1; var mount = new GameObject(s == 0 ? "Left gun" : "Right gun").transform; mount.SetParent(body, false); mount.localPosition = new Vector3(side * (w / 2 + .1f), y1 - .1f, zc + len * .15f);
                Geo.Obj("Ring", Geo.Cylinder(.42f, .22f, 12), dark, mount, Vector3.zero, Quaternion.Euler(0, 0, side * 90));
                var p = new GameObject("Pivot").transform; p.SetParent(mount, false); p.localPosition = new Vector3(side * .25f, .15f, 0); p.localRotation = Quaternion.Euler(0, side * 90, 0); pivots[s] = p;
                Geo.Obj("Breech", Geo.Box(new Vector3(.38f, .32f, .6f)), navy, p, Vector3.zero, Quaternion.identity); Geo.Obj("Shield", Geo.Box(new Vector3(.75f, .5f, .07f)), dark, p, new Vector3(0, .12f, .32f), Quaternion.identity);
                for (int k = -1; k <= 1; k += 2) Geo.Obj("Barrel", Geo.Cylinder(.06f, 1.1f, 8), dark, p, new Vector3(k * .1f, .02f, .8f), Quaternion.Euler(90, 0, 0)); guns[s] = p;
            }
            v.rig.renderers = v.rig.root.GetComponentsInChildren<Renderer>();
        }

        void Panel()
        {
            if (!HUD.I || !HUD.I.canvas) return; ui = Kit.Fill(HUD.I.canvas.transform, "Co-op"); ui.SetAsFirstSibling(); float y = 0;
            foreach (var p in Coop.Players)
            {
                var row = Kit.Rect(ui, p.Name, Kit.LC, new Vector2(30, 150 - y), new Vector2(330, 40)); Kit.Img(row, null, p.Color, Kit.LC, new Vector2(0, 0), new Vector2(8, 34)); var t = Kit.Txt(row, "", 26, Kit.Paper, Kit.LC, new Vector2(20, 0), new Vector2(300, 34), TextAnchor.MiddleLeft, true, true); var h = Kit.Img(row, null, p.Color, Kit.LC, new Vector2(20, -19), new Vector2(0, 4)); rows.Add((p, t, h)); y += 46;
                if (p.home == Seat.Driver) continue; var ring = Kit.Img(ui, "Tex/ui_reticle", p.Color, Kit.CC, p.cross, new Vector2(54, 54)); var tag = Kit.Txt(ring.transform, p.Name, 20, p.Color, Kit.CC, new Vector2(0, -42), new Vector2(60, 24), TextAnchor.MiddleCenter, true, true); marks[p] = (ring, tag);
            }
            Kit.Txt(ui, "Y / Tab: take or leave the roof gun", 20, Kit.Dim, Kit.LC, new Vector2(30, 150 - y - 6), new Vector2(420, 26), TextAnchor.MiddleLeft, false, true);
        }

        void OnDestroy() { if (ui) Destroy(ui.gameObject); }

        void Update()
        {
            if (!v || !Coop.Active) return; if (!ui) Panel(); float dt = Time.unscaledDeltaTime; clock += Time.deltaTime; bool live = GameManager.I.Fighting && v.Alive && Time.timeScale > 0 && !GameManager.I.paused;
            // light bar flashes red, blue, red, blue
            float t = Time.time * 3.2f % 2; for (int s = 0; s < 2; s++) { bool on = (t < 1) == (s == 0) && Mathf.Repeat(t, 1) % .5f < .32f; bar[s].intensity = on ? 9 : 0; }
            var cam = ChaseCamera.I ? ChaseCamera.I.cam : null; Vector2 size = ui ? ui.rect.size : new Vector2(1920, 1080); var roof = Coop.Roof;
            foreach (var p in Coop.Players)
            {
                if (p.home == Seat.Driver) continue;
                if (live && p.SwapDown) { if (p.seat == Seat.Roof) p.seat = p.home == Seat.Roof ? Seat.Roof : p.home; else if (roof == null) { p.seat = Seat.Roof; roof = p; AudioMan.UI("lock", .4f); } }
                p.cross += p.Move(dt); p.cross = new Vector2(Mathf.Clamp(p.cross.x, -size.x / 2 + 40, size.x / 2 - 40), Mathf.Clamp(p.cross.y, -size.y / 2 + 40, size.y / 2 - 40));
                p.heat = Mathf.MoveTowards(p.heat, 0, dt * GameTuning.I.mgCool); if (p.hot && p.heat <= .35f) p.hot = false;
                if (!live || !cam) continue; var aim = Aim(p, cam, size, out var lockOn);
                if (p.seat == Seat.Roof) { v.target = lockOn; v.aimPoint = aim; v.Trigger(p.Fire); int c = p.Cycle; if (c != 0) v.Cycle(c); }
                else Side(p.seat == Seat.Left ? 0 : 1, p, aim, lockOn, dt);
            }
            if (roof == null) v.aimPoint = null;
            // panel and crosshairs
            foreach (var r in rows) { var s = r.p.seat; r.t.text = r.p.Name + "  " + Coop.SeatName[(int)s] + (r.p.home == Seat.Driver && roof == null ? " + ROOF" : ""); r.t.color = r.p.hot ? Kit.Red : Kit.Paper; r.heat.rectTransform.sizeDelta = new Vector2(r.p.home == Seat.Driver ? 0 : 200 * r.p.heat, 4); }
            foreach (var kv in marks) { var (ring, tag) = kv.Value; ring.enabled = tag.enabled = live && ChaseCamera.I && ChaseCamera.I.Cine < .05f; ring.rectTransform.anchoredPosition = kv.Key.cross; ring.rectTransform.localScale = Vector3.one * (kv.Key.seat == Seat.Roof ? 1.35f : 1); tag.text = kv.Key.Name + (kv.Key.seat == Seat.Roof ? " ROOF" : ""); }
        }

        /// <summary>Where a gunner's crosshair points in the world, pulled onto a rival close to it.</summary>
        Vector3 Aim(CoopPlayer p, Camera cam, Vector2 size, out Vehicle lockOn)
        {
            var sp = new Vector2((p.cross.x / size.x + .5f) * Screen.width, (p.cross.y / size.y + .5f) * Screen.height); lockOn = null; float best = 80f * Screen.height / 1080;
            foreach (var o in GameManager.I.vehicles) { if (!o || !o.Alive || o.team == v.team) continue; var q = cam.WorldToScreenPoint(o.Center); if (q.z < 0) continue; float d = Vector2.Distance(sp, q); if (d < best) { best = d; lockOn = o; } }
            if (lockOn) return lockOn.Center + lockOn.car.Body.linearVelocity * .08f;
            var ray = cam.ScreenPointToRay(sp); return Vehicle.Trace(ray.origin, ray.direction, 220, 0, v, out var h) ? h.point : ray.origin + ray.direction * 140;
        }

        void Side(int s, CoopPlayer p, Vector3 aim, Vehicle lockOn, float dt)
        {
            var piv = pivots[s]; var mount = piv.parent; var to = aim - piv.position; float side = s == 0 ? -1 : 1;
            // each gun covers its own flank: from straight ahead, round its side, to straight behind
            var l = v.transform.InverseTransformDirection(to); float yaw = Mathf.Atan2(l.x, l.z) * Mathf.Rad2Deg; yaw = side > 0 ? Mathf.Clamp(yaw, 5, 175) : Mathf.Clamp(yaw, -175, -5); float pitch = Mathf.Clamp(-Mathf.Atan2(l.y, new Vector2(l.x, l.z).magnitude) * Mathf.Rad2Deg, -30, 15);
            var want = v.transform.rotation * Quaternion.Euler(pitch, yaw, 0); piv.rotation = Quaternion.RotateTowards(piv.rotation, want, 540 * dt);
            if (!p.Fire || p.hot || clock < next[s]) return; var T = GameTuning.I; next[s] = clock + T.mgInterval * 1.05f; p.heat += T.mgHeat * .9f; if (p.heat >= 1) { p.heat = 1; p.hot = true; AudioMan.UI("empty"); return; }
            var m = piv.TransformPoint(new Vector3((Time.frameCount % 2 * 2 - 1) * .1f, .02f, 1.4f)); var dir = Quaternion.Euler(Random.insideUnitSphere * 1.1f) * piv.forward; var end = m + dir * T.mgRange;
            if (Vehicle.Trace(m, dir, T.mgRange, 0, v, out var h))
            {
                end = h.point; var o = h.rigidbody ? h.rigidbody.GetComponent<Vehicle>() : null; if (o && o.team != v.team) { o.Damage(T.mgDamage * v.mods.mg * v.mods.damage, v, h.point, "Side gun"); }
                var d = h.collider.GetComponentInParent<Destructible>(); if (d) d.Hit(T.mgDamage, v); FX.Sparks(h.point, h.normal, 2);
            }
            FX.Tracer(m, end, Color.Lerp(p.Color, Color.white, .4f)); FX.Muzzle(m, dir, .8f); AudioMan.Play("mg", m, .26f, Random.Range(.98f, 1.1f), 70);
        }
    }
}
