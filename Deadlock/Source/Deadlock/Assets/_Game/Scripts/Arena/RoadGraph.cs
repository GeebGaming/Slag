using System;
using UnityEngine;
using System.Collections.Generic;

namespace Deadlock {
public sealed class RoadGraph {
    public readonly List<Vector3> nodes=new List<Vector3>();
    public readonly List<List<int>> edges=new List<List<int>>();
    readonly CityPlan plan;
    readonly float[] distance;
    readonly int[] previous;
    readonly bool[] done;
    public RoadGraph(CityPlan p){
        plan=p;
        for(int i=-5;i<=5;i++)for(int j=-5;j<=5;j++){
            var v=new Vector3(i*p.pitch*.5f,0,j*p.pitch*.5f);
            if(!p.Clear(v,3))continue;
            edges.Add(new List<int>());
            for(int k=0;k<nodes.Count;k++){
                if((nodes[k]-v).sqrMagnitude>p.pitch*p.pitch*.53f||!Open(nodes[k],v))continue;
                edges[k].Add(nodes.Count);edges[nodes.Count].Add(k);
            }
            nodes.Add(v);
        }
        distance=new float[nodes.Count];previous=new int[nodes.Count];done=new bool[nodes.Count];
    }
    public bool Open(Vector3 a,Vector3 b){
        int steps=1+(int)(Vector3.Distance(a,b)/1.5f);
        for(int i=0;i<=steps;i++)if(!plan.Clear(a+(b-a)*((float)i/steps),2.3f))return false;
        return true;
    }
    public int Closest(Vector3 p){
        int best=0;float d=float.MaxValue;
        for(int i=0;i<nodes.Count;i++){
            float s=(p-nodes[i]).sqrMagnitude;
            if(s<d){d=s;best=i;}
        }
        if(Open(p,nodes[best]))return best;
        // Only pay for extra segment tests when the nearest node is behind cover.
        d=float.MaxValue;
        for(int i=0;i<nodes.Count;i++){
            float s=(p-nodes[i]).sqrMagnitude;
            if(s<d&&Open(p,nodes[i])){d=s;best=i;}
        }
        return best;
    }
    public bool Route(int start,int end,List<Vector3> result){
        result.Clear();Array.Fill(distance,float.PositiveInfinity);Array.Clear(done,0,done.Length);
        distance[start]=0;previous[start]=-1;
        while(true){
            int u=-1;float best=float.PositiveInfinity;
            for(int i=0;i<nodes.Count;i++){
                if(done[i]||float.IsInfinity(distance[i]))continue;
                float f=distance[i]+Vector3.Distance(nodes[i],nodes[end]);if(f<best){best=f;u=i;}
            }
            if(u<0)return false;
            if(u==end){
                for(int k=u;k>=0;k=previous[k])result.Add(nodes[k]);
                result.Reverse();return true;
            }
            done[u]=true;
            foreach(int v in edges[u]){
                float d=distance[u]+Vector3.Distance(nodes[u],nodes[v]);
                if(d<distance[v]){previous[v]=u;distance[v]=d;}
            }
        }
    }
}
public partial class CityArena {
    public RoadGraph Roads {get;private set;}
    void OnDrawGizmos(){
        if(Roads==null)return;
        Gizmos.color=Color.green;
        for(int i=0;i<Roads.nodes.Count;i++)
            foreach(var j in Roads.edges[i])Gizmos.DrawLine(Roads.nodes[i],Roads.nodes[j]);
    }
}
}
