using System.Linq;
using System;
namespace Deadlock {
public sealed partial class GameManager {
    public static float Accuracy(int hits,int shots)=>shots<=0?0:100f*hits/shots;
    partial void Results(){
        ui.Title(Run.won?"CITY CHAMPION":"WRECKED","RUN ENDED   /   SEED "+Run.seed);
        ui.Text("+"+credits+" TOKENS",421,250,261,63,32,Deck.Mint);
        string[] names={"ROUNDS CLEARED","ELIMINATIONS","DAMAGE DEALT","DAMAGE TAKEN","RAM DAMAGE","SCRAP COLLECTED","PLACE","TIME"};
        var val=new[]{Run.completed.ToString(),Run.kills.ToString(),Run.dealt.ToString("0"),Run.taken.ToString("0"),Run.ramDamage.ToString("0"),Run.totalScrap.ToString(),"#"+Run.placement,((int)Run.seconds/60)+":"+((int)Run.seconds%60).ToString("00")};
        for(int i=0;i<8;i++){
            float x=(i%4-1.5f)*280,y=118-i/4*114;
            ui.Box(x,y,261,101,Deck.Panel);ui.Text(names[i],x,y+23,248,33,17,Deck.Dim);
            ui.Text(val[i],x,y-17,240,55,36,Deck.Paper);
        }
        ui.Text($"{Player.Stats.name}  /  {Run.build.primary}  /  {Run.build.secondary?.ToString()??"NO SECONDARY"}  /  LV {Run.level}  /  {Run.loot} PICKUPS   /   {Accuracy(Run.hits,Run.shots):0}% BALLISTIC ACCURACY",0,-96,1110,42,21,Deck.Mint);
        ui.Text(string.Join("    /    ",Run.build.perks.Select(k=>catalog[k.Key].title+" x"+k.Value)),0,-153,1090,65,18,Deck.Paper);
        ui.Button("MAIN MENU",-239,-247,433,84,SceneLoader.Menu);
        ui.Button("NEW RUN   >",239,-247,433,84,NewRun,true);
    }
}
}
