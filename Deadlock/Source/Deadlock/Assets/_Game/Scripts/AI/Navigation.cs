using UnityEngine;
using System;
using System.Collections.Generic;
namespace Deadlock {
public sealed partial class AIVehicleController {
    public readonly List<Vector3> path=new List<Vector3>();
    int waypoint;
    float repath;
    public static float Desired(float angle,float speed)=>Math.Max(7,speed*.85f-Math.Abs(angle)*.28f);
    partial void Drive(Vector3 goal){
        var p=car.Position;var graph=car.Network;var aim=goal;
        if(!graph.Open(p,goal)){
            if(Time.time>repath||waypoint>=path.Count){
                repath=Time.time+.85f;waypoint=0;
                graph.Route(graph.Closest(p),graph.Closest(goal),path);
            }
            while(waypoint<path.Count-1&&((p-path[waypoint]).sqrMagnitude<30||graph.Open(p,path[waypoint+1])))waypoint++;
            if(waypoint<path.Count)aim=path[waypoint];
        }else repath=0;
        var local=car.transform.InverseTransformDirection(aim-p);
        float angle=Mathf.Atan2(local.x,local.z)*Mathf.Rad2Deg;
        float vmax=Desired(angle,car.Stats.speed);
        float speed=car.ForwardSpeed;
        float steering=Mathf.Clamp(angle/36,-1,1);
        if(Physics.SphereCast(car.Center,.9f,car.transform.forward,out var h,4+Mathf.Max(0,speed)*.42f,CityArena.Obstruct,QueryTriggerInteraction.Ignore)){
            vmax=7;
            if(Mathf.Abs(steering)<.46f)steering=Vector3.Dot(h.normal,car.transform.right)<0?-1:1;
        }
        car.Cmd.turn=steering;car.Cmd.throttle=speed>vmax+2?-.55f:1;
        car.Cmd.brake=Mathf.Abs(angle)>65&&speed>13;
        car.Cmd.boost=Mathf.Abs(angle)<10&&local.z>42&&car.Energy>1;
    }
}
}
