using UnityEngine;
namespace Deadlock {
[CreateAssetMenu(menuName="Deadlock/Boss")]
public class BossDefinition:ScriptableObject {
    public string callSign;
    public int model;
    public Gun primary,alt;
    public float hp,threshold,radius,pulseDamage;
    public static bool Enraged(float fraction,float threshold)=>fraction<=threshold;
}
public sealed partial class GameManager {
    public Car Champion;
    BossDefinition chief;
    GameObject ring;
    float pulse;
    partial void ConfigureBoss(Car c){
        Champion=c;chief=Resources.Load<BossDefinition>("Bosses/B"+Run.index);
        c.name=chief.callSign;
        c.Kit.primary=chief.primary;c.Kit.secondary=chief.alt;
        c.Kit.armor[0]=3;c.Kit.integrity[0]=1;
        c.Bonuses.Add(new Mod(Stat.Health,chief.hp));Rebuild(c);
        c.Brain.profile=DriverProfile.Create(Style.Rammer,encounter.skill);
        Shapes.Box(c.shell,"Weak point",new Vector3(0,1,-2.31f),new Vector3(1.8f,.6f,.16f),0xFF3024);
        c.WeakRear=true;
        ring=new GameObject("Pulse warning");
        for(int i=0;i<28;i++){
            float a=i*360f/28;
            var rot=Quaternion.Euler(0,a,0);
            var part=Shapes.Box(ring.transform,"Warning",rot*Vector3.forward*chief.radius,new Vector3(chief.radius*.17f,.12f,.48f),0xFF4420);
            part.transform.localRotation=rot;
        }
        pulse=6;ring.SetActive(false);
    }
    partial void TickFeedback();
    partial void WorldTick(){
        TickFeedback();
        if(!boss||!Champion||!Champion.Active)return;
        bool rage=BossDefinition.Enraged(Champion.Health.Current/Champion.Health.Max,chief.threshold);
        pulse-=Time.deltaTime;
        ring.transform.position=Champion.Position+Vector3.up*.1f;
        if(ring.activeSelf!=(pulse<1.8f))ring.SetActive(pulse<1.8f);
        if(pulse>0)return;
        pulse=rage?4:7;
        Explosion?.Invoke(Champion.Center);
        if(Player.Active&&Vector3.Distance(Player.Center,Champion.Center)<chief.radius&&CityArena.Visible(Champion.Center,Player.Center))
            Player.Hurt(new DamageInfo(Champion,chief.pulseDamage,DamageType.Explosive,Champion.Center));
    }
}
public sealed partial class Car {public bool WeakRear;}
}
