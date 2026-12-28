using UnityEngine;

namespace SlagBowl
{
    /// <summary>A car's engine: a low and a high recording that cross over as it revs, in three characters picked by weight.
    /// It climbs through three gears, and eases off for a moment on each upshift.</summary>
    public class EngineSound
    {
        readonly AudioSource low, high; readonly float tone, loud; readonly bool player; float rev, cut; int gear;
        const float Match = .47f; /* the high recording runs this much faster, so both sit on the same note */

        public EngineSound(GameObject car, float mass, bool player)
        {
            string kind = mass < 1400 ? "light" : mass < 2400 ? "mid" : "heavy"; this.player = player; loud = player ? .3f : .36f; tone = Mathf.Lerp(1.1f, .92f, Mathf.InverseLerp(1000, 3400, mass));
            low = AudioMan.Loop(car, "engine_" + kind + "_low", 55); high = AudioMan.Loop(car, "engine_" + kind + "_high", 65); if (player) low.priority = high.priority = 32;
        }
        static readonly float[] Tops = { .36f, .66f, 1 }; /* where each gear runs out, as a share of top speed */
        public float Rev { get { return rev; } }
        public int Gear { get { return gear + 1; } }
        /// <summary>speed: how fast the wheels turn, 1 at top speed and more on turbo. throttle: 0 to 1.
        /// Within a gear the revs rise in step with the wheels. It shifts down later than up, so it never flutters between two gears.</summary>
        public void Tick(float speed, float throttle, bool boosting, float dt)
        {
            speed = Mathf.Max(0, speed); cut -= dt;
            if (gear < 2 && speed >= Tops[gear]) { gear++; cut = .13f; } else if (gear > 0 && speed < Tops[gear - 1] * .85f) gear--;
            float want = speed / Tops[gear]; if (want > 1) want = Mathf.Min(1.35f, 1 + (want - 1) * .6f); want = Mathf.Max(want, throttle * .16f);
            rev = Mathf.Lerp(rev, want, 1 - Mathf.Exp(-dt * 16));
            float pitch = Mathf.LerpUnclamped(.75f, 2.1f, rev) * tone * AudioMan.Warp; low.pitch = pitch; high.pitch = pitch * Match;
            float x = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.25f, .8f, rev)) * Mathf.PI * .5f, vol = loud * (.62f + .38f * throttle + (boosting ? .15f : 0)) * (cut > 0 && player ? .5f : 1);
            low.volume = Mathf.MoveTowards(low.volume, Mathf.Cos(x) * vol, dt * 4); high.volume = Mathf.MoveTowards(high.volume, Mathf.Sin(x) * vol * .85f, dt * 4);
        }
        public void Stop() { low.Stop(); high.Stop(); }
        public string Report() { return low.clip.name + " " + low.volume.ToString("0.00") + "@" + low.pitch.ToString("0.00") + " | high " + high.volume.ToString("0.00") + "@" + high.pitch.ToString("0.00") + " gear " + (gear + 1); }
    }
}
