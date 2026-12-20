using UnityEngine;
using UnityEngine.InputSystem;
using System;
namespace Deadlock {
public sealed partial class GameManager {
    partial void Shortcuts(){
        if(Keyboard.current?.escapeKey.wasPressedThisFrame==true){
            if(Flow.Live)Flow.Go(GameState.Pause);
            else if(Flow.State==GameState.Pause)Flow.Go(GameState.Fighting);
            else if(Flow.State==GameState.Menu)Open(Page.Home);
        }
    }
    partial void SettingsView(){
        bool paused=Flow.State==GameState.Pause;
        ui.Title(paused?"PAUSED":"SETTINGS","DRIVER SETUP");
        void Change(){
            Save();QualitySettings.SetQualityLevel(profile.quality,true);
            if(Controls){Controls.sensitivity=profile.steering;Player.assist=profile.assist;CameraRig.response=profile.camera;}
            RefreshScreen();
        }
        void Stepper(string title,int i,float value,float lo,float hi,Action<float> apply){
            float x=i<3?-281:281,y=126-i%3*98;
            ui.Button("-",x-220,y,75,71,()=>{apply(Mathf.Max(lo,value-.1f));Change();});
            ui.Text(title+"    "+Mathf.RoundToInt(value*100)+"%",x,y,345,56,22,Deck.Paper);
            ui.Button("+",x+220,y,75,71,()=>{apply(Mathf.Min(hi,value+.1f));Change();});
        }
        Stepper("MASTER",0,profile.master,0,1,v=>profile.master=v);
        Stepper("MUSIC",1,profile.music,0,1,v=>profile.music=v);
        Stepper("EFFECTS",2,profile.effects,0,1,v=>profile.effects=v);
        Stepper("CAMERA",3,profile.camera,.6f,1.8f,v=>profile.camera=v);
        Stepper("STEERING",4,profile.steering,.6f,1.8f,v=>profile.steering=v);
        ui.Button(profile.quality==0?"GRAPHICS   /   ECO":"GRAPHICS   /   HIGH",282,-70,515,70,()=>{profile.quality=1-profile.quality;Change();});
        ui.Button(profile.assist?"TOUCH ASSIST   /   ON":"TOUCH ASSIST   /   OFF",-280,-163,515,70,()=>{profile.assist=!profile.assist;Change();});
        if(paused){
            ui.Button(Controls.mobile?"CONTROLS   /   TOUCH":"CONTROLS   /   PC",282,-163,515,70,()=>{Controls.mobile=!Controls.mobile;RefreshScreen();});
            ui.Button("END RUN",-280,-259,515,77,()=>{Run.placement=Cars.FindAll(c=>c.Active).Count;if(Run.completed>0||Run.kills>0)Payout();else credits=0;Flow.Go(GameState.Results);});
            ui.Button("RESUME   >",282,-259,515,77,()=>Flow.Go(GameState.Fighting),true);
        }else Back();
    }
}
}
