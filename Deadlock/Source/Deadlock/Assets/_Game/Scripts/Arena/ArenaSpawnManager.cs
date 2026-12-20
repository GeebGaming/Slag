using System;
using System.Collections.Generic;
using UnityEngine;
namespace Deadlock {
public sealed class ArenaSpawnManager {
    public readonly List<Vector3> points=new List<Vector3>();
    public ArenaSpawnManager(CityPlan plan){
        float p=plan.pitch*1.5f;
        for(int side=0;side<2;side++){
            int s=side==0?-1:1;
            foreach(float t in new[]{-1f,1f,-1f/3,1f/3})points.Add(new Vector3(t*p,.1f,s*p));
        }
    }
    public Vector3 Get(int slot,int count,bool teams,bool boss=false){
        if(count>8||slot<0||slot>=count)throw new ArgumentOutOfRangeException(nameof(slot));
        int i=teams?slot%(count/2)+4*(slot/(count/2)):new[]{0,5,1,4,2,7,3,6}[slot];
        if(boss)i=5;
        return points[i];
    }
    public static bool Valid(CityPlan plan,Vector3 p,float margin=4) =>
        plan.Clear(p,margin)&&!Physics.CheckSphere(p+Vector3.up,margin,CityArena.Obstruct|(1<<10)|(1<<12),QueryTriggerInteraction.Ignore);
    public static Quaternion Heading(Vector3 p)=>Quaternion.LookRotation(p.z<=0?Vector3.forward:Vector3.back);
}
public partial class CityArena {
    void OnDrawGizmosSelected(){
        var plan=Plan??(config?config.Create():new CityPlan());
        Gizmos.color=Color.cyan;
        foreach(var p in new ArenaSpawnManager(plan).points) Gizmos.DrawWireSphere(p,4);
        Gizmos.DrawWireCube(Vector3.zero,new Vector3(2*plan.edge,1,2*plan.edge));
    }
}
}
