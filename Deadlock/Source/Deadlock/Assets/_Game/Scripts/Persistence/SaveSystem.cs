using System;
using System.Collections.Generic;
using UnityEngine;
namespace Deadlock {
public static class SaveSystem {
    const string Key="Deadlock.profile",Backup="Deadlock.lastGood";
    public static Profile Normalize(Profile p){
        if(p==null||p.version<1||p.version>2)return null;
        if(p.version==1){p.steering=p.camera=1;p.assist=true;p.version=2;}
        p.achievements??=new List<string>();p.unlocks??=new List<string>();
        p.currency=Math.Max(0,p.currency);p.quality=Math.Clamp(p.quality,0,1);
        p.master=Volume(p.master);p.music=Volume(p.music);p.effects=Volume(p.effects);
        p.steering=Math.Clamp(float.IsFinite(p.steering)?p.steering:1,.6f,1.8f);
        p.camera=Math.Clamp(float.IsFinite(p.camera)?p.camera:1,.6f,1.8f);
        return p;
    }
    static float Volume(float x)=>float.IsFinite(x)?Math.Clamp(x,0,1):.7f;
    static Profile Read(string key){
        try{
            string value=PlayerPrefs.GetString(key,"");
            if(!value.Contains("\"version\""))return null;
            return Normalize(JsonUtility.FromJson<Profile>(value));
        }catch(Exception){return null;}
    }
    public static Profile Load()=>Read(Key)??Read(Backup)??new Profile();
    public static bool Store(Profile p){
        try{
            if(Read(Key)!=null)PlayerPrefs.SetString(Backup,PlayerPrefs.GetString(Key));
            PlayerPrefs.SetString(Key,JsonUtility.ToJson(Normalize(p)));PlayerPrefs.Save();return true;
        }catch(Exception ex){Debug.LogWarning(ex.Message);return false;}
    }
}
public sealed partial class GameManager {
    bool saveError;
    partial void StartUI();
    partial void Begin(){
        profile=SaveSystem.Load();IsUnlocked=id=>profile.unlocks.Contains(id);StartUI();
    }
    partial void Save(){saveError=!SaveSystem.Store(profile);}
}
}
