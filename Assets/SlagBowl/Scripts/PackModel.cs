using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace SlagBowl
{
    public class WeaponRig
    {
        public WeaponId id;
        public Transform root, spinner, blade; public Vector3[] muzzles; public float spinRate = 1600;
        /// <summary>The railgun's coils, back to front. They light up as it charges.</summary>
        public MeshRenderer[] cells;

        public Vector3 Muzzle(int i)
        {
            if (muzzles != null) return root.TransformPoint(muzzles[i % muzzles.Length]);
            // the rocket pods and the missile rack: twelve tubes, left and right in turn
            float s = i % 2 == 0 ? 1 : -1; return root.TransformPoint(s * (.36f + .17f * ((i / 2) % 3)), .28f + .2f * ((i / 6) % 2), .7f);
        }
    }

    public class VehicleRig
    {
        public Transform root, body, socket, ram;
        public List<Transform> wheels = new List<Transform>();
        public List<Vector3> pivots = new List<Vector3>();
        public List<float> radii = new List<float>();
        /// <summary>The tires are drawn smaller and narrower than the wheels the physics drive on, so they fit under the bodywork.</summary>
        public const float Slim = .88f, Narrow = .8f;
        /// <summary>Radius of the tire as it is drawn. Anything that turns a wheel must use this, or the tread no longer covers the distance driven.</summary>
        public float Seen(int i) { return radii[i] * Slim; }
        /// <summary>How far each wheel can move up before it meets the bodywork (CarModels.cs, Rooms).</summary>
        public float[] room;
        /// <summary>Middle of a drawn wheel at rest: low enough that the smaller tire still stands on the road.</summary>
        public Vector3 Hub(int i) { var p = pivots[i]; p.y -= radii[i] - Seen(i); return p; }
        WheelLook[] looks;
        /// <summary>Tells a wheel how many degrees it turned this frame, so its tread is drawn to suit.</summary>
        public void Tread(int i, float turn) { if (looks == null || looks.Length != wheels.Count) looks = new WheelLook[wheels.Count]; looks[i].Set(wheels[i], turn); }
        public List<Transform> plates = new List<Transform>();
        public Bounds bounds;
        /// <summary>Mouth of each exhaust pipe on the chassis, and the way it blows.</summary>
        public List<(Vector3 p, Vector3 dir)> pipes = new List<(Vector3, Vector3)>();
        public Material material;
        /// <summary>The whole body before it is cut into panels, and the boost flame color (Loot, kind Flame; 0 is the standard blue).</summary>
        public Mesh skin; public int flame;
        /// <summary>The wheel inside the tire, drawn for a tire of radius .5 and half width .24, outside toward -x. Null on the old models.</summary>
        public Mesh rim; public bool modelled;
        public Renderer[] renderers;
        /// <summary>Only the boss mech has these: where each weapon fires from (its arm guns), instead of a roof turret.</summary>
        public Dictionary<WeaponId, Transform> mounts;
    }

    /// <summary>Loads the meshes converted from CrashCrew.blend and assembles them.</summary>
    public static partial class PackModel
    {
        class Part { public string name; public Vector3 pivot; public Mesh mesh; }
        static Dictionary<string, List<Part>> groups;
        static string[] colors;
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

        static string Str(BinaryReader r) { return Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32())); }

        static void Load()
        {
            if (groups != null && groups["Viper"][0].mesh != null) return;
            groups = new Dictionary<string, List<Part>>(); mats.Clear();
            using (var r = new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("SlagBowlPack").bytes)))
            {
                r.ReadInt32();
                colors = new string[r.ReadInt32()];
                for (int i = 0; i < colors.Length; i++) colors[i] = Str(r);
                int n = r.ReadInt32();
                for (int p = 0; p < n; p++)
                {
                    string g = Str(r), name = Str(r);
                    var part = new Part { name = name, pivot = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()) };
                    int nv = r.ReadInt32(), nt = r.ReadInt32();
                    var v = new Vector3[nv]; var nr = new Vector3[nv]; var uv = new Vector2[nv]; var t = new int[nt];
                    for (int i = 0; i < nv; i++)
                    {
                        v[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                        nr[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                        uv[i] = new Vector2((r.ReadInt32() + .5f) / 16f, .5f);
                    }
                    for (int i = 0; i < nt; i++) t[i] = r.ReadInt32();
                    if (nv > 0)
                    {
                        var m = new Mesh { name = g + "_" + name };
                        if (nv > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                        m.vertices = v; m.normals = nr; m.uv = uv; m.triangles = t; m.RecalculateBounds();
                        part.mesh = m;
                    }
                    if (!groups.TryGetValue(g, out var list)) groups[g] = list = new List<Part>();
                    list.Add(part);
                }
            }
        }

        static string Title(string s) { return s.Substring(0, 1).ToUpper() + s.Substring(1).ToLower(); }

        /// <summary>One material per car: a small palette where the hull color is swapped for the paint job.</summary>
        public static Material Mat(string hullHex, Color paint, bool wreck = false)
        {
            Load();
            string key = hullHex + ColorUtility.ToHtmlStringRGB(paint) + wreck;
            if (mats.TryGetValue(key, out var m) && m != null) return m;
            var alb = new Texture2D(16, 3, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var em = new Texture2D(16, 3, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            bool special = GameTuning.Special(paint, out var fin);
            for (int i = 0; i < 16; i++)
            {
                Color c = Color.black, e = Color.black;
                if (i < colors.Length)
                {
                    c = colors[i] == hullHex ? paint : GameTuning.Hex(colors[i]);
                    if (colors[i] == "ffda85" || colors[i] == "ff3311") e = c;
                    if (wreck) { c = Color.Lerp(c * .12f, new Color(.07f, .06f, .055f), .6f); c.a = 1; e = Color.black; }
                }
                string n = i < colors.Length ? colors[i] : ""; bool tint = n == hullHex; if (!wreck) c = tint ? Assets.Weather(c, .9f) : Assets.Weather(c, .85f);
                // alpha carries shine, emission alpha carries metal: glass, rubber, bare steel and clear-coated paint all answer light differently
                c.a = wreck ? .12f : n == "123245" ? .97f : n == "171d26" ? .3f : n == "b6c4cc" || n == "485569" || n == "343e51" ? .62f : tint ? .84f : .6f; e.a = wreck ? .1f : n == "b6c4cc" ? .9f : n == "485569" || n == "343e51" ? .7f : tint ? .12f : 0;
                if (tint && !wreck && special) { c = fin.metal > .5f ? paint : c; c.a = fin.shine; e = fin.glow; e.a = fin.metal; }
                alb.SetPixel(i, 1, c); em.SetPixel(i, 1, e);
            }
            PaintFinishes(alb, em, wreck); alb.Apply(); em.Apply();
            m = new Material(Assets.LitEmissive) { name = "Car_" + key };
            m.SetTexture("_BaseMap", alb); m.SetColor("_BaseColor", Color.white);
            m.SetTexture("_EmissionMap", em); m.SetColor("_EmissionColor", Color.white * 2);
            m.SetFloat("_Paint", 1); m.SetFloat("_Smoothness", wreck ? .1f : .4f); m.SetFloat("_Metallic", wreck ? 0 : .04f);
            mats[key] = m;
            return m;
        }

        static Transform Make(Part p, Transform parent, Material mat)
        {
            var go = new GameObject(p.name);
            go.transform.SetParent(parent, false); go.transform.localPosition = p.pivot;
            if (p.mesh != null) { go.AddComponent<MeshFilter>().sharedMesh = p.mesh; go.AddComponent<MeshRenderer>().sharedMaterial = mat; }
            return go.transform;
        }

        /// <summary>Paint for a gun that is not on its own car.</summary>
        public static Material GunMat(int w) { var d = GameTuning.I.vehicles[w < 6 ? w : 0]; return Mat(d.hullHex, GameTuning.Hex(d.hullHex)); }
        public static WeaponRig BuildWeapon(WeaponId id, Transform parent, Material mat)
        {
            Load(); return GunShapes.Build(id, parent, mat);
        }

        /// <summary>Which Deadlock body stands in for each car in the pack.</summary>
        public static readonly int[] Kit = { 0, 1, 3, 2, 0, 4 };
        [System.Serializable] class BodyData { public float[] xyz; public int[] tri, paint; }
        static readonly Dictionary<string, Mesh> kitMeshes = new Dictionary<string, Mesh>();
        public static float PaintU(string hex) { Load(); return (Col(hex) + .5f) / 16f; }
        static int Col(string hex) { return Mathf.Max(0, System.Array.IndexOf(colors, hex)); }

        /// <summary>Deadlock body, recolored onto the pack palette so paint jobs and wreck materials keep working.</summary>
        static Mesh Body(int id, string hull)
        {
            string k = "b" + id + hull; if (kitMeshes.TryGetValue(k, out var m) && m) return m; var d = JsonUtility.FromJson<BodyData>(Resources.Load<TextAsset>("Bodies/" + id).text); int[] map = { Col(hull), Col("171d26"), Col("123245"), Col("b6c4cc"), Col("fff2cc"), Col("ff3311"), Col("ffda85") };
            int n = d.tri.Length; var v = new Vector3[n]; var uv = new Vector2[n]; var t = new int[n]; for (int i = 0; i < n; i++) { int q = d.tri[i] * 3; v[i] = new Vector3(d.xyz[q], d.xyz[q + 1], d.xyz[q + 2]); uv[i] = new Vector2((map[d.paint[i / 3]] + .5f) / 16f, .5f); t[i] = i; }
            m = new Mesh { name = "Deadlock body " + id, vertices = v, uv = uv, triangles = t }; m.RecalculateNormals(); m.RecalculateBounds(); kitMeshes[k] = m; return m;
        }
        static Mesh Repaint(Mesh src, string from, string to)
        {
            string k = src.name + from + to; if (kitMeshes.TryGetValue(k, out var m) && m) return m; m = Object.Instantiate(src); m.name = k; var uv = m.uv; float a = (Col(from) + .5f) / 16f, b = (Col(to) + .5f) / 16f; for (int i = 0; i < uv.Length; i++) if (Mathf.Abs(uv[i].x - a) < .01f) uv[i].x = b; m.uv = uv; kitMeshes[k] = m; return m;
        }

        /// <summary>Same parts and pivots as the pack cars, so physics, armor and turrets need no changes.</summary>
        static VehicleRig BuildKit(VehicleDef def, Transform parent, Material mat, int kit)
        {
            var rig = new VehicleRig { root = new GameObject("Model").transform, material = mat }; rig.root.SetParent(parent, false); rig.body = new GameObject("Chassis").transform; rig.body.SetParent(rig.root, false); bool soft = Soft.Car(Title(def.name)); var mesh = Body(kit, def.hullHex); if (soft) mesh = Soft.Kit(mesh, PaintU("171d26")); Make(new Part { name = "Body", mesh = mesh }, rig.body, mat); rig.bounds = mesh.bounds;
            Mesh right = null, left = null; foreach (var p in groups["Viper"]) { if (p.name == "Wheel_0") right = Repaint(p.mesh, "e73329", def.hullHex); if (p.name == "Wheel_2") left = Repaint(p.mesh, "e73329", def.hullHex); } if (soft) { right = Soft.Part(right, "Wheel"); left = Soft.Part(left, "Wheel"); } const float R = .5f;
            for (int i = 0; i < 4; i++) { bool r = i < 2; var pv = new Vector3(r ? 1.05f : -1.05f, R, i % 2 == 0 ? 1.5f : -1.5f); var w = Make(new Part { name = "Wheel_" + i, pivot = pv, mesh = r ? right : left }, rig.root, mat); w.localScale = Vector3.one * (R / right.bounds.extents.y); rig.wheels.Add(w); rig.pivots.Add(pv); rig.radii.Add(R); }
            rig.socket = Make(new Part { name = "RoofSocket", pivot = new Vector3(0, mesh.bounds.max.y - .03f, 0) }, rig.body, mat); int s = 0;
            foreach (var p in groups[Title(def.name)]) { if (p.name == "Armor_Ram") rig.ram = Make(new Part { name = p.name, pivot = new Vector3(0, Mathf.Max(.56f, p.pivot.y), 2.4f), mesh = soft ? Soft.Part(p.mesh, p.name) : p.mesh }, rig.body, mat); else if (p.name.StartsWith("Armor_Side")) { rig.plates.Add(Make(new Part { name = p.name, pivot = new Vector3(Mathf.Sign(p.pivot.x) * 1.12f, .92f, p.pivot.z * 1.1f), mesh = soft ? Soft.Part(p.mesh, p.name) : p.mesh }, rig.body, mat)); s++; } }
            rig.renderers = rig.root.GetComponentsInChildren<Renderer>(); return rig;
        }

        public static VehicleRig BuildVehicle(VehicleDef def, Transform parent, Material mat, int kit = -1, bool light = false)
        {
            Load(); if (def.name == MechBoss.Name) return MechBoss.Build(def, parent, mat); var rig = BuildCar(def, parent, mat, kit); Dress(rig, def, IsCustom(def.name) ? -1 : kit, light || Perf.Low); Fit(rig, IsCustom(def.name) || kit < 0 ? def.name : "KIT" + kit); var bd = rig.body.Find("Body"); if (bd) rig.skin = bd.GetComponent<MeshFilter>().sharedMesh; Exhaust.Pipes(rig, def.name, IsCustom(def.name) ? -1 : kit); rig.renderers = rig.root.GetComponentsInChildren<Renderer>(); return rig;
        }
        static VehicleRig BuildCar(VehicleDef def, Transform parent, Material mat, int kit)
        {
            if (IsCustom(def.name)) return BuildCustom(def, parent, mat); if (kit >= 0) return BuildKit(def, parent, mat, kit);
            var rig = new VehicleRig { root = new GameObject("Model").transform, material = mat };
            rig.root.SetParent(parent, false);
            rig.body = new GameObject("Chassis").transform; rig.body.SetParent(rig.root, false);
            bool soft = Soft.Car(Title(def.name));
            foreach (var p in groups[Title(def.name)])
            {
                bool wheel = p.name.StartsWith("Wheel");
                var t = Make(soft ? new Part { name = p.name, pivot = p.pivot, mesh = Soft.Part(p.mesh, p.name) } : p, wheel ? rig.root : rig.body, mat);
                if (wheel) { rig.wheels.Add(t); rig.pivots.Add(p.pivot); rig.radii.Add(p.mesh.bounds.extents.y); }
                else if (p.name == "RoofSocket") rig.socket = t;
                else if (p.name == "Armor_Ram") rig.ram = t;
                else if (p.name.StartsWith("Armor_Side")) rig.plates.Add(t);
                else if (p.name == "Body") rig.bounds = p.mesh.bounds;
            }
            rig.renderers = rig.root.GetComponentsInChildren<Renderer>();
            return rig;
        }
    }

    /// <summary>Shared materials, textures and cached resource loading.</summary>
    public static class Assets
    {
        static readonly Dictionary<string, Object> cache = new Dictionary<string, Object>();
        static T Get<T>(string path) where T : Object
        {
            string k = typeof(T).Name + path;
            if (cache.TryGetValue(k, out var o) && o != null) return (T)o;
            var r = Resources.Load<T>(path); cache[k] = r; return r;
        }

        public static Texture2D Tex(string n) { return Get<Texture2D>("Tex/" + n); }
        public static AudioClip Sfx(string n) { return Get<AudioClip>("Sfx/" + n); }
        public static Font Display { get { return Get<Font>("Fonts/Anton"); } }
        public static Font Body { get { return Get<Font>("Fonts/BigShoulders"); } }

        static Material lit;
        /// <summary>Template for every solid surface: real grain, grime and wetness on top of one flat color.</summary>
        public static Material Lit { get { if (!lit) { lit = new Material(Get<Shader>("Shaders/Surface")) { name = "Surface" }; lit.SetColor("_EmissionColor", Color.black); } return lit; } }
        public static Material LitEmissive { get { return Lit; } }
        public static void SurfaceGlobals(bool wet, int arena, Color dust, Color hazeSun)
        {
            bool dirt = arena == 0 || arena == 4;
            Shader.SetGlobalTexture("_SurfRoad", Tex(arena == 4 ? "surf_grass" : dirt ? "surf_dirt" : "surf_road")); Shader.SetGlobalTexture("_SurfWall", Tex("surf_wall")); Shader.SetGlobalTexture("_SurfMacro", Tex("surf_macro")); Shader.SetGlobalFloat("_Wet", wet ? 1 : 0); Shader.SetGlobalFloat("_Dusty", dirt ? 1 : 0); Shader.SetGlobalColor("_DustCol", dust); Shader.SetGlobalColor("_HazeSun", hazeSun);
        }
        /// <summary>Paint fades outdoors. Pure toy colors are the quickest way to make light look fake.</summary>
        public static Color Weather(Color c, float sat = .74f) { Color.RGBToHSV(c, out float h, out float s, out float v); var q = Color.HSVToRGB(h, s * sat, Mathf.Min(v * .9f, .86f)); q.a = c.a; return q; }

        public static Material Jet()
        {
            if (surf.TryGetValue("jet", out var m) && m != null) return m; m = new Material(Get<Shader>("Shaders/FxJet")) { name = "jet" }; surf["jet"] = m; return m;
        }
        public static Material Flame(float glow)
        {
            string k = "flame" + glow; if (surf.TryGetValue(k, out var m) && m != null) return m; m = new Material(Get<Shader>("Shaders/FxFlame")) { name = k }; m.SetFloat("_Glow", glow); m.SetTexture("_Sheet", Tex("fx_firesheet")); surf[k] = m; return m;
        }
        static Texture3D noise;
        /// <summary>A small block of random numbers that the fire and smoke shaders read. One look-up replaces eight calculations in every layer of every pixel.</summary>
        static void Noise()
        {
            if (noise) return; const int N = 32; noise = new Texture3D(N, N, N, TextureFormat.R16, false) { name = "Fire noise", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave }; var r = new System.Random(5); var d = new ushort[N * N * N]; for (int i = 0; i < d.Length; i++) d[i] = (ushort)r.Next(65536); noise.SetPixelData(d, 0); noise.Apply(false, true); Shader.SetGlobalTexture("_FxNoise", noise);
        }
        public static Material Blast(float glow)
        {
            Noise(); string k = "blast" + glow; if (surf.TryGetValue(k, out var m) && m != null) return m; m = new Material(Get<Shader>("Shaders/FxBlast")) { name = k }; m.SetFloat("_Glow", glow); surf[k] = m; return m;
        }
        public static Material Puff(float glow)
        {
            Noise(); string k = "puff" + glow; if (surf.TryGetValue(k, out var m) && m != null) return m; m = new Material(Get<Shader>("Shaders/FxPuff")) { name = k }; m.SetFloat("_Glow", glow); surf[k] = m; return m;
        }

        /// <summary>Solid color. This is the whole material set of the Deadlock look.</summary>
        public static Material Flat(int rgb, float glow = 0, float gloss = .12f)
        {
            string k = "flat" + rgb + "_" + glow + "_" + gloss; if (surf.TryGetValue(k, out var m) && m != null) return m; var c = District.Rgb(rgb); m = new Material(glow > 0 ? LitEmissive : Lit) { name = glow > 0 ? "glow" : "flat", enableInstancing = true }; m.SetFloat("_Smoothness", gloss); m.SetFloat("_Metallic", 0);
            if (glow > 0) { m.SetTexture("_EmissionMap", null); m.SetColor("_EmissionColor", c * glow); m.SetColor("_BaseColor", glow > 1 ? c * .4f : Weather(c)); } else m.SetColor("_BaseColor", Weather(c)); surf[k] = m; return m;
        }
        static readonly Dictionary<string, Color> flatBase = new Dictionary<string, Color> { { "metal", new Color(.66f, .7f, .75f) }, { "hazard", new Color(.976f, .686f, .22f) }, { "concrete", new Color(.8f, .8f, .78f) }, { "ground", new Color(.8f, .76f, .7f) }, { "corrugated", new Color(.85f, .85f, .85f) } };

        static readonly Dictionary<string, Material> surf = new Dictionary<string, Material>();
        public static Material Surface(string tex, Color tint, float smooth = .15f, float metal = 0, float emission = 0)
        {
            string k = tex + tint + smooth + metal + emission;
            if (surf.TryGetValue(k, out var m) && m != null) return m;
            m = new Material(emission > 0 ? LitEmissive : Lit) { name = tex };
            Color fb = Color.white; if (!string.IsNullOrEmpty(tex)) flatBase.TryGetValue(tex, out fb); if (tex == "facade" || fb.a == 0) fb = Color.white; var col = tint * fb; col.a = 1;
            if (smooth > .85f) m.SetFloat("_Grain", 0); else col = Weather(col); m.SetColor("_BaseColor", col); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            if (emission > 0)
            {
                Texture e = null;
                m.SetTexture("_EmissionMap", e); m.SetColor("_EmissionColor", (e != null ? Color.white : tint) * emission); if (e == null) m.SetColor("_BaseColor", tint * .35f);
            }
            m.enableInstancing = true; surf[k] = m; return m;
        }

        public static Material Fx(string tex, bool add, float gain = 2)
        {
            string k = "fx" + tex + add + gain;
            if (surf.TryGetValue(k, out var m) && m != null) return m;
            m = new Material(Get<Shader>(add ? "Shaders/FxAdd" : "Shaders/FxAlpha")) { name = k, mainTexture = Tex(tex) };
            if (add) m.SetFloat("_Gain", gain);
            surf[k] = m; return m;
        }

        /// <summary>See-through glowing volume for beacons and strike markers.</summary>
        public static Material Beam(Color c)
        {
            string k = "beam" + c; if (surf.TryGetValue(k, out var m) && m != null) return m;
            m = new Material(Get<Shader>("Shaders/Beam")); m.SetColor("_Color", c); surf[k] = m; return m;
        }

        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        public static Sprite Spr(string path, float border = 0)
        {
            if (sprites.TryGetValue(path, out var s) && s != null) return s;
            var t = Get<Texture2D>(path); if (t == null) return null;
            s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, Vector4.one * border);
            sprites[path] = s; return s;
        }
    }
}
