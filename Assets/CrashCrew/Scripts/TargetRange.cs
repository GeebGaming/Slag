using System.Collections.Generic;
using UnityEngine;

namespace CrashCrew
{
    /// <summary>The target range: a scrapyard shooting gallery. Smash every target before the clock runs out.
    /// Targets are scrap signs on posts, tall poles with a kicker ramp in front, barrels hung from a gantry, and signs that slide on a rail.</summary>
    public static class TargetRange
    {
        public enum Kind { Post, Pole, Hanging, Slider }
        public static readonly List<Destructible> Live = new List<Destructible>();
        public static readonly List<Kind> Kinds = new List<Kind>();
        public static int Total, Hit;
        public static bool Running { get { return Total > 0; } }
        public static int Left { get { return Total - Hit; } }

        public static void Clear() { Live.Clear(); Kinds.Clear(); Total = Hit = 0; }

        /// <summary>Sets up n targets in the arena, spread out and away from the player's start. Returns how many were placed.</summary>
        public static int Build(Arena a, System.Random r, int n)
        {
            Clear(); var state = Random.state; Random.InitState(r.Next());
            var spots = new List<Vector3>(); Vector3 start = a.playerStart;
            for (int guard = 0; guard < 4000 && spots.Count < n; guard++)
            {
                var p = a.nav.Random(); float gap = guard < 2500 ? 16 : 10, near = guard < 2500 ? 22 : 14; if ((p - start).magnitude < near) continue;
                bool ok = true; foreach (var q in spots) if ((q - p).magnitude < gap) { ok = false; break; } if (ok) spots.Add(p);
            }
            Random.state = state;
            for (int i = 0; i < spots.Count; i++)
            {   // about a quarter high up, a sixth hanging, a sixth moving, the rest at bumper height
                var k = i % 12 == 1 || i % 12 == 5 || i % 12 == 9 ? Kind.Pole : i % 12 == 3 || i % 12 == 10 ? Kind.Hanging : i % 12 == 7 || i % 12 == 11 ? Kind.Slider : Kind.Post;
                Make(a.transform, spots[i], start, k, r);
            }
            Total = Live.Count; return Total;
        }

        /// <summary>Height of the centre of a target's face above the ground.</summary>
        public static float Height(Kind k) { return k == Kind.Pole ? 5.2f : k == Kind.Hanging ? 3.4f : 1.7f; }

