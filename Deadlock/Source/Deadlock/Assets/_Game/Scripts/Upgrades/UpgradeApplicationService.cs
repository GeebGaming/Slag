using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace Deadlock {
public static class UpgradeApplicationService {
    public static bool Grant(Loadout build,Perk p,System.Func<string,bool> unlocked){
        if(!p.Eligible(build,unlocked))return false;
        build.perks[p.id]=build.Stacks(p.id)+1;
        if(p.effect==Effect.Weapon){if(p.choice<2)build.primary=(Gun)p.choice;else build.secondary=(Gun)p.choice;}
        if(p.effect==Effect.Plate){build.armor[p.choice]++;build.integrity[p.choice]=1;}
        return true;
    }
}
public sealed partial class Car {
    public Loadout Kit;
    public List<Mod> Bonuses=new List<Mod>();
}
public sealed partial class GameManager {
    partial void Plates(Car car,List<Mod> mods);
    partial void Evolve(Loadout kit);
    partial void StartingKit(Car car,Loadout kit){
        car.Kit=kit;
        if(car.Brain!=null)for(int i=0;i<budget;i++){
            var options=Draft.Offer(catalog.Values.Where(p=>p.effect!=Effect.Repair&&p.effect!=Effect.Weapon),kit,Run.random,key=>true);
            var preferred=car.Brain.profile.style switch { Style.Rammer=>"Ram",Style.Sniper=>"Guns",Style.Survivor=>"Armor",_=>"Hull"};
            var best=options.FirstOrDefault(p=>p.category==preferred)??options[0];
            if(best.id!="scrap")UpgradeApplicationService.Grant(kit,best,key=>true);
        }
        Rebuild(car);
    }
    void Rebuild(Car car){
        var kit=car.Kit;
        Evolve(kit);
        var mods=new List<Mod>(car.Bonuses);
        foreach(var pair in kit.perks)if(catalog.TryGetValue(pair.Key,out var p))
            for(int j=0;j<pair.Value;j++)mods.AddRange(p.mods);
        Plates(car,mods);
        car.Stats=Modifiers.Build(fleet[car.Model].stats,mods);car.Body.mass=car.Stats.mass;
        car.Health?.Resize(car.Stats.hp);
        if(car.mounts[0].weapon?.spec.kind!=kit.primary)car.Equip(0,kit.primary);
        if(kit.secondary.HasValue&&car.mounts[1].weapon?.spec.kind!=kit.secondary.Value)car.Equip(1,kit.secondary.Value);
        foreach(var m in car.mounts)if(m.weapon!=null)m.weapon.capacity=m.weapon.spec.rounds+car.Stats.ammo;
        var t=car.mounts[0].model.transform;if(car.Stats.barrels>1&&!t.Find("Twin"))Shapes.Box(t,"Twin",new Vector3(.32f,0,.75f),new Vector3(.24f,.22f,1.17f),0xF2AC47);
    }
    bool Apply(Perk p){
        if(p.id=="scrap"){Run.Earn(30);return true;}
        if(!UpgradeApplicationService.Grant(Run.build,p,IsUnlocked))return false;
        Rebuild(Player);
        if(p.effect==Effect.Repair)Repair(45);
        if(!Flow.Live&&afterChoice==GameState.Garage&&Player.Active)Run.health=Player.Health.Current;
        return true;
    }
    void Repair(float amount){
        if(Player.Active){Player.Health.Repair(amount);Run.health=Player.Health.Current;}
        else Run.health=Mathf.Min(Player.Stats.hp,Run.health+amount);
    }
    public void Choose(Perk p){
        if(Flow.State!=GameState.Upgrade||offers==null||!offers.Contains(p)||!Apply(p))return;
        offers=null;Run.pending--;
        if(Run.pending>0){
            offers=Draft.Offer(catalog.Values,Run.build,Run.random,IsUnlocked);
            RefreshScreen();return;
        }
        if(afterChoice==GameState.Garage)PrepareShop();
        Flow.Go(afterChoice);
    }
    partial void RefreshScreen();
}
}
