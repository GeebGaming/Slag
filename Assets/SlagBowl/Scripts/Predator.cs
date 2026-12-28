using UnityEngine;

namespace SlagBowl
{
    /// <summary>
    /// The Predator Missile upgrade: once per fight, a missile drops from high above the arena and the player flies it down
    /// from its own nose camera, in the scope's grainy green look with rivals lit up. Steer with the drive controls, boost to
    /// dive faster, and it blows up on whatever it hits (or after <see cref="MaxTime"/> seconds). The car is left coasting
    /// with nobody at the wheel the whole time, which is the price.
    /// </summary>
    [DefaultExecutionOrder(500)] // after the chase camera, so this one wins the view
    public class Predator : MonoBehaviour
    {
        public static Predator Live; public const float MaxTime = 6, Height = 110, Radius = 15, Dmg = 95;
        public Vehicle owner; public Vector3 pos, vel; public float age; public bool Done; public Vector3 HitAt; float after, floor; Vector3 heading = Vector3.forward; Transform body; Light glow;
        /// <summary>Test hooks: steering and boost come from here instead of the keyboard when set.</summary>
        public static System.Func<Vector2> SteerOverride; public static System.Func<bool> BoostOverride;

        public static bool Fire(Vehicle v)
        {
            if (Live || v == null || !v.Alive || v.predators <= 0) return false;
            v.predators--; var f = v.transform.forward; f.y = 0; f = f.sqrMagnitude < .01f ? Vector3.forward : f.normalized;
            var go = new GameObject("Predator missile"); var p = Live = go.AddComponent<Predator>(); Highlights.Track(go.transform); p.owner = v;
            // start high over a spot a little ahead of the car, already falling
            p.pos = v.transform.position + f * 30 + Vector3.up * Height; p.vel = Vector3.down * 24 + f * 5; p.heading = f; p.floor = v.transform.position.y - 60; p.Build();
            AudioMan.Play("rocket", v.transform.position, 1, .7f, 200); AudioMan.UI("lock", .5f); return true;
        }

        void Build()
        {
            body = new GameObject("Body").transform; body.SetParent(transform, false);
            Geo.Obj("Hull", Geo.Cylinder(.32f, 2.6f, 10), Assets.Flat(0x5A5F66), body, Vector3.zero, Quaternion.Euler(90, 0, 0));
            Geo.Obj("Nose", Geo.Cylinder(.32f, .7f, 10, 0), Assets.Flat(0xD8D2C4), body, new Vector3(0, 0, 1.3f), Quaternion.Euler(90, 0, 0));
            for (int i = 0; i < 4; i++) Geo.Obj("Fin", Geo.Box(new Vector3(.05f, .6f, .5f)), Assets.Flat(0x3A3E44), body, Quaternion.Euler(0, 0, i * 90 + 45) * new Vector3(0, .42f, -1.1f), Quaternion.Euler(0, 0, i * 90 + 45));
            glow = new GameObject("Flame").AddComponent<Light>(); glow.transform.SetParent(body, false); glow.transform.localPosition = new Vector3(0, 0, -1.6f); glow.type = LightType.Point; glow.color = new Color(1, .6f, .25f); glow.range = 9; glow.intensity = 4;
            Place();
        }
        void Place() { transform.position = pos; if (vel.sqrMagnitude > .01f) body.rotation = Quaternion.LookRotation(vel); }

        void Update() { if (Time.timeScale > 0) Step(Time.deltaTime); }

