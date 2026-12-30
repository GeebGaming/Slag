using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SlagBowl
{
    /// <summary>
    /// How damage and repairs show on the car itself: soot, scratches and crazed glass that build up as armor drops (the Surface
    /// shader's _Wear), a short flash on every hit (white for small, red for big), smoke that goes white, grey, black and then fire,
    /// and a green glow with rising sparks for a second whenever the car is repaired.
    /// </summary>
    public partial class Vehicle
    {
        static readonly int WearId = Shader.PropertyToID("_Wear"), FlashId = Shader.PropertyToID("_Flash");
        static Material auraMat; static MaterialPropertyBlock auraLook;
        /// <summary>The body kit this car was built with (-1 for the original), so replays can rebuild the same model.</summary>
        [System.NonSerialized] public int kit = -1; public WeaponRig Weapon { get { return weapon; } } public int PlatesLost { get { return platesLost; } }
        MaterialPropertyBlock look; readonly List<Renderer> paintRends = new List<Renderer>(); readonly List<(MeshRenderer r, Mesh m)> auraParts = new List<(MeshRenderer, Mesh)>();
        float wearShown = -1, flashT, flashMax = .001f, healT, healPending, healTick, sparkTick; Color flashC;

        /// <summary>Paint wear follows lost armor, but a repaired car keeps a little of its history.</summary>
        float WearTarget { get { return Mathf.Clamp01((1 - health / maxHealth) * 1.15f - .08f); } }

        void LookInit()
        {
            look = new MaterialPropertyBlock(); paintRends.Clear(); var root = rig != null && rig.root ? rig.root : transform;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true)) if (r.sharedMaterial && r.sharedMaterial.HasProperty(WearId)) paintRends.Add(r);
        }

        /// <summary>Something outside the car's own model that flashes and wears with it, like the helicopter around a hidden car.</summary>
        public void Wears(Renderer r) { if (look == null) LookInit(); paintRends.Add(r); }

        /// <summary>A hit: a quick flash weighted to the silhouette, and sparks thrown off the side that was struck.</summary>
        void HitLook(float dmg, Vector3 point)
        {
            if (dmg <= 0) return; float k = Mathf.Clamp01(dmg / 30); var c = Color.Lerp(new Color(1, .95f, .85f), new Color(1, .25f, .15f), k) * .8f;
            if (flashT <= 0 || k * .3f + .15f > flashT) { flashC = c; flashT = flashMax = .12f + k * .18f; }
            if (dmg >= 3) { var n = point - Center; n = n.sqrMagnitude < .01f ? Vector3.up : n.normalized; FX.Sparks(point + n * .2f, n + Vector3.up * .3f, Perf.Low ? 3 : 4 + Mathf.RoundToInt(k * 8), 7 + k * 8); }
        }

        /// <summary>A repair: green glow around the car for about a second, green sparks rising, and +N on the dash for the player.</summary>
        void HealLook(float amount)
        {
            if (amount < .5f || !Alive) return; healT = 1.1f; flashC = new Color(.25f, 1, .45f); flashT = flashMax = .5f;
            FX.Glow(Center, new Color(.3f, 1, .5f), Perf.Low ? 8 : 16); FX.Ring(transform.position, 6, new Color(.3f, 1, .5f, .7f), .45f);
            if (isPlayer) HUD.Healed(amount);
        }

        void TickLook(float dt)
        {
            if (look == null) LookInit();
            // regen and leech trickle in; show them in one lump every so often instead of every frame
            if (healPending > 0) { healTick -= dt; if (healTick <= 0 && healPending >= 6) { HealLook(healPending); healPending = 0; healTick = 1.5f; } }
            float wear = Mathf.MoveTowards(wearShown < 0 ? WearTarget : wearShown, WearTarget, dt * .6f); flashT -= dt; healT -= dt;
            float f = Mathf.Clamp01(flashT / flashMax); bool flashing = f > 0 || healT > 0;
            if (Mathf.Abs(wear - wearShown) > .004f || flashing || look.GetVector(FlashId).w > 0)
            {
                wearShown = wear; var fc = healT > 0 ? new Color(.25f, 1, .45f, Mathf.Clamp01(healT * 1.6f) * .9f + f * .3f) : new Color(flashC.r, flashC.g, flashC.b, f * .75f);
                look.SetFloat(WearId, wear); look.SetColor(FlashId, fc.a > .001f ? fc : Color.clear);
                for (int i = paintRends.Count - 1; i >= 0; i--) { var r = paintRends[i]; if (!r) { paintRends.RemoveAt(i); continue; } r.SetPropertyBlock(look); }
            }
            if (healT > 0) Aura(Mathf.Clamp01(healT / 1.1f));
            // a dying engine spits sparks from under the hood
            float hp = health / maxHealth; if (hp < .35f && (sparkTick -= dt) <= 0) { sparkTick = Random.Range(.25f, .9f) * (Perf.Low ? 2 : 1); FX.Sparks(transform.TransformPoint(Random.Range(-.4f, .4f), rig.bounds.max.y * .55f, rig.bounds.max.z * .62f), Vector3.up + transform.forward * .4f, 3, 6); }
        }

        /// <summary>The heal shell: the car's own meshes drawn again as a green outline and glow.</summary>
        void Aura(float k)
        {
            if (!auraMat) { auraMat = new Material(Resources.Load<Shader>("Shaders/Highlight")) { name = "Heal aura" }; auraLook = new MaterialPropertyBlock(); }
            if (auraParts.Count == 0) foreach (var r in GetComponentsInChildren<MeshRenderer>()) { var mf = r.GetComponent<MeshFilter>(); if (mf && mf.sharedMesh && r.sharedMaterial && r.sharedMaterial.HasProperty(WearId)) auraParts.Add((r, mf.sharedMesh)); }
            var cam = ChaseCamera.I ? ChaseCamera.I.cam : Camera.main; if (!cam) return; float pulse = .65f + .35f * Mathf.Sin(Time.time * 18);
            auraLook.SetColor("_Color", new Color(.2f, 1, .4f) * (.55f * k * pulse)); auraLook.SetFloat("_Body", .35f); auraLook.SetFloat("_Line", 1.6f * k); auraLook.SetFloat("_Ghost", 0);
            var rp = new RenderParams(auraMat) { matProps = auraLook, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, layer = gameObject.layer };
            foreach (var (r, m) in auraParts) if (r && r.enabled && r.gameObject.activeInHierarchy) for (int s = 0; s < m.subMeshCount; s++) Graphics.RenderMesh(rp, m, s, r.localToWorldMatrix);
        }

        /// <summary>Smoke by state: a thin white wisp when scuffed, grey when hurt, black when badly hurt, fire when nearly gone.</summary>
        void DamageSmoke(float dt)
        {
            float hp = health / maxHealth; smokeTick -= dt; if (hp >= .72f || smokeTick > 0) return; var p = transform.TransformPoint(0, rig.bounds.max.y * .62f, rig.bounds.max.z * .6f); var vel = Vector3.up * 2.2f + car.Body.linearVelocity * .25f;
            if (hp >= .5f) { smokeTick = .32f; FX.Smoke(p, .8f, .9f, .22f, vel); }
            else if (hp >= .3f) { smokeTick = .14f; FX.Smoke(p, 1.05f, .45f, .4f, vel); }
            else { smokeTick = .07f; FX.Smoke(p, 1.25f, .07f, .55f, vel, 1.4f); if (hp < .18f) FX.Flame(p, .8f, Vector3.up * 2 + car.Body.linearVelocity * .5f, .45f, false, Vector3.up * 6 - car.Body.linearVelocity * .5f); }
            if (Perf.Low) smokeTick *= 1.7f;
        }
    }
}
