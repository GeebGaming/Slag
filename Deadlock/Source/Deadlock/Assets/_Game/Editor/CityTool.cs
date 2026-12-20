using UnityEditor;
using UnityEngine;
namespace Deadlock.Editor {
public static class CityTool {
    [MenuItem("Deadlock/City/Clear preview")]
    static void Clear(){
        var old=GameObject.Find("City Preview");
        if(old && old.GetComponent<CityArena>())Undo.DestroyObjectImmediate(old);
    }
    [MenuItem("Deadlock/City/Generate preview")]
    static void Generate(){
        Clear();
        var go=new GameObject("City Preview");
        Undo.RegisterCreatedObjectUndo(go,"City");
        var arena=go.AddComponent<CityArena>();
        arena.config=Selection.activeObject as CityArenaConfig;
        arena.Generate();Selection.activeGameObject=go;
    }
}
}
