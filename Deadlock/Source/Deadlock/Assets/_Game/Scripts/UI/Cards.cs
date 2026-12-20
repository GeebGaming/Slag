using UnityEngine;
namespace Deadlock {
public sealed partial class GameManager {
    public static int RarityColor(Rarity r)=>new[]{0xABC3D6,0x55E6A3,0x50B5FF,0xC18AFF,0xFFAE39}[(int)r];
    partial void Cards(){
        ui.Title("PICK A PART","LEVEL "+Run.level+"   /   "+Run.pending+" PICKS LEFT");
        for(int i=0;i<offers.Count;i++){
            var p=offers[i];float x=(i-(offers.Count-1)*.5f)*376;
            var color=Deck.Hex(RarityColor(p.rarity));
            ui.Box(x,-38,349,416,Deck.Panel);ui.Box(x,166,349,8,color);
            ui.Text(p.rarity.ToString().ToUpperInvariant(),x,126,311,38,20,color);
            ui.Text(p.title.ToUpperInvariant(),x,66,319,59,36,Deck.Paper);
            ui.Text(p.detail,x,-9,291,89,25,Deck.Dim);
            ui.Text(p.category.ToUpperInvariant()+"   /   "+Run.build.Stacks(p.id)+" FITTED",x,-91,310,39,18,color);
            ui.Button("INSTALL   >",x,-184,300,79,()=>Choose(p),true);
        }
        ui.Text("EVOLUTION    /    TWO FEED BELTS  +  TWIN FEED  +  MACHINE GUN   =   CYCLONE",0,-294,1120,34,17,Deck.Dim);
    }
}
}
