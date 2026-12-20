using UnityEngine;

namespace Deadlock {
public sealed partial class GameManager {
    float period;
    int samples,slowPeriods;
    public static int QualityAfter(int quality,int periodsSlow)=>periodsSlow>=3?0:quality;
    void Performance(){
        if(!Flow.Live){samples=0;period=0;slowPeriods=0;return;}
        samples++;period+=Time.unscaledDeltaTime;
        if(period<3)return;
        float fps=samples/period;
        slowPeriods=fps<28?slowPeriods+1:0;
        if(QualityAfter(profile.quality,slowPeriods)<QualitySettings.GetQualityLevel()){
            QualitySettings.SetQualityLevel(0,true);
            if(particles){var main=particles.main;main.maxParticles=Cap(0);}
        }
#if DEVELOPMENT_BUILD
        Debug.Log($"Deadlock | {fps:0.0} FPS | {Cars.Count} cars | {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()/1048576L} MB allocated");
#endif
        samples=0;period=0;
    }
}
}
