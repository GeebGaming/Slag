using System;
using UnityEngine;
namespace Deadlock {
public enum Rarity { Common,Uncommon,Rare,Epic,Legendary }
public enum Effect { Tune,Weapon,Plate,Repair,NitroShield,Siphon }
[Serializable]
public class Perk {
    public string id,title,detail,category,requires,excludes;
    public Rarity rarity;
    public int weight,cap,choice;
    public bool locked;
    public Effect effect;
    public Mod[] mods=Array.Empty<Mod>();
    public bool Eligible(Loadout kit,Func<string,bool> unlocked){
        if(locked&&!unlocked(id)||kit.Stacks(id)>=cap)return false;
        if(!string.IsNullOrEmpty(requires)&&kit.Stacks(requires)==0)return false;
        if(!string.IsNullOrEmpty(excludes)&&kit.Stacks(excludes)>0)return false;
        if(effect==Effect.Weapon&&choice==0&&kit.primary==Gun.Cyclone)return false;
        if(effect==Effect.Weapon)return choice<2?kit.primary!=(Gun)choice:kit.secondary!=(Gun)choice;
        if(effect==Effect.Plate)return kit.armor[choice]<3;
        return true;
    }
}
[CreateAssetMenu(menuName="Deadlock/Upgrade")]
public class UpgradeDefinition:ScriptableObject { public Perk data;public Sprite icon; }
}
