import * as THREE from 'three';
import {buildCity} from './city.js';
import {blocks} from './data.js';
import {addArena} from './arenaArt.js';
import {makeCar,updateCar,disposeCar,FX} from './models.js';
import {makeCar as display} from './progression.js';
import {get} from './interface.js';

const {PI,sin,cos,hypot,atan2,abs,min,max}=Math;
const clamp=(x,l,h)=>max(l,min(x,h));
const ease=(a,b,rate,dt)=>b+(a-b)*Math.exp(-dt*rate);
const delta=a=>atan2(sin(a),cos(a));
const dist=(a,b)=>hypot(a.x-b.x,(a.y||0)-(b.y||0),a.z-b.z);
const v=new THREE.Vector3();
const DEG=PI/180;
// Heights account for the SUV light bar and the Hauler's forward cab.
const hoodHeights=[2.09,2.09,2.18,2.24,2.65];

// Conservative, axis-aligned clearance volumes. The curved banks and launch
// ramps use thin slices so a rising camera can also see over their lips.
function occluders({blocks,ramps,edge,bank}){
    const shapes=[];
    const box=(x,z,w,d,y,margin=0)=>shapes.push({
        left:x-w/2-margin,right:x+w/2+margin,near:z-d/2-margin,far:z+d/2+margin,top:y+.23
    });
    for(const b of blocks)box(b.x,b.z,b.w,b.d,b.h,b.style===4?.3:.86);
    for(const r of ramps){
        const sx=sin(r.a),sz=-cos(r.a);
        const n=Math.ceil(r.d/.85),step=r.d/n;
        for(let i=0;i<n;i++){
            const f=(i+.5)*step-r.d*.5;
            box(r.x+sx*f,r.z+sz*f,abs(sx)*step+abs(sz)*r.w,abs(sz)*step+abs(sx)*r.w,r.h*((i+1)/n)**2);
        }
    }
    for(const sign of [-1,1]){
        for(let i=0;i<14;i++){
            const t=(i+1)/14, step=bank/14;
            const y=bank*(1-Math.sqrt(1-t*t));
            const pos=sign*(edge-bank+bank*t-step*.5);
            box(pos,0,step,edge*2,y,.11);
            box(0,pos,edge*2,step,y,.11);
        }
        box(sign*(edge+1),0,2,edge*2,100,.48);
        box(0,sign*(edge+1),edge*2,2,100,.48);
    }
    return shapes;
}

// Sweep from the car towards the camera. If a wall leaves insufficient room
// to shorten the boom, pivot up just enough to clear it without hiding the car.
function clearance(shapes,x,y,z,dx,dz,length,pitch){
    const ix=1/(dx||1e-9),iz=1/(dz||1e-9), horizon=length*cos(pitch);
    let lift=pitch, span=length;
    for(const s of shapes){
        if(s.prop?.hp<=0)continue;
        if(abs(x-clamp(x,s.left,s.right))>length||abs(z-clamp(z,s.near,s.far))>length)continue;
        const xa=(s.left-x)*ix,xb=(s.right-x)*ix,za=(s.near-z)*iz,zb=(s.far-z)*iz;
        const entry=max(0,min(xa,xb),min(za,zb)),exit=min(length,max(xa,xb),max(za,zb));
        if(entry>exit)continue;
        const h=s.top-y;
        // Surface below the pivot matters at the far edge on a descending boom.
        const slope=atan2(h,h>0?entry:exit);
        if(slope<=pitch)continue;
        // Leave room for the near plane even when the boom ends exactly
        // against the narrow rear face of a launch ramp.
        lift=max(lift,min(Math.acos(max(0,entry-.14)/length),slope));
        if(entry<horizon&&h>=0){
            const relief=clamp((slope-pitch)/.35,0,1);
            span=min(span,length+(max(0,entry-.2)/cos(pitch)-length)*relief);
        }
    }
    return {angle:lift,range:span};
}

