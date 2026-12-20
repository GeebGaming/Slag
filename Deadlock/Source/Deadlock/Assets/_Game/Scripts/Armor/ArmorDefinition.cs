using UnityEngine;
using System;
using System.Collections.Generic;
namespace Deadlock {
[CreateAssetMenu(menuName="Deadlock/Armor")]
public class ArmorDefinition:ScriptableObject {
    public float durability=72,resistance=.25f,mass=75,slow=.018f;
    public GameObject visual;
}
public static class VehicleArmorController {
    public static int Face(Vector3 v){
        if(v.y>Math.Max(Math.Abs(v.z),Math.Abs(v.x)))return 4;
        return Math.Abs(v.x)>Math.Abs(v.z)?(v.x>0?3:2):(v.z>0?0:1);
    }
    public static float Block(float damage,int tier,ref float fraction,float resistance,float durability){
        if(tier<=0||fraction<=0)return damage;
        float absorbed=Math.Min(damage*Math.Min(.68f,resistance+.1f*(tier-1)),durability*tier*fraction);
        fraction=Math.Max(0,fraction-absorbed/(durability*tier));return damage-absorbed;
    }
}
public sealed partial class Car {
    public ArmorDefinition Plate;
    public readonly GameObject[] guards=new GameObject[5];
    partial void Absorb(ref DamageInfo hit){
        if(Kit.Stacks("dynamo")>0&&Boosting)hit.amount*=.5f;
        int side=VehicleArmorController.Face(transform.InverseTransformDirection(hit.origin-Center));
        if(WeakRear&&side==1)hit.amount*=1.8f;
        void Wear(int i,ref DamageInfo info){
            info.amount=VehicleArmorController.Block(info.amount,Kit.armor[i],ref Kit.integrity[i],Plate.resistance,Plate.durability);
            if(guards[i]&&Kit.integrity[i]<=0)guards[i].SetActive(false);
        }
        Wear(side,ref hit);
        if(side!=4&&hit.type==DamageType.Explosive)Wear(4,ref hit);
    }
}
public sealed partial class GameManager {
    partial void Plates(Car c,List<Mod> mods){
        if(!c.Plate)c.Plate=Resources.Load<ArmorDefinition>("Plate");
        for(int i=0;i<5;i++){
            int n=c.Kit.armor[i];if(n==0)continue;
            mods.Add(new Mod(Stat.Mass,n*c.Plate.mass));mods.Add(new Mod(Stat.Speed,-n*c.Plate.slow,Op.Add));
            var scale=i==4?new Vector3(2,.12f,2):i<2?new Vector3(2.4f,.64f,.24f):new Vector3(.18f,.65f,3.8f);
            if(!c.guards[i])c.guards[i]=c.Plate.visual?Instantiate(c.Plate.visual,c.armor[i],false):Shapes.Box(c.armor[i],"Plate",Vector3.zero,scale,0x8FA9B6);
            c.guards[i].transform.localScale=scale*(1+.07f*n);
            c.guards[i].SetActive(c.Kit.integrity[i]>0);
        }
    }
}
}
