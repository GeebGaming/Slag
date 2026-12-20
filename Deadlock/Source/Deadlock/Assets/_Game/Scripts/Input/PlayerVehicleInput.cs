using UnityEngine;
using UnityEngine.InputSystem;
namespace Deadlock {
public partial class PlayerVehicleInput:MonoBehaviour {
    public Car driver;
    public Camera view;
    InputActionMap map;
    InputAction steer,gas,reverse,fire,alt,drift,boost,aim;
    bool focus=true;
    public bool mobile;
    public float sensitivity=1;
    void Awake(){
        map=InputActionAsset.FromJson(Resources.Load<TextAsset>("Driving").text).FindActionMap("Drive",true);
        steer=map["Steer"];gas=map["Gas"];reverse=map["Reverse"];fire=map["Fire"];alt=map["Alt"];
        drift=map["Drift"];boost=map["Boost"];aim=map["Aim"];
        mobile=Application.isMobilePlatform||Touchscreen.current!=null&&Mouse.current==null;
    }
    void OnEnable()=>map.Enable();
    void OnDisable(){map.Disable();ResetInput();}
    void OnDestroy(){if(map.asset)Destroy(map.asset);}
    public static float Axis(bool positive,bool negative)=>(positive?1:0)-(negative?1:0);
    void OnApplicationFocus(bool value){focus=value;if(!value)ResetInput();}
    partial void ClearTouches();
    partial void TouchInput(ref VehicleInputState state);
    public void ResetInput(){if(driver)driver.Cmd=default;ClearTouches();}
    void Update(){
        if(!focus||!driver||!driver.Active||!driver.Game.Flow.Live){ResetInput();return;}
        if(!mobile&&Touchscreen.current?.primaryTouch.press.wasPressedThisFrame==true){mobile=true;if(pads)pads.gameObject.SetActive(true);}
        var cmd=new VehicleInputState{turn=steer.ReadValue<float>(),throttle=Axis(gas.IsPressed(),reverse.IsPressed()),
            brake=drift.IsPressed(),fire=!mobile&&fire.IsPressed(),alt=!mobile&&alt.IsPressed(),boost=boost.IsPressed()};
        if(!mobile&&UnityEngine.EventSystems.EventSystem.current&&UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
            cmd.fire=cmd.alt=false;
        if(mobile)TouchInput(ref cmd);
        else if(view&&Mouse.current!=null){
            cmd.manualAim=true;var ray=view.ScreenPointToRay(aim.ReadValue<Vector2>());
            
            cmd.target=ray.GetPoint(140);
            if(driver.FirstHit(ray.origin,ray.direction,180,out var hit))
                cmd.target=hit.rigidbody?hit.rigidbody.worldCenterOfMass+Vector3.up*.75f:hit.point;
        }
        driver.Cmd=cmd;
    }
}
}
