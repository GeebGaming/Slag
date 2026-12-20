using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

namespace Deadlock {
public class DrivePad:MonoBehaviour,IPointerDownHandler,IPointerUpHandler,IDragHandler {
    int? owner;
    public Vector2 Value{get;private set;}
    public bool Held=>owner.HasValue;
    public bool stick;
    public static Vector2 Scale(Vector2 delta,float sensitivity)=>Vector2.ClampMagnitude(delta*sensitivity,1);
    public void OnPointerDown(PointerEventData e){if(Held)return;owner=e.pointerId;OnDrag(e);GetComponent<Image>().color=new Color(1,.42f,.15f,.92f);}
    public void OnDrag(PointerEventData e){
        if(owner!=e.pointerId||!stick)return;
        var t=(RectTransform)transform;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(t,e.position,e.pressEventCamera,out var p);
        Value=Scale(p,2/t.rect.width);
        t.GetChild(0).localPosition=(Vector3)Value*t.rect.width*.27f;
    }
    public void OnPointerUp(PointerEventData e){if(owner==e.pointerId)Clear();}
    public void Clear(){
        if(!Held)return;
        owner=null;Value=Vector2.zero;
        if(stick)transform.GetChild(0).localPosition=Vector3.zero;
        GetComponent<Image>().color=new Color(.07f,.13f,.2f,.79f);
    }
    void OnDisable()=>Clear();
}
public partial class PlayerVehicleInput {
    public RectTransform pads;
    readonly DrivePad[] buttons=new DrivePad[7];
    public void Mount(Transform parent){
        pads=new GameObject("Touch controls",typeof(RectTransform)).GetComponent<RectTransform>();
        pads.SetParent(parent,false);pads.anchorMin=Vector2.zero;pads.anchorMax=Vector2.one;pads.sizeDelta=Vector2.zero;
        void Pad(int index,string caption,float x,float y,float size){
            var obj=new GameObject(caption,typeof(Image),typeof(DrivePad));
            var t=(RectTransform)obj.transform;t.SetParent(pads,false);
            t.anchorMin=t.anchorMax=new Vector2(x<0?1:0,0);t.anchoredPosition=new Vector2(x,y);t.sizeDelta=Vector2.one*size;
            obj.GetComponent<Image>().color=new Color(.07f,.13f,.2f,.79f);
            var label=new GameObject("Label",typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            label.rectTransform.SetParent(t,false);label.rectTransform.sizeDelta=t.sizeDelta;
            label.text=caption;label.fontSize=19;label.fontStyle=FontStyles.Bold;label.alignment=TextAlignmentOptions.Center;
            label.raycastTarget=false;buttons[index]=obj.GetComponent<DrivePad>();buttons[index].stick=index==0;
        }
        Pad(0,"STEER",113,110,184);Pad(1,"GAS",-58,64,92);Pad(2,"REV",-166,61,94);
        Pad(3,"FIRE",-64,177,112);Pad(4,"ALT",-177,171,94);Pad(5,"BOOST",-275,61,94);Pad(6,"DRIFT",267,61,94);
        pads.gameObject.SetActive(mobile);
    }
    partial void ClearTouches(){foreach(var pad in buttons)if(pad)pad.Clear();}
    partial void TouchInput(ref VehicleInputState state){
        if(!pads)return;
        var v=DrivePad.Scale(buttons[0].Value,sensitivity);
        if(buttons[0].Held){state.turn=v.x;state.throttle=Mathf.Abs(v.y)<.2f?0:v.y;}
        if(buttons[1].Held||buttons[2].Held)state.throttle=Axis(buttons[1].Held,buttons[2].Held);
        state.fire|=buttons[3].Held;state.alt|=buttons[4].Held;state.boost|=buttons[5].Held;state.brake|=buttons[6].Held;
    }
}
}
