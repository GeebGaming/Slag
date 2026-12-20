using System;
using System.Collections.Generic;
using System.Diagnostics;
using Deadlock;
using UnityEngine;
public static class Performance {
 public static void Main(){
  var g=new RoadGraph(new CityPlan());
  var path=new List<Vector3>(64);var sw=new Stopwatch();int sum=0;
  for(int rep=0;rep<5;rep++){
   long mem=GC.GetAllocatedBytesForCurrentThread();sw.Restart();
   for(int i=0;i<1500;i++){
     var p=g.nodes[i%g.nodes.Count];var q=g.nodes[(i*3+1)%g.nodes.Count];
     int s=g.Closest(p+Vector3.forward*2);int e=g.Closest(q+Vector3.right*2);
     if(!g.Route(s,e,path))throw new Exception("No path");
     sum+=path.Count;
   }
   sw.Stop();
   long bytes=GC.GetAllocatedBytesForCurrentThread()-mem;
   Console.WriteLine($"{sw.Elapsed.TotalMilliseconds:F2} ms, {bytes} bytes");
  }
  Console.WriteLine("path checksum "+sum);
 }
}
