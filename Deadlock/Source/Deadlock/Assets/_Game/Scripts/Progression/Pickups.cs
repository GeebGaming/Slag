using UnityEngine;
namespace Deadlock {
public enum Loot { Scrap,Repair,Ammo,Boost }
public sealed class Pickup {
    public GameObject obj;public Loot type;public Vector3 location;public float respawn;
    public int value;
    public static bool Useful(Loot kind,float hp,float boost,int ammo)=>kind switch{
        Loot.Repair=>hp<.68f,Loot.Ammo=>ammo<4,Loot.Boost=>boost<1,_=>false
    };
}
public sealed partial class GameManager {
    readonly Pickup[] drops=new Pickup[36];
    public event System.Action<Loot> Collected;
    public static readonly int[] Colors={0xFAC646,0x36E399,0xFF7543,0x4FE6FB};
    partial void BindCar(Car car);
    partial void MoreWorld();
    partial void ArenaReady(){
        for(int i=0;i<drops.Length;i++)drops[i]=null;
        for(int i=0;i<12;i++){
            var p=City.Roads.nodes[(i*17+4)%City.Roads.nodes.Count];
            Drop((Loot)(1+i%3),p,true);
        }
        MoreWorld();
    }
    void Drop(Loot type,Vector3 p,bool permanent=false){
        p.y=1;
        if(!City.Plan.Clear(p,1.1f)||Physics.CheckSphere(p,.6f,CityArena.Obstruct))
            p=City.Roads.nodes[City.Roads.Closest(p)]+Vector3.up;
        for(int i=0;i<drops.Length;i++){
            var item=drops[i]??=new Pickup();
            if(item.obj&&(item.obj.activeSelf||item.respawn>0))continue;
            item.location=p;item.type=type;item.respawn=permanent?-1:0;item.value=Run.random.Next(9,18);
            if(!item.obj)item.obj=Shapes.Box(null,"Pickup",p,Vector3.one*1.25f,Colors[(int)type]);
            item.obj.transform.position=p;item.obj.GetComponent<Renderer>().sharedMaterial=Shapes.Paint(Colors[(int)type]);
            item.obj.SetActive(true);return;
        }
    }
    Vector3? Useful(Car c){
        float best=42*42;Vector3? loc=null;
        foreach(var drop in drops){
            if(drop==null||!drop.obj.activeSelf||!Pickup.Useful(drop.type,c.Health.Current/c.Health.Max,c.Energy,c.mounts[0].weapon.ammo))continue;
            float d=(c.Position-drop.location).sqrMagnitude;
            if(d<best){best=d;loc=drop.location;}
        }
        return loc;
    }
    partial void Track(Car c){
        if(c.Brain!=null)c.Brain.usefulPickup=Useful;
        BindCar(c);
    }
    partial void Killed(Car c,DamageInfo hit){
        Explosion?.Invoke(c.Center);
        if(hit.source&&hit.source.Active&&hit.source.Kit.Stacks("scavenger")>0)hit.source.Health.Repair(20);
        Drop(Loot.Scrap,c.Center+c.transform.right*4);
        if(Run.random.NextDouble()<.7)Drop((Loot)Run.random.Next(1,4),c.Center-c.transform.right*4);
    }
    partial void WorldTick();
    partial void ArenaTick(){
        foreach(var d in drops){
            if(d==null||!d.obj)continue;
            if(!d.obj.activeSelf){
                if(d.respawn>0&&Time.time>=d.respawn){d.respawn=-1;d.obj.SetActive(true);}
                continue;
            }
            d.obj.transform.Rotate(new Vector3(36,80,14)*Time.deltaTime);
            foreach(var c in Cars){
                if(!c.Active||(c.Center-d.location).sqrMagnitude>11||!CityArena.Visible(c.Center,d.location))continue;
                if(c!=Player&&!Pickup.Useful(d.type,c.Health.Current/c.Health.Max,c.Energy,c.mounts[0].weapon.ammo))continue;
                switch(d.type){
                    case Loot.Scrap:Run.Earn(d.value);break;
                    case Loot.Repair:c.Health.Repair(36);break;
                    case Loot.Ammo:foreach(var m in c.mounts)m.weapon?.Refill();break;
                    case Loot.Boost:c.Energy=c.Stats.boost;break;
                }
                if(c==Player){Run.loot++;Collected?.Invoke(d.type);}
                d.obj.SetActive(false);if(d.respawn<0)d.respawn=Time.time+22;break;
            }
        }
        WorldTick();
    }
}
}
