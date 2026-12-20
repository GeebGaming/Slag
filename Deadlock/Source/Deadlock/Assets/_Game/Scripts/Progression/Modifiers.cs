using System;
using System.Collections.Generic;
using System.Linq;
namespace Deadlock {
public enum Stat { Health,Mass,Speed,Accel,Handling,Grip,Armor,Boost,Ram,Damage,Rate,Reload,Ammo,Barrels,Resist,Braking,Reverse }
public enum Op { Flat,Add,Multiply }
[Serializable]
public struct Mod {
    public Stat stat;public Op op;public float value;
    public Mod(Stat stat,float value,Op op=Op.Flat){this.stat=stat;this.op=op;this.value=value;}
}
public static class Modifiers {
    public static VehicleRuntimeStats Build(VehicleRuntimeStats source,IEnumerable<Mod> list){
        var s=source.Copy();
        var mods=list.ToList();
        float Get(Stat key,float start,float low,float high){
            float add=1,mult=1;
            foreach(var m in mods)if(m.stat==key){
                if(m.op==Op.Flat)start+=m.value;
                if(m.op==Op.Add)add+=m.value;
                if(m.op==Op.Multiply)mult*=1+m.value;
            }
            return Math.Clamp(start*add*mult,low,high);
        }
        s.hp=Get(Stat.Health,s.hp,1,600);s.mass=Get(Stat.Mass,s.mass,650,4300);
        s.speed=Get(Stat.Speed,s.speed,22,65);s.accel=Get(Stat.Accel,s.accel,12,45);
        s.steering=Get(Stat.Handling,s.steering,70,190);s.grip=Get(Stat.Grip,s.grip,4,15);
        s.armor=Get(Stat.Armor,s.armor,0,.55f);s.boost=Get(Stat.Boost,s.boost,1,9);
        s.ram=Get(Stat.Ram,s.ram,.5f,2.8f);s.damage=Get(Stat.Damage,s.damage,.5f,2.6f);
        s.rate=Get(Stat.Rate,s.rate,.5f,2);s.reload=Get(Stat.Reload,s.reload,.36f,1.5f);
        s.ammo=(int)Get(Stat.Ammo,s.ammo,0,40);s.barrels=(int)Get(Stat.Barrels,s.barrels,1,3);
        s.resist=Get(Stat.Resist,s.resist,0,.45f);s.brake=Get(Stat.Braking,s.brake,16,65);s.reverse=Get(Stat.Reverse,s.reverse,8,29);
        return s;
    }
}
}
