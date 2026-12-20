using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using TMPro;
using System;
namespace Deadlock {
public class Deck {
    public static Color Ink=Hex(0x0B121E),Paper=Hex(0xF5F1E6),Fire=Hex(0xFF6630),Panel=Hex(0x1B2A3F),Dim=Hex(0xAFC0D1),Mint=Hex(0x60DFBB);
    public static Color Hex(int n)=>new Color32((byte)(n>>16),(byte)(n>>8),(byte)n,255);
    public RectTransform root,screen;
    public Canvas canvas;
    Rect safe;
    public Deck(){
        var go=new GameObject("Interface",typeof(Canvas),typeof(GraphicRaycaster));
        canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        if(!EventSystem.current)new GameObject("UI input",typeof(EventSystem),typeof(InputSystemUIInputModule));
        root=Rect(go.transform,"Safe area",0,0,1200,675);
        screen=Rect(root,"Screen",0,0,1200,675);
        Resize();
    }
    int width,height;
    public void Resize(){
        if(safe==Screen.safeArea&&width==Screen.width&&height==Screen.height)return;
        safe=Screen.safeArea;width=Screen.width;height=Screen.height;
        canvas.scaleFactor=Mathf.Max(.1f,Mathf.Min(safe.width/1200,safe.height/675));
        root.anchoredPosition=(safe.center-new Vector2(width,height)*.5f)/canvas.scaleFactor;
    }
    public static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h){
        var t=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
        t.SetParent(parent,false);t.sizeDelta=new Vector2(w,h);t.anchoredPosition=new Vector2(x,y);return t;
    }
    public void Clear(){
        screen.gameObject.SetActive(false);UnityEngine.Object.Destroy(screen.gameObject);
        screen=Rect(root,"Screen",0,0,1200,675);
    }
    public Image Box(float x,float y,float w,float h,Color color){
        var image=Rect(screen,"Panel",x,y,w,h).gameObject.AddComponent<Image>();
        image.color=color;image.raycastTarget=false;return image;
    }
    public TMP_Text Text(string message,float x,float y,float w,float h,int size,Color color,bool left=false){
        var t=Rect(screen,"Label",x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
        t.fontSize=size;t.enableAutoSizing=true;t.fontSizeMax=size;t.fontSizeMin=Math.Min(14,size);
        t.fontStyle=FontStyles.Bold;t.text=message;t.color=color;t.raycastTarget=false;
        t.alignment=left?TextAlignmentOptions.MidlineLeft:TextAlignmentOptions.Center;
        return t;
    }
    public Button Button(string caption,float x,float y,float w,float h,Action callback,bool accent=false,bool enabled=true){
        var img=Box(x,y,w,h,accent?Fire:Panel);img.raycastTarget=true;
        var btn=img.gameObject.AddComponent<Button>();btn.targetGraphic=img;btn.interactable=enabled;
        btn.navigation=new Navigation{mode=Navigation.Mode.None};
        btn.onClick.AddListener(()=>{if(btn&&btn.isActiveAndEnabled)callback();});
        Text(caption,x,y,w-18,h-6,23,enabled?(accent?Ink:Paper):Dim);
        return btn;
    }
    public void Title(string title,string tag){
        Box(0,0,5000,5000,new Color(.025f,.051f,.09f,.94f));
        Box(-553,259,12,72,Fire);
        Text(tag,-38,288,985,29,18,Fire,true);
        Text(title,-38,243,985,66,47,Paper,true);
        Box(0,197,1120,2,Panel);
    }
}
}
