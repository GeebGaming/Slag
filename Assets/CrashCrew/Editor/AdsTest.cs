using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace CrashCrew.EditorTools
{
    /// <summary>Checks the plain gun aim (no scope) for every gun on every car: the gun must sit below the crosshair. Writes
    /// DevBridge/ads_test.txt, a contact sheet of all guns on the first car (ads_sheet.jpg) and the blend into the seat at
    /// 0, 50 and 100 percent (ads_blend.jpg).</summary>
    public static class AdsTest
    {
        const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
        [MenuItem("Crash Crew/Test Gun Aim View")] static void Menu() { Run(); }
        public static void Batch() { EditorSceneManager.OpenScene(EditorBuildSettings.scenes[0].path); Run(); }

        static void Run()
        {
            var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc); var log = new StringBuilder(); var T = GameTuning.I; float blendWas = T.adsBlendTime;
            try
            {
                var g = new GameObject("gm").AddComponent<GameManager>(); GameManager.I = g; Layers.Setup(); g.arena = Arena.Generate(0, 4242); g.phase = GameManager.Phase.Fight;
                var o = g.arena.nav.Nearest(Vector3.zero); var post = new GameObject("Post").AddComponent<Volume>(); post.isGlobal = true; post.sharedProfile = g.arena.rig.Grade();
                var cam = new GameObject("Cam").AddComponent<Camera>(); cam.farClipPlane = 900; cam.nearClipPlane = .06f; cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                const int W = 480, H = 270; var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; cam.aspect = 16f / 9;
                var tile = new Texture2D(W, H, TextureFormat.RGB24, false);
                Vehicle Car(int c, int w)
                {
                    var v = Vehicle.Spawn(T.vehicles[c], GameTuning.Paints[0], o + Vector3.up * .1f, Quaternion.identity, "YOU", true, new Mods(), 300, 0, -1); g.vehicles.Add(v); g.player = v;
                    v.Give(w, 1); v.Select(w); v.manned = true; v.aimYaw = 0; v.aimPitch = 2; if (v.Weapon != null) v.Weapon.root.rotation = w == (int)WeaponId.Mortar ? Quaternion.identity : v.AimRotation; v.ShowSelf(false, true); return v;
                }
                // the highest point of the gun on screen, from its mesh vertices (0 = bottom, 0.5 = crosshair)
                float Top(Vehicle v, out bool center)
                {
                    float top = -1; center = false;
                    foreach (var mf in v.Weapon.root.GetComponentsInChildren<MeshFilter>(true)) { if (!mf.sharedMesh || !mf.sharedMesh.isReadable) continue; var r = mf.GetComponent<MeshRenderer>(); if (r && !r.enabled) continue; foreach (var p in mf.sharedMesh.vertices) { var vp = cam.WorldToViewportPoint(mf.transform.TransformPoint(p)); if (vp.z < cam.nearClipPlane) continue; top = Mathf.Max(top, vp.y); if (Mathf.Abs(vp.x - .5f) < .05f && Mathf.Abs(vp.y - .5f) < .05f) center = true; } }
                    return top;
                }
                void Grab(Texture2D into, int x, int y)
                {
                    cam.Render(); cam.Render(); RenderTexture.active = rt; tile.ReadPixels(new Rect(0, 0, W, H), 0, 0); tile.Apply(); RenderTexture.active = null;
                    for (int i = -9; i <= 9; i++) { if (Mathf.Abs(i) < 3) continue; tile.SetPixel(W / 2 + i, H / 2, new Color(1, .75f, .2f)); tile.SetPixel(W / 2, H / 2 + i, new Color(1, .75f, .2f)); }
                    into.SetPixels(x, y, W, H, tile.GetPixels());
                }
                int guns = System.Enum.GetValues(typeof(WeaponId)).Length; var sheet = new Texture2D(W * 4, H * 4, TextureFormat.RGB24, false); int fails = 0;
                for (int c = 0; c < T.vehicles.Length; c++)
                {
                    var line = new StringBuilder(T.vehicles[c].name + ":");
                    for (int w = 0; w < guns; w++)
                    {
                        Vehicle v = null;
                        try
                        {
                            v = Car(c, w); if (v.Weapon == null) { line.Append(" " + (WeaponId)w + " none"); continue; }
                            cam.transform.SetPositionAndRotation(v.Eye, v.AimRotation); cam.fieldOfView = 60 - ChaseCamera.AimZoom(w); float top = Top(v, out bool center); bool ok = top < .46f && !center; if (!ok) fails++;
                            line.Append(" " + (WeaponId)w + " " + top.ToString("0.00") + (ok ? "" : " BLOCKS")); if (c == 0) Grab(sheet, (w % 4) * W, (3 - w / 4) * H);
                        }
                        catch (System.Exception e) { line.Append(" " + (WeaponId)w + " EXC " + e.Message); fails++; }
                        finally { if (v) { g.vehicles.Remove(v); Object.DestroyImmediate(v.gameObject); } }
                    }
                    log.AppendLine(line.ToString());
                }
                log.AppendLine("guns that reach the crosshair: " + fails + "   (number = top of the gun on screen; the crosshair is 0.50)");
                File.WriteAllBytes("DevBridge/ads_sheet.jpg", sheet.EncodeToJPG(88));

                // the blend into the seat, through the real chase camera
                var me = Car(0, (int)WeaponId.Railgun); me.manned = true; var cc = cam.gameObject.AddComponent<ChaseCamera>(); ChaseCamera.I = cc; cc.cam = cam; cc.target = me; cc.Snap(); T.adsBlendTime = 1e6f;
                var blend = new Texture2D(W * 3, H, TextureFormat.RGB24, false); var late = typeof(ChaseCamera).GetMethod("LateUpdate", F); var seat = typeof(ChaseCamera).GetField("seat", F);
                for (int i = 0; i < 3; i++) { float k = i * .5f; seat.SetValue(cc, k); me.ShowSelf(!(cc.Seat > .6f), true); for (int n = 0; n < 30; n++) late.Invoke(cc, null); seat.SetValue(cc, k); late.Invoke(cc, null); Grab(blend, i * W, 0); log.AppendLine("blend " + (k * 100) + "%: camera " + cam.transform.position.ToString("0.0") + " fov " + cam.fieldOfView.ToString("0") ); }
                File.WriteAllBytes("DevBridge/ads_blend.jpg", blend.EncodeToJPG(88)); rt.Release();
            }
            catch (System.Exception e) { log.AppendLine("EXCEPTION " + e); }
            finally { T.adsBlendTime = blendWas; File.WriteAllText("DevBridge/ads_test.txt", log.ToString()); foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); GameManager.I = null; ChaseCamera.I = null; }
        }
    }
}
