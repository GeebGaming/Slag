using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace CrashCrew.EditorTools
{
    /// <summary>Draws the garage icons for cars that do not have one yet, and a side-by-side still of the four new cars (DevBridge/new_cars.jpg).
    /// Dev bridge: call CrashCrew.EditorTools.CarIcons.Run x (Run all draws every icon again)</summary>
    public static class CarIcons
    {
        [MenuItem("Crash Crew/Draw Missing Car Icons")] static void Menu() { Debug.Log(Run("")); }

        public static string Run(string a)
        {
            var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc); bool fog = RenderSettings.fog; var made = new System.Text.StringBuilder();
            try
            {
                var T = GameTuning.I; RenderSettings.fog = false; RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = Color.white * .9f; RenderSettings.ambientEquatorColor = Color.white * .6f; RenderSettings.ambientGroundColor = Color.white * .35f;
                var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 2.2f; sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(42, 150, 0);
                var cam = new GameObject("Cam").AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.clear; cam.allowHDR = false;
                Transform Build(int c, Vector3 at, float yaw)
                {
                    var d = T.vehicles[c]; var root = new GameObject(d.name).transform; root.position = at; root.rotation = Quaternion.Euler(0, yaw, 0); var m = PackModel.Mat(d.hullHex, GameTuning.Paints[GameTuning.StartPaint(c)]);
                    var rig = PackModel.BuildVehicle(d, root, m); PackModel.BuildWeapon(d.weapon, rig.socket, m); return root;
                }
                Bounds Box(Transform r) { var b = new Bounds(r.position, Vector3.zero); bool one = false; foreach (var x in r.GetComponentsInChildren<Renderer>()) { if (!one) { b = x.bounds; one = true; } else b.Encapsulate(x.bounds); } return b; }
                Texture2D Shot(int w, int h) { var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 }; cam.targetTexture = rt; cam.Render(); cam.Render(); RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = null; cam.targetTexture = null; rt.Release(); return t; }

                // garage icons, 384x240, the car's nose toward the lower right like the others
                cam.orthographic = true; cam.aspect = 384f / 240;
                for (int c = 0; c < T.vehicles.Length; c++)
                {
                    string path = "Assets/CrashCrew/Resources/Icons/car_" + c + ".png"; if (a != "all" && File.Exists(path)) continue;
                    var r = Build(c, Vector3.right * 40 * c, 128); var b = Box(r); cam.transform.rotation = Quaternion.Euler(24, 0, 0); cam.transform.position = b.center - cam.transform.forward * 20;
                    cam.orthographicSize = Mathf.Max((b.extents.y * .914f + b.extents.z * .407f) * 1.03f, b.extents.x / cam.aspect * 1.05f); var t = Shot(384, 240); File.WriteAllBytes(path, t.EncodeToPNG()); Object.DestroyImmediate(t); Object.DestroyImmediate(r.gameObject);
                    AssetDatabase.ImportAsset(path); var src = (TextureImporter)AssetImporter.GetAtPath("Assets/CrashCrew/Resources/Icons/car_0.png"); var dst = (TextureImporter)AssetImporter.GetAtPath(path);
                    if (src && dst) { var s = new TextureImporterSettings(); src.ReadTextureSettings(s); dst.SetTextureSettings(s); dst.textureType = src.textureType; dst.spriteImportMode = src.spriteImportMode; dst.SaveAndReimport(); }
                    made.Append("car_" + c + " ");
                }

                // the four new cars side by side on a concrete pad
                var pad = GameObject.CreatePrimitive(PrimitiveType.Cube); pad.transform.localScale = new Vector3(60, 1, 30); pad.transform.position = new Vector3(0, -.5f, 0); pad.GetComponent<Renderer>().sharedMaterial = Assets.Flat(0x6E737A);
                for (int i = 0; i < 4; i++) Build(6 + i, new Vector3(-9.6f + i * 6.4f, 0, 0), 145);
                cam.orthographic = false; cam.fieldOfView = 30; cam.backgroundColor = new Color(.08f, .1f, .14f); cam.fieldOfView = 30; cam.transform.position = new Vector3(0, 7f, -33); cam.transform.LookAt(new Vector3(0, .6f, 0)); cam.backgroundColor = new Color(.45f, .58f, .72f);
                var sheet = Shot(1920, 820); Directory.CreateDirectory("DevBridge"); File.WriteAllBytes("DevBridge/new_cars_raw.png", sheet.EncodeToPNG()); Object.DestroyImmediate(sheet);
            }
            finally { RenderSettings.fog = fog; foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); AssetDatabase.Refresh(); }
            return "icons drawn: " + (made.Length > 0 ? made.ToString() : "none needed");
        }
    }
}