        static void Make(Transform parent, Vector3 at, Vector3 start, Kind k, System.Random r)
        {
            var T = GameTuning.I; Vector3 face = start - at; face.y = 0; if (face.sqrMagnitude < .01f) face = Vector3.forward; var rot = Quaternion.LookRotation(face.normalized);
            var root = new GameObject("Range " + k); root.transform.SetParent(parent, false); root.transform.SetPositionAndRotation(at, rot);
            var metal = Assets.Flat(0x5B5F66); var post = Assets.Flat(0x3A3D42); float y = Height(k);
            if (k == Kind.Pole) { Geo.Obj("Pole", Geo.Cylinder(.16f, y, 8), post, root.transform, Vector3.up * y / 2, Quaternion.identity); Kicker(root.transform, at, rot); }
            else if (k == Kind.Hanging)
            {
                for (int s = -1; s <= 1; s += 2) Geo.Obj("Leg", Geo.Box(new Vector3(.3f, 5.6f, .3f)), post, root.transform, new Vector3(s * 3.2f, 2.8f, 0), Quaternion.identity);
                Geo.Obj("Beam", Geo.Box(new Vector3(6.8f, .35f, .35f)), metal, root.transform, new Vector3(0, 5.6f, 0), Quaternion.identity);
                Geo.Obj("Chain", Geo.Box(new Vector3(.08f, 1.1f, .08f)), metal, root.transform, new Vector3(0, 4.9f, 0), Quaternion.identity);
            }
            else Geo.Obj("Post", Geo.Box(new Vector3(.22f, y, .22f)), post, root.transform, Vector3.up * y / 2, Quaternion.identity);
            if (k == Kind.Slider) Geo.Obj("Rail", Geo.Box(new Vector3(13, .2f, .5f)), metal, root.transform, new Vector3(0, .1f, 0), Quaternion.identity);

            // the target itself: the only part with a collider, so bullets, rockets and bumpers all count
            var t = new GameObject("Target"); t.transform.SetParent(root.transform, false); t.transform.localPosition = Vector3.up * y;
            if (k == Kind.Hanging)
            {
                var barrel = Geo.Cylinder(.7f, 1.6f, 14); Geo.Obj("Barrel", barrel, Assets.Flat(0xE8E2D2), t.transform, Vector3.zero, Quaternion.identity);
                for (int b = -1; b <= 1; b++) Geo.Obj("Band", Geo.Cylinder(.72f, .22f, 14), Assets.Flat(0xD9432C, b == 0 ? .6f : 0), t.transform, Vector3.up * b * .5f, Quaternion.identity);
                var c = t.AddComponent<CapsuleCollider>(); c.radius = .75f; c.height = 1.8f;
            }
            else
            {   // round scrap sign painted as a bullseye, standing on edge and facing the start
                var flat = Quaternion.Euler(90, 0, 0); float[] rad = { 1.15f, .85f, .55f, .26f }; int[] col = { 0xE8E2D2, 0xD9432C, 0xE8E2D2, 0xD9432C };
                for (int i = 0; i < rad.Length; i++) Geo.Obj("Ring", Geo.Cylinder(rad[i], .16f + i * .04f, 20), Assets.Flat(col[i], i == 3 ? .8f : 0), t.transform, Vector3.zero, flat);
                var c = t.AddComponent<BoxCollider>(); c.size = new Vector3(2.4f, 2.4f, .5f);
            }
            var d = t.AddComponent<Destructible>(); d.hp = d.maxHp = T.rangeTargetHp; d.dust = new Color(.85f, .8f, .7f); d.target = true; d.popped = () => { Hit++; Live.Remove(d); HUD.Toast(Left == 0 ? "ALL TARGETS DOWN" : "TARGET  " + Hit + "/" + Total, Left == 0 ? Kit.Green : Kit.Amber); };
            if (k == Kind.Slider) { var m = t.AddComponent<RangeSlider>(); m.span = 5.5f; m.speed = .55f + (float)r.NextDouble() * .4f; m.phase = (float)r.NextDouble() * 6.28f; }
            Live.Add(d); Kinds.Add(k);
        }

        /// <summary>A little kicker ramp in front of a tall target, so a jump off it lines up a shot or a ram.</summary>
        static void Kicker(Transform root, Vector3 at, Quaternion rot)
        {
            const float len = 7, rise = 1.4f; float ang = Mathf.Atan2(rise, len) * Mathf.Rad2Deg; var k = new GameObject("Kicker"); k.transform.SetParent(root, true);
            var spot = at + rot * new Vector3(0, 0, 13); if (Physics.Raycast(spot + Vector3.up * 30, Vector3.down, out var gh, 60, Layers.World, QueryTriggerInteraction.Ignore)) spot.y = gh.point.y; // sits on the hills
            k.transform.SetPositionAndRotation(spot + Vector3.up * (rise / 2 - .25f), rot * Quaternion.Euler(-ang, 180, 0));
            var size = new Vector3(4.5f, .5f, Mathf.Sqrt(len * len + rise * rise)); Geo.Obj("Deck", Geo.Box(size), Assets.Surface("hazard", Color.white), k.transform, Vector3.zero, Quaternion.identity); k.AddComponent<BoxCollider>().size = size;
        }

        /// <summary>Aim help toward the nearest standing target inside the cone, for the player's guns. Zero if none.</summary>
        public static Vector3 Assist(Vector3 from, Vector3 fwd, float cone, float range)
        {
            Vector3 best = Vector3.zero; float ba = cone; foreach (var d in Live) { if (!d) continue; var to = d.transform.position - from; float m = to.magnitude; if (m > range) continue; float an = Vector3.Angle(fwd, to); if (an < ba) { ba = an; best = to / m; } }
            return best;
        }
    }

    /// <summary>Slides a range target back and forth along its rail.</summary>
    public class RangeSlider : MonoBehaviour
    {
        public float span = 5, speed = .7f, phase; float t; Vector3 home; bool set;
        void Update() { Step(Time.deltaTime); }
        public void Step(float dt) { if (!set) { home = transform.localPosition; set = true; } t += dt; transform.localPosition = home + Vector3.right * Mathf.Sin(t * speed * 2 + phase) * span; }
    }
}
