using System.Collections.Generic;
using UnityEngine;

namespace CrashCrew
{
    /// <summary>
    /// The main menu's background: AI cars fighting a free-for-all in the Salvage Yard, seen from high above at a slight angle,
    /// with the camera drifting slowly after the action. Wrecks clear away and fresh cars roll in so it never runs dry.
    /// Runs only on menu pages that don't need the showroom; phones get fewer cars.
    /// </summary>
    public class Attract : MonoBehaviour
    {
        static Attract I; public static bool On { get { return I && I.on; } }
        bool on; readonly List<Vehicle> cars = new List<Vehicle>(); readonly Dictionary<Vehicle, float> dead = new Dictionary<Vehicle, float>();
        float spawnT, yaw, height, pickT; Vector3 look; bool snapped; Vehicle a, b; int Want { get { return Perf.Low ? 4 : 6; } }

        /// <summary>Start (or keep) the background derby.</summary>
        public static void Begin()
        {
            var G = GameManager.I; if (!G || G.phase != GameManager.Phase.Menu || !G.arena || Intro.Live) return;
            if (!I) I = new GameObject("Attract derby").AddComponent<Attract>(); if (I.on) return;
            I.on = true; G.attract = true; I.snapped = false; I.yaw = Random.Range(0, 360f); for (int i = 0; i < I.Want; i++) I.Spawn(true);
        }
        /// <summary>Clear the background derby away (the showroom, a run or the intro needs the arena).</summary>
        public static void End()
        {
            if (!I || !I.on) return; I.on = false; var G = GameManager.I; if (G) { G.attract = false; foreach (var v in I.cars) if (v) G.vehicles.Remove(v); }
            foreach (var v in I.cars) if (v) Destroy(v.gameObject); I.cars.Clear(); I.dead.Clear(); FX.Clear();
        }

        void Spawn(bool start)
        {
            var G = GameManager.I; var T = GameTuning.I; Vector3 p = Vector3.zero; float best = -1;
            for (int k = 0; k < 12; k++) { var q = G.arena.nav.Random(); if (q.y > 1.5f || q.magnitude > G.arena.half * .8f) continue; float m = 1e9f; foreach (var o in cars) if (o && o.Alive) m = Mathf.Min(m, (o.transform.position - q).sqrMagnitude); if (m > best) { best = m; p = q; } }
            if (best < 0) return; int c = Random.Range(0, T.vehicles.Length); var def = T.vehicles[c]; if (def.name == MechBoss.Name) def = T.vehicles[0];
            var style = (Style)Random.Range(0, 4); var rot = Quaternion.LookRotation(new Vector3(-p.x, 0, -p.z) + Random.insideUnitSphere * 8 + Vector3.forward * .01f);
            var v = Vehicle.Spawn(def, GameTuning.Paints[Random.Range(0, GameTuning.Paints.Length)], p + Vector3.up * (start ? .6f : 6), rot, GameManager.Drivers[Random.Range(0, GameManager.Drivers.Length)], false, new Mods(), def.armor * T.armorScale * .55f, 100 + cars.Count + Random.Range(0, 9999), c < PackModel.Kit.Length ? PackModel.Kit[c] : -1);
            v.Give((int)def.weapon, 1); var ai = v.gameObject.AddComponent<AIDriver>(); ai.Init(v, new EnemyKind { name = v.driver, near = AIDriver.Near(style), gun = true }); ai.style = style; ai.fireDelay = 1.5f;
            cars.Add(v); G.vehicles.Add(v); if (!start) FX.Dust(p, 6, 1.2f);
        }

        void Update()
        {
            if (!on) return; var G = GameManager.I;
            if (!G || G.phase != GameManager.Phase.Menu || Intro.Live || !G.arena) { End(); return; }
            int alive = 0; float now = Time.time;
            for (int i = cars.Count - 1; i >= 0; i--)
            {
                var v = cars[i]; if (!v) { cars.RemoveAt(i); continue; } if (v.Alive) { alive++; continue; }
                if (!dead.TryGetValue(v, out float at)) dead[v] = now; else if (now - at > 9) { dead.Remove(v); G.vehicles.Remove(v); cars.RemoveAt(i); Destroy(v.gameObject); }
            }
            // a fresh challenger rolls in a few seconds after each wreck
            if (alive < Want) { spawnT -= Time.deltaTime; if (spawnT <= 0) { spawnT = Random.Range(2.5f, 4.5f); Spawn(false); } } else spawnT = 3;
        }

        void LateUpdate()
        {
            if (!on) return; var G = GameManager.I; var cam = G.cam; if (!cam || cam.target) return;
            // follow the closest pair of cars (they are the ones trading blows), switching to a new pair every so often
            float dt0 = Time.unscaledDeltaTime; pickT -= dt0; if (pickT <= 0 || !a || !b || !a.Alive || !b.Alive) { pickT = Random.Range(7f, 11f); a = b = null; float bd = 1e9f; for (int i = 0; i < cars.Count; i++) for (int j = i + 1; j < cars.Count; j++) { var x = cars[i]; var y = cars[j]; if (!x || !y || !x.Alive || !y.Alive) continue; float d = (x.transform.position - y.transform.position).sqrMagnitude; if (d < bd) { bd = d; a = x; b = y; } } }
            Vector3 mid = a && b ? (a.transform.position + b.transform.position) * .5f : Vector3.zero; mid.y = 0; mid = Vector3.ClampMagnitude(mid, G.arena.half * .6f);
            float dt = Time.unscaledDeltaTime; yaw += dt * 2.2f; var rot = Quaternion.Euler(0, yaw, 0);
            // the menu sits on the left of the screen, so aim a little left of the action and the cars fill the open right side
            var want = mid - rot * Vector3.right * 11; look = snapped ? Vector3.Lerp(look, want, 1 - Mathf.Exp(-dt * .8f)) : want;
            height = Mathf.Lerp(snapped ? height : 44, 40 + Mathf.Sin(Time.unscaledTime * .07f) * 5, snapped ? dt * .5f : 1); snapped = true;
            var eye = look + rot * new Vector3(0, height, -height * .7f); cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye)); cam.cam.fieldOfView = 44;
        }
    }
}