function radar(battle,p,heading,target,depots){
    const ctx=get('radar').getContext('2d');
    const {blocks,ramps,pads,edge}=battle.arena;
    const radius=clamp(edge*1.08,78,145), scale=180/radius, unit=1/scale;
    ctx.setTransform(1,0,0,1,180,180);
    ctx.fillStyle='#101720';ctx.fillRect(-180,-180,360,360);
    ctx.save();ctx.rotate(-heading);ctx.scale(scale,scale);ctx.translate(-p.x,-p.z);
    ctx.fillStyle='#303940';ctx.fillRect(-edge,-edge,2*edge,2*edge);
    ctx.strokeStyle='#f97026';ctx.lineWidth=3*unit;ctx.strokeRect(-edge,-edge,2*edge,2*edge);
    for(const b of blocks){
        ctx.fillStyle=b.style===4?'#191d23':'#0d151a';
        ctx.fillRect(b.x-b.w/2,b.z-b.d/2,b.w,b.d);
    }
    for(const r of ramps){
        ctx.save();ctx.translate(r.x,r.z);ctx.rotate(r.a);
        ctx.fillStyle='#76562d';ctx.fillRect(-r.w/2,-r.d/2,r.w,r.d);
        ctx.strokeStyle='#ffc065';ctx.lineWidth=2.4*unit;
        ctx.beginPath();ctx.moveTo(-r.w*.34,r.d*.12);ctx.lineTo(0,-r.d*.18);ctx.lineTo(r.w*.34,r.d*.12);ctx.stroke();
        ctx.restore();
    }
    ctx.strokeStyle='#6ae9ff';ctx.lineWidth=2*unit;
    for(const pad of pads){ctx.beginPath();ctx.arc(pad.x,pad.z,4*unit,0,2*PI);ctx.stroke()}
    const markers={repair:'#46f6a1',boost:'#64beff',ammo:'#ff8545',scrap:'#ffe24e'};
    for(const o of battle.pickups){ctx.fillStyle=markers[o.type];ctx.fillRect(o.x-3*unit,o.z-3*unit,6*unit,6*unit)}
    for(const o of depots){
        const r=min(1,.9*radius/hypot(p.x-o.x,p.z-o.z));
        ctx.save();ctx.translate(p.x+(o.x-p.x)*r,p.z+(o.z-p.z)*r);
        ctx.rotate(heading+PI/4);
        ctx.fillStyle='#ffb435';ctx.fillRect(-8*unit,-8*unit,16*unit,16*unit);
        ctx.strokeStyle='#fff3c4';ctx.lineWidth=2*unit;ctx.strokeRect(-8*unit,-8*unit,16*unit,16*unit);
        ctx.restore();
    }
    for(const c of battle.cars)if(c!==p&&c.hp>0){
        const r=min(1,.9*radius/hypot(p.x-c.x,p.z-c.z)),x=p.x+(c.x-p.x)*r,z=p.z+(c.z-p.z)*r;
        ctx.fillStyle=c.team===p.team?'#5cebd3':'#ff4538';
        ctx.beginPath();ctx.arc(x,z,(c.boss?13:8)*unit,0,2*PI);ctx.fill();
        ctx.strokeStyle='#ffead4';ctx.lineWidth=1.7*unit;ctx.stroke();
        if(c===target){ctx.beginPath();ctx.arc(x,z,17*unit,0,2*PI);ctx.stroke()}
    }
    ctx.restore();
    ctx.rotate(p.a-heading);
    ctx.fillStyle='#fffaea';ctx.beginPath();ctx.moveTo(0,-19);ctx.lineTo(13,13);ctx.lineTo(0,8);ctx.lineTo(-13,13);ctx.fill();
}

