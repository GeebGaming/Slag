using System.Collections.Generic;
using UnityEngine;
namespace Deadlock {
public static class Shapes {
    static readonly Dictionary<int,Material> paint=new Dictionary<int,Material>();
    public static Material Paint(int rgb){
        if(!paint.TryGetValue(rgb,out var m)||!m){
            m=new Material(Resources.Load<Material>("Paint")){color=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255)};
            m.enableInstancing=true;paint[rgb]=m;
        }
        return m;
    }
    public static GameObject Box(Transform parent,string name,Vector3 at,Vector3 scale,int rgb,int layer=14,bool solid=false,PrimitiveType kind=PrimitiveType.Cube){
        var go=GameObject.CreatePrimitive(kind);go.name=name;go.layer=layer;
        var t=go.transform;t.SetParent(parent,false);t.localPosition=at;t.localScale=scale;
        go.GetComponent<Renderer>().sharedMaterial=Paint(rgb);
        var c=go.GetComponent<Collider>();
        if(!solid){c.enabled=false;if(Application.isPlaying)Object.Destroy(c);else Object.DestroyImmediate(c);}
        return go;
    }
}
public partial class CityArena:MonoBehaviour {
    public CityArenaConfig config;
    public CityPlan Plan {get;private set;}
    partial void Cover();
    public void Generate(){
        Plan=config?config.Create():new CityPlan();
        float edge=Plan.edge;
        var asphalt=Shapes.Box(transform,"Asphalt",Vector3.down*.5f,new Vector3(edge*2,1,edge*2),0x303944,8,true);
        Shapes.Box(transform,"Plaza",Vector3.zero,new Vector3(Plan.pitch,.02f,Plan.pitch),0x53616C);
        Cover();Roads=new RoadGraph(Plan);
        gameObject.AddComponent<DistrictArt>().Bake(Plan,asphalt.GetComponent<MeshFilter>().sharedMesh);
    }
}
}
