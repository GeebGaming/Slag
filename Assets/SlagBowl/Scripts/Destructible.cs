using UnityEngine;

namespace SlagBowl
{
    /// <summary>Barrels, wooden boxes, depots and targets. Barrels chain-react and credit whoever lit them. Boxes burst when a car touches them, without slowing it, and can hold scrap, ammo or armor.
    /// This class needs a file of its own: in Combat.cs the set piece prefabs lost their link to it, which left their boxes solid.</summary>
    public class Destructible : MonoBehaviour
    {
        public float hp = 12, maxHp = 12; public bool explosive, depot, target; public System.Action popped; public Color dust = Color.grey; bool dead; Vehicle by; Vector3 push;
        /// <summary>A wooden box: nothing that explodes, and not a goal of the fight.</summary>
        public bool Wood { get { return !explosive && !depot && !target; } }
        public void Hit(float d, Vehicle who, bool told = false) { if (Net.Fight && !told && (who ? who.remote : !Net.Hosting)) return; /* the machine that broke it says so */ if (dead || depot && (who == null || !who.isPlayer && !who.human || !GameManager.I.Fighting)) return; if (depot && !told) HUD.Depot(this); if (depot && Net.Follows) { Net.DepotHit(this, d, who); return; } hp -= d; if (depot) Net.DepotHp(this); by = who; if (hp <= 0) { dead = true; Invoke(nameof(Pop), explosive ? Random.Range(.04f, .18f) : 0); } }

        static readonly Collider[] cols = new Collider[64], above = new Collider[16]; static float nextSound;
        /// <summary>Called before every physics step: bursts the boxes this car is about to touch. They are gone before the physics sees a contact, so the car keeps all its speed.</summary>
        public static void Plow(Vehicle v, Rigidbody body, float dt)
        {
            var vel = body.linearVelocity; float s = vel.magnitude; if (s < .5f) return; var t = v.transform; var ahead = t.InverseTransformDirection(vel) * dt * 1.6f; var b = v.rig.bounds;
            var half = b.extents + new Vector3(Mathf.Abs(ahead.x), Mathf.Abs(ahead.y), Mathf.Abs(ahead.z)) * .5f + Vector3.one * .15f;
            int n = Physics.OverlapBoxNonAlloc(t.TransformPoint(b.center + ahead * .5f), half, cols, t.rotation, 1 << 0 | 1 << Layers.Prop, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) { var d = cols[i].GetComponentInParent<Destructible>(); if (!d || d.dead || !d.Wood || s < 2.5f && d.GetComponent<Rigidbody>()) continue; d.dead = true; d.by = v; d.push = vel; d.Pop(); }
        }

        /// <summary>It broke at another machine.</summary>
        public void NetPop(Vehicle v) { if (dead) return; dead = true; by = v; if (v) push = v.car.PrevVelocity; Net.Quiet = true; try { Pop(); } finally { Net.Quiet = false; } }
        void Pop()
        {
            Net.Popped(this, by);
            Vector3 p = transform.position + Vector3.up * .6f; if (Wood) p = Burst(); foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false; if (popped != null) popped();
            if (target) { FX.Dust(p, 8, 1.3f); FX.Explosion(p, 1.1f, null); AudioMan.Play("crash", p, .6f, 1.5f); if (Application.isPlaying) Destroy(gameObject); else DestroyImmediate(gameObject); return; }
            if (depot) { FX.Explosion(p, 11, "explosion_big"); Explode.Damage(p, 11, 45, 10, by, null, "Fuel depot"); GameManager.I.enc.DepotDown(this); } else if (explosive) { FX.Explosion(p, 7.5f); Explode.Damage(p, 8, 34, 9, by, null, "Barrel"); }
            if (Application.isPlaying) Destroy(gameObject); else DestroyImmediate(gameObject);
        }

        /// <summary>Planks, dust, loot, and whatever stood on top comes down.</summary>
        Vector3 Burst()
        {
            var own = GetComponentInChildren<Collider>(); var b = own ? own.bounds : new Bounds(transform.position, Vector3.one); var p = b.center;
            int n = Physics.OverlapBoxNonAlloc(p + Vector3.up * (b.extents.y + .3f), new Vector3(b.extents.x * .8f, .25f, b.extents.z * .8f), above, Quaternion.identity, 1 << 0 | 1 << Layers.Prop, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) { var d = above[i].GetComponentInParent<Destructible>(); if (!d || d == this || d.dead || !d.Wood && !d.explosive) continue; var rb = d.GetComponent<Rigidbody>(); if (!rb) rb = Prop.Loosen(d.gameObject, 60, d.explosive ? PropKind.Can : PropKind.Box).body; rb.WakeUp(); }
            if (!Application.isPlaying) return p;
            var G = GameManager.I; var pl = G ? G.player : null; float size = Mathf.Clamp(b.size.y, .6f, 2.2f); FX.Dust(p, 6, size * .8f); if (Time.time >= nextSound) { nextSound = Time.time + .05f; AudioMan.Play("crash", p, .5f, Random.Range(1.2f, 1.45f), 70); }
            if (!pl || (pl.Center - p).sqrMagnitude < 70 * 70) for (int i = 0; i < (Perf.Low ? 3 : 7); i++)
            {
                var g = Geo.Obj("Plank", Soft.Box(new Vector3(.22f, .07f, .8f) * size, .02f), Assets.Flat(i % 3 == 0 ? 0x8A6238 : 0xC79A5E), null, p + Random.insideUnitSphere * size * .4f, Random.rotation); g.layer = Layers.Debris; g.AddComponent<BoxCollider>(); var r = g.AddComponent<Rigidbody>(); r.mass = .4f;
                r.linearVelocity = push * Random.Range(.4f, 1.05f) + Random.insideUnitSphere * 6 + Vector3.up * 4; r.angularVelocity = Random.insideUnitSphere * 18; Destroy(g, Random.Range(1.6f, 2.8f));
            }
            if (by && by.isPlayer && G && G.Fighting) Loot(G, p); return p;
        }
        void Loot(GameManager G, Vector3 p)
        {
            var T = GameTuning.I; float x = Random.value; if (x < T.boxArmor) { ScrapBit.Gift(p, 2); return; } x -= T.boxArmor; if (x < T.boxAmmo) { ScrapBit.Gift(p, 1); return; } x -= T.boxAmmo;
            if (x >= T.boxScrap || G.match || !G.arena || G.arena.boxScrap >= T.boxScrapMax) return; int n = Mathf.Min(Random.Range(2, 5), T.boxScrapMax - G.arena.boxScrap); G.arena.boxScrap += n; ScrapBit.Burst(p, n, true);
        }

        void OnCollisionEnter(Collision c)
        {
            if (!c.rigidbody) return; float s = c.relativeVelocity.magnitude; var v = c.rigidbody.GetComponent<Vehicle>();
            if (GetComponent<Rigidbody>()) { if (v ? !explosive && s < 13 : s < 14) return; } // loose ones get knocked about first; only a hard hit breaks them
            if (s > 5) Hit(depot ? 25 : explosive ? 4 : 99, v);
        }
    }
}
