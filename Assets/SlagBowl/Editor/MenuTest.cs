using System.Collections.Generic;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SlagBowl.EditorTools
{
    /// <summary>Checks the run menus without Play mode and without drawing anything. Dev bridge: call SlagBowl.EditorTools.MenuTest.Cards</summary>
    public static class MenuTest
    {
        const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        /// <summary>Every upgrade and every gun on a card, new and with copies fitted: has a 3D part, and all of its text fits.</summary>
        public static string Cards()
        {
            var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc); var b = new System.Text.StringBuilder(); int cards = 0, bad = 0, least = 99;
            try
            {
                var g = new GameObject("gm").AddComponent<GameManager>(); GameManager.I = g; Menu.I = null; Menu.Create(); var card = typeof(Menu).GetMethod("Card", F); var all = new List<Offer>(); foreach (var u in Upgrade.All) all.Add(new Offer { up = u }); foreach (var u in Upgrade.Earned) all.Add(new Offer { up = u }); for (int i = 0; i < GameTuning.Guns; i++) all.Add(new Offer { weapon = i });
                foreach (var o in all) for (int have = 0; have < 3; have++)
                    {
                        if (o.up == null && !PartMesh.Has("gun" + o.weapon)) { bad++; b.AppendLine("no part: gun" + o.weapon); } if (o.up != null && !PartMesh.Has(o.up.id)) { bad++; b.AppendLine("no part: " + o.up.id); }
                        g.run = new RunState(); if (o.up == null) g.run.weapons[o.weapon] = have; else for (int k = 0; k < have; k++) { g.run.ups.Add(o.up.id); foreach (var s in BuildSet.Of(o.up.id)) foreach (var id in s.ids) if (id != o.up.id && g.run.ups.Count < 5) g.run.ups.Add(id); }
                        var c = (Button)card.Invoke(Menu.I, new object[] { Menu.I.canvas.transform, "CARD0", o, Vector2.zero, (System.Action)(() => { }), "188 SCRAP", false, null, false }); cards++;
                        foreach (var t in c.GetComponentsInChildren<Text>()) { var z = t.rectTransform.rect.size; bool wide = t.horizontalOverflow == HorizontalWrapMode.Overflow && t.preferredWidth > z.x + 1, tall = t.horizontalOverflow == HorizontalWrapMode.Wrap && t.preferredHeight > z.y + 1; least = Mathf.Min(least, t.fontSize); if (wide || tall) { bad++; b.AppendLine(o.Name + " x" + have + ": '" + t.text + "' size " + t.fontSize + " needs " + t.preferredWidth.ToString("0") + " x " + t.preferredHeight.ToString("0") + ", has " + z); } }
                        Object.DestroyImmediate(c.gameObject);
                    }
            }
            finally { if (Menu.I) Object.DestroyImmediate(Menu.I.gameObject); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); Menu.I = null; GameManager.I = null; }
            return cards + " cards, smallest text " + least + ", problems " + bad + "\n" + b;
        }
        /// <summary>Buttons that the arrow keys or the D-pad can't reach from the one selected first.</summary>
        public static string Paths(Canvas cv, Button lit0)
        {
            if (!lit0) return "nothing selected"; var seen = new HashSet<Selectable>(); var todo = new Queue<Selectable>(); todo.Enqueue(lit0); while (todo.Count > 0) { var x = todo.Dequeue(); if (!x || !seen.Add(x)) continue; todo.Enqueue(x.FindSelectableOnLeft()); todo.Enqueue(x.FindSelectableOnRight()); todo.Enqueue(x.FindSelectableOnUp()); todo.Enqueue(x.FindSelectableOnDown()); }
            var b = new System.Text.StringBuilder(); foreach (var x in cv.GetComponentsInChildren<Button>()) if (x.interactable && !seen.Contains(x)) b.Append(" UNREACHABLE " + x.name); return b.Length == 0 ? ", all reachable" : b.ToString();
        }
    }
}
