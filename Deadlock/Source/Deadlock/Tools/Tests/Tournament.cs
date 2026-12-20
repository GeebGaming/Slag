using Deadlock;
using System;
using System.Linq;
using UnityEngine;
static partial class Checks {
    static void ExerciseRuns(){
        for(int i=0;i<100;i++){
            var runs=new RunManager();
            var p=new Profile();var run=runs.Start(i%5,i%2==0,i);
            var pool=Enumerable.Range(0,24).Select(k=>new Perk{id=k.ToString(),cap=2,weight=k+1}).ToArray();
            for(int n=1;n<=10;n++){
                var grid=DifficultyDirector.Grid(n%5==0?2:8,n%5==0);
                var sp=new ArenaSpawnManager(new CityPlan());
                var points=Enumerable.Range(0,grid).Select(k=>sp.Get(k,grid,run.teams,n%5==0&&k==1)).ToArray();
                Is(points.Distinct().Count()==grid);
                var state=new VehicleHealth(125);int kills=0;
                state.Died+=hit=>kills++;
                var hit=new DamageInfo(null,27,DamageType.Explosive,Vector3.zero);
                for(int j=0;j<15;j++)state.Apply(hit,.1f,.1f);
                Is(kills==1&&state.Current==0);
                run.kills+=kills;run.completed++;run.Earn(25);Experience.Award(run,72);
                var o=Draft.Offer(pool,run.build,run.random,_=>true);
                Is(o.Count==3&&o.Distinct().Count()==3);
                Is(UpgradeApplicationService.Grant(run.build,o[0],_=>true));
                Is(Garage.Spend(run,18));run.index=Math.Min(n+1,10);
            }
            run.won=true;
            Is(MetaProgressionManager.Award(p,run)>0&&MetaProgressionManager.Award(p,run)==0);
            Is(runs.Start(0,false,43).build.perks.Count==0&&p.championships==1);
        }
    }
}
