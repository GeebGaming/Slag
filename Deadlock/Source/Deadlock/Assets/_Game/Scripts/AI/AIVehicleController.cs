using UnityEngine;
namespace Deadlock {
public enum Tactic { Idle, Navigate, Pursue, Attack, Retreat, Collect, Recover }
public sealed partial class AIVehicleController {
    public readonly Car car;
    public Tactic mode;
    float next,stale,reverseUntil;
    public float interval=.15f;
    public AIVehicleController(Car driver){car=driver;}
    public static bool Recovery(float speed,float demand,float duration)=>speed<1.5f&&Mathf.Abs(demand)>.55f&&duration>1.1f;
    partial void Goal(ref Vector3 goal);
    partial void Drive(Vector3 goal);
    public void Step(){
        if(Time.time<next)return;
        next=Time.time+interval;
        if(car.Body.linearVelocity.magnitude<1.5f&&car.Cmd.throttle>.55f)stale+=interval;else stale=0;
        if(Recovery(car.Body.linearVelocity.magnitude,car.Cmd.throttle,stale)){reverseUntil=Time.time+.95f;stale=0;}
        if(Time.time<reverseUntil){
            mode=Tactic.Recover;car.Cmd=new VehicleInputState{throttle=-1,turn=car.Id%2==0?1:-1};return;
        }
        var goal=Vector3.zero;mode=Tactic.Navigate;car.Cmd=default;
        Goal(ref goal);Drive(goal);
    }
}
public sealed partial class Car {
    public AIVehicleController Brain;
    partial void Decide()=>Brain?.Step();
}
}
