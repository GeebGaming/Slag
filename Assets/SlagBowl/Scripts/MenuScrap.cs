using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SlagBowl
{
    public static partial class PartMesh
    {
        static readonly List<string> rides = new List<string>();
        /// <summary>A whole car as one hanging part, in its own paint and with its gun on. Returns the id for a PartView; the front three-quarter view is at yaw 0.</summary>
        public static string Ride(VehicleDef def, Color paint, int kit, int gun)
        {
            string id = "ride " + def.name + " " + ColorUtility.ToHtmlStringRGB(paint) + " " + kit + " " + gun; if (cache.TryGetValue(id, out var had) && had) return id;
            var hold = new GameObject("Ride"); hold.SetActive(false); var mat = PackModel.Mat(def.hullHex, paint); var rig = PackModel.BuildVehicle(def, hold.transform, mat, kit); if (gun >= 0 && rig.socket) PackModel.BuildWeapon((WeaponId)gun, rig.socket, mat);
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color32>(); var d = new List<Vector4>(); var t = new List<int>(); var looks = new Dictionary<Material, (Color[] a, Color[] e, int w, int h, Color tint)>(); var turn = Quaternion.Euler(0, 214, 0);
            foreach (var r in hold.GetComponentsInChildren<MeshRenderer>(true))
            {
                var f = r.GetComponent<MeshFilter>(); var m = f ? f.sharedMesh : null; var s = r.sharedMaterial; if (!m || !m.isReadable || !s || !r.enabled) continue;
                if (!looks.TryGetValue(s, out var k)) { var al = s.HasProperty("_BaseMap") ? s.GetTexture("_BaseMap") as Texture2D : null; var em = s.HasProperty("_EmissionMap") ? s.GetTexture("_EmissionMap") as Texture2D : null; bool ok = al && al.isReadable, oe = ok && em && em.isReadable && em.width == al.width; k = (ok ? al.GetPixels() : null, oe ? em.GetPixels() : null, ok ? al.width : 1, ok ? al.height : 1, s.HasProperty("_BaseColor") ? s.GetColor("_BaseColor") : Color.white); looks[s] = k; }
                int b = v.Count; var mv = m.vertices; var mn = m.normals; var mu = m.uv; var mc = m.colors32; var x = hold.transform.worldToLocalMatrix * r.localToWorldMatrix;
                for (int i = 0; i < mv.Length; i++)
                {
                    int at = mu.Length > i ? Mathf.Clamp((int)(mu[i].x * k.w), 0, k.w - 1) + k.w * Mathf.Clamp((int)(mu[i].y * k.h), 0, k.h - 1) : 0; var a = k.a != null ? k.a[at] : new Color(.5f, .5f, .5f, .5f); var e = k.e != null ? k.e[at] : new Color(0, 0, 0, .3f); var q = mc.Length > i ? mc[i] : new Color32(255, 255, 255, 255); a = new Color(a.r * k.tint.r, a.g * k.tint.g, a.b * k.tint.b, a.a);
                    v.Add(turn * x.MultiplyPoint3x4(mv[i])); n.Add(mn.Length > i ? turn * x.MultiplyVector(mn[i]).normalized : Vector3.up); c.Add(a); d.Add(new Vector4(e.a, Mathf.Clamp01(Mathf.Max(e.r, Mathf.Max(e.g, e.b)) * .6f), (255 - q.g) / 255f * (1 - (255 - q.b) / 255f), q.r / 255f));
                }
                for (int s0 = 0; s0 < m.subMeshCount; s0++) foreach (int i in m.GetTriangles(s0)) t.Add(b + i);
            }
            if (Application.isPlaying) UnityEngine.Object.Destroy(hold); else UnityEngine.Object.DestroyImmediate(hold); if (v.Count == 0) return "lucky";
            var box = new Bounds(v[0], Vector3.zero); foreach (var q in v) box.Encapsulate(q); float far = 0; foreach (var q in v) far = Mathf.Max(far, new Vector2(q.x - box.center.x, q.z - box.center.z).magnitude); float z = 1.32f / far; for (int i = 0; i < v.Count; i++) v[i] = (v[i] - box.center) * z;
            var o = new Mesh { name = "Part " + id, hideFlags = HideFlags.DontSave, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; o.SetVertices(v); o.SetNormals(n); o.SetColors(c); o.SetUVs(0, d); o.SetTriangles(t, 0); o.bounds = new Bounds(Vector3.zero, Vector3.one * 3); o.UploadMeshData(true); cache[id] = o; tops[id] = box.extents.y * z;
            rides.Add(id); if (rides.Count > 4) { var old = rides[0]; rides.RemoveAt(0); if (cache.TryGetValue(old, out var om) && om) { if (Application.isPlaying) UnityEngine.Object.Destroy(om); else UnityEngine.Object.DestroyImmediate(om); } cache.Remove(old); } return id;
        }
    }

    /// <summary>Something flat that lights up and lifts a little when it is selected: a torn strip, a bottle cap, a car on the rail.</summary>
    public class Lift : MonoBehaviour, IPointerEnterHandler, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        public float grow = .05f, tilt; public Graphic glow; public float glowMost = .6f; struct Inked { public Graphic g; public Color idle, hot; } readonly List<Inked> inks = new List<Inked>(); Button b; bool lit, held; float k = -1, rock, spin;
        public Lift Ink(Graphic g, Color hot) { inks.Add(new Inked { g = g, idle = g.color, hot = hot }); return this; }
        public void OnPointerEnter(PointerEventData e) { if (b && b.interactable && EventSystem.current) EventSystem.current.SetSelectedGameObject(gameObject); }
        public void OnPointerDown(PointerEventData e) { held = true; } public void OnPointerUp(PointerEventData e) { held = false; } public void OnPointerExit(PointerEventData e) { held = false; }
        public void OnSelect(BaseEventData e) { if (!lit) { AudioMan.UI("ui_move", .3f); spin += 60; } lit = true; }
        public void OnDeselect(BaseEventData e) { lit = held = false; }
        void Awake() { b = GetComponent<Button>(); } void OnEnable() { k = -1; } void Start() { Look(0); }
        void Update()
        {
            float dt = Mathf.Min(.04f, Time.unscaledDeltaTime), want = lit && b && b.interactable ? held ? .5f : 1 : 0, was = k; k = k < 0 ? want : Mathf.MoveTowards(k, want, dt * 9); if (tilt > 0) { spin += (-rock * 160 - spin * 7) * dt; rock += spin * dt; } if (was != k || Mathf.Abs(rock) + Mathf.Abs(spin) > .02f) Look(k);
        }
        /// <summary>For previews outside Play mode: draws it lit (1) or not (0).</summary>
        public void Show(float n) { if (!b) b = GetComponent<Button>(); Look(n); }
        void Look(float n) { k = n; float s = Mathf.SmoothStep(0, 1, n), off = b && !b.interactable ? .5f : 1; transform.localScale = Vector3.one * (1 + grow * s); transform.localRotation = Quaternion.Euler(0, 0, rock * tilt); if (glow) { var c = glow.color; c.a = s * glowMost; glow.color = c; } foreach (var i in inks) if (i.g) { var c = Color.Lerp(i.idle, i.hot, s); c.a *= off; i.g.color = c; } }
    }

    public static partial class Steel
    {
        public static readonly Color Mark = District.Rgb(0x17110B);
        static void Edge(Text t) { var o = t.gameObject.AddComponent<Shadow>(); o.effectColor = new Color(0, 0, 0, .75f); o.effectDistance = new Vector2(2, -2); }
        /// <summary>Paint on metal: one line with a dark edge, so it reads on rust.</summary>
        public static Text Paint(Transform p, string s, int size, Color c, Vector2 a, Vector2 pos, Vector2 box, TextAnchor al = TextAnchor.MiddleCenter) { var t = Line(p, s, size, c, a, pos, box, al); Edge(t); return t; }
        /// <summary>A torn strip of car body to press. size is the painted part; the ragged edge goes round the outside. value is a second word at the right.</summary>
        public static Button Strip(Transform p, string name, string label, string value, Vector2 a, Vector2 pos, Vector2 size, Action act, int look = 0, bool primary = false, int font = 30)
        {
            var r = Kit.Rect(p, name, a, pos, size); Deck.Center(r); var hit = r.gameObject.AddComponent<Image>(); hit.color = Color.clear; var glow = Kit.Img(r, "Tex/fx_glow", A(Kit.Gold, 0), Kit.CC, Vector2.zero, new Vector2(size.x * 1.35f, size.y * 2.6f)); var art = Kit.Img(r, "Tex/menu_strip" + (primary ? "go" : look.ToString()), new Color(.82f, .82f, .82f), Kit.CC, Vector2.zero, new Vector2(size.x * 1.07f, size.y * 1.3f));
            var b = r.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.onClick.AddListener(() => { AudioMan.UI("ui_ok", .5f); act(); }); var l = r.gameObject.AddComponent<Lift>(); l.glow = glow; l.tilt = .16f; l.Ink(art, Color.white); float room = size.x - Mathf.Min(76, size.x * .24f);
            if (value == null) l.Ink(Paint(r, label, font, Kit.Paper, Kit.CC, Vector2.zero, new Vector2(room, size.y)), Kit.Gold); else { l.Ink(Paint(r, label, font - 3, Dust, Kit.CC, Vector2.zero, new Vector2(room, size.y), TextAnchor.MiddleLeft), Kit.Paper); l.Ink(Paint(r, value, font, Kit.Paper, Kit.CC, new Vector2(room * .17f, 0), new Vector2(room * .66f, size.y), TextAnchor.MiddleRight), Kit.Gold); } return b;
        }
        /// <summary>A plain rusty plate to press, for lists; put text on it through PlateFx.Ink.</summary>
        public static Button Slab(Transform p, string name, Vector2 a, Vector2 pos, Vector2 size, Action act)
        {
            var face = Face(p, a, pos, size); face.name = name; face.raycastTarget = true; Deck.Center(face.rectTransform); var t = face.transform; var glow = Glow(t, size + Vector2.one * 10); Tiled(t, "Tex/menu_rim", 48, 15, Kit.CC, Vector2.zero, size).fillCenter = false; var mesh = face.gameObject.AddComponent<PlateMesh>(); mesh.lean = 0;
            var b = face.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.onClick.AddListener(() => { AudioMan.UI("ui_ok", .5f); act(); }); var fx = face.gameObject.AddComponent<PlateFx>(); fx.top = KeyTop; fx.bottom = KeyBottom; fx.Init(); fx.Ink(glow, A(Kit.Gold, .85f)); return b;
        }
    }

    public partial class Menu
    {
        /// <summary>Anything on a crane chain: a 3D part in front of a torn sign. root is as big as the button may be; faceAt and partAt are measured from the hook at its top. act null: it only hangs there.</summary>
        Hang Thing(Transform p, string name, int index, Vector2 hook, Vector2 root, string part, float big, Vector2 partAt, string art, Vector2 size, Vector2 faceAt, Action act, float span = .31f, float hole = .30f)
        {
            var r = Kit.Rect(p, name, Kit.TL, hook, root); r.pivot = Kit.TC; var h = r.gameObject.AddComponent<Hang>(); var sw = h.swing = Kit.Rect(r, "Swing", Kit.TC, Vector2.zero, new Vector2(10, 10)); sw.pivot = Kit.CC; var steel = new List<Graphic> { Chain(sw, new Vector2(0, 1500), new Vector2(0, -8), 40) }; var sl = h.sling = Kit.Rect(sw, "Sling", Kit.CC, new Vector2(0, -34), new Vector2(10, 10));
            var glow = Kit.Rect(sl, "Light", Kit.CC, (partAt + faceAt) / 2, new Vector2(size.x * 1.5f, (big + size.y) * 1.25f)).gameObject.AddComponent<RawImage>(); glow.texture = Assets.Tex("fx_glow"); glow.raycastTarget = false; glow.color = new Color(1, .62f, .24f, 0);
            h.face = Kit.Img(sl, "Tex/" + art, Color.white, Kit.CC, faceAt, size); h.face.raycastTarget = act != null; h.face.raycastPadding = new Vector4(size.x, size.y, size.x, size.y) * .06f; h.panel = h.face.rectTransform; steel.Add(h.face); foreach (int s in new[] { -1, 1 }) steel.Add(Chain(sl, new Vector2(s * 8, -14), faceAt + new Vector2(s * size.x * span, size.y * hole), 26));
            if (part != null) { float top = partAt.y + PartMesh.Top(part) / PartView.Reach * big / 2; if (top < -40 && Mathf.Abs(partAt.x) < 1) steel.Add(Chain(sl, new Vector2(0, -14), new Vector2(0, top - 10), 24)); h.part = PartView.Make(sl, part, partAt, big); h.part.GetComponent<RawImage>().raycastTarget = act != null; }
            steel.Add(Kit.Img(sl, "Tex/menu_hook", Color.white, Kit.CC, new Vector2(0, 11), new Vector2(58, 72))); h.steel = steel.ToArray(); h.idle = act == null ? .95f : .84f; Button b = null;
            if (act != null) { b = r.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.onClick.AddListener(() => { AudioMan.UI("ui_ok", .5f); act(); }); } h.Init(b, index, glow); return h;
        }
        /// <summary>One metal word of the name on its two chains.</summary>
        void Letters(Transform p, string id, int index, Vector2 hook, Vector2 at, float big, Vector2 lug, float x1, float x2, bool drop)
        {
            var r = Kit.Rect(p, id, Kit.TL, hook, new Vector2(10, 10)); r.pivot = Kit.TC; var h = r.gameObject.AddComponent<Hang>(); h.swing = Kit.Rect(r, "Swing", Kit.TC, Vector2.zero, new Vector2(10, 10)); h.swing.pivot = Kit.CC; var sl = h.sling = Kit.Rect(h.swing, "Sling", Kit.CC, new Vector2(0, -6), new Vector2(10, 10)); var l = new List<Graphic>(); foreach (float x in new[] { x1, x2 }) l.Add(Chain(sl, at + new Vector2(x * big, 1500), at + new Vector2(x * big, lug.y * big), 34));
            h.part = PartView.Make(sl, id, at, big); h.part.GetComponent<RawImage>().raycastTarget = false; h.part.px = Perf.Low ? 512 : 1024; h.steel = l.ToArray(); h.calm = .22f; h.idle = 1; h.partIdle = 1.12f; h.Init(null, index, null); if (drop) h.Drop(.02f + index * .12f);
        }
        /// <summary>True when the parts should be let down by the crane: not when a page is only laid out again.</summary>
        bool Fresh { get { return !still && Application.isPlaying; } }

        /// <summary>Right end of the beam: how much chrome you have, painted on, and the way back.</summary>
        void BeamEnd(RectTransform p, Action leave, bool chrome = true)
        {
            float x = -28; if (leave != null) { Steel.Strip(p, "BACK", "BACK", null, Kit.TR, new Vector2(x, -17), new Vector2(170, 56), leave, 0, false, 32); x -= 200; } if (chrome) Steel.Line(p, "CHROME  " + GameManager.Chrome, 40, Steel.Mark, Kit.TR, new Vector2(x, -14), new Vector2(260, 66), TextAnchor.MiddleRight);
        }
    }
}
