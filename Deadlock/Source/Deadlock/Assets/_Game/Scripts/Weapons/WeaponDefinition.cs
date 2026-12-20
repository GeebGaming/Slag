using UnityEngine;
using System;
namespace Deadlock {
public enum Gun { MachineGun, Shotgun, Rocket, Grenade, Mine, Cyclone }
[Serializable]
public class WeaponSpec {
    public Gun kind;
    public float damage=6,rate=9,reload=1.8f,range=80,speed=46,spread=1.8f,blast=0;
    public int rounds=36,pellets=1;
}
[CreateAssetMenu(menuName="Deadlock/Weapon")]
public class WeaponDefinition:ScriptableObject { public WeaponSpec spec=new WeaponSpec(); }
public class WeaponRuntimeState {
    public readonly WeaponSpec spec;
    public int ammo,capacity;
    public float ready,loading;
    public bool Reloading=>loading>0;
    public WeaponRuntimeState(WeaponSpec spec,int extra=0){
        this.spec=spec;ammo=capacity=spec.rounds+extra;
    }
    public void Tick(float dt){
        ready=Math.Max(0,ready-dt);
        if(loading>0){loading=Math.Max(0,loading-dt);if(!Reloading)ammo=capacity;}
    }
    public bool Shoot(VehicleRuntimeStats stats){
        if(ready>0||Reloading||ammo<=0)return false;
        ready=1/(spec.rate*stats.rate);
        if(--ammo==0)loading=Math.Max(.1f,spec.reload*stats.reload);
        return true;
    }
    public void Refill(){ammo=capacity;loading=0;}
}
public class VehicleWeaponMount {
    public Transform point;
    public WeaponRuntimeState weapon;
    public GameObject model;
}
public static class WeaponController {
    static WeaponDefinition[] definitions;
    public static WeaponSpec Spec(Gun type){
        definitions??=Resources.LoadAll<WeaponDefinition>("Guns");
        foreach(var d in definitions)if(d.spec.kind==type)return d.spec;
        throw new InvalidOperationException("Missing weapon "+type);
    }
}
public sealed partial class Car {
    public readonly VehicleWeaponMount[] mounts={new VehicleWeaponMount(),new VehicleWeaponMount()};
    public void Equip(int i,Gun type){
        var m=mounts[i];m.point=i==0?primary:secondary;
        if(m.model)Destroy(m.model);
        m.weapon=new WeaponRuntimeState(WeaponController.Spec(type),Stats.ammo);
        m.model=new GameObject(type.ToString());var t=m.model.transform;t.SetParent(m.point,false);
        Coachwork.Weapon(t,type,Paint);
    }
    public void Unequip(int i){
        if(mounts[i].model)Destroy(mounts[i].model);
        mounts[i].weapon=null;
    }
}
}
