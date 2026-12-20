using UnityEngine;
using UnityEditor;
namespace Deadlock.Editor {
public static class CarTool {
    [MenuItem("Deadlock/Vehicles/Create base prefab")]
    public static void Create(){
        const string file="Assets/_Game/Resources/Chassis.prefab";
        if(AssetDatabase.LoadAssetAtPath<GameObject>(file))return;
        var car=new GameObject("Chassis").AddComponent<Car>();
        car.Frame();PrefabUtility.SaveAsPrefabAsset(car.gameObject,file);
        Object.DestroyImmediate(car.gameObject);
    }
}
}
namespace Deadlock.Editor {
public static class Variants {
    [UnityEditor.MenuItem("Deadlock/Vehicles/Create variants")]
    public static void Make(){
        CarTool.Create();
        foreach(var def in UnityEngine.Resources.LoadAll<VehicleDefinition>("Cars")){
            var path="Assets/_Game/Prefabs/"+def.name+".prefab";
            if(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path))continue;
            var go=(GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(Resources.Load<GameObject>("Chassis"));
            go.name=def.name;var car=go.GetComponent<Car>();
            car.Model=def.model;car.Stats=def.stats.Copy();car.Body.mass=def.stats.mass;
            UnityEditor.PrefabUtility.SaveAsPrefabAsset(go,path);
            Object.DestroyImmediate(go);
        }
    }
}
}