// Chassis roll is deliberately absent from the camera basis. During flips the
// forward view follows momentum, and pitch tracks the flight path gradually.
export class CameraRig{
    constructor(profile,arena){
        this.profile=profile;
        this.shapes=occluders(arena);
        this.permanent=this.shapes.length;
        this.reset();
    }
    setProps(props){
        this.props=props;
        this.shapes.length=this.permanent;
        for(const prop of props?.items||[]){
            const {x,z,w,d,h}=prop;
            this.shapes.push({prop,left:x-w-.12,right:x+w+.12,near:z-d-.12,far:z+d+.12,top:h+.2});
        }
    }
    reset(){
        this.car=null;this.target=null;this.keep=0;this.shake=0;
        this.mode=null;this.back=false;
    }
    chooseTarget(c,b,dt){
        if(!b)return null;
        if(c.lockDepot?.hp>0&&b.visible(c,c.lockDepot)){
            this.keep=.28;return c.lockDepot;
        }
        let best=null,cost=Infinity;
        for(const enemy of b.cars){
            if(enemy.hp<=0||enemy.team===c.team||!b.visible(c,enemy))continue;
            if(c.lock===enemy.id){best=enemy;break}
            const weighted=dist(c,enemy)*(enemy===this.target ? .72 : 1);
            if(weighted<cost){cost=weighted;best=enemy}
        }
        if(best)this.keep=.28;
        else if(this.target?.hp>0&&(this.keep-=dt)>0)return this.target;
        return best;
    }
    orbit(cam,c,cut,full,minRange,base,dt){
        const pivot=(c.y||0)+1.2;
        const desired=this.yaw,prev=this.heading;
        let heading=desired,tilt,length,cost=Infinity;
        let limit=full,raise=base;
        // A straight camera boom changes length abruptly when sliding past
        // the corner of a building. Search a small arc to keep the previous
        // camera position in sight as we ease around that corner.
        const sample=a=>{
            const dx=-sin(a),dz=cos(a);
            const clear=clearance(this.shapes,c.x,pivot,c.z,dx,dz,full,base);
            const range=clamp(clear.range,minRange,limit);
            const len=cut?range:min(range,ease(this.length,range,4.4,dt));
            const safe=len===full?clear:clearance(this.shapes,c.x,pivot,c.z,dx,dz,len,base);
            const floor=max(raise,safe.angle,Math.asin(clamp((1.25-pivot)/len,-1,1)));
            const angle=cut?floor:max(floor,ease(this.tilt,floor,6.8,dt));
            const d=len*cos(angle),p=cam.position;
            const motion=(c.x+dx*d-p.x)**2+(c.z+dz*d-p.z)**2+(pivot+len*sin(angle)-p.y)**2;
            // At a near-vertical angle a tiny movement can still spin the
            // horizon. Include yaw in the cost to maintain a stable heading.
            const rotation=cut?0:(a-prev)**2*19;
            const score=motion+rotation+((a-desired)*max(d,4))**2*.14;
            if(score<cost){cost=score;heading=a;tilt=angle;length=len}
        };
        sample(desired);
        if(!cut&&(cost>(95*dt)**2||abs(desired-prev)>8*dt)){
            limit=min(full,max(length,this.length-46*dt));
            raise=min(tilt,this.tilt+4*dt);
            const start=clamp(prev,desired-1.65,desired+1.65);
            sample(start);
            for(let i=1;i<=5;i++)sample(start+(desired-start)*i/6);
            for(const a of [.065,.16,.32]){sample(start-a);sample(start+a)}
        }
        this.heading=heading;this.length=length;this.tilt=tilt;
        const d=length*cos(tilt);
        cam.position.set(c.x-sin(heading)*d,pivot+length*sin(tilt),c.z+cos(heading)*d);
    }
    follow(cam,c,app,dt){
        if(this.props!==app.props)this.setProps(app.props);
        const p=this.profile, aspect=cam.aspect;
        const mode=app.cameraMode||'chase',back=!!app.lookBack, hood=mode==='hood'&&!back;
        const reset=c!==this.car||hypot(c.x-this.x,c.z-this.z,(c.y||0)-this.y)>20;
        const cut=reset||back!==this.back||hood!==(this.mode==='hood'&&!this.back);
        const handling=clamp(p.camera??1,.5,1.6);
        const y=c.y||0,vy=c.vy||0,speed=hypot(c.vx,c.vz);
        const flying=c.grounded===false||c.onWall;
        const rush=clamp((speed-8)/46,0,1), kick=c.boosting?1:0;
        const fov=clamp(p.fov??69,55,95)+rush*4+kick*4+(aspect<1?9:0);
        cam.fov=cut?fov:ease(cam.fov,fov,5,dt);
        const half=Math.tan(cam.fov*DEG/2);
        if(reset){this.target=null;this.shake=0}
        this.target=mode==='target'&&!back?this.chooseTarget(c,app.battle,dt):null;
        let bearing=c.a, pitch=0;
        if(this.target){
            const t=this.target,range=hypot(t.x-c.x,t.z-c.z);
            bearing=range<3&&this.car===c?this.heading:atan2(t.x-c.x,c.z-t.z);
            pitch=atan2((t.y||0)-y,range+3);
        }else{
            // Drift keeps the road ahead in sight without locking the view to
            // the velocity when braking, reversing, or pivoting at low speed.
            const travel=atan2(c.vx,-c.vz),slip=delta(travel-c.a);
            if(!hood&&!back&&speed>1){
                const blend=clamp((speed-2)/12,0,1);
                if(flying)bearing+=slip*.83*blend;
                else if(c.speed>0)bearing+=clamp(slip,-1.13,1.13)*blend*(c.drifting?.54:.22);
            }
            pitch=atan2(vy,max(speed,14))*(flying?.57:.46);
            // Tilt toward the landing zone near the apex of a jump.
            if(flying)pitch-=clamp((y-(c.surfaceY||0)-4)*.012,0,.23);
            if(back){bearing=c.a+PI;pitch=0}
        }
        this.x=c.x;this.y=y;this.z=c.z;this.car=c;this.back=back;this.mode=mode;
        if(cut)this.yaw=bearing;
        else{
            const diff=delta(bearing-this.yaw);
            const yawRate=(hood?24:this.target?8.5:flying?7:12)*handling;
            this.yaw+=clamp(diff*(1-Math.exp(-yawRate*dt)),-6.2*dt,6.2*dt);
        }
        const targetPitch=clamp(pitch,-.76,.83);
        this.pitch=cut?targetPitch:ease(this.pitch,targetPitch,7.8*handling,dt);
        if(hood){
            this.heading=this.yaw;
            const dx=sin(this.heading),dz=-cos(this.heading);
            const eye=y+(hoodHeights[c.model]??2.09)+clamp((half-.69)*.9,0,.47);
            this.hideHood=flying||c.surfaceNormal?.y<.85||
                clearance(this.shapes,c.x,eye,c.z,dx,dz,.64,0).range<.64;
            const nose=this.hideHood?0:.36;
            cam.position.set(c.x+dx*nose,eye,c.z+dz*nose);
            cam.rotation.set(this.pitch-.105,-this.heading,0,'YXZ');
        }else{
            const elevation=clamp(p.height??4.7,2,8)-1.2;
            const distance=clamp(p.distance??9.5,6,15);
            const extra=1.55*rush+(flying?1.22:0)+(c.speed<-2?.65:0);
            const minRange=max(5.7,3.05/(half*min(aspect,1))+1.2);
            const full=max(minRange,hypot(distance+extra,elevation));
            const base=min(1.27,atan2(elevation,distance+extra*.7)-this.pitch);
            this.orbit(cam,c,cut,full,minRange,base,dt);
            // Set yaw directly, even when the boom approaches vertical.
            const offset=Math.atan(half*(this.target?.27:.255));
            cam.rotation.set(offset-this.tilt,-this.heading,0,'YXZ');
        }
        if(this.shake>0&&p.shake!==false){
            cam.rotation.x+=sin(this.shake*350)*this.shake*.072;
            cam.rotation.y+=cos(this.shake*240)*this.shake*.05;
        }
        this.shake=max(0,this.shake-1.1*dt);
        cam.updateProjectionMatrix();cam.updateMatrixWorld();
    }
}

