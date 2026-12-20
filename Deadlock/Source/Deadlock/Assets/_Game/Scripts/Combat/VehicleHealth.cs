using System;
using UnityEngine;
namespace Deadlock {
public enum DamageType { Ballistic,Explosive,Collision,Environmental }
public struct DamageInfo {
    public Car source;
    public float amount;
    public DamageType type;
    public Vector3 origin;
    public DamageInfo(Car source,float amount,DamageType type,Vector3 origin){
        this.source=source;this.amount=amount;this.type=type;this.origin=origin;
    }
}
public interface IDamageReceiver { float Hurt(DamageInfo hit); }
public sealed class VehicleHealth {
    public float Current{get;private set;}
    public float Max{get;private set;}
    public event Action<float> Changed;
    public event Action<DamageInfo> Died;
    public event Action<DamageInfo,float> Damaged;
    public VehicleHealth(float max,float current=float.MaxValue){Max=max;Current=Math.Clamp(current,0,max);}
    public void Repair(float amount){if(Current>0){Current=Math.Clamp(Current+Math.Max(0,amount),0,Max);Changed?.Invoke(Current);}}
    public void Resize(float max){float d=max-Max;Max=max;if(Current>0){Current=Math.Clamp(Current+Math.Max(0,d),1,max);Changed?.Invoke(Current);}}
    public float Apply(DamageInfo hit,float armor,float resist){
        if(Current<=0||hit.amount<=0||!float.IsFinite(hit.amount))return 0;
        float loss=Math.Min(Current,hit.amount*(1-Math.Clamp(armor,0,.68f))*(1-Math.Clamp(resist,0,.55f)));
        Current-=loss;Damaged?.Invoke(hit,loss);Changed?.Invoke(Current);
        if(Current<=0)Died?.Invoke(hit);
        return loss;
    }
}
public sealed partial class Car:IDamageReceiver {
    public VehicleHealth Health;
    public bool FriendlyFire;
    public bool Enemy(Car other)=>other&&other.Active&&other!=this&&Team!=other.Team;
    partial void Absorb(ref DamageInfo hit);
    public float Hurt(DamageInfo hit){
        if(!Active||!Game.Flow.Live||Health==null)return 0;
        if(hit.source&&hit.source!=this&&hit.source.Team==Team&&!FriendlyFire)return 0;
        Absorb(ref hit);return Health.Apply(hit,Stats.armor,Stats.resist);
    }
}
}
