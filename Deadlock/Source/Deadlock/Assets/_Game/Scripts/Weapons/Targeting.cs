using UnityEngine;
using System.Collections.Generic;
namespace Deadlock {
public sealed partial class GameManager {
    public readonly List<Car> Cars=new List<Car>();
}
public static class Targeting {
    public static float Priority(float distance,float alignment,float range)=>distance>range||alignment<-.78f?float.NegativeInfinity:alignment*38-distance*.58f;
    public static Car Assist(Car car,float range){
        Car best=null;float score=float.NegativeInfinity;
        foreach(var candidate in car.Game.Cars){
            if(!car.Enemy(candidate))continue;
            Vector3 delta=candidate.Center-car.Center;
            float utility=Priority(delta.magnitude,Vector3.Dot(delta.normalized,car.transform.forward),range);
            if(utility>score&&CityArena.Visible(car.primary.position,candidate.Center)){score=utility;best=candidate;}
        }
        return best;
    }
    public static bool Aim(VehicleWeaponMount m,Vector3 point,Transform chassis,float dt,float limit){
        Vector3 diff=point-m.point.position;
        if(diff.sqrMagnitude<.001f)return false;
        var local=chassis.InverseTransformDirection(diff);
        float yaw=Mathf.Atan2(local.x,local.z)*Mathf.Rad2Deg;
        float tilt=-Mathf.Atan2(local.y,new Vector2(local.x,local.z).magnitude)*Mathf.Rad2Deg;
        var dest=Quaternion.Euler(Mathf.Clamp(tilt,-18,23),Mathf.Clamp(yaw,-limit,limit),0);
        m.point.localRotation=Quaternion.RotateTowards(m.point.localRotation,dest,dt*360);
        return Vector3.Dot(m.point.forward,diff.normalized)>.96f;
    }
}
}
