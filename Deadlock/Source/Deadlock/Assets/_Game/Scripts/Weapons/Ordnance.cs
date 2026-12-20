using UnityEngine;
using System;
namespace Deadlock {
public sealed partial class Car {
    partial void Launch(WeaponSpec spec,Vector3 start,Vector3 dir)=>Game.SpawnShot(this,spec,start,dir);
}
public sealed partial class GameManager {
    sealed class Munition {
        public Car owner;
        public GameObject body;
        public WeaponSpec spec;
        public float life,damage;
        public Vector3 velocity;
    }
    readonly Munition[] rounds=new Munition[48];
    public static float Blast(float damage,float distance,float radius)=>damage*Math.Clamp(1-.88f*distance/radius,0,1);
    public void SpawnShot(Car car,WeaponSpec spec,Vector3 pos,Vector3 dir){
        bool mine=spec.kind==Gun.Mine;
        if(mine){
            pos=car.Position-car.transform.forward*3+Vector3.up*.25f;
            if(!CityArena.Visible(car.Center,pos))return;
        }
        for(int i=0;i<rounds.Length;i++){
            var r=rounds[i]??=new Munition();
            if(r.body&&r.body.activeSelf)continue;
            if(!r.body)r.body=Shapes.Box(null,"Charge",pos,Vector3.one,0xFF5724,14,false,PrimitiveType.Sphere);
            r.body.SetActive(true);r.body.transform.position=pos;
            r.body.transform.localScale=mine?new Vector3(1.5f,.5f,1.5f):Vector3.one*.5f;
            r.owner=car;r.spec=spec;r.damage=car.Stats.damage*spec.damage;
            r.life=mine?18:spec.range/spec.speed;
            r.velocity=dir*spec.speed+(spec.kind==Gun.Grenade?Vector3.up*9:Vector3.zero);
            break;
        }
    }
    public event Action<Vector3> Explosion;
    void FixedUpdate(){
        if(!Flow.Live)return;
        float dt=Time.fixedDeltaTime;
        foreach(var r in rounds){
            if(r==null||!r.body||!r.body.activeSelf)continue;
            r.life-=dt;
            Vector3 p=r.body.transform.position;
            bool explode=r.life<=0;
            if(r.spec.kind==Gun.Mine){
                if(r.life<17.45f)foreach(var c in Cars)
                    if(c.Active&&c!=r.owner&&(c.Center-p).sqrMagnitude<10)explode=true;
            }else{
                if(r.spec.kind==Gun.Grenade)r.velocity+=Vector3.down*18*dt;
                if(Physics.Raycast(p,r.velocity.normalized,out var h,r.velocity.magnitude*dt,CityArena.Hit,QueryTriggerInteraction.Ignore)&&h.rigidbody!=r.owner.Body){
                    p=h.point+h.normal*.15f;explode=true;
                }else p+=r.velocity*dt;
                r.body.transform.position=p;
            }
            if(!explode)continue;
            r.body.SetActive(false);Explosion?.Invoke(p);
            foreach(var c in Cars){
                float d=(c.Center-p).magnitude;
                if(!c.Active||d>r.spec.blast||!CityArena.Visible(p,c.Center))continue;
                c.Hurt(new DamageInfo(r.owner,Blast(r.damage,d,r.spec.blast),DamageType.Explosive,p));
            }
        }
    }
}
}
