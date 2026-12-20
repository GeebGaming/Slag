using Deadlock;
using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

static partial class Checks {
    static int count;
    static void Is(bool condition,string reason="assertion"){
        if(!condition) throw new Exception(reason);
        ++count;
    }
    public static void Main(){
        count=0;
        Is(Vector3.Distance(Vector3.one,new Vector3(1,4,1))==3);
        {
            Is(BrowserProbe.NextColor(2)==0 && BrowserProbe.NextColor(0)==1,"probe color cycle");
        }
        {
            var flow=new Flow();int events=0;flow.Changed+=s=>events++;flow.Go(GameState.Fighting);Is(flow.Live&&!flow.Frozen);flow.Go(GameState.Fighting);flow.Go(GameState.Pause);Is(flow.Frozen&&!flow.Live&&events==2);
        }
        {
            var p=new CityPlan();Is(p.blocks.Count==36&&p.Clear(Vector3.zero,7));Is(new CityPlan(312).blocks[0].size==p.blocks[0].size);for(int i=-145;i<=145;i++)Is(p.Clear(new Vector3(28,0,i),3),"open street");Is(p.Clear(new Vector3(112,0,56),4),"alley");
        }
        {
            var p=new CityPlan();Is(!p.Clear(new Vector3(0,0,112)));Is(!p.Clear(new Vector3(151,0,0)));Is((CityArena.Hit&512)!=0);Is(p.blocks.Count(b=>b.style==4)==4);
        }
        {
            var p=new CityPlan();var sp=new ArenaSpawnManager(p);for(int i=0;i<8;i++){Is(p.Clear(sp.Get(i,8,true),4));for(int j=0;j<i;j++)Is(Vector3.Distance(sp.Get(i,8,false),sp.Get(j,8,false))>15);}Is(sp.Get(0,8,true).z<0&&sp.Get(4,8,true).z>0);
        }
        {
            var g=new RoadGraph(new CityPlan());var path=new List<Vector3>();Is(g.nodes.Count>60);for(int i=0;i<g.nodes.Count;i++){Is(g.Route(0,i,path),"route "+i);for(int j=1;j<path.Count;j++)Is(g.Open(path[j-1],path[j]),"crosses building");}
        }
        {
            var a=new VehicleRuntimeStats();var b=a.Copy();b.hp=1;Is(a.hp==120&&a.mass>0);Is(typeof(Car).GetField("armor")!=null);
        }
        {
            var s=new VehicleRuntimeStats();var d=new VehicleInputState{throttle=1,turn=1};var r=ArcadeVehicleController.Step(s,d,20,4,.02f,0);Is(r.x>20&&r.y<4&&r.z>0);d.brake=true;Is(ArcadeVehicleController.Step(s,d,20,4,.02f,0).y>r.y);d.throttle=-1;Is(ArcadeVehicleController.Step(s,d,-14,0,.02f,0).z<0);
        }
        {
            Is(PlayerVehicleInput.Axis(true,true)==0 && PlayerVehicleInput.Axis(false,true)==-1);
        }
        {
            var x=DrivePad.Scale(new Vector2(12,8),1);Is(x.x>0&&x.y>0&&x.magnitude<1.001f);Is(DrivePad.Scale(Vector2.zero,1)==Vector2.zero);
        }
        {
            Is(Chase.Fov(-10)==Chase.Fov(10)&&Chase.Fov(1000)==75&&Chase.Fov(0)==60);
        }
        {
            Is(Car.Fuel(2,3,.5f,true)==1.5f&&Car.Fuel(2,3,10,false)==3&&Car.Fuel(0,3,1,true)==0);
        }
        {
            Is(typeof(VehicleRuntimeStats).GetFields().Length>=14);
        }
        {
            var h=new VehicleHealth(100);int d=0;h.Died+=hit=>d++;var a=new DamageInfo(null,50,DamageType.Ballistic,Vector3.zero);Is(h.Apply(a,.2f,0)==40);h.Apply(a,0,0);h.Apply(a,0,0);h.Apply(a,0,0);h.Repair(40);Is(h.Current==0&&d==1);
        }
        {
            Is(Impact.Damage(7,2,1,1)==0);Is(Impact.Damage(24,2,1,1)>Impact.Damage(24,.5f,1,1));Is(Impact.Damage(30,1,1,1)>Impact.Damage(20,1,0,1));
        }
        {
            var w=new WeaponRuntimeState(new WeaponSpec{rounds=2});var s=new VehicleRuntimeStats();Is(w.Shoot(s)&&!w.Shoot(s));w.Tick(1);Is(w.Shoot(s)&&w.Reloading);w.Tick(2);Is(w.ammo==2&&w.spec.rounds==2);
        }
        {
            Is(Targeting.Priority(20,1,90)>Targeting.Priority(10,0,90));Is(float.IsNegativeInfinity(Targeting.Priority(110,1,80)));
        }
        {
            var s=new VehicleRuntimeStats{accel=28};float v=0;foreach(int boost in new[]{0,1}){for(int i=0;i<300;i++)v=ArcadeVehicleController.Step(s,new VehicleInputState{throttle=1},v,0,.02f,boost).x;Is(Math.Abs(v-s.speed*(1+.37f*boost))<.01f);}
        }
        {
            var gun=new WeaponRuntimeState(new WeaponSpec());int shots=0;for(int i=0;i<50;i++){gun.Tick(.02f);if(gun.Shoot(new VehicleRuntimeStats()))shots++;}Is(shots==9,"fire cadence");
        }
        {
            Is(GameManager.Blast(80,4,8)<80&&GameManager.Blast(80,0,8)==80);
        }
        {
            Is(Car.DamageStage(1)==0&&Car.DamageStage(.4f)==1&&Car.DamageStage(.2f)==2&&Car.DamageStage(0)==3);
        }
        {
            Is(AIVehicleController.Recovery(.5f,1,2)&&!AIVehicleController.Recovery(2,1,2));
        }
        {
            Is(AIVehicleController.Desired(90,40)<AIVehicleController.Desired(5,40)&&AIVehicleController.Desired(-90,40)==AIVehicleController.Desired(90,40));
        }
        {
            Is(AIVehicleController.Score(25,.3f,true,90,true,1)>AIVehicleController.Score(25,.8f,false,90,false,1));
        }
        {
            var lo=DriverProfile.Create(Style.Rammer,0);var hi=DriverProfile.Create(Style.Sniper,1);Is(lo.reaction>hi.reaction&&lo.error>hi.error);
        }
        {
            var r=new RunManager();var old=r.Start(1,true,33);old.Earn(8);old.build.perks["test"]=2;old.index++;Is(old.scrap==8&&old.build.Stacks("test")==2);var fresh=r.Start(1,true,33);Is(fresh.index==1&&fresh.scrap==0&&fresh.build.Stacks("test")==0&&fresh.random.Next()==old.random.Next());
        }
        {
            Is(RoundManager.Evaluate(0,2,true)==Outcome.Ongoing);Is(RoundManager.Evaluate(0,1,true)==Outcome.Win);Is(RoundManager.Evaluate(0,1,false)==Outcome.Loss);Is(RoundManager.Evaluate(0,0,false)==Outcome.Draw);
        }
        {
            Is(DifficultyDirector.Grid(8,true)==2&&DifficultyDirector.Grid(7,false)==6);var a=new System.Random(5);var b=new System.Random(5);for(int i=0;i<10;i++)Is(DifficultyDirector.Model(a,i)==DifficultyDirector.Model(b,i));
        }
        {
            var r=new RunState(0,false,42);Is(Experience.Award(r,130)==2&&r.pending==2&&r.level==3&&r.xp==0);Is(Experience.Award(r,-10)==0);
        }
        {
            var s=new VehicleRuntimeStats{hp=100};var mods=new[]{new Mod(Stat.Health,10),new Mod(Stat.Health,.5f,Op.Add),new Mod(Stat.Health,.2f,Op.Multiply),new Mod(Stat.Damage,10)};var b=Modifiers.Build(s,mods);Is(Math.Abs(b.hp-198)<.001&&s.hp==100&&b.damage==2.6f);Is(Modifiers.Build(s,new Mod[0]).hp==100);
        }
        {
            var p=new Perk{id="front",requires="frame",excludes="glass",cap=1};var k=new Loadout();Is(!p.Eligible(k,_=>true));k.perks["frame"]=1;Is(p.Eligible(k,_=>true));k.perks["glass"]=1;Is(!p.Eligible(k,_=>true));
        }
        {
            var k=new Loadout();var pool=Enumerable.Range(0,8).Select(i=>new Perk{id=i.ToString(),cap=1,weight=i+1}).ToList();var x=Draft.Offer(pool,k,new System.Random(12),_=>true);var y=Draft.Offer(pool,k,new System.Random(12),_=>true);Is(x.Count==3&&x.Distinct().Count()==3&&x.SequenceEqual(y));Is(Draft.Offer(new Perk[0],k,new System.Random(),_=>false)[0].id=="scrap");
        }
        {
            var kit=new Loadout();var p=new Perk{id="mines",effect=Effect.Weapon,choice=4,cap=1};Is(UpgradeApplicationService.Grant(kit,p,_=>true)&&kit.secondary==Gun.Mine);Is(!UpgradeApplicationService.Grant(kit,p,_=>true));
        }
        {
            float f=1;Is(VehicleArmorController.Face(Vector3.left)==2&&VehicleArmorController.Face(Vector3.back)==1);Is(VehicleArmorController.Block(100,1,ref f,.25f,50)==75&&f==.5f);Is(VehicleArmorController.Block(300,1,ref f,.25f,50)==275&&f==0);
        }
        {
            var k=new Loadout();k.perks["feed_belt"]=2;Is(!EvolutionRecipe.Ready(k,"feed_belt",2,"twin_feed"));k.perks["twin_feed"]=1;Is(EvolutionRecipe.Ready(k,"feed_belt",2,"twin_feed"));
        }
        {
            Is(Pickup.Useful(Loot.Repair,.3f,3,0)&&!Pickup.Useful(Loot.Repair,.99f,3,0));Is(!Pickup.Useful(Loot.Scrap,.2f,0,0)&&Pickup.Useful(Loot.Boost,.2f,0,0));
        }
        {
            var sp=new ArenaSpawnManager(new CityPlan());foreach(int n in new[]{2,4,6,8}){var slots=Enumerable.Range(0,n).Select(i=>sp.Get(i,n,true,n==2&&i==1)).ToList();Is(slots.Distinct().Count()==n);Is(slots.Take(n/2).All(p=>p.z<0)&&slots.Skip(n/2).All(p=>p.z>0));}
        }
        {
            var r=new RunState(0,false,1);r.Earn(30);Is(!Garage.Spend(r,31)&&!Garage.Spend(r,-1)&&r.scrap==30);Is(Garage.Spend(r,30)&&r.scrap==0);
        }
        {
            var kit=new Loadout{primary=Gun.Cyclone};Is(!new Perk{effect=Effect.Weapon,choice=0,id="hail",cap=99}.Eligible(kit,_=>true));
        }
        {
            var p=new Profile();var r=new RunState(0,false,0){completed=5,won=true};Is(MetaProgressionManager.Award(p,r)==7&&MetaProgressionManager.Award(p,r)==0);Is(MetaProgressionManager.Buy(p,"SUV")&&!MetaProgressionManager.Buy(p,"SUV")&&p.currency==4);
        }
        {
            var bad=new Profile{version=1,currency=-5,unlocks=null,camera=99,master=float.NaN};var p=SaveSystem.Normalize(bad);Is(p.camera==1&&p.currency==0&&p.version==2&&p.unlocks.Count==0&&p.master==.7f);Is(SaveSystem.Normalize(new Profile{version=7})==null&&SaveSystem.Normalize(null)==null);
        }
        {
            Is(BossDefinition.Enraged(.4f,.5f)&&!BossDefinition.Enraged(.6f,.5f));
        }
        {
            Is(GameManager.Cycle(-1,5)==4&&GameManager.Cycle(5,5)==0);
        }
        {
            var w=new WeaponRuntimeState(new WeaponSpec{rounds=1});Is(GameManager.GunLabel(null)=="EMPTY");w.Shoot(new VehicleRuntimeStats());Is(GameManager.GunLabel(w).Contains("RELOAD"));
        }
        {
            Is(Enumerable.Range(0,5).Select(i=>GameManager.RarityColor((Rarity)i)).Distinct().Count()==5);
        }
        {
            Is(GameManager.Project(new Vector3(150,0,-150),150)==new Vector2(83,-83));
        }
        {
            Is(GameManager.Accuracy(5,8)==62.5f&&GameManager.Accuracy(0,0)==0);
        }
        {
            var p=SaveSystem.Normalize(new Profile{effects=-1,music=2,steering=0,quality=3});Is(p.effects==0&&p.music==1&&p.steering==.6f&&p.quality==1);
        }
        {
            var d=new BodyData{xyz=new float[9],tri=new[]{0,1,2},paint=new[]{0}};Is(d.Valid());d.tri[2]=3;Is(!d.Valid());
        }
        {
            Is(typeof(DistrictArt).GetMethod("Bake")!=null);var plan=new CityPlan();Is(plan.blocks.Where(b=>b.style!=4).All(b=>b.size.x>2&&b.size.z>2&&b.size.y>4));
        }
        {
            Is(GameManager.Cap(0)<GameManager.Cap(1)&&GameManager.Cap(1)<600);
        }
        {
            Is(GameManager.Volume(0,1,0)==0&&GameManager.Volume(.8f,.5f,80)<.4f);
        }
        {
            Is(Impact.Limit(148,95)==76&&Impact.Limit(14,95)==14);var d=new List<Perk>{new Perk{id="a",cap=1,weight=1},new Perk{id="b",cap=1,weight=1},new Perk{id="c",cap=1,weight=1}};var pool=d.Concat(new[]{new Perk{id="r",cap=1,weight=1,effect=Effect.Weapon,choice=2},new Perk{id="f",cap=1,weight=1,effect=Effect.Plate,choice=0}}).ToArray();Draft.Opening(d,pool,new Loadout(),new System.Random(1),_=>true);Is(d.Any(p=>p.id=="r")&&d.Any(p=>p.id=="f")&&d.Count==3);
        }
        {
            Is(GameManager.QualityAfter(1,2)==1&&GameManager.QualityAfter(1,3)==0);
        }
        {
            ExerciseRuns();
        }
        // NEXT
        Console.WriteLine(count+" managed assertions passed");
    }
}
