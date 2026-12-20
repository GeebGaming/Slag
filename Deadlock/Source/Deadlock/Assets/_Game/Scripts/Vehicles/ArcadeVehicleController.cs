using UnityEngine;
using System;
namespace Deadlock {
public static class ArcadeVehicleController {
    public static Vector3 Step(VehicleRuntimeStats s,VehicleInputState input,float forward,float side,float dt,float boost){
        float t=Math.Clamp(input.throttle,-1,1),v=Math.Abs(forward);
        float acc=t*forward<0?s.brake:s.accel;
        float f=forward+t*acc*dt*(1+boost);
        float drag=dt*(input.brake?10:t==0?4:1.2f);
        f=Math.Sign(f)*Math.Max(0,Math.Abs(f)-drag);
        float cap=s.speed*(1+.37f*boost);
        if(f>cap)f=Math.Max(cap,forward-18*dt);
        f=Math.Max(-s.reverse,f);
        float lateral=side*Math.Max(0,1-s.grip*dt*(input.brake?.24f:1));
        float turn=s.steering*Math.Clamp(input.turn,-1,1)*Math.Clamp(f/4,-1,1)*(input.brake?1.5f:1)/(1+.75f*v/s.speed);
        return new Vector3(f,lateral,turn);
    }
}
public sealed partial class Car {
    public float ForwardSpeed=>Vector3.Dot(Body.linearVelocity,transform.forward);
    partial void Thrust(ref float power);
    partial void Combat(float dt);
    partial void Decide();
    void FixedUpdate(){
        if(!Game||!Active||!Game.Flow.Live||Body.isKinematic)return;
        Decide();float boost=0;Thrust(ref boost);
        var tr=transform;var v=Body.linearVelocity;float dt=Time.fixedDeltaTime;
        var result=ArcadeVehicleController.Step(Stats,Cmd,ForwardSpeed,Vector3.Dot(v,tr.right),dt,boost);
        Body.linearVelocity=tr.forward*result.x+tr.right*result.y+Vector3.up*Mathf.Min(v.y,1.8f);
        Body.angularVelocity=Vector3.up*Mathf.Lerp(Body.angularVelocity.y,result.z*Mathf.Deg2Rad,dt*14);
        foreach(var w in wheels)w.Rotate(Vector3.right,result.x*dt*115,Space.Self);
        Combat(dt);
    }
}
}
