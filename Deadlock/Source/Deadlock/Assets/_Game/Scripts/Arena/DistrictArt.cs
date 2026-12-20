using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering;
namespace Deadlock {
// Bake static details into batches, leaving only the solid block colliders on the road graph.
public sealed class DistrictArt:MonoBehaviour {
    readonly List<Mesh> owned=new List<Mesh>();
    readonly Dictionary<(int,int,int),List<CombineInstance>> groups=new Dictionary<(int,int,int),List<CombineInstance>>();
    const int Amber=0xF9AF39,Steel=0x344052,Glass=0x1E3347,Chalk=0xD4D2BD,Curb=0x838689;
    Mesh unit;
    void Piece(float x,float y,float z,float w,float h,float d,int color,int level=0){
        var key=(color,level,Mathf.FloorToInt((x+240)/90)*10+Mathf.FloorToInt((z+240)/90));
        if(!groups.TryGetValue(key,out var parts))groups[key]=parts=new List<CombineInstance>();
        parts.Add(new CombineInstance{mesh=unit,transform=Matrix4x4.TRS(new Vector3(x,y,z),Quaternion.identity,new Vector3(w,h,d))});
    }
    void Building(Block b){
        float x=b.center.x,z=b.center.z,w=b.size.x,h=b.size.y,d=b.size.z;
        if(b.style==4){
            for(int i=-3;i<=3;i++)Piece(x+i,1.3f,z,.53f,.58f,d+.08f,i%2==0?Steel:Amber);
            Piece(x,h,z,w,.1f,d,Chalk);return;
        }
        int trim=new[]{0xE59339,0xDCD1AE,0x49D5C9,0xDB5F36}[b.style];
        Piece(x,.09f,z,w+2,.18f,d+2,Curb);
        Piece(x,h,z,w+.53f,.65f,d+.53f,Steel);
        Piece(x,3.54f,z,w+.34f,.23f,d+.34f,trim);
        Piece(x,h+1,z,4.8f,2,5.8f,Curb);
        for(int k=0;k<3;k++)Piece(x,h+1.2f,z+k*1.6f-1.6f,5,1.5f,.8f,Steel,1);
        for(int s=-1;s<=1;s+=2){
            float side=x+w*.5f*s,front=z+d*.5f*s;
            Piece(x,1.73f,front,w*.76f,3,.21f,Glass);
            Piece(side,1.73f,z,.21f,3,d*.76f,Glass);
            for(int f=0;f<6;f++){
                Piece(x, .58f+f*.42f,front+s*.14f,w*.4f,.11f,.09f,Curb,1);
                Piece(side+s*.14f,.58f+f*.42f,z,.09f,.11f,d*.4f,Curb,1);
            }
            for(float y=5.5f;y<h-1;y+=3.7f){
                Piece(x,y,front,w-2,1.75f,.15f,Glass);
                Piece(side,y,z,.15f,1.75f,d-2,Glass);
                Piece(x+w*.19f*s,y,front+s*.1f,2.3f,1.61f,.1f,(int)y%3==0?0xFFE7AB:0x476882,1);
                Piece(side+s*.1f,y,z-d*.26f,.1f,1.65f,2.4f,(int)y%2==0?0x52728C:0xF6B664,1);
            }
            for(float a=-w/2+3;a<w/2;a+=3)Piece(x+a,h*.5f+2,front,.24f,h-4,.27f,Steel,1);
            for(float a=-d/2+3;a<d/2;a+=3)Piece(side,h*.5f+2,z+a,.27f,h-4,.24f,Steel,1);
            Piece(side-s*1.65f,h/2,front+s*.2f,.8f,h,.33f,trim);
            // A small, non-colliding lamp on the curb.
            Piece(side+s*.49f,2.9f,front,.15f,5.8f,.15f,Steel,1);
            Piece(side+s*1.11f,5.72f,front,1.44f,.16f,.39f,0xFFE5B3,1);
        }
    }
    void Streets(CityPlan plan){
        float pitch=plan.pitch,half=plan.road/2,edge=plan.edge;
        for(int i=-5;i<=5;i+=2){
            float p=i*pitch/2;
            for(int j=-2;j<=2;j++){
                float q=j*pitch,run=pitch-2*half;
                for(float t=-run*.5f+3;t<run*.5f-1;t+=7){
                    Piece(p,.025f,q+t,.22f,.03f,3.6f,Amber);
                    Piece(q+t,.025f,p,3.6f,.03f,.22f,Amber);
                }
                for(int s=-1;s<=1;s+=2){
                    Piece(q,.028f,p+s*(half-2),run,.03f,.13f,Chalk);
                    Piece(p+s*(half-2),.028f,q,.13f,.03f,run,Chalk);
                    for(int k=-3;k<=3;k++){
                        Piece(p+k*1.8f,.025f,q+s*(run/2+1),1.05f,.025f,1.7f,Chalk,1);
                        Piece(q+s*(run/2+1),.025f,p+k*1.8f,1.7f,.025f,1.05f,Chalk,1);
                    }
                }
            }
        }
        for(int s=-1;s<=1;s+=2)for(int k=-1;k<=1;k+=2)
            for(int j=-3;j<=3;j++)Piece(s*(pitch-6),.03f,k*pitch+j*4,9,.04f,.15f,Chalk);
        var rng=new System.Random(102);
        for(float t=-edge;t<=edge;t+=17){
            float h=rng.Next(22,74);
            for(int s=-1;s<=1;s+=2){
                Piece(t,h*.5f,s*(edge+28),15,h,21,Steel);
                Piece(s*(edge+29),h*.35f,t,19,h*.7f,16,Steel);
                Piece(t,3,s*(edge-0.1f),14,.7f,.14f,Amber);
                Piece(s*(edge-.1f),3,t,.14f,.7f,14,Amber);
            }
        }
    }
    public void Bake(CityPlan plan,Mesh cube){
        unit=cube;Streets(plan);foreach(var b in plan.blocks)Building(b);
        foreach(var g in groups){
            var o=new GameObject("District batch");o.transform.SetParent(transform,false);o.layer=14;
            var mesh=new Mesh();owned.Add(mesh);mesh.CombineMeshes(g.Value.ToArray(),true,true,false);
            o.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=Shapes.Paint(g.Key.Item1);r.shadowCastingMode=ShadowCastingMode.Off;
            if(g.Key.Item2!=0){
                var lod=o.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.14f,new Renderer[]{r})});lod.RecalculateBounds();
            }
        }
        groups.Clear();
        if(!Application.isPlaying)return;
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=60;
        RenderSettings.fogEndDistance=215;RenderSettings.fogColor=new Color(.67f,.72f,.78f);
        RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.61f,.65f,.73f);
        var cam=Camera.main;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=RenderSettings.fogColor;
        var sun=FindFirstObjectByType<Light>();if(sun){sun.color=new Color(1,.87f,.71f);sun.intensity=1.78f;sun.transform.rotation=Quaternion.Euler(44,-56,0);}
    }
    void OnDestroy(){
        foreach(var m in owned)if(m){if(Application.isPlaying)Destroy(m);else DestroyImmediate(m);}
    }
}
}
