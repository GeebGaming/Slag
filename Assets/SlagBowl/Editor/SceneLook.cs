using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace SlagBowl.EditorTools
{
    /// <summary>Close photos of props and arena pieces, without Play mode. The driver's view of a whole arena is LookPreview.Shot.</summary>
    public static class SceneLook
    {
        /// <summary>Switches between the modelled props (1) and the old block shapes (0) until scripts reload.</summary>
        public static string Use(string a) { Scene3D.On = a.Trim() != "0"; return "modelled props " + Scene3D.On; }
        /// <summary>file[,biome] : one of everything on open ground.</summary>
        public static string Line(string a)
        {
            var s = a.Split(','); int biome = s.Length > 1 ? int.Parse(s[1]) : 0; return Photo(s[0], () => Arena.Build(biome), (ar, cam) =>
            {
                var F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic; object Call(string n, params object[] p) { return typeof(Arena).GetMethod(n, F).Invoke(ar, p); } object Get(string n) { return typeof(Arena).GetField(n, F).GetValue(ar); }
                ar.art = new District(new System.Random(3)) { soft = Soft.On, models = ar.transform }; var o = new Vector3(0, 0, -50); var pro = ar.transform;
                Call("Can", o.x - 9f, 0f, o.z + 7f, 78f, 1); Call("Can", o.x - 9f, 3.2f, o.z + 7.5f, 84f, 0); Call("R", o.x + 8f, 0f, o.z + 7f, 6.4f, 3.2f, 9f, 150f, Get("metal")); Call("B", o.x + 1f, 0f, o.z + 9f, 2.2f, 12f, 2.2f, Get("steel"), 20f, true); Call("Lamp", o.x + 3.6f, o.z + 6f, Color.white, 9f, 0f, 1f); Call("B", o.x + 1.5f, 0f, o.z + 3.2f, 6f, 1.25f, 1.1f, Get("hazard"), 8f, true);
                Call("Crate", o.x - 5.6f, o.z + 1.6f, 0f, 1.7f); Call("Crate", o.x - 3.7f, o.z + 2f, 0f, 1.7f); Call("Crate", o.x - 4.7f, o.z + 1.8f, 1.7f, 1.7f); Call("Barrels", o.x + 6.3f, o.z + 1.2f, 3, 0f);
                Prop P(PropKind k, float x, float y, float z, float yaw) { return Prop.Make(k, o + new Vector3(x, y, z), yaw, pro); } P(PropKind.Cone, -2.2f, 0, -1.4f, 0); P(PropKind.Cone, -1, 0, -1.9f, 20); P(PropKind.Barrier, 1.2f, 0, -.6f, 12); for (int i = 0; i < 3; i++) P(PropKind.Tire, 3.4f + i * .06f, .18f + i * .35f, -1.2f, i * 40); var lean = P(PropKind.Tire, 4.6f, .6f, -1.2f, 0); lean.transform.rotation = Quaternion.Euler(72, 30, 0); P(PropKind.Can, 5.9f, 0, -1.6f, 60); P(PropKind.Box, -4, 0, -1.6f, 12); P(PropKind.Box, -5.1f, 0, -1.4f, -8); P(PropKind.Box, -4.6f, 1.01f, -1.5f, 3); P(PropKind.Pot, -6.6f, 0, -1.7f, 0);
                ar.art.Bake(ar.transform); cam.fieldOfView = 40; cam.transform.position = o + new Vector3(-.5f, 4.6f, -15.5f); cam.transform.LookAt(o + new Vector3(0, 1.7f, 1)); return "";
            });
        }
        /// <summary>file,biome,seed,x,y,z,look x,y,z : any spot in a generated arena (biome 3 = the hand-made city). y counts from the ground there.</summary>
        public static string At(string a)
        {
            var s = a.Split(','); int id = int.Parse(s[1]), seed = int.Parse(s[2]); float N(int i) { return float.Parse(s[i], System.Globalization.CultureInfo.InvariantCulture); }
            return Photo(s[0], () => id == 3 ? Arena.Build(3) : Arena.Generate(id, seed), (ar, cam) => { cam.fieldOfView = 60; cam.transform.position = new Vector3(N(3), N(4) + ar.Ground(N(3), N(5)), N(5)); cam.transform.LookAt(new Vector3(N(6), N(7), N(8))); return ""; });
        }
        /// <summary>file,biome,seed,n : the first n set pieces and zones, a small picture each on one sheet.</summary>
        public static string Pieces(string a)
        {
            var s = a.Split(','); int id = int.Parse(s[1]), seed = int.Parse(s[2]), n = int.Parse(s[3]); string got = "";
            for (int i = 0; i < n; i++) { int k = i; got += Photo(s[0] + k + ".jpg", () => Arena.Generate(id, seed), (ar, cam) => { var l = new System.Collections.Generic.List<(string, Vector3, float)>(); foreach (var p in ar.GetComponentsInChildren<SetPiece>()) l.Add((p.name, p.transform.position, p.radius)); foreach (var z in ar.zones) l.Add(("zone", z, 17)); if (k >= l.Count) return "none "; var (name, at, r) = l[k]; var inw = new Vector3(-at.x, 0, -at.z).normalized; var sd = Vector3.Cross(Vector3.up, inw); cam.fieldOfView = 50; cam.transform.position = at + inw * r * 1.25f + sd * r * 1.0f + Vector3.up * r * .6f; cam.transform.LookAt(at + Vector3.up * 2); return name + " "; }, 960, 540); } return got;
        }
        static string Photo(string file, System.Func<Arena> build, System.Func<Arena, Camera, string> set, int w = 1600, int h = 900)
        {
            var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc);
            try
            {
                var ar = build(); Physics.SyncTransforms(); var v = new GameObject("Post").AddComponent<Volume>(); v.isGlobal = true; v.sharedProfile = ar.rig.Grade(); var cam = new GameObject("Cam").AddComponent<Camera>(); cam.farClipPlane = 1700; cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; string info = set(ar, cam);
                var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; cam.Render(); cam.Render(); var old = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = old; cam.targetTexture = null; File.WriteAllBytes("DevBridge/" + file, t.EncodeToJPG(90)); Object.DestroyImmediate(t); rt.Release(); return info;
            }
            finally { foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); WreckingBall.I = null; }
        }
    }
}
