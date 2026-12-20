using System;
using System.Collections.Generic;
using UnityEngine;
namespace Deadlock {
[Serializable]
public class BodyData {
    public float[] xyz;
    public int[] tri,paint;
    public bool Valid(){
        if(xyz==null||tri==null||paint==null||xyz.Length%3!=0||tri.Length!=3*paint.Length||paint.Length<1||tri.Length>=65000)return false;
        foreach(float d in xyz)if(!float.IsFinite(d)||Math.Abs(d)>3)return false;
        foreach(int i in tri)if(i<0||i>=xyz.Length/3)return false;
        foreach(int p in paint)if(p<0||p>6)return false;
        return true;
    }
    public Mesh Bake(){
        if(!Valid())throw new FormatException("Invalid body mesh");
        var verts=new Vector3[tri.Length];var faces=new List<int>[7];
        for(int i=0;i<7;i++)faces[i]=new List<int>();
        for(int i=0;i<tri.Length;i++){
            int ix=tri[i]*3;
            verts[i]=new Vector3(xyz[ix],xyz[ix+1],xyz[ix+2]);
            faces[paint[i/3]].Add(i);
        }
        var mesh=new Mesh{name="Panel shell",vertices=verts,subMeshCount=7};
        for(int i=0;i<7;i++)mesh.SetTriangles(faces[i],i);
        mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
    }
}
public static class Coachwork {
    static readonly Mesh[] bodies=new Mesh[5];
    public static Mesh Body(int id){
        if(!bodies[id]){
            var source=Resources.Load<TextAsset>("Bodies/"+id);
            if(!source)throw new InvalidOperationException("Missing car mesh "+id);
            bodies[id]=JsonUtility.FromJson<BodyData>(source.text).Bake();
        }
        return bodies[id];
    }
    public static void Install(Car c,VehicleDefinition def){
        if(def.visual)UnityEngine.Object.Instantiate(def.visual,c.shell,false);
        else{
            c.shell.gameObject.AddComponent<MeshFilter>().sharedMesh=Body(c.Model);
            int[] colors={c.Paint,0x1B2531,0x294456,0x98AAB0,0xFFF2CB,0xFE3227,0xFFAE28};
            c.shell.gameObject.AddComponent<MeshRenderer>().sharedMaterials=Array.ConvertAll(colors,Shapes.Paint);
        }
        foreach(var w in c.wheels){
            void Disc(string name,float diameter,float width,int shade){
                var t=Shapes.Box(w,name,Vector3.zero,new Vector3(diameter,width,diameter),shade,14,false,PrimitiveType.Cylinder).transform;
                t.localRotation=Quaternion.Euler(0,0,90);
            }
            Disc("Rubber",.98f,.22f,0x11151D);Disc("Rim",.61f,.225f,0x7C858C);
            Disc("Hub",.39f,.24f,0x293440);
            Shapes.Box(w,"Lock",Vector3.zero,new Vector3(.5f,.11f,.34f),c.Paint);
        }
    }
    public static void Weapon(Transform t,Gun type,int color){
        void Part(string key,float x,float y,float z,float width,float height,float length,int tint){
            Shapes.Box(t,key,new Vector3(x,y,z),new Vector3(width,height,length),tint);
        }
        const int steel=0x303A48, dark=0x101925;
        Part("Base",0,.035f,0,.86f,.19f,.92f,steel);
        if(type==Gun.Mine){
            Part("Hopper",0,.18f,0,1,.35f,.64f,dark);
            Part("Warning",0,.24f,-.34f,.8f,.09f,.05f,0xFFA224);return;
        }
        int tubes=type switch{Gun.Rocket=>4,Gun.Shotgun=>2,Gun.Cyclone=>3,_=>1};
        float length=type==Gun.MachineGun?1.25f:type==Gun.Cyclone?1.16f:.82f;
        float size=type==Gun.Grenade?.38f:type==Gun.Rocket?.23f:.17f;
        Part("Shield",0,.24f,-.1f,1.03f,.35f,.65f,color);
        for(int i=0;i<tubes;i++){
            float x=(i-(tubes-1)*.5f)*(type==Gun.Rocket?.26f:.28f);
            Part("Tube",x,.25f,.53f,size,size,length,dark);
            Part("Brake",x,.25f,.46f+length*.5f,size*1.24f,size*1.24f,.17f,0x96A1AB);
            Part("Bore",x,.25f,.56f+length*.5f,size*.8f,size*.8f,.06f,dark);
        }
    }
}
}
