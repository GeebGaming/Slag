using UnityEngine;
namespace Deadlock {
public struct VehicleInputState {
    public float throttle,turn;
    public bool brake,boost,fire,alt;
    public Vector3 target;
    public bool manualAim;
}
[RequireComponent(typeof(Rigidbody),typeof(BoxCollider))]
public sealed partial class Car:MonoBehaviour {
    public VehicleRuntimeStats Stats;
    public Rigidbody Body;
    public int Id,Team,Model,Paint;
    public GameManager Game;
    public VehicleInputState Cmd;
    public bool Active=true;
    public Transform shell,primary,secondary;
    public Transform[] wheels=new Transform[4];
    public Transform[] armor=new Transform[5];
    public Vector3 Position=>transform.position;
    public Vector3 Center=>Position+Vector3.up*1.2f;
    public Transform Socket(string id,Vector3 position){
        var t=new GameObject(id).transform;t.SetParent(transform,false);t.localPosition=position;return t;
    }
    public void Frame(){
        gameObject.layer=10;
        var c=GetComponent<BoxCollider>();c.center=Vector3.up*.91f;c.size=new Vector3(2.35f,1.80f,4.6f);
        Body=GetComponent<Rigidbody>();Body.centerOfMass=Vector3.up*.36f;
        Body.constraints=RigidbodyConstraints.FreezeRotationX|RigidbodyConstraints.FreezeRotationZ;
        Body.interpolation=RigidbodyInterpolation.Interpolate;Body.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
        shell=Socket("Shell",Vector3.zero);
        primary=Socket("Turret",Vector3.up*1.99f);secondary=Socket("Payload",new Vector3(0,1.93f,-1.55f));
        for(int i=0;i<4;i++)wheels[i]=Socket("Wheel_"+i,new Vector3(i%2==0?-1.07f:1.07f,.49f,i<2?1.5f:-1.5f));
        var slots=new[]{Vector3.forward*2.32f,Vector3.back*2.32f,Vector3.left*1.19f,Vector3.right*1.19f,Vector3.up*1.04f};
        for(int i=0;i<slots.Length;i++)armor[i]=Socket("Armor_"+i,slots[i]+Vector3.up*.88f);
    }
    public void Fit(GameManager game,VehicleDefinition def,int id,int team,int color){
        if(!shell)Frame();Game=game;Model=def.model;Id=id;Team=team;Paint=color;
        Stats=def.stats.Copy();Body.mass=Stats.mass;
        Coachwork.Install(this,def);
    }
}
}
