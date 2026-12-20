using UnityEngine;
namespace Deadlock {
public partial class CityArena {
    public const int Obstruct=(1<<9)|(1<<13);
    public const int Hit=Obstruct|(1<<10)|(1<<8);
    public static bool Visible(Vector3 a,Vector3 b)=>!Physics.Linecast(a,b,Obstruct,QueryTriggerInteraction.Ignore);
    public GameObject buildingPrefab,barrierPrefab;
    GameObject MakeSolid(Block b){
        var prefab=b.style==4?barrierPrefab:buildingPrefab;
        if(prefab){
            var part=Instantiate(prefab,transform);
            part.transform.localPosition=b.center;part.transform.localScale=b.size;
            return part;
        }
        return Shapes.Box(transform,b.style==4?"Divider":"Tower",b.center,b.size,
            new[]{0x52627B,0xA56548,0x58787A,0xA5A69E,0xD98435}[b.style],9,true);
    }
    partial void Cover(){
        foreach(var b in Plan.blocks)MakeSolid(b);
        float e=Plan.edge+1;
        foreach(int s in new[]{-1,1}){
            Shapes.Box(transform,"End wall",new Vector3(0,3,s*e),new Vector3(e*2,6,2),0x293441,9,true);
            Shapes.Box(transform,"Side wall",new Vector3(s*e,3,0),new Vector3(2,6,e*2),0x293441,9,true);
        }
        Physics.SyncTransforms();
    }
}
}
