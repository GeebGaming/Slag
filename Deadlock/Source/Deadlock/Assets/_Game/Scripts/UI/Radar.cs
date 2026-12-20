using UnityEngine;
using UnityEngine.UI;
using TMPro;
namespace Deadlock {
public sealed partial class GameManager {
    readonly Image[] positions=new Image[8],supplies=new Image[36];
    readonly TMP_Text[] targets=new TMP_Text[8];
    Image arrow;float flash;Vector3 damageFrom;
    public static Vector2 Project(Vector3 v,float edge)=>new Vector2(v.x,v.z)*(83/edge);
    static readonly Vector2 origin=new Vector2(-495,142);
    partial void Minimap(){
        ui.Box(origin.x,origin.y,181,181,new Color(.035f,.07f,.125f,.88f));
        float edge=City.Plan.edge;
        foreach(var b in City.Plan.blocks){
            Vector2 p=origin+Project(b.center,edge),s=Project(b.size,edge);ui.Box(p.x,p.y,s.x,s.y,Deck.Hex(0x4B5664));
        }
        foreach(var c in Cars){
            positions[c.Id]=ui.Box(0,0,10,c==Player?17:10,c==Player?Deck.Paper:c.Team==Player.Team?Deck.Mint:Deck.Fire);
            targets[c.Id]=ui.Text("",0,0,147,31,20,c.Team==Player.Team?Deck.Mint:Deck.Fire);
        }
        for(int i=0;i<supplies.Length;i++)supplies[i]=ui.Box(0,0,6,6,Deck.Paper);
        arrow=ui.Box(0,0,105,10,Deck.Fire);
        arrow.enabled=false;
    }
    partial void MapTick(){
        float edge=City.Plan.edge;
        foreach(var c in Cars){
            Image dot=positions[c.Id];
            dot.enabled=c.Active;
            dot.rectTransform.anchoredPosition=origin+Project(c.Position,edge);
            dot.rectTransform.localEulerAngles=Vector3.back*c.transform.eulerAngles.y;
            var label=targets[c.Id];label.text="";
            if(c==CameraRig.target||!c.Active)continue;
            Vector3 p=Camera.main.WorldToScreenPoint(c.Position+Vector3.up*3.2f);
            if(p.z<=0||p.z>100||!CityArena.Visible(Camera.main.transform.position,c.Center))continue;
            Vector2 where=((Vector2)p-Screen.safeArea.center)/ui.canvas.scaleFactor;
            if(Mathf.Abs(where.x)>548||where.y>225||where.y< -195)continue;
            label.rectTransform.anchoredPosition=where;
            label.text=(Player.Lock==c?"[ ":"")+(c.Team==Player.Team?"ALLY ":"")+Mathf.CeilToInt(c.Health.Current)+" HP"+(Player.Lock==c?" ]":"");
        }
        for(int i=0;i<supplies.Length;i++){
            var obj=supplies[i];var d=drops[i];obj.enabled=d!=null&&d.obj&&d.obj.activeSelf;
            if(obj.enabled){obj.rectTransform.anchoredPosition=origin+Project(d.location,edge);obj.color=Deck.Hex(Colors[(int)d.type]);}
        }
        arrow.enabled=Time.time<flash;
        if(arrow.enabled){
            var v=Player.transform.InverseTransformDirection(damageFrom-Player.Center);
            arrow.rectTransform.anchoredPosition=new Vector2(v.x,v.z).normalized*145;
            arrow.rectTransform.localEulerAngles=Vector3.back*Mathf.Atan2(v.x,v.z)*Mathf.Rad2Deg;
        }
    }
    partial void BindCar(Car c){
        if(c==Player)c.Health.Damaged+=(h,n)=>{flash=Time.time+.48f;damageFrom=h.origin;};
        CarEffects(c);
    }
    partial void CarEffects(Car c);
}
}
