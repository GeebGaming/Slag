using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace Deadlock {
public static class Draft {
    public static void Opening(List<Perk> offers,IEnumerable<Perk> pool,Loadout kit,System.Random rng,Func<string,bool> unlocked){
        if(offers.Count<3)return;
        int slot=0;
        void Reserve(Func<Perk,bool> want){
            int found=offers.FindIndex(p=>want(p));
            if(found>=0){var saved=offers[slot];offers[slot]=offers[found];offers[found]=saved;}
            else{
                var extra=Offer(pool.Where(want),kit,rng,unlocked,1)[0];
                if(extra.id=="scrap")return;
                offers[slot]=extra;
            }
            slot++;
        }
        if(!kit.secondary.HasValue)Reserve(p=>p.effect==Effect.Weapon&&p.choice>=2);
        if(kit.armor.Sum()==0)Reserve(p=>p.effect==Effect.Plate);
    }
    public static List<Perk> Offer(IEnumerable<Perk> pool,Loadout kit,System.Random rng,Func<string,bool> unlocked,int n=3){
        var eligible=pool.Where(p=>p.weight>0&&p.Eligible(kit,unlocked)).OrderBy(p=>p.id,StringComparer.Ordinal).ToList();
        var choices=new List<Perk>();
        while(eligible.Count>0&&choices.Count<n){
            int pick=rng.Next(eligible.Sum(p=>p.weight));
            var chosen=eligible.First(p=>(pick-=p.weight)<0);
            choices.Add(chosen);eligible.RemoveAll(p=>p.id==chosen.id);
        }
        if(choices.Count<n)choices.Add(new Perk{id="scrap",title="Sell parts",category="Salvage",detail="Collect 30 scrap",cap=int.MaxValue});
        return choices;
    }
}
public sealed partial class GameManager {
    public List<Perk> offers;
    public Dictionary<string,Perk> catalog;
    GameState afterChoice;
    public Func<string,bool> IsUnlocked=key=>false;
    partial void PrepareShop();
    partial void BeforeRound(){
        catalog=Resources.LoadAll<UpgradeDefinition>("Perks").ToDictionary(u=>u.data.id,u=>u.data);
        offers=null;
    }
    partial void TryOffer(){
        if(Run.pending<1||!Player.Active&&Flow.Live)return;
        afterChoice=Flow.State;offers=Draft.Offer(catalog.Values,Run.build,Run.random,IsUnlocked);
        if(afterChoice==GameState.Garage&&Run.index==1)Draft.Opening(offers,catalog.Values,Run.build,Run.random,IsUnlocked);
        Flow.Go(GameState.Upgrade);
    }
}
}
