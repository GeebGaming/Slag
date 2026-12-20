using System;
using System.Linq;
using UnityEngine;
using TMPro;

namespace Deadlock {
public enum Page { Home,Unlocks,Manual,Settings,Credits }
public sealed partial class GameManager {
    Page page;
    Transform showcase;
    GameObject preview;
    GameObject stage;
    TMP_Text rotate;
    partial void StartUI(){Flow.Changed+=_=>RefreshScreen();InitSound();}
    partial void InitSound();
    void Open(Page value){page=value;RefreshScreen();}
    partial void SetupMenu(){
        runs.Clear();Cars.Clear();Player=null;Round=null;
        Fleet();page=Page.Home;
        MakeUI();
        Camera.main.clearFlags=CameraClearFlags.SolidColor;Camera.main.backgroundColor=Deck.Ink;
        Camera.main.transform.position=new Vector3(0,3.3f,-9.8f);
        Camera.main.transform.LookAt(new Vector3(0,1,0));
        Camera.main.fieldOfView=36;
        stage=new GameObject("Showroom");
        stage.transform.position=new Vector3(2.33f,0,.7f);
        showcase=new GameObject("Turntable").transform;showcase.SetParent(stage.transform,false);
        Shapes.Box(stage.transform,"Stripe",Vector3.down*.28f,new Vector3(6.3f,.18f,6.3f),0xFF6432,14,false,PrimitiveType.Cylinder);
        Shapes.Box(stage.transform,"Pad",Vector3.down*.12f,new Vector3(6.4f,.12f,6.4f),0x243145,14,false,PrimitiveType.Cylinder);
        SelectModel(selection);
    }
    void MakeUI(){
        ui=new Deck();
        rotate=new GameObject("Portrait hint",typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        rotate.rectTransform.SetParent(ui.root,false);rotate.rectTransform.sizeDelta=new Vector2(1060,160);
        rotate.rectTransform.anchoredPosition=new Vector2(0,435);rotate.fontSize=46;rotate.alignment=TextAlignmentOptions.Center;
        rotate.text="ROTATE FOR LANDSCAPE";rotate.color=Deck.Fire;
        QualitySettings.SetQualityLevel(profile.quality,true);
    }
    public static int Cycle(int i,int total)=>(i+total)%total;
    void SelectModel(int id){
        selection=Cycle(id,fleet.Length);
        if(preview)Destroy(preview);
        preview=new GameObject("Display");
        preview.transform.SetParent(showcase,false);
        var c=preview.AddComponent<Car>();c.Fit(this,fleet[selection],0,0,0xF46425);
        c.Body.isKinematic=true;c.Active=false;c.Equip(0,Gun.MachineGun);
        showcase.localRotation=Quaternion.Euler(0,-135,0);RefreshScreen();
    }
    partial void MoreWorld(){
        MakeUI();Controls.sensitivity=profile.steering;Controls.Mount(ui.root);
        CameraRig.response=profile.camera;Player.assist=profile.assist;
        ReadyEffects();RefreshScreen();
    }
    partial void ReadyEffects();
    partial void Hud();
    partial void Cards();
    partial void Results();
    partial void SettingsView();
    partial void TickUI();
    partial void RefreshScreen(){
        if(ui==null||!ui.canvas)return;
        ui.Clear();
        if(Controls&&Controls.pads)Controls.pads.gameObject.SetActive(Flow.Live&&Controls.mobile&&Player.Active);
        if(stage)stage.SetActive(page==Page.Home);
        switch(Flow.State){
            case GameState.Menu:
                if(page==Page.Home)Home();
                else if(page==Page.Unlocks)Unlocks();
                else if(page==Page.Settings)SettingsView();
                else Help(page==Page.Manual);
                break;
            case GameState.Countdown:case GameState.Fighting:Hud();break;
            case GameState.Upgrade:Cards();break;
            case GameState.Garage:GarageView();break;
            case GameState.Results:Results();break;
            case GameState.Pause:SettingsView();break;
        }
        rotate.rectTransform.SetAsLastSibling();
        if(saveError)ui.Text("LOCAL SAVE UNAVAILABLE",0,-314,420,30,17,Deck.Fire);
    }
    partial void ScreenTick(){
        if(ui==null||!ui.canvas)return;
        ui.Resize();bool narrow=Screen.height>Screen.width*1.16f;
        if(rotate.gameObject.activeSelf!=narrow)rotate.gameObject.SetActive(narrow);
        if(showcase&&page==Page.Home){
            float scale=Mathf.Min(1,Camera.main.aspect*9/16);
            stage.transform.localScale=Vector3.one*scale;
            stage.transform.position=new Vector3(2.45f*scale,1-scale,.7f);
            showcase.Rotate(Vector3.up,Time.unscaledDeltaTime*13);
        }
        TickUI();
    }
    void Home(){
        var s=fleet[selection].stats;bool open=Available(selection);
        ui.Box(-547,277,14,24,Deck.Fire);
        ui.Text("DEADLOCK CITY    /    ELIMINATION SERIES",-292,277,459,37,19,Deck.Dim,true);
        ui.Text("<i>DEAD<color=#FF6630>LOCK</color></i>",-305,197,517,122,90,Deck.Paper,true);
        ui.Text("10 ROUNDS     /     2 BOSSES     /     ONE LIFE",-304,121,500,50,21,Deck.Dim,true);
        ui.Button(teams?"MODE     /     LAST TEAM":"MODE     /     LAST CAR",-310,43,488,67,()=>{teams=!teams;RefreshScreen();});
        ui.Button(open?"START RUN    >":"UNLOCK CHASSIS    >",-310,-48,488,85,()=>{if(open)NewRun();else Open(Page.Unlocks);},true);
        ui.Button("GARAGE   /   "+profile.currency,-435,-146,238,65,()=>Open(Page.Unlocks));
        ui.Button("HOW TO PLAY",-185,-146,238,65,()=>Open(Page.Manual));
        ui.Button("SETTINGS",-435,-225,238,65,()=>Open(Page.Settings));
        ui.Button("AI CREDITS",-185,-225,238,65,()=>Open(Page.Credits));
        ui.Text("BEST ROUND    "+profile.best+"     /     WINS    "+profile.championships,-310,-290,488,30,17,Deck.Dim,true);
        ui.Text("0"+(selection+1)+"   /   05      "+(open?"AVAILABLE":"LOCKED"),294,277,480,28,18,open?Deck.Mint:Deck.Fire);
        ui.Button("<",86,210,75,65,()=>SelectModel(selection-1));
        ui.Text(s.name.ToUpperInvariant(),296,210,325,65,42,Deck.Paper);
        ui.Button(">",507,210,75,65,()=>SelectModel(selection+1));
        ui.Box(293,-240,522,138,Deck.Panel);
        ui.Text($"HULL   {s.hp}     /     ARMOR   {s.armor:P0}     /     RAM   {s.ram:0.00}x",293,-210,488,43,21,Deck.Paper);
        ui.Text($"TOP   {s.speed*3.6f:0} KM/H    /    ACCEL   {s.accel}    /    TURN   {s.steering}",293,-267,488,41,19,Deck.Mint);
    }
    void Back()=>ui.Button("BACK",-463,-254,202,70,()=>Open(Page.Home));
    void Unlocks(){
        ui.Title("PERMANENT GARAGE","BLUEPRINTS   /   KEEP BETWEEN RUNS");
        ui.Text(profile.currency+" TOKENS",436,249,238,70,32,Deck.Mint);
        int i=0;
        foreach(var id in MetaProgressionManager.IDs){
            bool owned=profile.unlocks.Contains(id);
            string title=id.Replace('_',' ').ToUpperInvariant();
            ui.Button(title+"     /     "+(owned?"OWNED":"3 TOKENS"),i%2==0?-280:280,136-(i/2)*87,537,72,()=>{
                if(MetaProgressionManager.Buy(profile,id)){Save();RefreshScreen();}
            },false,!owned&&profile.currency>=3);i++;
        }
        Back();ui.Text("Chassis unlock immediately. Parts join future drafts.",116,-254,818,62,23,Deck.Dim);
    }
    void Help(bool manual){
        ui.Title(manual?"HOW TO PLAY":"CREDITS",manual?"FIELD GUIDE":"DEADLOCK CITY");
        string[] lines=manual?new[]{
            "Win each derby. In team mode an ally can carry you to the next round.",
            "Drive with WASD. Aim with the mouse. Left fires your main gun. Right uses a fitted secondary.",
            "Shift boosts. Space drifts. Esc pauses. Weapons reload automatically.",
            "Touch: drag STEER to drive. Hold FIRE to auto-aim. ALT uses the secondary. Tap II to pause.",
            "Ram at speed. Buildings stop shots. Green repairs, blue boosts, orange reloads and gold pays scrap.",
            "Choose one upgrade per draft. Beat bosses in rounds 5 and 10. Aim at the red rear panel.",
            "A loss clears this build. Spend tokens in the garage to unlock future parts and vehicles."
        }:new[]{"AI TOOLS USED","OpenAI ChatGPT   /   game design and development prompts",
        "OpenAI Codex   /   C#, automation, art tools, testing and debugging","Built with Unity and Blender. Generated audio and original vehicle designs.",
        "TextMeshPro uses Liberation Sans. License notices are included with the source."};
        for(int i=0;i<lines.Length;i++)ui.Text(lines[i],0,146-i*51,1110,46,23,i==0?Deck.Mint:Deck.Paper,true);
        Back();
    }
}
}
