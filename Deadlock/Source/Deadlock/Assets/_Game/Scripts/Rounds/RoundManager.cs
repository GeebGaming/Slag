using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace Deadlock {
public enum Outcome { Ongoing,Win,Loss,Draw }
public sealed class RoundManager {
    public readonly List<int> eliminated=new List<int>();
    public float elapsed,countdown=3;
    public int placement;
    public static Outcome Evaluate(int playerTeam,int survivors,bool playerSideAlive){
        if(survivors==0)return Outcome.Draw;
        if(!playerSideAlive)return Outcome.Loss;
        return survivors==1?Outcome.Win:Outcome.Ongoing;
    }
    readonly HashSet<int> alive=new HashSet<int>();
    public Outcome Check(List<Car> cars,int team){
        alive.Clear();
        foreach(var car in cars)if(car.Active)alive.Add(car.Team);
        return Evaluate(team,alive.Count,alive.Contains(team));
    }
}
public sealed partial class GameManager {
    public Car Player;
    public PlayerVehicleInput Controls;
    public Chase CameraRig;
    public CityArena City;
    public RoundManager Round;
    public VehicleDefinition[] fleet;
    public int roundCount=5;
    public bool boss;
    partial void Composition(ref int count);
    partial void ConfigureBot(int i,ref int model);
    partial void Outfit(Car c);
    partial void BeforeRound();
    partial void ArenaReady();
    partial void Started(Car car);
    partial void OnKill(Car car,DamageInfo hit);
    partial void WonRound();
    partial void Payout();
    partial void TryOffer();
    partial void ArenaTick();
    partial void ScreenTick();
    public void Fleet(){
        fleet=Resources.LoadAll<VehicleDefinition>("Cars").OrderBy(c=>c.model).ToArray();
    }
    partial void SetupArena(){
        if(Run==null)runs.Start(selection,teams,1);
        Fleet();Cars.Clear();Round=new RoundManager();
        City=new GameObject("District").AddComponent<CityArena>();
        City.config=Resources.Load<CityArenaConfig>("District");City.Generate();
        var spawns=new ArenaSpawnManager(City.Plan);
        int count=4;boss=false;Composition(ref count);BeforeRound();
        var basePrefab=Resources.Load<GameObject>("Chassis");
        for(int i=0;i<count;i++){
            int model=Run.model;
            if(i>0)ConfigureBot(i,ref model);
            int team=Run.teams?(i<count/2?0:1):i;
            int slot=i;
            var pos=spawns.Get(slot,count,Run.teams,boss&&i==1);
            if(!ArenaSpawnManager.Valid(City.Plan,pos))throw new InvalidOperationException("Spawn obstructed "+i);
            var obj=basePrefab?Instantiate(basePrefab):new GameObject();
            obj.transform.SetPositionAndRotation(pos,ArenaSpawnManager.Heading(pos));
            obj.name=fleet[model].stats.name+" "+i;
            int color=i==0?0xF9892C:team==0?0x26DACA:new[]{0xE4424E,0xBCD63F,0xAE69F3,0xBD3148,0xFBD35B,0x5D95EF,0xEF5368}[i-1];
            var car=obj.GetComponent<Car>();if(!car)car=obj.AddComponent<Car>();
            car.Fit(this,fleet[model],i,team,color);
            car.Network=City.Roads;car.Body.isKinematic=true;
            if(i==0)Player=car;else car.Brain=new AIVehicleController(car);
            car.Equip(0,Gun.MachineGun);Outfit(car);
            car.InitHealth(i==0?Run.health:float.MaxValue);car.Energy=car.Stats.boost;
            car.Eliminated+=Kill;Cars.Add(car);
            Started(car);
        }
        CameraRig=Camera.main.gameObject.AddComponent<Chase>();CameraRig.target=Player;
        Controls=Player.gameObject.AddComponent<PlayerVehicleInput>();Controls.driver=Player;Controls.view=Camera.main;
        ArenaReady();
    }
    void Kill(Car car,DamageInfo hit){
        Round.eliminated.Add(car.Id);
        if(car==Player){
            Round.placement=Cars.Count-Round.eliminated.Count+1;
            Controls.ResetInput();if(Controls.pads)Controls.pads.gameObject.SetActive(false);
        }
        if(hit.source==Player&&car!=Player)Run.kills++;
        OnKill(car,hit);
    }
    partial void Advance(){
        ScreenTick();
        if(Run==null||Player==null)return;
        if(Flow.State==GameState.Countdown){
            Round.countdown-=Time.deltaTime;
            if(Round.countdown<=0){
                foreach(var c in Cars){c.Body.isKinematic=false;c.Body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;}
                Flow.Go(GameState.Fighting);
            }
            return;
        }
        if(!Flow.Live)return;
        Run.seconds+=Time.deltaTime;Round.elapsed+=Time.deltaTime;
        var result=Round.Check(Cars,Player.Team);
        if(result!=Outcome.Ongoing){
            Run.placement=Run.teams?(result==Outcome.Win?1:2):Math.Max(1,Round.placement);
            Run.health=Player.Active?Player.Health.Current:Player.Health.Max*.35f;
            if(result==Outcome.Win){Run.completed++;WonRound();}
            if(result==Outcome.Win&&Run.index<roundCount){Flow.Go(GameState.Garage);TryOffer();}
            else {Run.won=result==Outcome.Win;Payout();Flow.Go(GameState.Results);}
            return;
        }
        if(!Player.Active&&Run.teams&&(!CameraRig.target||!CameraRig.target.Active)){
            CameraRig.target=Cars.Find(c=>c.Active&&c.Team==Player.Team);
            Controls.ResetInput();
        }
        ArenaTick();TryOffer();
    }
    public void NextRound(){
        if(Flow.State!=GameState.Garage)return;
        Run.index++;Flow.Go(GameState.Countdown);SceneLoader.Arena();
    }
}
}
