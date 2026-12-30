using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace SlagBowl
{
    /// <summary>
    /// The modelled cars: Resources/Cars/(name).bytes, written by Tools/Cars/make.sh from the Blender scripts next to it. Each file holds a full copy and a light one for traffic.
    /// Only looks come from here. Bounds, wheel positions, plate and gun mounts stay those of the old block models, so driving, hits and upgrades are untouched.
    /// PackModel.Modelled = false shows the old models again (for before and after pictures).
    /// </summary>
    public static partial class PackModel
    {
        public static bool Modelled = true;
        /// <summary>Everything a car is made of besides its own paint. shine .97 is glass; wear is how easily it chips and rusts.</summary>
        struct Finish { public string name; public Color c; public float shine, metal, glow, wear; public Finish(string n, float r, float g, float b, float s, float m, float gl, float w) { name = n; c = new Color(r, g, b); shine = s; metal = m; glow = gl; wear = w; } }
        static readonly Finish[] Finishes =
        {
            new Finish("steel", .40f, .41f, .43f, .55f, .8f, 0, .75f), new Finish("dark", .15f, .155f, .165f, .46f, .6f, 0, .6f), new Finish("gun", .22f, .23f, .25f, .56f, .8f, 0, .4f), new Finish("chrome", .74f, .75f, .77f, .88f, 1, 0, .12f), new Finish("raw", .47f, .44f, .40f, .44f, .75f, 0, .9f),
            new Finish("rust", .34f, .18f, .10f, .16f, .15f, 0, 1), new Finish("black", .04f, .041f, .045f, .3f, 0, 0, 0), new Finish("rubber", .055f, .055f, .057f, .2f, 0, 0, 0), new Finish("trim", .075f, .077f, .083f, .4f, .05f, 0, .15f), new Finish("glass", .035f, .05f, .06f, .97f, .1f, 0, 0),
            new Finish("copper", .66f, .37f, .21f, .62f, .9f, 0, .2f), new Finish("brass", .70f, .53f, .24f, .74f, .95f, 0, .15f), new Finish("head", 1, .93f, .76f, .86f, 0, 1, 0), new Finish("tail", .9f, .08f, .04f, .8f, 0, .8f, 0), new Finish("amber", 1, .5f, .08f, .8f, 0, .55f, 0), new Finish("white", .78f, .77f, .72f, .6f, 0, 0, 1),
            new Finish("heal", .1f, 1, .3f, .5f, 0, .8f, 0), new Finish("nitro", .06f, .25f, .8f, .8f, .2f, 0, .4f), new Finish("flame", .88f, .32f, .05f, .7f, 0, 0, 1), new Finish("yellow", .80f, .54f, .08f, .5f, 0, 0, 1), new Finish("red", .56f, .07f, .05f, .55f, 0, 0, .9f), new Finish("canvas", .32f, .29f, .2f, .06f, 0, 0, 0),
            new Finish("wood", .35f, .23f, .14f, .14f, 0, 0, .1f), new Finish("hot", 1, .42f, .08f, .3f, 0, 1, 0), new Finish("cyan", .2f, .85f, 1, .6f, 0, 1, 0), new Finish("violet", .62f, .25f, 1, .6f, 0, 1, 0), new Finish("void", .004f, .004f, .006f, .85f, 0, 0, 0),
            new Finish("concrete", .50f, .485f, .46f, .12f, 0, 0, 0), new Finish("bark", .22f, .165f, .12f, .08f, 0, 0, 0), new Finish("clay", .50f, .29f, .185f, .16f, 0, 0, 0), new Finish("plank", .55f, .405f, .265f, .12f, 0, 0, .06f), new Finish("vinyl", .80f, .79f, .74f, .3f, 0, 0, 0),
        };
        /// <summary>Fills the rows above and below the old 16 colours with the finishes. The old colours keep the middle row, where every uv of .5 lands.</summary>
        static void PaintFinishes(Texture2D alb, Texture2D em, bool wreck)
        {
            for (int i = 0; i < 32; i++)
            {
                Color c = Color.black, e = Color.black; int y = i < 16 ? 0 : 2; if (i < Finishes.Length) { var f = Finishes[i]; c = f.c; e = f.c * f.glow; c.a = f.shine; e.a = f.metal; if (wreck) { c = Color.Lerp(c * .12f, new Color(.07f, .06f, .055f), .6f); c.a = .12f; e = Color.black; e.a = .1f; } }
                alb.SetPixel(i % 16, y, c); em.SetPixel(i % 16, y, e);
            }
        }

        class Shape { public Vector3 at; public Vector3[] v, n; public byte[] look; public int[] t; }
        class CarFile { public string[] names; public Dictionary<string, Shape>[] parts = new Dictionary<string, Shape>[2]; }
        /// <summary>Editor only use: forget loaded cars after their files were made again.</summary>
        public static void ForgetCars() { files.Clear(); shapes.Clear(); }
        static readonly Dictionary<string, CarFile> files = new Dictionary<string, CarFile>(); static readonly Dictionary<string, Mesh> shapes = new Dictionary<string, Mesh>();

        static CarFile CarParts(string name)
        {
            if (!Modelled && !name.StartsWith("S:")) return null; if (files.TryGetValue(name, out var f)) return f; var a = Resources.Load<TextAsset>(name.StartsWith("S:") ? "Scenery/" + name.Substring(2) : name.StartsWith("H:") ? "Heli/" + name.Substring(2) : "Cars/" + name.ToLower()); if (!a) return files[name] = null; f = new CarFile();
            using (var r = new BinaryReader(new MemoryStream(a.bytes)))
            {
                r.ReadBytes(4); f.names = new string[r.ReadInt32()]; for (int i = 0; i < f.names.Length; i++) f.names[i] = Str(r);
                for (int q = 0; q < 2; q++)
                {
                    r.ReadInt32(); int n = r.ReadInt32(); var d = f.parts[q] = new Dictionary<string, Shape>();
                    for (int p = 0; p < n; p++)
                    {
                        string k = Str(r); Vector3 V3() { return new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); } var s = new Shape { at = V3() }; int nv = r.ReadInt32(), nt = r.ReadInt32(); s.v = new Vector3[nv]; s.n = new Vector3[nv]; s.t = new int[nt];
                        for (int i = 0; i < nv; i++) s.v[i] = V3(); for (int i = 0; i < nv; i++) s.n[i] = new Vector3(r.ReadSByte(), r.ReadSByte(), r.ReadSByte()).normalized; s.look = r.ReadBytes(nv * 4); for (int i = 0; i < nt; i++) s.t[i] = nv < 65536 ? r.ReadUInt16() : r.ReadInt32(); d[k] = s;
                    }
                }
            }
            Resources.UnloadAsset(a); return files[name] = f;
        }

        /// <summary>One part as a mesh. Vertex colour: red = open to the sky, green = away from edges, blue = does not wear, alpha = tone of its own piece. All white means no wear at all, which is what every other model has.
        /// The second uv is the place on the car (w = 7 says so, 8 = a piece that stays when a panel is torn off): rust and dirt keep to it when a panel is cut out or hangs loose.</summary>
        static Mesh CarMesh(string car, string part, string hull, bool light)
        {
            string key = car + part + hull + light; if (shapes.TryGetValue(key, out var m) && m) return m; var f = CarParts(car); if (f == null || !f.parts[light ? 1 : 0].TryGetValue(part, out var s)) return null;
            int n = s.v.Length; var uv = new Vector2[n]; var col = new Color32[n]; var where = new List<Vector4>(n); var at = new Vector2[f.names.Length]; var wear = new float[f.names.Length];
            for (int i = 0; i < at.Length; i++) { int k = System.Array.FindIndex(Finishes, x => x.name == f.names[i]); wear[i] = f.names[i] == "plain" ? 0 : k < 0 ? 1 : Finishes[k].wear; at[i] = k < 0 ? new Vector2((Col(hull) + .5f) / 16, .5f) : new Vector2((k % 16 + .5f) / 16, k < 16 ? 1 / 6f : 5 / 6f); }
            for (int i = 0; i < n; i++) { int k = s.look[i * 4] & 127; uv[i] = at[k]; col[i] = new Color32(s.look[i * 4 + 1], (byte)(255 - s.look[i * 4 + 2]), (byte)(255 - 255 * wear[k]), s.look[i * 4 + 3]); var q = s.v[i] + (part == "Rim" ? Vector3.zero : s.at); if (car.StartsWith("H:")) q.y += 1.45f; /* measured from its middle, not from the road */ where.Add(new Vector4(q.x, q.y, q.z, s.look[i * 4] > 127 ? 8 : 7)); }
            m = new Mesh { name = car + " " + part + (light ? " light" : "") }; if (n > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.vertices = s.v; m.normals = s.n; m.uv = uv; m.colors32 = col; if (!car.StartsWith("S:")) m.SetUVs(1, where); m.triangles = s.t; m.RecalculateBounds(); shapes[key] = m; return m;
        }

        /// <summary>A prop or arena piece (Scene3D.cs). It has no second uv, so rust follows the place in the arena and two containers side by side never match.</summary>
        public static Mesh SceneMesh(string name, bool light) { Load(); return CarMesh("S:" + name, "Body", "e73329", light); }
        /// <summary>One part of a helicopter (Tools/Cars/heli.sh) and where it sits. Null when the model is not there: the files come from a store pack and are kept out of the public repo.</summary>
        public static Mesh HeliMesh(string name, string part, bool light, out Vector3 at) { Load(); at = Vector3.zero; var f = CarParts("H:" + name); if (f == null || !f.parts[light ? 1 : 0].TryGetValue(part, out var s)) return null; at = s.at; return CarMesh("H:" + name, part, "e73329", light); }
        /// <summary>The engine under a torn-off hood. Null when this car has the old look, or already wears its engine outside.</summary>
        public static Mesh Engine(string body, out bool none) { none = body.StartsWith("VIPER") || body.StartsWith("FURNACE"); return none ? null : CarMesh("ENGINE", "Body", "e73329", body.Contains("light")); }
        /// <summary>Room above the front, middle and rear tires, measured with TireFit.Rooms (a little more on the low cars, where only the hidden inner wall is touched). Measure again after changing a body.</summary>
        static readonly Dictionary<string, float[]> Rooms = new Dictionary<string, float[]>
        {
            { "VIPER", new[] { 0.13f, 0.27f, 0.16f } },
            { "JACKAL", new[] { 0.19f, 0.27f, 0.20f } },
            { "BULWARK", new[] { 0.17f, 0.27f, 0.17f } },
            { "OXIDE", new[] { 0.21f, 0.12f, 0.15f } },
            { "SPECTER", new[] { 0.04f, 0.27f, 0.12f } },
            { "MASTODON", new[] { 0.18f, 0.16f, 0.19f } },
            { "SKIPJACK", new[] { 0.18f, 0.27f, 0.27f } },
            { "RONIN", new[] { 0.10f, 0.27f, 0.13f } },
            { "DOZER", new[] { 0.16f, 0.09f, 0.13f } },
            { "FURNACE", new[] { 0.11f, 0.27f, 0.10f } },
            { "KINGPIN", new[] { 0.12f, 0.27f, 0.13f } },
            { "KIT0", new[] { 0.15f, 0.27f, 0.17f } },
            { "KIT1", new[] { 0.19f, 0.27f, 0.19f } },
            { "KIT2", new[] { 0.16f, 0.27f, 0.17f } },
            { "KIT3", new[] { 0.16f, 0.27f, 0.17f } },
            { "KIT4", new[] { 0.09f, 0.27f, 0.17f } },
        };
        /// <summary>Draws the tires at their visible size and notes how far they can move.</summary>
        static void Fit(VehicleRig rig, string body)
        {
            Rooms.TryGetValue(body, out var room); int n = rig.wheels.Count; rig.room = new float[n];
            for (int i = 0; i < n; i++) { rig.wheels[i].localScale = Vector3.Scale(rig.wheels[i].localScale, new Vector3(VehicleRig.Narrow, VehicleRig.Slim, VehicleRig.Slim)); rig.wheels[i].localPosition = rig.Hub(i); float z = rig.pivots[i].z; rig.room[i] = room == null ? .1f : room[z > .6f ? 0 : z > -.9f ? 1 : 2]; }
        }
        /// <summary>Puts the modelled look on a car that was just built from blocks. kit: which second body, or -1.</summary>
        static void Dress(VehicleRig rig, VehicleDef def, int kit, bool light)
        {
            string name = def.name, body = kit >= 0 ? "KIT" + kit : name; var f = CarParts(body); var g = kit >= 0 ? CarParts(name) : f; if (f == null) return;
            var t = rig.body.Find("Body"); if (t) t.GetComponent<MeshFilter>().sharedMesh = CarMesh(body, "Body", def.hullHex, light); foreach (var n in new[] { "Headlights", "Taillights" }) { var l = rig.body.Find(n); if (l) Object.DestroyImmediate(l.gameObject); }
            if (g != null)
            {
                var ram = CarMesh(name, "Ram", def.hullHex, light); if (rig.ram && ram) rig.ram.GetComponent<MeshFilter>().sharedMesh = ram;
                foreach (var p in rig.plates) { string best = null; float bd = 1e9f; foreach (var q in g.parts[0]) if (q.Key.StartsWith("Plate_")) { var a = q.Value.at; float d = (Mathf.Sign(a.x) == Mathf.Sign(p.localPosition.x) ? 0 : 100) + Mathf.Abs(a.z - p.localPosition.z); if (d < bd) { bd = d; best = q.Key; } } var m = best == null ? null : CarMesh(name, best, def.hullHex, light); if (m) p.GetComponent<MeshFilter>().sharedMesh = m; }
            }
            rig.rim = CarMesh(body, "Rim", def.hullHex, light); if (rig.rim) foreach (var w in rig.wheels) { var mf = w.GetComponent<MeshFilter>(); mf.sharedMesh = Soft.Rimmed(mf.sharedMesh, rig.rim, w.localPosition.x > 0); }
            rig.modelled = true;
        }
    }
}
