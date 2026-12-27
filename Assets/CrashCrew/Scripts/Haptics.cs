using UnityEngine;
using UnityEngine.InputSystem;

namespace CrashCrew
{
    /// <summary>Controller vibration for the driver. Everything that shakes the camera shakes the pad too (ChaseCamera.Kick and Shake),
    /// plus a light buzz for the machine gun, turbo and drifting. Silent on keyboard, in menus, when paused and when switched off.</summary>
    public class Haptics : MonoBehaviour
    {
        static Haptics I; float hit, tick, sentLow, sentHigh; Gamepad pad;
        public static bool Enabled { get { return PlayerPrefs.GetInt("vibration", 1) == 1; } set { PlayerPrefs.SetInt("vibration", value ? 1 : 0); if (value) { Hit(.7f); if (I) I.sample = .25f; } } }
        float sample; /* lets the setting be felt when it is switched on from a menu */
        /// <summary>For tests: works while the game window is in the background.</summary>
        public static bool InBackground;
        public static float Low { get { return I ? I.sentLow : 0; } }

        public static void Create() { if (!I) I = new GameObject("Haptics").AddComponent<Haptics>(); }
        public static void Hit(float a) { if (I) I.hit = Mathf.Max(I.hit, Mathf.Clamp01(a)); }
        public static void Tick(float a) { if (I) I.tick = Mathf.Max(I.tick, a); }

        void Update()
        {
            float dt = Time.unscaledDeltaTime; hit = Mathf.MoveTowards(hit, 0, dt * 2.8f); tick = Mathf.MoveTowards(tick, 0, dt * 2.5f); sample -= dt; var G = GameManager.I; var now = Coop.DriverPad;
            if (now != pad) { Send(0, 0); pad = now; }
            bool on = pad != null && Enabled && GameInput.GamepadActive && (Application.isFocused || InBackground) && G && (sample > 0 || !G.paused && G.phase == GameManager.Phase.Fight); if (!on) { Send(0, 0); return; }
            float low = hit, high = hit * hit * .8f + tick; var p = G.player; if (p && p.Alive && !G.paused) { if (p.car.Boosting) { low += .1f; high += .14f; } if (p.car.Skidding) high += .1f; }
            Send(Mathf.Clamp01(low), Mathf.Clamp01(high));
        }
        void Send(float low, float high) { if (pad == null || Mathf.Approximately(low, sentLow) && Mathf.Approximately(high, sentHigh)) return; sentLow = low; sentHigh = high; if (pad.added) pad.SetMotorSpeeds(low, high); }
        void OnDisable() { Send(0, 0); }
        void OnApplicationQuit() { Send(0, 0); }
    }
}
