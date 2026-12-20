using System;
using System.Collections.Generic;
using UnityEngine;
namespace Deadlock {
public static class Impact {
    public static float Limit(float raw,float maxHP)=>Math.Min(raw,.8f*maxHP);
    public static float Damage(float speed,float weightRatio,float front,float ram,float threshold=8){
        float v=Math.Max(0,speed-threshold);
        return Math.Min(110,v*v*.060f)*Math.Clamp((float)Math.Sqrt(weightRatio),.65f,1.38f)*
            (.55f+.45f*Math.Clamp(front,0,1))*ram;
    }
}
public sealed partial class Car {
    public float impactCooldown=.55f,impactThreshold=8;
    readonly Dictionary<int,float> recent=new Dictionary<int,float>();
    void OnCollisionEnter(Collision c){
        if(!Active||!Game||!Game.Flow.Live||c.contactCount==0||c.gameObject.layer==8)return;
        var other=c.rigidbody?c.rigidbody.GetComponent<Car>():null;
        if(other&&(!other.Active||Id>other.Id))return;
        int key=c.collider.GetInstanceID();
        if(recent.TryGetValue(key,out float t)&&Time.time<t)return;
        Vector3 n=c.GetContact(0).normal;
        float speed=Mathf.Abs(Vector3.Dot(n,c.relativeVelocity));
        if(speed<impactThreshold)return;
        recent[key]=Time.time+impactCooldown;
        if(!other){
            Hurt(new DamageInfo(null,Impact.Damage(speed,1,0,.42f,impactThreshold),DamageType.Environmental,c.GetContact(0).point));return;
        }
        float ratio=Stats.mass/other.Stats.mass;
        float a=Impact.Damage(speed,ratio,Vector3.Dot(transform.forward,-n),Stats.ram,impactThreshold);
        float b=Impact.Damage(speed,1/ratio,Vector3.Dot(other.transform.forward,n),other.Stats.ram,impactThreshold);
        other.Hurt(new DamageInfo(this,Impact.Limit(a,other.Stats.hp),DamageType.Collision,Center));
        Hurt(new DamageInfo(other,Impact.Limit(b,Stats.hp),DamageType.Collision,other.Center));
    }
}
}
