using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SlagBowl
{
    /// <summary>
    /// What you see, hear and feel when your own gunfire lands: a marker, a bright burst on the metal, a flash on the car and a tick whose pitch
    /// climbs as the target runs out of armor. Shots a shield soaks up look and sound blue and glassy. Wrecks by gunfire get their own crunch.
    /// Nothing here moves the camera, so it all works with screen shake at 0.
    /// </summary>
    public static class HitFeel
    {
        static readonly Dictionary<string, bool> guns = new Dictionary<string, bool>(); static float fxAt = -9, fxK, soundAt = -9, soundK, killAt = -9;
        static readonly Color Warm = new Color(1, .86f, .55f), Hot = new Color(1, .55f, .2f), Shield = new Color(.35f, .75f, 1);
        /// <summary>The last sound asked for, so an editor test can check it.</summary>
        public static string Last = "";
        static float Now { get { return Vehicle.TestClock >= 0 ? Vehicle.TestClock : Time.unscaledTime; } }

        /// <summary>True for damage from a barrel the player fires: any roof gun by name, or any source ending in "gun" (Machine gun, Side gun). Fire, mines, rams and drones are not gunfire.</summary>
        public static bool IsGun(string source)
        {
            if (string.IsNullOrEmpty(source)) return false; if (guns.TryGetValue(source, out bool g)) return g;
            g = source.EndsWith("gun", StringComparison.OrdinalIgnoreCase) || source == "Explosive tips"; /* the machine gun's exploding rounds */ foreach (var w in GameTuning.I.weapons) g |= w.name == source; return guns[source] = g;
        }
        /// <summary>The laser and the flamethrower tick many times a second, so they get a softer, sparser version.</summary>
        static bool Steady(string source) { var w = GameTuning.I.weapons; return source == w[(int)WeaponId.Laser].name || source == w[(int)WeaponId.Flamer].name; }

        /// <summary>One shot by the player reached a rival. dmg is the armor it took off (0 when a shield took all of it).</summary>
        public static void Landed(Vehicle v, float dmg, Vector3 point, Vehicle by, string source, bool blocked, bool crit)
        {
            if (!IsGun(source)) return; float now = Now, k = Mathf.Clamp01((dmg - 2) / 40); if (crit) k = Mathf.Max(k, .5f); bool steady = Steady(source);
            HUD.GunHit(point, k, blocked, crit); v.GunFlash(k, blocked); Haptics.Tick(steady ? .2f : .4f + .4f * k);
            if (now < fxAt || now - fxAt >= .04f || k > fxK + .2f)
            {   // thrown back toward the shooter, so it is on the side you can see
                fxAt = now; fxK = k; var back = (by.Center - point).normalized; var at = point + back * .3f; if (!steady) FX.Glint(at, blocked ? Shield : Color.Lerp(Warm, Hot, k), 2 + 3 * k);
                if (blocked) FX.Glow(at, Shield, Perf.Low ? 2 : 4); else { FX.Sparks(at, back + Vector3.up * .5f, (steady ? 2 : Perf.Low ? 3 : 6) + Mathf.RoundToInt(k * 10), 12 + 10 * k); if (!steady) FX.Chips(at, back, 1 + Mathf.RoundToInt(k * 5)); }
            }
            if (!blocked && !v.Alive) return; /* the wreck has its own sound */ if (now >= soundAt && now - soundAt < (steady ? .16f : .07f) && k <= soundK + .25f) return; soundAt = now; soundK = k;
            float hurt = 1 - v.health / v.maxHealth; bool big = k > .3f; Last = blocked ? "gun_block" : big ? "gun_hit_big" : "gun_hit";
            AudioMan.Hit(Last, blocked ? .38f : big ? Mathf.Lerp(.45f, .75f, k) : steady ? .2f : .36f, (big || blocked ? 1 : Mathf.Lerp(.94f, 1.3f, hurt)) * UnityEngine.Random.Range(.97f, 1.03f));
        }

        /// <summary>The player's gunfire finished a rival. The freeze itself is in Vehicle.Die, next to the one for rams.</summary>
        public static void Killed(Vehicle v, Vehicle by, string source)
        {
            if (!IsGun(source)) return; Haptics.Hit(.8f); float now = Now; if (now < killAt || now - killAt > .06f) { killAt = now; Last = "gun_kill"; AudioMan.Hit(Last, .85f, UnityEngine.Random.Range(.97f, 1.03f)); } /* two at once make one crunch */
            FX.Ring(v.Center, 17, new Color(1, .8f, .45f, .9f), .38f); FX.Chips(v.Center, (by.Center - v.Center).normalized + Vector3.up, Perf.Low ? 5 : 14);
        }
    }

    public partial class Vehicle
    {
        /// <summary>A brighter flash than HitLook gives small hits, so single bullets show on sunlit paint. It fades only part way between machine gun shots, so it does not strobe.</summary>
        public void GunFlash(float k, bool blocked)
        {
            if (!Alive || healT > 0) return; flashC = blocked ? new Color(.15f, .45f, 1.15f) : Color.Lerp(new Color(.75f, .62f, .42f), new Color(1.95f, .75f, .3f), k); flashT = flashMax = .16f + .1f * k;
        }
    }

    public partial class HUD
    {
        float hitKick, killK; bool hitBlock; Image killMark; const float KillTime = .5f;
        /// <summary>Every shot punches the hit marker; it used to stay still, and vanish for hits under 2 damage.</summary>
        public static void GunHit(Vector3 at, float k, bool blocked, bool crit) { if (!I) return; I.hitT = Mathf.Max(I.hitT, .26f); I.hitAt = at; I.hitBig = crit; I.hitBlock = blocked; I.hitKick = Mathf.Max(I.hitKick, 1 + k * .6f); }
        /// <summary>A dark edge, so a marker reads on pale concrete and inside a fireball.</summary>
        static Image Rimmed(Image i) { var o = i.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0, 0, 0, .75f); o.effectDistance = new Vector2(2.5f, -2.5f); return i; }
        void KillPop() { killK = 1; hitKick = 1.5f; hitBlock = false; }
        /// <summary>A second marker that bursts outward when a rival is wrecked. Runs on real time, so it opens during the freeze.</summary>
        void KillBurst(float dt, bool on, Vector2 at)
        {
            hitKick = Mathf.MoveTowards(hitKick, 0, dt * 9); killK = Mathf.MoveTowards(killK, 0, dt / KillTime); if (!killMark) { if (killK <= 0) return; killMark = Rimmed(Kit.Img(root, "Tex/ui_hit", Color.clear, Kit.CC, Vector2.zero, Vector2.one * 90)); }
            killMark.enabled = on && killK > 0; if (!killMark.enabled) return; float t = 1 - killK, open = 1 - Mathf.Pow(1 - t, 3); killMark.rectTransform.anchoredPosition = at; killMark.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(100, 280, open); killMark.color = A(Sight.On ? Phos : Kit.Red, Mathf.Clamp01(killK * 1.6f));
        }
    }
}
