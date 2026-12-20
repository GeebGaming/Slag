using UnityEngine;
namespace Deadlock {
public sealed partial class AIVehicleController {
    public Car target;
    float lockUntil;
    public static float Score(float d,float hp,bool visible,float range,bool locked,float threat)=>
        -d+(1-hp)*24+(visible?34:0)+(d<range?10:0)+(locked?18:0)+threat*6;
    public Car Select(){
        if(car.Enemy(target)&&Time.time<lockUntil)return target;
        float max=float.NegativeInfinity;Car best=null;
        foreach(var c in car.Game.Cars){
            if(!car.Enemy(c))continue;
            float d=Vector3.Distance(car.Position,c.Position);
            float weight=Score(d,c.Health.Current/c.Health.Max,CityArena.Visible(car.Center,c.Center),
               car.mounts[0].weapon.spec.range,c==target,c.Stats.damage);
            if(weight>max){max=weight;best=c;}
        }
        lockUntil=Time.time+.7f;
        return target=best;
    }
}
}
