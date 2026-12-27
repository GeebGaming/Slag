using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace CrashCrew.EditorTools
{
    /// <summary>Play mode check of the laser beam. Dev bridge: call CrashCrew.EditorTools.LaserTest.Go arena. Photographs the beam from the driving view, the aimed view,
    /// against a wall, from a rival, and in the highlight replay (DevBridge/laser_(arena).jpg), and reports gaps in the beam, damage and frame time.</summary>
    public static class LaserTest
    {
        public class Runner : MonoBehaviour { }
        public static string Go(string a) { if (!Application.isPlaying) return "not playing"; FinaleTest.Keep(); var r = new GameObject("LaserTest").AddComponent<Runner>(); Object.DontDestroyOnLoad(r.gameObject); r.StartCoroutine(Run(int.Parse(a), r.gameObject)); return "started"; }
        /// <summary>Close-ups of the muzzle: laser from the side, aimed to the left and in the aimed view, then the nail gun. Reports how far the beam strays from the barrel (DevBridge/laser_barrel.jpg).</summary>
        public static string Barrel(string a) { if (!Application.isPlaying) return "not playing"; FinaleTest.Keep(); var r = new GameObject("LaserTest").AddComponent<Runner>(); Object.DontDestroyOnLoad(r.gameObject); r.StartCoroutine(Close(int.Parse(a), r.gameObject)); return "started"; }
        static IEnumerator Close(int arena, GameObject me)
        {
            var G = GameManager.I; var log = new StringBuilder(); var sheet = new Texture2D(W * 2, H * 2, TextureFormat.RGB24, false); int shot = 0; DevTest.Match("0," + arena + ",3,0,0"); float t0 = Time.realtimeSinceStartup; while (G.phase != GameManager.Phase.Fight && Time.realtimeSinceStartup - t0 < 20) yield return null;
            var p = G.player; Object.Destroy(p.GetComponent<PlayerDriver>()); p.car.cmd = default; p.maxHealth = p.health = 90000; foreach (var v in G.vehicles) if (v && !v.isPlayer) { Object.Destroy(v.GetComponent<AIDriver>()); v.fireMg = false; v.car.cmd = default; } int L = (int)WeaponId.Laser; p.Give(L, 1); p.Select(L); yield return new WaitForSeconds(1.5f);
            var cam = new GameObject("Close cam").AddComponent<Camera>(); cam.CopyFrom(G.cam.cam); cam.enabled = false; cam.fieldOfView = 50; UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true; var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            IEnumerator Snap(bool side) { yield return new WaitForEndOfFrame(); if (side) { var w = p.Weapon.root; cam.transform.position = w.position + w.right * 3.2f + w.up * 1.6f + w.forward * 1.2f; cam.transform.LookAt(w.position + w.up * .5f + w.forward * 1.3f); cam.targetTexture = rt; cam.Render(); } else { var t = ScreenCapture.CaptureScreenshotAsTexture(); var lin = new RenderTexture(W, H, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear); Graphics.Blit(t, lin); RenderTexture.active = lin; sheet.ReadPixels(new Rect(0, 0, W, H), shot % 2 * W, (1 - shot / 2) * H); RenderTexture.active = null; lin.Release(); Object.Destroy(t); shot++; yield break; } RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), shot % 2 * W, (1 - shot / 2) * H); RenderTexture.active = null; shot++; }
            float off = 0, bend = 0; int n = 0; var marks = new[] { new Vector3(0, 0, 25), new Vector3(-12, 0, 5), new Vector3(3, 0, 6), new Vector3(8, 6, 20) };
            foreach (bool aimed in new[] { false, true }) for (int k = 0; k < marks.Length; k++)
            {
                p.charge[L] = p.MaxCharge(L); p.manned = aimed; for (float s = 0; s < 1; s += Time.deltaTime)
                {
                    var at = p.transform.TransformPoint(marks[k]); if (aimed) { var d = at - p.Eye; p.aimYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; p.aimPitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg; p.aimHit = Vehicle.Trace(p.Eye, d.normalized, 210, 0, p, out var h) ? h.point : p.Eye + d.normalized * 210; } else p.aimPoint = at;
                    p.Trigger(true); yield return new WaitForEndOfFrame(); if (s < .12f) continue; var b = GameObject.Find("Laser beam"); if (!b) continue; var l = b.GetComponentInChildren<LineRenderer>(); Vector3 a0 = l.GetPosition(0), a1 = l.GetPosition(1); var w = p.Weapon.root; var q = w.InverseTransformPoint(a0); off = Mathf.Max(off, new Vector2(q.x, q.y - .56f).magnitude); bend = Mathf.Max(bend, Vector3.Angle(w.forward, a1 - a0)); n++;
                }
                if (!aimed && k < 2) yield return Snap(true); if (aimed && k == 0) yield return Snap(false);
            }
            p.Trigger(false); p.manned = false; p.aimPoint = p.transform.TransformPoint(marks[0]); yield return new WaitForSeconds(.3f); int N = (int)WeaponId.NailGun; p.Give(N, 1); p.Select(N); p.charge[N] = 2; for (float s = 0; s < .6f; s += Time.deltaTime) { p.Trigger(true); yield return null; } yield return Snap(true); p.Trigger(false);
            log.Append("frames " + n + " | beam starts at most " + off.ToString("0.000") + " m off the barrel's center line | worst bend at the muzzle " + bend.ToString("0.0") + " deg"); sheet.Apply(); File.WriteAllBytes("DevBridge/laser_barrel.jpg", sheet.EncodeToJPG(88)); Debug.Log("LASERTEST " + log + " | " + FinaleTest.Restore()); Object.Destroy(cam.gameObject); Object.Destroy(me);
        }
        const int W = 800, H = 450;
        static IEnumerator Run(int arena, GameObject me)
        {
            var G = GameManager.I; var log = new StringBuilder(); int sync = QualitySettings.vSyncCount; QualitySettings.vSyncCount = 0; var sheet = new Texture2D(W * 3, H * 3, TextureFormat.RGB24, false); int shot = 0;
            IEnumerator Snap() { yield return new WaitForEndOfFrame(); if (shot > 8) yield break; var t = ScreenCapture.CaptureScreenshotAsTexture(); var rt = new RenderTexture(W, H, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear); Graphics.Blit(t, rt); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), shot % 3 * W, (2 - shot / 3) * H); RenderTexture.active = null; rt.Release(); Object.Destroy(t); shot++; }
            DevTest.Match("0," + arena + ",3,0,0"); float t0 = Time.realtimeSinceStartup; while (G.phase != GameManager.Phase.Fight && Time.realtimeSinceStartup - t0 < 20) yield return null;
            var p = G.player; Object.Destroy(p.GetComponent<PlayerDriver>()); p.car.cmd = default; Vehicle foe = null; foreach (var v in G.vehicles) if (v && !v.isPlayer) { Object.Destroy(v.GetComponent<AIDriver>()); v.fireMg = false; v.car.cmd = default; v.maxHealth = v.health = 90000; foe = v; } p.maxHealth = p.health = 90000;
            float open = 0; var face = p.transform.rotation; for (int k = 0; k < 24; k++) { var q = Quaternion.Euler(0, k * 15, 0); float d = Physics.SphereCast(p.Center + Vector3.up * 2, 1.6f, q * Vector3.forward, out var wall, 60, Layers.World, QueryTriggerInteraction.Ignore) ? wall.distance : 60; if (d > open) { open = d; face = q; } }
            p.car.Teleport(p.transform.position + Vector3.up * .3f, face); int L = (int)WeaponId.Laser; p.Give(L, 1); p.Select(L); p.charge[L] = p.MaxCharge(L); foe.car.Teleport(G.arena.nav.Nearest(p.transform.position + face * Vector3.forward * Mathf.Min(24, open - 4)) + Vector3.up, face * Quaternion.Euler(0, 60, 0)); yield return new WaitForSeconds(1.5f);
            float still = 0; int n0 = 0; for (float s = 0; s < 1.5f; s += Time.unscaledDeltaTime) { still += Time.unscaledDeltaTime; n0++; yield return null; }
            // held on a rival from the driving view, through more than one charge
            p.target = foe; float h0 = foe.health, on = 0, worst = 0, gap = 0; int gaps = 0, n1 = 0, snaps = 0; bool was = false; var per = new StringBuilder(); float last = foe.health, next = 1;
            for (float s = 0; s < 6; s += Time.deltaTime) { p.Trigger(true); yield return null; bool lit = p.LaserOn; if (was && !lit) gaps++; if (was && !lit) gap += Time.deltaTime; was |= lit; on += Time.unscaledDeltaTime; worst = Mathf.Max(worst, Time.unscaledDeltaTime); n1++; if (s >= next) { per.Append((last - foe.health).ToString("0") + " "); last = foe.health; next++; } if (snaps == 0 && s > .3f || snaps == 1 && s > 4) { snaps++; yield return Snap(); } }
            float end = Time.time; int after = 0; while (p.LaserOn && Time.time - end < 2) { p.Trigger(false); yield return null; after++; } p.Trigger(false);
            log.Append("arena " + arena + " " + G.arena.name + " night " + FX.Night + " | off after release " + (Time.time - end).ToString("0.00") + "s | frames with a gap " + gaps + " | damage per second " + per + "| ms per frame off " + (still / n0 * 1000).ToString("0.0") + " on " + (on / n1 * 1000).ToString("0.0") + " worst " + (worst * 1000).ToString("0"));
            // aimed view: on the rival, then a wall or the ground
            void Aim(Vector3 at) { var d = at - p.Eye; p.aimYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; p.aimPitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg; p.aimHit = Vehicle.Trace(p.Eye, d.normalized, 210, 0, p, out var h) ? h.point : p.Eye + d.normalized * 210; }
            p.charge[L] = p.MaxCharge(L); p.manned = true; for (float s = 0; s < 1; s += Time.deltaTime) { Aim(foe.Center); yield return null; } for (float s = 0; s < 1.6f; s += Time.deltaTime) { Aim(foe.Center); p.Trigger(true); yield return null; } yield return Snap();
            for (float s = 0; s < .8f; s += Time.deltaTime) { Aim(p.transform.position + face * new Vector3(5, 0, 14)); p.Trigger(true); yield return null; } yield return Snap(); p.Trigger(false); p.manned = false; p.target = null; yield return new WaitForSeconds(1);
            // sweeping past the nearest wall from the driving view
            var side = face * Vector3.right; Vector3 mark = p.Center + side * 30; float bd = 1e9f; for (int k = 0; k < 36; k++) { var d = Quaternion.Euler(0, k * 10, 0) * Vector3.forward; if (Vector3.Angle(d, face * Vector3.forward) < 50 && Physics.Raycast(p.Center, d, out var h, 90, Layers.World) && h.normal.y < .3f && h.distance < bd) { bd = h.distance; mark = h.point; } }
            p.charge[L] = p.MaxCharge(L); for (float s = 0; s < 1; s += Time.deltaTime) { p.aimPoint = mark; p.Trigger(true); yield return null; } yield return Snap(); p.Trigger(false); p.aimPoint = null; yield return new WaitForSeconds(.7f);
            // a rival burns you, and is wrecked right after so the replay has something to show
            foe.Give(L, 1); foe.Select(L); foe.charge[L] = 2; foe.target = p; p.charge[L] = p.MaxCharge(L); p.target = foe; float mine = p.health; for (float s = 0; s < 1.8f; s += Time.deltaTime) { foe.FireSpecial(); if (s > .9f) p.Trigger(true); yield return null; if (snaps == 2 && s > .7f) { snaps++; yield return Snap(); } }
            log.Append(" | rival did " + (mine - p.health).ToString("0")); foe.Damage(1e6f, p, foe.Center, "LASER"); p.Trigger(false); yield return new WaitForSeconds(2.6f); int live = 0; foreach (var b in Object.FindObjectsByType<LaserBeam>(FindObjectsSortMode.None)) if (b.GetComponentInChildren<LineRenderer>()) live++; log.Append(" | beams still drawn after the wreck " + live + " | clips " + Highlights.Count);
            bool done = false; Highlights.Reel(() => done = true); float wait = 0; t0 = Time.realtimeSinceStartup; int seen = 0;
            while (!done && Time.realtimeSinceStartup - t0 < 25) { yield return null; wait -= Time.unscaledDeltaTime; bool beam = false; foreach (var l in Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None)) if (l.transform.parent && l.transform.parent.name == "Replay piece" && l.positionCount > 1) beam = true; if (beam) { seen++; if (wait <= 0) { wait = .9f; yield return Snap(); } } }
            log.Append(" | replay finished " + done + ", frames with a beam " + seen); sheet.Apply(); File.WriteAllBytes("DevBridge/laser_" + arena + ".jpg", sheet.EncodeToJPG(85)); QualitySettings.vSyncCount = sync; Debug.Log("LASERTEST " + log + " | " + FinaleTest.Restore()); Object.Destroy(me);
        }
    }
}
