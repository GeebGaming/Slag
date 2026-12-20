using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using System.Linq;
namespace Deadlock {
public sealed partial class GameManager {
    TMP_Text race,speed,health,guns,count,reticle,warning;
    Image hpBar,boostBar,xpBar;
    float updateHud;
    public static string GunLabel(WeaponRuntimeState w)=>w==null?"EMPTY":w.spec.kind.ToString().ToUpperInvariant()+
        (w.Reloading?"   /   RELOAD "+w.loading.ToString("0.0"):"   "+w.ammo+"/"+w.capacity);
    Image Meter(float x,float y,float w,Color color){
        ui.Box(x,y,w,9,Deck.Panel);
        var value=ui.Box(x,y,w,9,color);value.type=Image.Type.Filled;value.fillMethod=Image.FillMethod.Horizontal;
        var rt=value.rectTransform;rt.pivot=new Vector2(0,.5f);rt.anchoredPosition=new Vector2(x-w/2,y);
        return value;
    }
    static void Fill(Image value,float portion)=>value.rectTransform.localScale=new Vector3(Mathf.Clamp01(portion),1,1);
    partial void Minimap();
    partial void MapTick();
    partial void Shortcuts();
    partial void Hud(){
        ui.Box(0,292,1200,91,new Color(.025f,.05f,.09f,.91f));
        health=ui.Text("",-400,311,362,38,21,Deck.Paper,true);
        hpBar=Meter(-400,286,355,Deck.Mint);boostBar=Meter(-400,264,355,Deck.Fire);
        race=ui.Text("",-20,300,373,61,23,Deck.Paper);
        xpBar=Meter(-20,262,345,Deck.Hex(0x5FE0FF));
        guns=ui.Text("",343,294,317,81,21,Deck.Paper);
        ui.Button("II",546,291,94,92,()=>{if(Flow.Live)Flow.Go(GameState.Pause);});
        count=ui.Text("",0,35,990,144,88,Deck.Paper);
        speed=ui.Text("",0,-293,270,66,23,Deck.Paper);
        warning=ui.Text("",0,194,520,80,24,Deck.Fire);
        reticle=ui.Text("+",0,0,48,48,39,Deck.Paper);
        Minimap();updateHud=0;
    }
    partial void TickUI(){
        Shortcuts();
        if(!Player||!race||!(Flow.Live||Flow.State==GameState.Countdown))return;
        if(Player.Active&&!Controls.mobile&&Mouse.current!=null){
            Vector2 center=Mouse.current.position.ReadValue();
            reticle.rectTransform.anchoredPosition=(center-Screen.safeArea.center)/ui.canvas.scaleFactor;
        }else reticle.text="";
        if(Time.unscaledTime<updateHud)return;
        updateHud=Time.unscaledTime+.09f;
        MapTick();
        var p=Player;
        int enemies=0;foreach(var c in Cars)if(c.Active&&p.Team!=c.Team)enemies++;
        count.text=Flow.Live?"":Mathf.CeilToInt(Round.countdown).ToString();
        speed.text=$"{Mathf.Abs(p.ForwardSpeed)*3.6f:0} KM/H   /   {Run.kills} KO";
        race.text=$"R{Run.index}/{roundCount}    /    {enemies} HOSTILE    /    {(int)Round.elapsed/60:00}:{(int)Round.elapsed%60:00}\nLV {Run.level}   ·   {Run.xp}/{Experience.Next(Run.level)} XP    ·    {Run.scrap} SCRAP";
        int plates=0;for(int i=0;i<5;i++)if(p.Kit.integrity[i]>0)plates+=p.Kit.armor[i];
        health.text=!p.Active?"SPECTATING ALLIES":$"HP {p.Health.Current:0}/{p.Stats.hp:0}    PLATES {plates}    BOOST {p.Energy:0.0}";
        Fill(hpBar,p.Health.Current/p.Stats.hp);Fill(boostBar,p.Energy/p.Stats.boost);Fill(xpBar,(float)Run.xp/Experience.Next(Run.level));
        guns.text=GunLabel(p.mounts[0].weapon)+"\n"+GunLabel(p.mounts[1].weapon);
        warning.text=boss&&Champion?(pulse<1.8f?"EXIT THE RED RING":chief.callSign+"   /   "+Mathf.CeilToInt(Champion.Health.Current)+" HP"):p.Active&&p.Stage==2?"HULL CRITICAL":"";
    }
}
}