        /// <summary>One step of flight. Public so the editor test can fly it by hand.</summary>
        public void Step(float dt)
        {
            if (dt <= 0) return;
            if (Done) { after -= dt; if (after <= 0) End(); return; }
            if (owner == null || !owner.Alive || GameManager.I == null || !GameManager.I.Live) { Blow(pos); return; }
            age += dt;
            Vector2 s = SteerOverride != null ? SteerOverride() : new Vector2(GameInput.Steer, GameInput.Throttle); s = Vector2.ClampMagnitude(s, 1);
            bool boost = BoostOverride != null ? BoostOverride() : GameInput.Turbo || GameInput.Gun;
            // steering pushes sideways in the camera's own frame (up on the stick = toward the top of the screen)
            Vector3 fwd = heading; var right = Vector3.Cross(Vector3.up, fwd);
            var flat = new Vector3(vel.x, 0, vel.z); flat += (right * s.x + fwd * s.y) * 30 * dt; flat = Vector3.ClampMagnitude(flat, 24); if (s.sqrMagnitude < .01f) flat = Vector3.MoveTowards(flat, Vector3.zero, 8 * dt);
            float fall = Mathf.MoveTowards(-vel.y, boost ? 75 : 26 + age * 2, (boost ? 60 : 8) * dt); vel = new Vector3(flat.x, -fall, flat.z);
            var step = vel * dt; float m = step.magnitude;
            if (Physics.SphereCast(pos, .5f, step / m, out var h, m, Layers.World | (1 << Layers.Vehicle) | (1 << Layers.Prop), QueryTriggerInteraction.Ignore)) { pos = h.point; Blow(h.point); return; }
            pos += step; Place(); if (glow) glow.intensity = boost ? 7 : 4;
            if (age >= MaxTime || pos.y < floor) Blow(pos);
        }

        void Blow(Vector3 p)
        {
            if (Done) return; Done = true; HitAt = p; after = .7f; if (body) body.gameObject.SetActive(false);
            FX.Explosion(p, Radius, "explosion_big"); Explode.Damage(p, Radius, Dmg, 16, owner, null, "Predator missile"); Net.Boom(owner, p, 0); ChaseCamera.Kick(1.2f);
        }
        void End() { if (Live == this) Live = null; if (Application.isPlaying) Destroy(gameObject); else DestroyImmediate(gameObject); }
        void OnDestroy() { if (Live == this) Live = null; }

        void LateUpdate()
        {
            var C = ChaseCamera.I; if (!C || !C.cam || Done && after < .35f) return;
            // the nose camera, a little behind and above the missile and looking down its path
            var look = vel.sqrMagnitude > .01f ? vel.normalized : Vector3.down; var up = Vector3.ProjectOnPlane(heading, look); if (up.sqrMagnitude < .01f) up = Vector3.forward;
            C.cam.transform.SetPositionAndRotation(pos - look * 3.5f, Quaternion.LookRotation(Vector3.Lerp(look, Vector3.down, .35f), up)); C.cam.fieldOfView = 58;
        }

        void OnGUI()
        {
            if (Done || Event.current.type != EventType.Repaint) return;
            float w = Screen.width, h = Screen.height, k = h / 1080f; var c = new Color(.36f, 1, .42f, .9f); var old = GUI.color; GUI.color = c;
            void Box(float x, float y, float bw, float bh) { GUI.DrawTexture(new Rect(x, y, bw, bh), Texture2D.whiteTexture); }
            float r = 60 * k, t = 3 * k; Box(w / 2 - r, h / 2 - t / 2, r * .6f, t); Box(w / 2 + r * .4f, h / 2 - t / 2, r * .6f, t); Box(w / 2 - t / 2, h / 2 - r, t, r * .6f); Box(w / 2 - t / 2, h / 2 + r * .4f, t, r * .6f);
            float bar = 420 * k; GUI.color = new Color(c.r, c.g, c.b, .25f); Box(w / 2 - bar / 2, h - 90 * k, bar, 10 * k); GUI.color = c; Box(w / 2 - bar / 2, h - 90 * k, bar * Mathf.Clamp01(1 - age / MaxTime), 10 * k);
            var st = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(26 * k), alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold }; st.normal.textColor = c;
            float alt = pos.y; if (Physics.Raycast(pos, Vector3.down, out var g, 400, Layers.World, QueryTriggerInteraction.Ignore)) alt = g.distance;
            GUI.Label(new Rect(0, 40 * k, w, 40 * k), "PREDATOR   ALT " + Mathf.RoundToInt(alt) + " m", st); st.fontSize = Mathf.RoundToInt(20 * k);
            GUI.Label(new Rect(0, h - 140 * k, w, 40 * k), GameInput.GamepadActive ? "Left stick to steer   ·   A or RB to boost" : "WASD to steer   ·   Shift or left click to boost", st); GUI.color = old;
        }
    }
}
