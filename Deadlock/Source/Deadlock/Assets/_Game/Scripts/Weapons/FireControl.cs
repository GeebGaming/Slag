using UnityEngine;
using System;
namespace Deadlock {
public sealed partial class Car {
    public event Action<Car,Gun> Shot;
    public event Action<Vector3> Impacted;
    public float aimLimit=165;
    public bool assist=true;
    public Car Lock{get;private set;}
    float refresh;
    partial void Launch(WeaponSpec spec,Vector3 start,Vector3 dir);
    partial void Combat(float dt){
        if(!Cmd.manualAim&&assist&&Time.time>=refresh){Lock=Targeting.Assist(this,100);refresh=Time.time+.14f;}
        Vector3 target=Cmd.manualAim?Cmd.target:(assist&&Enemy(Lock)?Lock.Center:primary.position+transform.forward*60);
        for(int i=0;i<mounts.Length;i++){
            var mount=mounts[i];var w=mount.weapon;
            if(w==null)continue;
            w.Tick(dt);
            bool mine=w.spec.kind==Gun.Mine;
            bool lined=mine||Targeting.Aim(mount,target,transform,dt,aimLimit);
            if(!(i==0?Cmd.fire:Cmd.alt)||(!lined&&(!Cmd.manualAim||Brain!=null))||!w.Shoot(Stats))continue;
            Shot?.Invoke(this,w.spec.kind);
            var start=mount.point.position;
            if(!mine && i==1)start.y=primary.position.y;
            int count=w.spec.pellets*(i==0?Stats.barrels:1);
            for(int j=0;j<count;j++){
                var spread=UnityEngine.Random.insideUnitCircle*w.spec.spread;
                Vector3 direction=Quaternion.Euler(spread.y,spread.x,0)*mount.point.forward;
                if(w.spec.blast>0)Launch(w.spec,start,direction);
                else Hitscan(w.spec,start,direction);
            }
        }
    }
    readonly RaycastHit[] hitBuffer=new RaycastHit[16];
    public bool FirstHit(Vector3 start,Vector3 dir,float range,out RaycastHit hit){
        int n=Physics.RaycastNonAlloc(start,dir,hitBuffer,range,CityArena.Hit,QueryTriggerInteraction.Ignore);
        float d=float.MaxValue;hit=default;
        for(int i=0;i<n;i++){
            var h=hitBuffer[i];if(h.rigidbody==Body||h.distance>=d)continue;
            hit=h;d=h.distance;
        }
        return d<float.MaxValue;
    }
    void Hitscan(WeaponSpec spec,Vector3 start,Vector3 dir){
        if(this==Game.Player)Game.Run.shots++;
        Vector3 end=start+dir*spec.range;
        if(FirstHit(start,dir,spec.range,out var hit)){
            end=hit.point;Impacted?.Invoke(end);
            if(hit.rigidbody&&hit.rigidbody!=Body&&hit.rigidbody.TryGetComponent<Car>(out var car))
                car.Hurt(new DamageInfo(this,spec.damage*Stats.damage,DamageType.Ballistic,start));
        }
        Game.Trace(start,end);
    }
}
public sealed partial class GameManager {
    readonly GameObject[] traces=new GameObject[48];
    readonly float[] vanish=new float[48];
    int cursor;
    public void Trace(Vector3 a,Vector3 b){
        int slot=cursor++%traces.Length;
        if(!traces[slot])traces[slot]=Shapes.Box(null,"Tracer",Vector3.zero,Vector3.one,0xFFD354);
        var t=traces[slot].transform;t.gameObject.SetActive(true);
        t.SetPositionAndRotation((a+b)*.5f,Quaternion.LookRotation(b-a));
        t.localScale=new Vector3(.046f,.046f,Vector3.Distance(a,b));vanish[slot]=Time.time+.052f;
    }
    void FadeTraces(){
        for(int i=0;i<traces.Length;i++)if(traces[i]&&traces[i].activeSelf&&Time.time>=vanish[i])traces[i].SetActive(false);
    }
    partial void Advance();
    void Update(){Performance();Mix();FadeTraces();Advance();}
}
}
