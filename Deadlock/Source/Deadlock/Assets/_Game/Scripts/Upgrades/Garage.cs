using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace Deadlock {
public static class Garage {
    public static int Price(Perk p)=>20+(int)p.rarity*8;
    public static bool Spend(RunState run,int price){
        if(price<0||price>run.scrap)return false;
        run.scrap-=price;return true;
    }
}
public sealed partial class GameManager {
    Deck ui;
    List<Perk> inventory;
    partial void EndOfRound(){PrepareShop();}
    partial void PrepareShop(){
        inventory=Draft.Offer(catalog.Values.Where(p=>p.effect!=Effect.Repair),Run.build,Run.random,IsUnlocked);
        inventory.RemoveAll(p=>p.id=="scrap");
    }
    void Buy(Perk p){
        if(Flow.State!=GameState.Garage||!inventory.Contains(p)||!Garage.Spend(Run,Garage.Price(p)))return;
        if(Apply(p))inventory.Remove(p);else Run.scrap+=Garage.Price(p);
        RefreshScreen();
    }
    void GarageView(){
        ui.Title("PIT LANE","ROUND "+Run.index+"  /  CLEAR");
        ui.Text(Run.scrap+" SCRAP",425,251,250,60,30,Deck.Mint);
        var kit=Run.build;
        ui.Text($"{Player.Stats.name}    /    {Run.health:0} OF {Player.Stats.hp:0} HP    /    {kit.primary}  +  {kit.secondary?.ToString()??"EMPTY"}    /    {kit.armor.Sum()} PLATES",0,153,1110,50,24,Deck.Paper);
        for(int i=0;i<inventory.Count;i++){
            var p=inventory[i];int price=Garage.Price(p);float x=(i-1)*375;
            ui.Box(x,2,355,220,Deck.Panel);
            ui.Text(p.title,x,73,326,45,31,Deck.Paper);
            ui.Text(p.detail,x,13,315,62,22,Deck.Dim);
            ui.Button("FIT    /    "+price,x,-62,316,60,()=>Buy(p),true,Run.scrap>=price);
        }
        ui.Button("REPAIR   +50 HP    /    18",-360,-219,364,79,()=>{
            if(Garage.Spend(Run,18)){Repair(50);RefreshScreen();}
        },false,Run.scrap>=18&&Run.health<Player.Stats.hp);
        ui.Button("REPLATE    /    12",0,-219,305,79,()=>{
            if(Garage.Spend(Run,12)){Array.Fill(kit.integrity,1f);RefreshScreen();}
        },false,Run.scrap>=12&&Enumerable.Range(0,5).Any(i=>kit.armor[i]>0&&kit.integrity[i]<1));
        ui.Button("ROUND "+(Run.index+1)+"   >",364,-219,355,79,NextRound,true);
    }
}
}
