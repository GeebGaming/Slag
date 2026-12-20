using System;
using System.Collections.Generic;
using UnityEngine;
namespace Deadlock {
public struct Block {
    public Vector3 center,size;
    public int style;
    public Block(float x,float z,float width,float depth,float height,int type){
        center=new Vector3(x,height/2,z);size=new Vector3(width,height,depth);style=type;
    }
    public bool Contains(Vector3 point,float margin) =>
        Math.Abs(point.x-center.x)<size.x*.5f+margin && Math.Abs(point.z-center.z)<size.z*.5f+margin;
}
public class CityPlan {
    public readonly List<Block> blocks=new List<Block>();
    public readonly float pitch,road,edge;
    public CityPlan(int seed=312,float pitch=56,float road=20){
        this.pitch=pitch=Math.Clamp(pitch,42,90);
        this.road=road=Math.Clamp(road,14,pitch-24);
        edge=pitch*2.5f+road*.5f;
        var rng=new System.Random(seed);
        float size=pitch-road;
        for(int i=-2;i<=2;i++)for(int j=-2;j<=2;j++){
            if(i==0&&j==0)continue;
            float x=pitch*i,z=pitch*j;
            int type=rng.Next(4);
            float h=10+rng.Next(26);
            if(Math.Abs(i)+Math.Abs(j)==3){
                float part=(size-12)*.5f,d=(size-part)*.5f;
                foreach(int sign in new[]{-1,1})
                    blocks.Add(Math.Abs(i)==2 ? new Block(x,z+sign*d,size,part,h+sign*4,type)
                        :new Block(x+sign*d,z,part,size,h+sign*4,type));
            }else if(Math.Abs(i)==Math.Abs(j)&&Math.Abs(i)==1){
                blocks.Add(new Block(x+Math.Sign(i)*size*.24f,z,size*.52f,size,12,type));
            }else blocks.Add(new Block(x,z,size,size,h,type));
        }
        foreach(int sign in new[]{-1,1}){
            blocks.Add(new Block(sign*13,9,9,2,1.7f,4));
            blocks.Add(new Block(sign*13,-9,9,2,1.7f,4));
        }
    }
    // Driving clearance includes the footprint of the car.
    public bool Clear(Vector3 p,float radius=3){
        if(Math.Abs(p.x)+radius>edge || Math.Abs(p.z)+radius>edge)return false;
        foreach(var b in blocks)if(b.Contains(p,radius))return false;
        return true;
    }
}
}
