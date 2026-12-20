using UnityEngine;
using System.Collections.Generic;
using UnityEngine.InputSystem;
namespace Deadlock {
public sealed partial class GameManager {
    readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
    readonly AudioSource[] voices=new AudioSource[12];
    AudioSource engine,music;
    int voice,tick;
    float slideTime;
    bool heard;
    public static float Volume(float master,float category,float distance)=>master*category/(1+distance*.037f);
    AudioSource Channel(string clip=null){
        var output=gameObject.AddComponent<AudioSource>();output.playOnAwake=false;
        if(clip!=null){output.clip=clips[clip];output.loop=true;}
        return output;
    }
    partial void InitSound(){
        foreach(var clip in Resources.LoadAll<AudioClip>("Sound"))clips[clip.name]=clip;
        engine=Channel("Motor");music=Channel("Pulse");
        for(int i=0;i<voices.Length;i++)voices[i]=Channel();
        Collected+=_=>Sfx("Pickup");
        Explosion+=point=>Sfx("Blast",Vector3.Distance(point,Player.Center));
        Flow.Changed+=s=>{
            if(s==GameState.Fighting&&tick>0){Sfx("Start");tick=0;}
            if(s==GameState.Upgrade)Sfx("Upgrade");
            if(s==GameState.Results)Sfx(Run.won?"Win":"Lose");
        };
    }
    void Sfx(string key,float distance=0,float gain=.75f){
        if(!heard||!clips.TryGetValue(key,out var clip))return;
        var src=voices[voice++%voices.Length];
        src.clip=clip;src.volume=gain*Volume(profile.master,profile.effects,distance);src.Play();
    }
    partial void SoundReady(){tick=4;if(boss)Sfx("Danger");}
    partial void SoundCar(Car c){
        c.Shot+=(car,g)=>Sfx(g==Gun.MachineGun||g==Gun.Cyclone?"Shot":"Launch",Vector3.Distance(c.Center,Player.Center),.46f);
        c.Health.Damaged+=(hit,loss)=>{
            if(hit.type==DamageType.Collision||hit.type==DamageType.Environmental)Sfx("Crash",Vector3.Distance(c.Center,Player.Center));
        };
    }
    void Mix(){
        if(!heard){
            if(!(Mouse.current?.leftButton.wasPressedThisFrame==true||Touchscreen.current?.primaryTouch.press.wasPressedThisFrame==true||Keyboard.current?.anyKey.wasPressedThisFrame==true))return;
            heard=true;music.Play();engine.Play();
        }
        bool live=Player&&Player.Active&&Flow.Live;
        music.volume=profile.master*profile.music*(Flow.Frozen?.22f:.62f);
        engine.volume=live?profile.master*profile.effects*.39f:0;
        if(Flow.State==GameState.Countdown&&Round!=null&&tick>Mathf.CeilToInt(Round.countdown)){tick--;Sfx("Tick");}
        if(!live)return;
        engine.pitch=.65f+Mathf.Abs(Player.ForwardSpeed)*.039f;
        if(Player.Cmd.brake&&Mathf.Abs(Player.ForwardSpeed)>8&&Time.time>slideTime){
            Sfx("Slide",0,.22f);slideTime=Time.time+.31f;
        }
    }
}
}
