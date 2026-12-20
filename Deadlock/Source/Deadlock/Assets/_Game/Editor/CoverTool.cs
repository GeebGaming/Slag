using UnityEditor;
using UnityEngine;
namespace Deadlock.Editor {
public static class CoverTool {
    [MenuItem("Deadlock/City/Create cover prefabs")]
    public static void Run(){
        foreach(var n in new[]{"Building","Barrier"}){
            string path="Assets/_Game/Prefabs/"+n+".prefab";
            if(AssetDatabase.LoadAssetAtPath<GameObject>(path))continue;
            var o=GameObject.CreatePrimitive(PrimitiveType.Cube);
            o.name=n;o.layer=9;o.isStatic=true;o.GetComponent<Renderer>().sharedMaterial=Resources.Load<Material>("Paint");
            PrefabUtility.SaveAsPrefabAsset(o,path);Object.DestroyImmediate(o);
        }
    }
}
}
