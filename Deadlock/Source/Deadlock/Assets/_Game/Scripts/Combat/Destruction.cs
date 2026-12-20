using System;
using UnityEngine;
namespace Deadlock {
public sealed partial class Car {
    public event Action<Car,DamageInfo> Eliminated;
    public int Stage{get;private set;}
    public static int DamageStage(float fraction)=>fraction<=0?3:fraction<=.25f?2:fraction<=.6f?1:0;
    public void InitHealth(float initial){
        Health=new VehicleHealth(Stats.hp,initial);
        Health.Changed+=ShowDamage;Health.Died+=DestroyCar;
        ShowDamage(Health.Current);
    }
    void ShowDamage(float hp){Stage=DamageStage(hp/Health.Max);}
    void DestroyCar(DamageInfo hit){
        if(!Active)return;
        Active=false;Cmd=default;Lock=null;
        Body.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;Body.isKinematic=true;GetComponent<Collider>().enabled=false;
        foreach(var m in mounts)if(m.model)m.model.SetActive(false);
        foreach(var r in GetComponentsInChildren<Renderer>())r.sharedMaterial=Shapes.Paint(0x242735);
        var wreck=Shapes.Box(null,"Wreck",Position+Vector3.up*.72f,new Vector3(2.4f,1.4f,4.6f),0x292B35,13,true);
        wreck.transform.rotation=transform.rotation;
        Destroy(wreck,6);Invoke(nameof(Hide),6);
        Eliminated?.Invoke(this,hit);
    }
    void Hide()=>gameObject.SetActive(false);
}
}
