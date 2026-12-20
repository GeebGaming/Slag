using UnityEngine;
using UnityEditor;
using System;
namespace Deadlock.Editor {
public static class VehicleAudit {
    [MenuItem("Deadlock/Vehicles/Validate meshes and pivots")]
    public static void Run(){
        var defs=Resources.LoadAll<VehicleDefinition>("Cars");
        if(defs.Length!=5)throw new Exception("Expected five car definitions");
        foreach(var def in defs){
            var mesh=Coachwork.Body(def.model);
            if(mesh.bounds.size.x<1.5f||mesh.bounds.size.z<3||mesh.bounds.size.y<.8f||mesh.subMeshCount!=7)
                throw new Exception("Check axes and material slots on "+def.name);
        }
        CarTool.Create();var vehicle=Resources.Load<GameObject>("Chassis").GetComponent<Car>();
        if(!vehicle.Body||!vehicle.shell||!vehicle.primary||!vehicle.secondary||vehicle.armor.Length!=5||vehicle.wheels.Length!=4)
            throw new Exception("Invalid chassis sockets");
        foreach(var pivot in vehicle.wheels)if(!pivot||Math.Abs(pivot.localPosition.y-.49f)>.01f)throw new Exception("Check wheel centers");
        Debug.Log("Validated body dimensions, material groups and chassis sockets.");
    }
}
}
