using System;
using System.Collections.Generic;
namespace Deadlock {
public sealed partial class Loadout {
    public Gun primary=Gun.MachineGun;
    public Gun? secondary;
    public int[] armor=new int[5];
    public float[] integrity=new float[5];
    public readonly Dictionary<string,int> perks=new Dictionary<string,int>();
    public int Stacks(string id)=>perks.TryGetValue(id,out var n)?n:0;
}
public sealed class RunState {
    public int seed,model,index=1,scrap,xp,level=1,kills,shots,hits,loot,totalScrap,placement,completed,pending;
    public float health=float.MaxValue,dealt,taken,ramDamage,seconds;
    public bool teams,won,paid;
    public Loadout build=new Loadout();
    public Random random;
    public RunState(int model,bool teams,int seed){
        this.model=model;this.teams=teams;this.seed=seed;
        random=new Random(seed);
    }
    public void Earn(int n){scrap+=n;totalScrap+=n;}
}
public sealed class RunManager {
    public RunState current;
    public RunState Start(int model,bool teams,int seed)=>current=new RunState(model,teams,seed);
    public void Clear()=>current=null;
}
public sealed partial class GameManager {
    public readonly RunManager runs=new RunManager();
    public RunState Run=>runs.current;
    public int selection;
    public bool teams;
    public void NewRun(){runs.Start(selection,teams,Environment.TickCount);SceneLoader.Arena();}
}
}
