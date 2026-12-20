using UnityEngine;
namespace Deadlock {
public sealed partial class GameManager {
    ParticleSystem particles;
    float nextFx;
    readonly GameObject[] skid=new GameObject[72];
    int skidSlot;
    public static int Cap(int setting)=>setting==0?220:550;
    partial void ReadyEffects(){
        Explosion-=Burst;Explosion+=Burst;
        particles=new GameObject("Shared debris").AddComponent<ParticleSystem>();
        particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=particles.main;main.simulationSpace=ParticleSystemSimulationSpace.World;
        main.maxParticles=Cap(profile.quality);main.loop=true;
        var emission=particles.emission;emission.enabled=false;
        var shape=particles.shape;shape.enabled=false;
        var fade=particles.colorOverLifetime;fade.enabled=true;var gradient=new Gradient();
        gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
             new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.8f,.4f),new GradientAlphaKey(0,1)});
        fade.color=new ParticleSystem.MinMaxGradient(gradient);
        particles.GetComponent<ParticleSystemRenderer>().sharedMaterial=Resources.Load<Material>("Sparks");
        particles.Play();nextFx=0;
        SoundReady();
    }
    void Spray(Vector3 pos,Color color,float size,float speed,float duration,int count,Vector3 bias=default){
        if(!particles)return;
        for(int i=0;i<count;i++){
            Vector3 direction=UnityEngine.Random.insideUnitSphere*speed+bias;
            var fx=new ParticleSystem.EmitParams{position=pos,velocity=direction,startLifetime=duration,
                startSize=size*UnityEngine.Random.Range(.6f,1.3f),startColor=color,rotation=UnityEngine.Random.Range(0f,360f)};
            particles.Emit(fx,1);
        }
    }
    void Burst(Vector3 point){
        Spray(point,new Color(.22f,.23f,.25f,.77f),2.2f,4,1.7f,14,Vector3.up*3);
        Spray(point,Deck.Fire,2.1f,6,.78f,22,Vector3.up*2);
        Spray(point,Color.yellow,.26f,14,.6f,31);
        if((point-Player.Center).sqrMagnitude<520)CameraRig.shake=.21f;
    }
    partial void CarEffects(Car c){
        c.Shot+=(car,g)=>{
            var m=car.mounts[car.mounts[0].weapon.spec.kind==g?0:1].point;
            if(g!=Gun.Mine)Spray(m.position+m.forward*1.18f+Vector3.up*.21f,Color.yellow,.49f,2,.08f,3);
        };
        c.Impacted+=pos=>Spray(pos,Color.yellow,.12f,6,.27f,4);
        if(c==Player)c.Health.Damaged+=(hit,loss)=>CameraRig.shake=Mathf.Min(.25f,loss*.004f);
        SoundCar(c);
    }
    partial void SoundCar(Car car);
    partial void SoundReady();
    partial void TickFeedback(){
        if(Time.time<nextFx)return;
        nextFx=Time.time+(profile.quality==0?.093f:.05f);
        foreach(var c in Cars){
            if(!c.Active)continue;
            var t=c.transform;
            if(c.Stage>0)Spray(c.Center,Color.gray,.94f,1,1.3f,2,Vector3.up*2);
            if(c.Stage==2)Spray(c.Center+t.forward*1.4f,Deck.Fire,.48f,.6f,.7f,4,Vector3.up*1.6f);
            if(c.Boosting)Spray(c.Center-t.forward*2.45f,Color.cyan,.49f,.69f,.24f,4,-t.forward*9);
            if(!c.Cmd.brake||Mathf.Abs(c.ForwardSpeed)<6)continue;
            for(int i=2;i<4;i++){
                var p=c.wheels[i].position;
                Spray(p,new Color(.72f,.74f,.77f,.38f),.75f,1,.86f,1,Vector3.up);
                int n=skidSlot++%skid.Length;
                if(!skid[n])skid[n]=Shapes.Box(null,"Rubber",Vector3.zero,new Vector3(.28f,.009f,1.7f),0x202934);
                skid[n].transform.SetPositionAndRotation(new Vector3(p.x,.05f,p.z),t.rotation);
            }
        }
    }
}
}
