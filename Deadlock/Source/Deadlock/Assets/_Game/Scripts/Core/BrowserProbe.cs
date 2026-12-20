using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using TMPro;

namespace Deadlock {
public class BrowserProbe : MonoBehaviour {
    public static int NextColor(int n) => (n+1)%3;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Launch(){
        if(SceneManager.GetActiveScene().name=="BrowserProbe")
            new GameObject("Web interaction probe").AddComponent<BrowserProbe>();
    }
    int taps;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
    int frames;
    float elapsed;
#endif
    TMP_Text label;
    readonly Color[] shades = {new Color(1,.23f,.04f),Color.cyan,Color.yellow};
    void Start(){
        var camera=Camera.main;
        camera.transform.position=new Vector3(0,4,-8);
        camera.transform.LookAt(Vector3.zero);
        var paint=Resources.Load<Material>("Paint");
        GameObject.CreatePrimitive(PrimitiveType.Plane).GetComponent<Renderer>().sharedMaterial=paint;
        for(int i=-1;i<2;i++){
            var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.position=new Vector3(i*2,1,0);
            cube.transform.localScale=new Vector3(1,2,1);
            cube.GetComponent<Renderer>().sharedMaterial=paint;
            cube.GetComponent<Renderer>().material.color=shades[i+1];
        }
        new GameObject("Events",typeof(EventSystem),typeof(InputSystemUIInputModule));
        var root=new GameObject("Web check",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        root.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
        var scale=root.GetComponent<CanvasScaler>();
        scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scale.referenceResolution=new Vector2(960,540); scale.matchWidthOrHeight=.5f;
        var button=new GameObject("Test",typeof(Image),typeof(Button));
        var t=(RectTransform)button.transform;t.SetParent(root.transform,false);
        t.anchorMin=t.anchorMax=new Vector2(.5f,.2f);t.sizeDelta=new Vector2(360,70);
        var image=button.GetComponent<Image>();image.color=shades[0];
        label=new GameObject("Status",typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        label.rectTransform.SetParent(t,false);
        label.rectTransform.sizeDelta=t.sizeDelta;label.alignment=TextAlignmentOptions.Center;
        label.fontSize=22;label.color=Color.black;label.text="TAP OR CLICK";
        button.GetComponent<Button>().onClick.AddListener(()=>{
            taps++;image.color=shades[NextColor(taps-1)];label.text="INPUT "+taps;
        });
    }
#if DEVELOPMENT_BUILD || UNITY_EDITOR
    void Update(){
        elapsed+=Time.unscaledDeltaTime;frames++;
        if(elapsed>=.5f){label.text=(taps==0?"TAP OR CLICK":"INPUT "+taps)+"   /   "+Mathf.RoundToInt(frames/elapsed)+" FPS";elapsed=0;frames=0;}
    }
#endif
}
}
