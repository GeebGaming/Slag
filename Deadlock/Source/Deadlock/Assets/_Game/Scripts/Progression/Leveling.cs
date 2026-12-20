using System;
namespace Deadlock {
public static class Experience {
    public static int Next(int level)=>44+level*14;
    public static int Award(RunState run,int amount){
        int levels=0;run.xp+=Math.Max(0,amount);
        while(run.xp>=Next(run.level)){run.xp-=Next(run.level);run.level++;run.pending++;levels++;}
        return levels;
    }
}
public sealed partial class GameManager {
    float fractional;
    partial void Track(Car car);
    partial void Killed(Car car,DamageInfo hit);
    partial void EndOfRound();
    partial void Started(Car c){
        if(c==Player)fractional=0;
        c.Health.Damaged+=(hit,loss)=>{
            if(c==Player)Run.taken+=loss;
            if(hit.source!=Player||c==Player)return;
            Run.dealt+=loss;if(hit.type==DamageType.Collision)Run.ramDamage+=loss;
            else if(hit.type==DamageType.Ballistic)Run.hits++;
            fractional+=loss*.15f;
            int whole=(int)fractional;fractional-=whole;Experience.Award(Run,whole);
        };
        Track(c);
    }
    partial void OnKill(Car c,DamageInfo hit){
        if(hit.source==Player&&c!=Player)Experience.Award(Run,32);
        Killed(c,hit);
    }
    partial void WonRound(){
        Experience.Award(Run,40);Run.pending++;Run.Earn(25);EndOfRound();
    }
}
}
