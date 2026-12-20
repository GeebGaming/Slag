using UnityEngine;
namespace Deadlock {
[CreateAssetMenu(menuName="Deadlock/Evolution")]
public class EvolutionRecipe:ScriptableObject {
    public Gun from,to;
    public string first,second;
    public int required;
    public static bool Ready(Loadout kit,string first,int count,string second)=>kit.Stacks(first)>=count&&kit.Stacks(second)>0;
}
public sealed partial class GameManager {
    partial void Evolve(Loadout kit){
        foreach(var recipe in Resources.LoadAll<EvolutionRecipe>("Recipes"))
            if(kit.primary==recipe.from&&EvolutionRecipe.Ready(kit,recipe.first,recipe.required,recipe.second))kit.primary=recipe.to;
    }
}
}
