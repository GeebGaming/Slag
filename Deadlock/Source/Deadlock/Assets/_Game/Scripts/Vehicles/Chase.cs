using UnityEngine;
namespace Deadlock {
public class Chase:MonoBehaviour {
    public Car target;
    public float height=5.3f, distance=9.8f, response=1,shake;
    Vector3 heading;
    Camera view;
    public static float Fov(float v)=>60+System.Math.Min(15,System.Math.Abs(v)*.36f);
    void Awake(){view=GetComponent<Camera>();view.nearClipPlane=.12f;view.farClipPlane=540;}
    void LateUpdate(){
        if(!target||Time.timeScale==0)return;
        float dt=Time.deltaTime;
        var tr=target.transform;
        var forward=tr.forward;
        float speed=target.ForwardSpeed;
        if(heading==Vector3.zero)heading=forward;
        heading=Vector3.Slerp(heading,forward,1-Mathf.Exp(-dt*response*10));
        Vector3 pivot=target.Center+Vector3.up*.95f;
        Vector3 offset=-heading*(distance+(speed<-2?3:0))+Vector3.up*(height+(speed<-2?3:0));
        if(Physics.SphereCast(pivot,.36f,offset.normalized,out var hit,offset.magnitude,CityArena.Obstruct,QueryTriggerInteraction.Ignore))
            offset=offset.normalized*Mathf.Max(.45f,hit.distance-.2f);
        transform.position=pivot+offset+UnityEngine.Random.insideUnitSphere*shake;
        shake=Mathf.MoveTowards(shake,0,dt);
        transform.LookAt(pivot+heading*(speed<-2?-1:4));
        view.fieldOfView=Mathf.Lerp(view.fieldOfView,Fov(speed),dt*5);
    }
}
}
