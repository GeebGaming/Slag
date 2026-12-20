using UnityEngine;
namespace Deadlock {
[CreateAssetMenu(menuName="Deadlock/City")]
public class CityArenaConfig:ScriptableObject {
    public int seed=312;
    [Range(42,90)] public float blockPitch=56;
    [Range(14,28)] public float roadWidth=20;
    public CityPlan Create()=>new CityPlan(seed,blockPitch,roadWidth);
}
}
