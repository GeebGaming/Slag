using UnityEngine;
namespace Deadlock {
[System.Serializable]
public class VehicleRuntimeStats {
    public string name="Coupe";
    public float hp=120,mass=1450,accel=22,speed=42,reverse=14,brake=32,steering=112,grip=7,armor=.08f,boost=3,ram=1;
    public float damage=1,rate=1,reload=1,resist=0;
    public int ammo=0,barrels=1;
    public VehicleRuntimeStats Copy()=>(VehicleRuntimeStats)MemberwiseClone();
}
[CreateAssetMenu(menuName="Deadlock/Vehicle")]
public class VehicleDefinition:ScriptableObject {
    public VehicleRuntimeStats stats=new VehicleRuntimeStats();
    public int model;
    public GameObject visual;
}
}
