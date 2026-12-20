using System;
using UnityEngine;
namespace Deadlock {
public sealed partial class Car {
    public float Energy=3;
    float ready,recover,wait;
    public RoadGraph Network;
    public event Action<bool> BoostChanged;
    public event Action Recovered;
    public bool Boosting{get;private set;}
    public static float Fuel(float val,float limit,float dt,bool used)=>Math.Clamp(val+dt*(used?-1:.32f),0,limit);
    partial void Thrust(ref float power){
        float dt=Time.fixedDeltaTime;
        bool use=Cmd.throttle>0&&Cmd.boost&&Energy>0&&Time.time>=ready;
        if(use!=Boosting){Boosting=use;BoostChanged?.Invoke(use);}
        if(use)power=1;
        Energy=Fuel(Energy,Stats.boost,dt,use);
        if(Energy<=0)ready=Time.time+1.8f;
        bool stuck=Position.y< -2||transform.up.y<.4f||(Mathf.Abs(Cmd.throttle)>.6f&&Body.linearVelocity.sqrMagnitude<1);
        recover=stuck?recover+dt:0;
        if(Network!=null && recover>3.8f&&Time.time>wait){
            var p=Network.nodes[Network.Closest(Position)];
            if(!Physics.CheckSphere(p+Vector3.up,3,CityArena.Obstruct,QueryTriggerInteraction.Ignore)&&
              (Position.y< -2||Vector3.Distance(p,Position)<31)&&
              Physics.OverlapSphere(p,4,1<<10).Length<=((p-Position).sqrMagnitude<6?1:0)){
                Body.position=p+Vector3.up*.2f;Body.rotation=ArenaSpawnManager.Heading(p);
                Body.linearVelocity=Body.angularVelocity=Vector3.zero;Recovered?.Invoke();
                recover=0;wait=Time.time+10;
            }
        }
    }
}
}
