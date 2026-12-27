using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace CrashCrew.EditorTools
{
    /// <summary>Photographs the roof guns outside Play mode. Dev bridge: call CrashCrew.EditorTools.GunTest.Look 9,7,11 (weapon numbers) writes DevBridge/guns_look.jpg, one row per gun:
    /// front, back, side and top. GunTest.Icons 9,7,11 draws their menu icons again.</summary>
    public static class GunTest
    {
        static string With(System.Func<GameManager, Camera, Vector3, string> f)
        {
            if (Application.isPlaying) return "stop Play mode first"; var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc);
            try
            {
                var g = new GameObject("gm").AddComponent<GameManager>(); GameManager.I = g; Layers.Setup(); g.arena = Arena.Generate(0, 4242); g.phase = GameManager.Phase.Fight; var post = new GameObject("Post").AddComponent<Volume>(); post.isGlobal = true; post.sharedProfile = g.arena.rig.Grade();
                var cam = new GameObject("Cam").AddComponent<Camera>(); cam.farClipPlane = 900; cam.nearClipPlane = .06f; cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; return f(g, cam, g.arena.nav.Nearest(Vector3.zero) + Vector3.up * .1f);
            }
            catch (System.Exception e) { return "EXC " + e; }
            finally { foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); GameManager.I = null; }
        }
        static int[] Ids(string a) { var l = new List<int>(); foreach (var s in a.Split(',')) l.Add(int.Parse(s)); return l.ToArray(); }

        public static string Look(string a)
        {
            var ids = Ids(a); const int W = 800, H = 520;
            return With((g, cam, o) =>
            {
                var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 }; cam.targetTexture = rt; cam.aspect = W / (float)H; cam.fieldOfView = 30; var sheet = new Texture2D(W * 4, H * ids.Length, TextureFormat.RGB24, false); var log = new StringBuilder();
                for (int n = 0; n < ids.Length; n++)
                {
                    int w = ids[n]; var v = Vehicle.Spawn(GameTuning.I.vehicles[0], GameTuning.Paints[0], o, Quaternion.Euler(0, 200, 0), "YOU", true, new Mods(), 300, 0, -1); v.Give(w, 1); v.Select(w); var r = v.Weapon.root; int tris = 0, draws = 0;
                    var b = new Bounds(); bool any = false; foreach (var mf in r.GetComponentsInChildren<MeshFilter>()) { tris += mf.sharedMesh.triangles.Length / 3; draws++; var x = mf.GetComponent<Renderer>().bounds; if (any) b.Encapsulate(x); else { b = x; any = true; } }
                    log.Append((WeaponId)w + ": " + tris + " triangles, " + draws + " draws, " + mfBytes(r) + " KB | ");
                    var dirs = new[] { new Vector3(.8f, .45f, 1), new Vector3(-.75f, .55f, -1), new Vector3(1, .12f, .1f), new Vector3(.02f, 1, -.35f) };
                    for (int k = 0; k < 4; k++) { cam.transform.position = b.center + r.TransformDirection(dirs[k].normalized) * b.extents.magnitude * 3.9f; cam.transform.LookAt(b.center); cam.Render(); cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), k * W, (ids.Length - 1 - n) * H); RenderTexture.active = null; }
                    Object.DestroyImmediate(v.gameObject);
                }
                sheet.Apply(); File.WriteAllBytes("DevBridge/guns_look.jpg", sheet.EncodeToJPG(90)); cam.targetTexture = null; rt.Release(); return log.ToString();
            });
        }
        static int mfBytes(Transform r) { int n = 0; foreach (var mf in r.GetComponentsInChildren<MeshFilter>()) n += mf.sharedMesh.vertexCount * 32 + mf.sharedMesh.triangles.Length * 2; return n / 1024; }

        class Runner : MonoBehaviour { }
        /// <summary>Play mode check, about 25 seconds: KINGPIN's railgun (shots per level, charge time, where the shot starts), a rival firing one, the ripsaw and laser in the aimed view and the replay (DevBridge/guns_play.jpg).</summary>
        public static string Play() { if (!Application.isPlaying) return "not playing"; FinaleTest.Keep(); var r = new GameObject("GunTest").AddComponent<Runner>(); Object.DontDestroyOnLoad(r.gameObject); r.StartCoroutine(Run(r.gameObject)); return "started"; }
        static System.Collections.IEnumerator Run(GameObject me)
        {
            const int W = 800, H = 450; var G = GameManager.I; var log = new StringBuilder(); var sheet = new Texture2D(W * 3, H * 3, TextureFormat.RGB24, false); int shot = 0;
            System.Collections.IEnumerator Snap() { yield return new WaitForEndOfFrame(); if (shot > 8) yield break; var t = ScreenCapture.CaptureScreenshotAsTexture(); var rt = new RenderTexture(W, H, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear); Graphics.Blit(t, rt); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), shot % 3 * W, (2 - shot / 3) * H); RenderTexture.active = null; rt.Release(); Object.Destroy(t); shot++; }
            DevTest.Match("10,0,3,0,0"); float t0 = Time.realtimeSinceStartup; while (G.phase != GameManager.Phase.Fight && Time.realtimeSinceStartup - t0 < 20) yield return null;
            var p = G.player; int R = (int)WeaponId.Railgun; Object.Destroy(p.GetComponent<PlayerDriver>()); p.car.cmd = default; p.maxHealth = p.health = 90000; Vehicle foe = null; foreach (var v in G.vehicles) if (v && !v.isPlayer) { Object.Destroy(v.GetComponent<AIDriver>()); v.fireMg = false; v.car.cmd = default; v.maxHealth = v.health = 90000; foe = v; }
            log.Append(p.def.name + " gun " + p.Weapon.id + " starts with " + p.Charges(R) + " shots; holds"); for (int l = 1; l <= 4; l++) { p.level[R] = l; log.Append(" L" + l + "=" + p.MaxCharge(R)); } p.level[R] = 1;
            float open = 0; var face = p.transform.rotation; for (int k = 0; k < 24; k++) { var q = Quaternion.Euler(0, k * 15, 0); float d = Physics.SphereCast(p.Center + Vector3.up * .5f, 1.6f, q * Vector3.forward, out var wall, 60, Layers.World, QueryTriggerInteraction.Ignore) ? wall.distance : 60; if (d > open) { open = d; face = q; } } p.car.Teleport(p.transform.position + Vector3.up * .3f, face);
            var at = G.arena.nav.Nearest(p.transform.position + face * Vector3.forward * Mathf.Min(24, open - 4)); foe.car.Teleport(at + Vector3.up, face * Quaternion.Euler(0, 60, 0)); var spot = foe.transform.position; var turn = foe.transform.rotation; yield return new WaitForSeconds(1.2f);
            p.charge[R] = 2; p.target = foe; float hp = foe.health, pull = Time.time; bool fired = false; int stage = 0; p.Trigger(true);
            while (Time.time - pull < 2.2f && !fired) { yield return null; p.Trigger(false); if (stage == 0 && p.RailCharge > .55f) { stage = 1; yield return Snap(); } if (foe.health < hp) { fired = true; log.Append(" | shot " + (Time.time - pull).ToString("0.00") + " s after the pull, damage " + (hp - foe.health).ToString("0") + ", shots left " + p.Charges(R)); } } if (!fired) log.Append(" | NO HIT"); yield return Snap(); yield return new WaitForSeconds(1.3f);
            // a rival charges and fires one
            foe.car.Teleport(spot, turn); yield return new WaitForSeconds(.5f); foe.Give(R, 1); foe.Select(R); foe.charge[R] = 2; foe.target = p; hp = p.health; foe.FireSpecial(); yield return new WaitForSeconds(.6f); yield return Snap(); yield return new WaitForSeconds(.8f); log.Append(" | rival hit you for " + (hp - p.health).ToString("0"));
            void Aim(Vector3 q) { var d = q - p.Eye; p.aimYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; p.aimPitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg; p.aimHit = Vehicle.Trace(p.Eye, d.normalized, 210, 0, p, out var h) ? h.point : p.Eye + d.normalized * 210; }
            foreach (var id in new[] { WeaponId.Railgun, WeaponId.Ripsaw, WeaponId.Laser })
            {
                int w = (int)id; foe.car.Teleport(spot, turn); p.target = null; p.Give(w, 1); p.charge[w] = 2; p.Select(w); p.manned = true; for (float s = 0; s < .8f; s += Time.deltaTime) { Aim(foe.Center); yield return null; }
                var m = p.Weapon.Muzzle(0); var tip = p.Weapon.root.InverseTransformPoint(m); float front = 0; foreach (var mf in p.Weapon.root.GetComponentsInChildren<MeshFilter>()) foreach (var q in mf.sharedMesh.vertices) front = Mathf.Max(front, p.Weapon.root.InverseTransformPoint(mf.transform.TransformPoint(q)).z); log.Append(" | " + id + " muzzle z " + tip.z.ToString("0.00") + ", front of the model " + front.ToString("0.00") + ", barrel off aim " + Vector3.Angle(p.Weapon.root.forward, p.aimHit - m).ToString("0.0") + " deg");
                hp = foe.health; float wait = id == WeaponId.Railgun ? .6f : id == WeaponId.Ripsaw ? .12f : .5f; for (float s = 0; s < wait; s += Time.deltaTime) { Aim(foe.Center); p.Trigger(true); yield return null; } yield return Snap(); for (float s = 0; s < 1.4f; s += Time.deltaTime) { Aim(foe.Center); p.Trigger(false); yield return null; } log.Append(", hit for " + (hp - foe.health).ToString("0")); p.manned = false;
            }
            p.Select(R); p.charge[R] = 2;
            p.target = foe; p.Trigger(true); yield return new WaitForSeconds(.4f); foe.health = 5; yield return new WaitForSeconds(3); log.Append(" | rival alive " + foe.Alive + ", clips " + Highlights.Count);
            bool done = false; Highlights.Reel(() => done = true); float next = 1; t0 = Time.realtimeSinceStartup; while (!done && Time.realtimeSinceStartup - t0 < 9) { yield return null; if (Time.realtimeSinceStartup - t0 > next && shot < 9) { next += 1.2f; yield return Snap(); } }
            sheet.Apply(); File.WriteAllBytes("DevBridge/guns_play.jpg", sheet.EncodeToJPG(88)); Debug.Log("GUNTEST " + log + " | " + FinaleTest.Restore()); Object.Destroy(me);
        }

        /// <summary>Play mode, about 30 seconds: every gun fired at a parked rival from the aimed view, with how far the shot starts from the front of the model and the damage done (DevBridge/guns_all.jpg).</summary>
        public static string All() { if (!Application.isPlaying) return "not playing"; FinaleTest.Keep(); var r = new GameObject("GunTest").AddComponent<Runner>(); Object.DontDestroyOnLoad(r.gameObject); r.StartCoroutine(Every(r.gameObject)); return "started"; }
        static System.Collections.IEnumerator Every(GameObject me)
        {
            const int W = 640, H = 360; var G = GameManager.I; var log = new StringBuilder(); var sheet = new Texture2D(W * 4, H * 4, TextureFormat.RGB24, false); DevTest.Match("1,0,2,0,0"); float t0 = Time.realtimeSinceStartup; while (G.phase != GameManager.Phase.Fight && Time.realtimeSinceStartup - t0 < 20) yield return null;
            var p = G.player; Object.Destroy(p.GetComponent<PlayerDriver>()); p.car.cmd = default; p.maxHealth = p.health = 90000; Vehicle foe = null; foreach (var v in G.vehicles) if (v && !v.isPlayer) { Object.Destroy(v.GetComponent<AIDriver>()); v.fireMg = false; v.car.cmd = default; v.maxHealth = v.health = 90000; foe = v; }
            /* two flat spots 16 m apart with nothing between them, seen from low, middle and high, and from both sides */
            Vector3 mine = p.transform.position, spot = mine; bool clear = false; var face = Quaternion.identity; var nav = G.arena.nav;
            for (int k = 0; k < 600 && !clear; k++)
            {
                var c = Random.insideUnitCircle * 70; var q = Quaternion.Euler(0, Random.value * 360, 0); Vector3 A = nav.Nearest(new Vector3(c.x, 0, c.y)), B = nav.Nearest(A + q * Vector3.forward * 16), d = B - A; if (Mathf.Abs(d.y) > .2f || d.magnitude < 14 || d.magnitude > 19) continue; face = Quaternion.LookRotation(new Vector3(d.x, 0, d.z)); clear = true;
                for (int s = -1; s < 2 && clear; s++) foreach (float y in new[] { .35f, 1.2f, 2.6f }) { var o = face * Vector3.right * s * 1.8f + Vector3.up * y; if (Physics.Linecast(A + o, B + o, Layers.World, QueryTriggerInteraction.Ignore) || Physics.Linecast(B + o, A + o, Layers.World, QueryTriggerInteraction.Ignore)) { clear = false; break; } }
                if (clear) { mine = A + Vector3.up * .3f; spot = B + Vector3.up * .3f; }
            }
            log.Append(clear ? " clear line" : " NO CLEAR LINE FOUND");
            for (int w = 0; w < GameTuning.Guns; w++)
            {
                if (!foe) break; foe.health = 90000; foe.car.Teleport(spot, face * Quaternion.Euler(0, 60, 0)); p.car.Teleport(mine, face); p.manned = false; float idle = Time.time; while (p.QueuedShots > 0 && Time.time - idle < 1) yield return null; if (p.level[w] == 0) p.Give(w, 1); p.charge[w] = 2; p.Select(w); p.manned = true; float hp = foe.health; bool shot = false;
                for (float s = 0; s < ((WeaponId)w == WeaponId.Mortar || (WeaponId)w == WeaponId.Singularity || (WeaponId)w == WeaponId.MissileRack ? 4.5f : 1.9f); s += Time.deltaTime)
                {
                    var d = foe.Center - p.Eye; p.aimYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; p.aimPitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg; p.aimHit = Vehicle.Trace(p.Eye, d.normalized, 210, 0, p, out var h) ? h.point : p.Eye + d.normalized * 210; p.Trigger(s > .5f && s < 1.2f); yield return null;
                    if (!shot && s > (w == (int)WeaponId.Railgun ? 1.1f : .62f)) { shot = true; yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); var rt = new RenderTexture(W, H, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear); Graphics.Blit(t, rt); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), w % 4 * W, (3 - w / 4) * H); RenderTexture.active = null; rt.Release(); Object.Destroy(t); }
                }
                var m = p.Weapon.root.InverseTransformPoint(p.Weapon.Muzzle(0)); float near = 1e9f; foreach (var mf in p.Weapon.root.GetComponentsInChildren<MeshFilter>()) foreach (var q in mf.sharedMesh.vertices) near = Mathf.Min(near, (p.Weapon.root.InverseTransformPoint(mf.transform.TransformPoint(q)) - m).sqrMagnitude);
                log.Append(" | " + (WeaponId)w + " on " + p.Weapon.id + " muzzle to model " + Mathf.Sqrt(near).ToString("0.00") + " m, damage " + (hp - foe.health).ToString("0"));
            }
            sheet.Apply(); File.WriteAllBytes("DevBridge/guns_all.jpg", sheet.EncodeToJPG(86)); Debug.Log("GUNTEST" + log + " | " + FinaleTest.Restore()); Object.Destroy(me);
        }

        /// <summary>Same framing as LookPreview.GunIcons, for the guns named.</summary>
        public static string Icons(string a)
        {
            foreach (int g in Ids(a)) { string p = "Assets/CrashCrew/Resources/Icons/weapon_" + g + ".png"; if (File.Exists(p)) File.Delete(p); } /* the .meta stays, so import settings and references survive */
            var s = LookPreview.GunIcons(); AssetDatabase.Refresh(); return s;
        }
    }
}
