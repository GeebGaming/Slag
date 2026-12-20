using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Deadlock {
public enum GameState { Boot, Menu, Countdown, Fighting, Pause, Upgrade, Garage, Results }
public sealed class Flow {
    public GameState State {get;private set;}
    public event Action<GameState> Changed;
    public bool Live => State==GameState.Fighting;
    public bool Frozen => State==GameState.Pause || State==GameState.Upgrade || State==GameState.Garage || State==GameState.Results;
    public void Go(GameState next){
        if(State==next)return;
        State=next;Changed?.Invoke(next);
    }
}
public static class SceneLoader {
    public static void Menu()=>SceneManager.LoadScene("MainMenu");
    public static void Arena()=>SceneManager.LoadScene("Arena");
}
public sealed partial class GameManager : MonoBehaviour {
    public readonly Flow Flow=new Flow();
    static GameManager current;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init(){
        if(current || SceneManager.GetActiveScene().name=="BrowserProbe")return;
        current=new GameObject("Deadlock").AddComponent<GameManager>();
        DontDestroyOnLoad(current.gameObject);
        current.Begin();
        current.Loaded(SceneManager.GetActiveScene(),LoadSceneMode.Single);
    }
    partial void Begin();
    partial void SetupMenu();
    partial void SetupArena();
    void OnEnable(){
        SceneManager.sceneLoaded+=Loaded;
        Flow.Changed+=Freeze;
    }
    void OnDisable(){
        SceneManager.sceneLoaded-=Loaded;
        Flow.Changed-=Freeze;
        Time.timeScale=1;
    }
    void Freeze(GameState state){Time.timeScale=Flow.Frozen?0:1;}
    void Loaded(Scene scene,LoadSceneMode mode){
        if(scene.name=="Bootstrap") SceneLoader.Menu();
        if(scene.name=="MainMenu"){Flow.Go(GameState.Menu);SetupMenu();}
        if(scene.name=="Arena"){Flow.Go(GameState.Countdown);SetupArena();}
    }
    void OnApplicationFocus(bool focus){if(!focus&&Flow.Live)Flow.Go(GameState.Pause);}
}
}
