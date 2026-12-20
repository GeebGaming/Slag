using System;
using System.Collections.Generic;
namespace Deadlock {
[Serializable]
public class Profile {
    public int version=2,currency,attempts,championships,best,kills;
    public List<string> unlocks=new List<string>();
    public List<string> achievements=new List<string>();
    public float master=.8f,music=.28f,effects=.7f,steering=1,camera=1;
    public bool assist=true;
    public int quality=0;
}
public static class MetaProgressionManager {
    public static readonly string[] IDs={"SUV","Hauler","road_salt","dynamo","scavenger","afterburner","chain_drive","laminate"};
    public static bool Buy(Profile p,string id){
        if(Array.IndexOf(IDs,id)<0||p.unlocks.Contains(id)||p.currency<3)return false;
        p.currency-=3;p.unlocks.Add(id);return true;
    }
    public static int Award(Profile p,RunState r){
        if(r.paid)return 0;
        r.paid=true;p.attempts++;p.best=Math.Max(p.best,r.index);p.kills+=r.kills;
        int amount=1+r.completed/2+r.kills/3+(r.won?4:0);p.currency+=amount;
        if(r.won)p.championships++;
        if(r.kills>0&&!p.achievements.Contains("First wreck"))p.achievements.Add("First wreck");
        if(r.won&&!p.achievements.Contains("Champion"))p.achievements.Add("Champion");
        return amount;
    }
}
public sealed partial class GameManager {
    public Profile profile=new Profile();
    int credits;
    partial void Save();
    partial void Payout(){credits=MetaProgressionManager.Award(profile,Run);Save();}
    public bool Available(int model)=>model<3||profile.unlocks.Contains(fleet[model].stats.name);
}
}
