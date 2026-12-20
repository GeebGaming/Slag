import * as THREE from 'three';

const keys=new Set(), touches=new Map(), buttons=new Set();
const mouse=new THREE.Vector2(),cast=new THREE.Raycaster(),sphere=new THREE.Sphere(),tmp=new THREE.Vector3();
let pointing=false,stick=null,touch=matchMedia('(pointer:coarse)').matches;
let jumps=0,oldButtons=[],pad=null,keyAction=()=>{};
export const mobile=()=>touch;
export function clear(){
    keys.clear();touches.clear();buttons.clear();pointing=false;stick=null;jumps=0;
    document.querySelectorAll('.down').forEach(el=>el.classList.remove('down'));
    const nub=document.getElementById('nub');if(nub)nub.style.transform='';
    const ret=document.getElementById('reticle');if(ret)ret.hidden=true;
}
function drag(e){
    if(!stick||stick.id!==e.pointerId)return;
    let x=(e.clientX-stick.x)/stick.r,y=(e.clientY-stick.y)/stick.r;
    const mag=Math.max(1,Math.hypot(x,y));x/=mag;y/=mag;
    stick.turn=Math.abs(x)<.12?0:x;stick.throttle=Math.abs(y)<.16?0:-y;
    const nub=document.getElementById('nub');if(nub)nub.style.transform='translate('+x*80+'%,'+y*80+'%)';
}
const dead=v=>Math.abs(v)>.15?(Math.abs(v)-.15)/.85*Math.sign(v):0;
export function pollPad(){
    let pads;
    try{pads=navigator.getGamepads?.()}catch{return}
    pad=pads&&Array.from(pads).find(p=>p?.mapping==='standard');
    if(!pad){oldButtons=[];return}
    const next=pad.buttons.map(b=>b.pressed);
    const pressed=i=>next[i]&&!oldButtons[i];
    handlePadButtons(pressed);
    oldButtons=next;
}
function handlePadButtons(pressed){
    if(pressed(9))keyAction('Escape');
    if(!document.body.classList.contains('play')){
        const list=[...document.querySelectorAll('#screen button:enabled')];
        let at=list.indexOf(document.activeElement);
        if(pressed(12)||pressed(14))list[(at<=0?list.length:at)-1]?.focus();
        if(pressed(13)||pressed(15))list[(at+1)%list.length]?.focus();
        if(pressed(0))keyAction('Enter');
        if(pressed(1))keyAction('Escape');
    }else{
        if(pressed(0))jumps++;
        if(pressed(3))keyAction('KeyC');
        if(pressed(8))keyAction('KeyT');
    }
}
export function setupInput({userAction,hotkey,change}){
    keyAction=k=>{userAction();hotkey(k)};
    const useTouch=t=>{if(touch!==t){touch=t;change()}};
    addEventListener('contextmenu',e=>e.preventDefault());
    addEventListener('keydown',e=>{
        if(e.ctrlKey||e.metaKey||e.altKey)return;
        if(e.target.type==='range'&&e.key.startsWith('Arrow'))return;
        if(['Space','ArrowUp','ArrowDown','ArrowLeft','ArrowRight','Enter'].includes(e.code))e.preventDefault();
        if(!e.repeat){
            if(e.code==='Space')jumps++;
            keyAction(e.code);
        }
        keys.add(e.code);
    });
    addEventListener('keyup',e=>keys.delete(e.code));
    const aimPoint=e=>{
        pointing=true;
        mouse.set(2*e.clientX/innerWidth-1,1-2*e.clientY/innerHeight);
        const ret=document.getElementById('reticle');
        if(ret){ret.style.left=e.clientX+'px';ret.style.top=e.clientY+'px';ret.hidden=touch}
    };
    addEventListener('pointerdown',e=>{
        userAction();
        if(e.pointerType!=='mouse')useTouch(true);
        else if(!touches.size)useTouch(false);
        const b=e.target.closest('[data-hold]');
        if(b){
            e.preventDefault();b.setPointerCapture(e.pointerId);
            const hold=b.dataset.hold;touches.set(e.pointerId,hold);b.classList.add('down');
            if(hold==='jump')jumps++;
            if(hold==='stick'){
                const r=b.getBoundingClientRect();
                stick={id:e.pointerId,x:r.x+r.width/2,y:r.y+r.height/2,r:r.width*.4,turn:0,throttle:0};drag(e);
            }
        }else if(e.pointerType==='mouse'&&e.target.id==='view'){
            buttons.add(e.button);aimPoint(e);
        }
    });
    addEventListener('pointermove',e=>{
        if(e.pointerType==='mouse'&&e.target.id==='view')aimPoint(e);
        if(stick)drag(e);
        // Slide from Jump to Boost for a two-thumb aerial while steering.
        if(touches.get(e.pointerId)==='jump'){
            const target=document.elementFromPoint(e.clientX,e.clientY)?.closest('[data-hold]');
            if(target?.dataset.hold==='boost'){
                touches.set(e.pointerId,'boost');
                document.querySelector('[data-hold="jump"]')?.classList.remove('down');
                target.classList.add('down');
            }
        }
    });
    function release(e){
        const hold=touches.get(e.pointerId);touches.delete(e.pointerId);
        if(hold&&![...touches.values()].includes(hold))document.querySelector('[data-hold="'+hold+'"]')?.classList.remove('down');
        if(e.pointerId===stick?.id){stick=null;const nub=document.getElementById('nub');if(nub)nub.style.transform=''}
        if(e.pointerType==='mouse')buttons.clear();
    }
    addEventListener('pointerup',release);addEventListener('pointercancel',release);
    addEventListener('mouseup',e=>buttons.delete(e.button));
    addEventListener('mousedown',e=>{if(e.target.id==='view')buttons.add(e.button)});
    addEventListener('lostpointercapture',e=>{if(touches.has(e.pointerId))release(e)});
}
function aimAt(cam,p,battle){
    cast.setFromCamera(mouse,cam);
    const {origin,direction}=cast.ray;
    let distance=direction.y<-.001?(1.25-origin.y)/direction.y:130;
    distance=distance<1?125:Math.min(distance,150);
    let aimTarget=null;
    // A target at altitude cannot be selected by projecting onto the street.
    for(const c of battle.cars){
        if(c.team===p.team||c.hp<=0||!battle.visible(p,c))continue;
        sphere.center.set(c.x,c.y+1.18,c.z);sphere.radius=2.08;
        if(cast.ray.intersectSphere(sphere,tmp)){
            const d=tmp.distanceTo(origin);
            if(d<distance){distance=d;aimTarget=c.id}
        }
    }
    // Use the same solids as the weapon ray when a player points to a tank,
    // a fuel drum or a supply crate above the road plane.
    const prop=battle.props?.trace(origin.x,origin.y,origin.z,direction.x,direction.y,direction.z,distance);
    const aimDepot=prop?.prop.kind==='depot'?prop.prop:null;
    if(prop){
        aimTarget=null;cast.ray.at(prop.d,tmp);
    }else if(aimTarget!=null){
        const c=battle.cars[aimTarget];tmp.set(c.x,c.y+1.18,c.z);
    }else cast.ray.at(distance,tmp);
    return {aim:Math.atan2(tmp.x-p.x,p.z-tmp.z),
        aimPitch:Math.atan2(tmp.y-p.y-2,Math.hypot(tmp.x-p.x,tmp.z-p.z)),aimTarget,aimDepot};
}
export function input(cam,p,profile,battle){
    const down=k=>keys.has(k),active=new Set(touches.values()),pressed=k=>active.has(k);
    const analog=k=>pad?.buttons[k]?.value||0,hit=k=>analog(k)>.45;
    const drive=+(down('KeyW')||down('ArrowUp')||pressed('gas'))-+(down('KeyS')||down('ArrowDown')||pressed('rev'));
    const steer=+(down('KeyD')||down('ArrowRight'))-+(down('KeyA')||down('ArrowLeft'));
    const roll=+(down('KeyE')||pressed('cw')||hit(5))-+(down('KeyQ')||pressed('ccw')||hit(4));
    const aim=pointing&&!touch&&!down('KeyF')&&!hit(2)?aimAt(cam,p,battle):{aim:null,aimTarget:null};
    const jumpPressed=jumps>0;
    if(jumpPressed)jumps--;
    return {
        turn:Math.max(-1,Math.min(1,(steer||stick?.turn||dead(pad?.axes[0]||0))*profile.steering)),
        throttle:drive||stick?.throttle||analog(7)-analog(6),pitch:-drive||-(stick?.throttle||0)||dead(pad?.axes[1]||0),roll,
        jump:down('Space')||pressed('jump')||hit(0),jumpPressed,
        drift:down('KeyX')||pressed('drift')||hit(10),boost:down('ShiftLeft')||down('ShiftRight')||pressed('boost')||hit(1),
        fire:buttons.has(0)||pressed('fire')||down('KeyF')||hit(2),alt:buttons.has(2)||pressed('alt')||down('KeyR')||hit(11),
        ...aim,assist:profile.assist||touch,lookBack:down('KeyV')||pressed('rear')||hit(13)
    };
}