function disposeScene(scene){
    const materials=new Set(),textures=new Set(),geometry=new Set();
    scene.traverse(o=>{
        if(o.geometry)geometry.add(o.geometry);
        if(o.material)for(const m of [].concat(o.material))materials.add(m);
        if(o.isInstancedMesh)o.dispose();
    });
    for(const m of materials){
        for(const t of Object.values(m))if(t?.isTexture)textures.add(t);
        m.dispose();
    }
    for(const t of textures)t.dispose();
    for(const g of geometry)g.dispose();
    scene.clear();
}

export class World{
    constructor(profile){
        this.profile=profile;
        const canvas=get('view'),gl=canvas.getContext('webgl2',{antialias:true,alpha:false,powerPreference:'high-performance'});
        if(!gl)throw Error('WebGL 2 is unavailable. Enable graphics acceleration and restart the game.');
        this.renderer=new THREE.WebGLRenderer({canvas,context:gl,antialias:true,alpha:false});
        this.cam=new THREE.PerspectiveCamera(55,1,.1,800);
        this.groups=[];this.time=0;this.res=1;this.radarTime=0;
        this.loadScene(null);
        this.resize();
        addEventListener('resize',()=>this.resize());
    }
    resize(){
        const w=innerWidth,h=innerHeight;
        this.cam.aspect=w/h;
        const q=this.profile.quality;
        const scale=min(q===2?2:q===1?.85:1.45,devicePixelRatio,Math.sqrt((q===2?3900000:q===1?560000:1650000)/(w*h)))*this.res;
        this.renderer.setPixelRatio(scale);
        this.renderer.setSize(w,h,false);this.cam.updateProjectionMatrix();
    }
    loadScene(arena){
        const key=arena?JSON.stringify([arena.layout,arena.edge,arena.bank,arena.blocks,arena.ramps,arena.pads]):'showroom';
        if(key===this.sceneKey)return;
        if(this.scene)disposeScene(this.scene);
        this.sceneKey=key;this.scene=new THREE.Scene();
        if(arena)addArena(this.scene,arena);
        else buildCity(this.scene,blocks);
    }
    clear(){
        this.groups.forEach(disposeCar);this.groups=[];
        this.fx?.dispose();this.fx=null;this.show=null;this.rig=null;this.radarTime=0;
    }
    home(model){
        this.clear();this.loadScene(null);
        this.show=display(model);
        const group=makeCar(model,this.show.color);
        this.scene.add(group);this.groups.push(group);
    }
    start(cars,arena){
        this.clear();this.loadScene(arena);
        this.groups=cars.map(c=>{const group=makeCar(c.model,c.color);this.scene.add(group);return group});
        this.fx=new FX(this.scene);
        this.cam.clearViewOffset();this.cam.aspect=innerWidth/innerHeight;
        this.rig=new CameraRig(this.profile,arena);
        this.rig.follow(this.cam,cars[0],{},0);
    }
    event(e){
        if(this.profile.shake!==false&&(e.type==='blast'||e.type==='crash'||e.type==='hit'&&e.id===0||e.type==='land'&&e.id===0)){
            const amount=e.type==='hit'?.044:e.type==='land'?clamp((e.amount-7)*.009,0,.11):.17;
            this.rig.shake=min(.21,this.rig.shake+amount/(1+dist(this.rig.car,e)*.15));
        }
        this.fx.event(e);
    }
    targets(app,dt){
        const {battle,focus}=app,parent=get('targets');
        const depots=app.goal==='demo'?(app.props?.depots||[]):[];
        if(parent.children.length!==battle.cars.length+depots.length||parent.dataset.cars!==String(battle.cars.length)){
            parent.dataset.cars=battle.cars.length;
            parent.innerHTML=battle.cars.map(c=>'<div class="mark" style="--tint:'+(c.team===0?'#4becce':'#ff4936')+'"><span></span><b><i></i></b></div>').join('')+
                '<div class="mark" style="--tint:#ffb435;color:#fff3cb"><span></span><div style="color:var(--tint);font-size:1.5em;line-height:1">◆</div></div>'.repeat(depots.length);
        }
        for(let i=0;i<depots.length;i++){
            const o=depots[i],mark=parent.children[battle.cars.length+i];
            v.set(o.x,(o.y||0)+(o.h||3.1)+.75,o.z).project(this.cam);
            mark.hidden=v.z < -1||v.z>1||abs(v.x)>1||abs(v.y)>1;
            if(mark.hidden)continue;
            mark.style.left=(50+50*v.x)+'%';mark.style.top=(50-50*v.y)+'%';
            mark.firstChild.textContent=Math.round(dist(o,focus))+' M';
        }
        for(const c of battle.cars){
            const mark=parent.children[c.id];
            v.set(c.x,(c.y||0)+3.28,c.z).project(this.cam);
            mark.hidden=c===focus||c.hp<=0||v.z < -1||v.z>1||abs(v.x)>1.04||abs(v.y)>1.08||!battle.visible(focus,c);
            if(mark.hidden)continue;
            mark.style.left=(50+50*v.x)+'%';mark.style.top=(50-50*v.y)+'%';
            mark.classList.toggle('lock',focus.lock===c.id||this.rig.target===c);
            mark.firstChild.textContent=c.team===focus.team?'ALLY':Math.round(dist(c,focus))+' M';
            mark.lastChild.firstChild.style.width=100*c.hp/c.stats.hp+'%';
        }
        this.radarTime-=dt;
        if(this.radarTime<=0){radar(battle,focus,this.rig.heading,this.rig.target,depots);this.radarTime=.05}
    }
    draw(app,dt,live){
        const cam=this.cam;
        this.time+=dt;
        if(this.show){
            const small=innerHeight>=innerWidth,t=this.time,c=this.show,w=innerWidth,h=innerHeight;
            updateCar(this.groups[0],c,dt,t);
            const angle=.80+.095*sin(t*.32);
            const distance=7.9*max(1,(small?.94:1.66)*h/w);
            const close=small?1.38:1.22;
            cam.position.set(c.x+sin(angle)*distance,close+(1.10+.12*sin(t*.45))*distance/7.9,c.z-cos(angle)*distance);
            cam.lookAt(c.x,close,c.z);
            cam.fov=small?39:38.5;
            cam.setViewOffset(w,h,small?0:-.184*w,small?.085*h:.051*h,w,h);
        } else if(app.battle){
            for(const c of app.battle.cars)updateCar(this.groups[c.id],c,live?dt:0,app.battle.time);
            this.fx.update(app.battle,live?dt:0);
            if(live)this.rig.follow(cam,app.focus,app,dt);
            if(this.rig.mode==='hood'&&!this.rig.back){
                const group=this.groups[app.focus.id];
                group.userData.rig.turret.visible=false;
                // The canopy rotates through a level camera in a roll.
                if(this.rig.hideHood)group.visible=false;
            }
            if(live)this.targets(app,dt);
        }
        this.renderer.render(this.scene,cam);
    }
}
