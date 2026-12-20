using System;
using UnityEngine;
namespace Deadlock {
public enum Style { Rammer, Sniper, Survivor, Balanced }
[Serializable]
public class DriverProfile {
    public Style style;
    public float error, reaction, aggression;
    public static DriverProfile Create(Style style,float difficulty){
        float d=Math.Clamp(difficulty,0,1);
        return new DriverProfile{style=style,error=4.7f-d*4,reaction=.23f-.14f*d,aggression=.35f+.5f*d};
    }
}
public sealed partial class AIVehicleController {
    public DriverProfile profile=DriverProfile.Create(Style.Balanced,.25f);
    public Func<Car,Vector3?> usefulPickup;
    float retreatEnd,nextRetreat;
    partial void Goal(ref Vector3 goal){
        interval=profile.reaction;var other=Select();if(!other)return;
        Vector3 delta=other.Center-car.Center;
        float d=delta.magnitude;
        var role=profile.style;
        var useful=usefulPickup?.Invoke(car);
        var graph=car.Network;
        bool visible=CityArena.Visible(car.primary.position,other.Center);
        goal=other.Position;mode=Tactic.Pursue;
        if(car.Health.Current/car.Health.Max<(role==Style.Survivor?.47f:.19f)&&Time.time>nextRetreat){
            retreatEnd=Time.time+2.8f;nextRetreat=Time.time+10;
        }
        if(useful.HasValue){mode=Tactic.Collect;goal=useful.Value;}
        else if(Time.time<retreatEnd || (visible&&role==Style.Sniper&&d<23)){
            mode=Tactic.Retreat;
            float best=float.MinValue;
            foreach(var n in graph.nodes){
                float dist=Vector3.Distance(n,car.Position);if(dist>57)continue;
                float s=Vector3.Distance(n,other.Position)-dist*.36f+(graph.Open(n,other.Position)?0:22);
                if(s>best){goal=n;best=s;}
            }
        }else if(visible&&d<55&&role!=Style.Rammer&&d<23*(1.32f-profile.aggression)){
            Vector3 side=other.Position+Vector3.Cross(delta.normalized,Vector3.up)*13;
            if(graph.Open(car.Position,side))goal=side;
        }
        car.Cmd.manualAim=true;
        car.Cmd.target=other.Center+UnityEngine.Random.insideUnitSphere*(profile.error*d/83);
        if(!visible)return;
        if(mode==Tactic.Pursue)mode=Tactic.Attack;
        car.Cmd.fire=d<car.mounts[0].weapon.spec.range;
        var alt=car.mounts[1].weapon;
        if(alt!=null)car.Cmd.alt=alt.spec.kind==Gun.Mine?d<15&&Vector3.Dot(delta,car.transform.forward)<0 :
            d>alt.spec.blast+2&&d<alt.spec.range&&UnityEngine.Random.value<profile.aggression;
    }
}
}
