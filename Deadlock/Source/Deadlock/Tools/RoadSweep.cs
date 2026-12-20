using System;using Deadlock;using System.Collections.Generic;using UnityEngine;
public class QA1 {
    static void Main(){
       foreach(var accel in new float[]{23,28,20,18,16}){
        var s=new VehicleRuntimeStats(){accel=accel,speed=42};
        float f=0;
        for(int i=0;i<500;i++)f=ArcadeVehicleController.Step(s,new VehicleInputState{throttle=1},f,0,.02f,0).x;
        Console.WriteLine(accel+" "+f);
       }
       foreach(var p in new float[]{42,45,50,56,60,70,80,90}){
          var bad=0;var thin=0;int arcs=0;int st=0;
          foreach(var w in new float[]{14,15,16,17,18,20,22,24,26,27,28}){
          var plan=new CityPlan(22,p,w);
          var g=new RoadGraph(plan);var path=new List<Vector3>();
          for(int j=0;j<g.nodes.Count;j++){
              if(!g.Route(0,j,path))bad++;
              foreach(var k in g.edges[j]){
                arcs++;
                for(int t=0;t<101;t++){
                  if(!plan.Clear(g.nodes[j]+(g.nodes[k]-g.nodes[j])*(.01f*t),2.584f)){thin++;break;}
                }
              }
          }
          foreach(var point in new ArenaSpawnManager(plan).points)if(!plan.Clear(point,4))st++;
          }
          Console.WriteLine("p"+p+" bad paths:"+bad+" narrow edges:"+thin+"/"+arcs+" spawn err:"+st);
       }
    }
}
