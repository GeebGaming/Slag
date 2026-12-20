using UnityEngine;
namespace Deadlock {
[CreateAssetMenu(menuName="Deadlock/Round")]
public class RoundDefinition:ScriptableObject {
    public int number,grid,budget;
    public bool boss;
    public float skill;
}
public static class DifficultyDirector {
    public static int Grid(int n,bool boss)=>boss?2:Mathf.Clamp(n/2*2,4,8);
    public static int Model(System.Random rng,int budget)=>rng.Next(System.Math.Min(5,budget+2));
}
public sealed partial class GameManager {
    RoundDefinition encounter;
    int budget;
    partial void Composition(ref int count){
        encounter=Resources.Load<RoundDefinition>("Rounds/R"+Run.index);
        roundCount=Resources.LoadAll<RoundDefinition>("Rounds").Length;
        boss=encounter.boss;budget=encounter.budget;
        count=DifficultyDirector.Grid(encounter.grid,boss);
    }
    partial void ConfigureBot(int i,ref int model){
        model=boss?Resources.Load<BossDefinition>("Bosses/B"+Run.index).model:DifficultyDirector.Model(Run.random,budget);
    }
    partial void StartingKit(Car car,Loadout kit);
    partial void ConfigureBoss(Car car);
    partial void Outfit(Car c){
        var kit=c==Player?Run.build:new Loadout();
        if(c!=Player){
            c.Brain.profile=DriverProfile.Create((Style)Run.random.Next(4),encounter.skill);
            if(budget>1&&Run.random.Next(2)==1)kit.primary=Gun.Shotgun;
            if(budget>0){kit.armor[0]=Mathf.Clamp(1+budget/3,1,3);kit.integrity[0]=1;}
            if(budget>=2)kit.secondary=(Gun)Run.random.Next(2,5);
        }
        StartingKit(c,kit);
        if(c.mounts[0].weapon.spec.kind!=kit.primary)c.Equip(0,kit.primary);
        if(kit.secondary.HasValue&&c.mounts[1].weapon?.spec.kind!=kit.secondary.Value)c.Equip(1,kit.secondary.Value);
        if(boss&&c!=Player)ConfigureBoss(c);
    }
}
}
