// Vehicle motion in metres and seconds. The rig pivots one metre above its tires.
// The contact solver rotates the velocity as well as the chassis on curved track.
import {Vector3 as Vec, Quaternion as Quat, Matrix4} from 'three';

const PI=Math.PI, G=21, TIRE=1.17, AXLE=1.08, FLIP_TIME=.53;
const UP=new Vec(0,1,0), DOWN=new Vec(0,-1,0);
const vel=new Vec(), nose=new Vec(), right=new Vec(), up=new Vec(), axis=new Vec();
const n=new Vec(), basis=new Matrix4(), rotation=new Quat(), target=new Quat();
const clamp=(x,a,b)=>Math.max(a,Math.min(b,x));
const angle=x=>Math.atan2(Math.sin(x),Math.cos(x));
const approach=(v,to,k,dt)=>v+(to-v)*(1-Math.exp(-k*dt));

function readVelocity(c){vel.set(c.vx,c.vy,c.vz)}
function writeVelocity(c){c.vx=vel.x;c.vy=vel.y;c.vz=vel.z}
function emit(w,c,type,amount){
    w.events.push({id:c.id,type,x:c.x,y:c.y,z:c.z,amount});
}
function heading(v,a){
    return v.set(Math.sin(a),0,-Math.cos(a));
}
function pointUp(q,headingAngle,normal){
    heading(nose,headingAngle).projectOnPlane(normal);
    if(nose.lengthSq()<.000001)nose.set(0,1,0);
    nose.normalize();
    right.crossVectors(nose,normal).normalize();
    return q.setFromRotationMatrix(basis.makeBasis(right,normal,nose.negate()));
}
function orient(c){
    nose.set(0,0,-1).applyQuaternion(c.q);
    right.set(1,0,0).applyQuaternion(c.q);
    up.set(0,1,0).applyQuaternion(c.q);
}
export function initMotion(c){
    c.y=c.y??0;c.vy=c.vy??0;
    c.a=c.a||0;c.aimPitch=0;
    c.q=new Quat().setFromAxisAngle(UP,-c.a);
    c.surfaceNormal=UP.clone();c.surfaceY=0;
    c.airTime=0;c.grounded=c.y<=.02;c.onWall=false;c.canFlip=true;
    c.stuck=0;c.turn=0;c.speed=0;c.boostReady=0;c.boosting=c.drifting=false;
    c.motion={
        n:UP.clone(),spin:new Vec(),flipAxis:new Vec(),flipStart:new Quat(),
        flip:0,hold:0,grace:0,freeFlip:true,used:false,holdW:false,
        jumpNormal:UP.clone(),touchTime:0,throwOff:0,releaseYaw:null,
        padTime:0,pad:null,impact:{speed:0,nx:0,nz:0}
    };
}
export function resetFlip(c){
    const m=c.motion;
    m.freeFlip=true;m.used=false;m.flip=0;m.hold=0;c.canFlip=true;
}
export function kickOff(c){
    if(c.grounded){
        c.airTime=0;c.grounded=false;c.onWall=false;
        c.motion.holdW=true;
        resetFlip(c);
    }
    c.motion.grace=0;
}

// Rolling off a lip preserves the spare jump until contact. A powered jump
// starts a timed dodge window and has a variable-height impulse while held.
function jump(w,c,cmd,dt){
    const m=c.motion;
    if(cmd.jumpPressed){
        if(c.grounded||m.grace>0){
            m.jumpNormal.copy(m.n);
            kickOff(c);
            m.freeFlip=false;m.used=false;
            m.hold=.19;m.holdW=cmd.throttle>.15||cmd.pitch<-.15;
            m.throwOff=.13;
            vel.addScaledVector(m.jumpNormal,10.9-Math.min(0,vel.dot(m.jumpNormal)));
            emit(w,c,'jump',vel.length());
        } else if(c.canFlip){
            m.used=true;c.canFlip=false;m.hold=0;
            const f=cmd.pitch==null?(cmd.throttle||0):-cmd.pitch;
            const r=cmd.turn||cmd.roll||0, size=Math.hypot(f,r);
            if(size>.25){
                // Directional dodge applies a real lateral/forward impulse and
                // rotates about the perpendicular body axis, including diagonals.
                const sf=f/size,sr=r/size;
                const sin=Math.sin(c.a),cos=Math.cos(c.a);
                vel.x+=16*(sin*sf+cos*sr);
                vel.z+=16*(-cos*sf+sin*sr);
                // A low dodge on the way down lets the tires catch the floor
                // and cancel the spin while keeping the horizontal impulse.
                if(vel.y>=-1||c.y-c.surfaceY>=1)vel.y=clamp(vel.y*.6+3,5,15);
                m.flipStart.copy(c.q);
                m.flipAxis.set(-sf,0,-sr);
                m.spin.set(0,0,0);m.flip=FLIP_TIME;
                emit(w,c,'flip',vel.length());
            } else {
                vel.y=Math.max(0,vel.y*.8)+11.8;
                emit(w,c,'jump',vel.length());
            }
        }
    }
    if(!cmd.jump)m.hold=0;
    if(m.hold>0){
        vel.addScaledVector(m.jumpNormal,31*Math.min(m.hold,dt));
        m.hold-=dt;
    }
}
function tumble(c,cmd,dt){
    const m=c.motion;
    // Hold-through protection gives a driver who is already accelerating a
    // clean ramp departure. Release W once for independent nose-down control.
    if(!(cmd.pitch<-.1))m.holdW=false;
    const pitch=m.holdW&&cmd.pitch<0?0:cmd.pitch||0;
    const yaw=cmd.turn||0,roll=cmd.roll||0;
    if(pitch||yaw||roll||m.flip)m.releaseYaw=null;
    if(m.flip>0){
        m.flip=Math.max(0,m.flip-dt);
        const t=1-m.flip/FLIP_TIME;
        c.q.copy(m.flipStart).multiply(rotation.setFromAxisAngle(m.flipAxis,2*PI*t*t*(3-2*t)));
        // Pull back against a dodge to arrest the spin and redirect the jet.
        if(t>.22 && t<.8 && pitch*m.flipAxis.x-roll*m.flipAxis.z<-.72)m.flip=0;
    }else{
        const spin=m.spin;
        spin.x=approach(spin.x,pitch*4.45,pitch?7.8:10,dt);
        spin.y=approach(spin.y,-yaw*3.92,yaw?8.8:9.5,dt);
        spin.z=approach(spin.z,-roll*5.6,roll?10:8,dt);
        const rate=spin.length();
        if(rate>1e-5)c.q.multiply(rotation.setFromAxisAngle(axis.copy(spin).divideScalar(rate),rate*dt)).normalize();
        if(m.releaseYaw!=null){
            // At the top of a wall, ease the nose back into the arena.
            // Rotating by hand takes priority over this automatic recovery.
            c.q.slerp(target.setFromAxisAngle(UP,-m.releaseYaw),1-Math.exp(-4.5*dt));
        }else if(!pitch&&!roll&&!yaw&&!c.boosting&&c.vy<0){
            const height=c.y-c.surfaceY;
            const gain=height<1-c.vy*.3?7.6:c.id?5:.45;
            c.q.slerp(target.setFromAxisAngle(UP,-c.a),1-Math.exp(-gain*dt));
        }
    }
    orient(c);
    // Keep the flattened heading continuous near vertical and during a dodge.
    const flat=Math.hypot(nose.x,nose.z);
    if(!m.flip&&m.releaseYaw==null&&flat>.28){
        const delta=angle(Math.atan2(nose.x,-nose.z)-c.a);
        c.a=angle(c.a+clamp(delta,-6.4*dt,6.4*dt));
    }
}
function fly(c,cmd,dt){
    const m=c.motion;
    m.grace=Math.max(0,m.grace-dt);
    c.airTime+=dt;
    c.canFlip=!m.used&&(m.freeFlip||c.airTime<1.35);
    c.drifting=false;
    c.turn=approach(c.turn,cmd.turn||0,10,dt);
    tumble(c,cmd,dt);
    vel.y-=G*dt;
    const thrust=40+.28*(c.stats.accel-20);
    if(c.boosting)vel.addScaledVector(nose,thrust*dt);
    else if(!c.id)vel.addScaledVector(nose,1.35*(cmd.throttle||0)*dt);
    vel.multiplyScalar(Math.exp(-.022*dt));
}

// Slip is retained through a powerslide and bleeds off rapidly when the driver
// lets go. Turn authority tapers at speed and stays responsive at parking speed.
function drive(c,cmd,dt){
    const s=c.stats,m=c.motion;
    const hand=!!cmd.drift, throttle=c.boosting?1:cmd.throttle||0;
    orient(c);
    let f=vel.dot(nose),side=vel.dot(right);
    const speed=Math.abs(f);
    const braking=throttle*f<0;
    const acceleration=braking?s.brake*1.55:s.accel*(1.58-.42*clamp(speed/s.speed,0,1));
    f+=throttle*acceleration*dt+(c.boosting?30*dt:0);
    const drag=hand?8:throttle===0?8.7:1.3;
    f=Math.sign(f)*Math.max(0,Math.abs(f)-drag*dt);
    const limit=s.speed*(c.boosting?1.42:1);
    if(f>limit)f=Math.max(limit,speed-15*dt);
    f=Math.max(-s.reverse,f);
    side*=Math.exp(-s.grip*(hand?.22:1.6)*dt);
    c.turn=approach(c.turn,cmd.turn||0,16,dt);
    c.drifting=hand&&speed>4;
    const steer=s.steering*PI/180*(hand?2.43:1.48)*c.turn*clamp(f/3.5,-1,1)/(1+.84*speed/s.speed);
    // Cars point down local -Z. Rotate the tread vector by only part of the
    // steering increment to give the rear tires predictable lateral inertia.
    vel.copy(nose).multiplyScalar(f).addScaledVector(right,side)
       .applyAxisAngle(m.n,-steer*dt*(hand?.04:.65));
    if(m.n.y<.998){
        axis.set(0,-G,0).projectOnPlane(m.n);
        vel.addScaledVector(axis,dt);
    }
    c.q.premultiply(rotation.setFromAxisAngle(m.n,-steer*dt)).normalize();
    nose.set(0,0,-1).applyQuaternion(c.q);
    if(Math.abs(nose.y)<.94)c.a=Math.atan2(nose.x,-nose.z);
    m.touchTime+=dt;
}
function impact(c,nx,nz,depth){
    c.x+=nx*depth;c.z+=nz*depth;
    const speed=-vel.x*nx-vel.z*nz;
    if(speed<=0)return;
    const impulse=speed*(speed>6?1.31:1);
    vel.x+=nx*impulse;vel.z+=nz*impulse;
    const result=c.motion.impact;
    if(speed>result.speed){result.speed=speed;result.nx=nx;result.nz=nz}
}

// A two-circle hull permits rapid cornering without cutting through buildings.
// Reaching the roof from above makes it a usable driving surface.
function solids(w,c,oldY){
    nose.set(0,0,-1).applyQuaternion(c.q);
    let roof=null;
    const dx=nose.x*AXLE,dz=nose.z*AXLE;
    for(const b of w.bounds){
        if(c.x+2.4<b.left||c.x-2.4>b.right||c.z+2.4<b.top||c.z-2.4>b.bottom)continue;
        if(Math.max(oldY,c.y)>=b.h-.08){
            if(c.x>=b.left-.04&&c.x<=b.right+.04&&c.z>=b.top-.04&&c.z<=b.bottom+.04&&(!roof||b.h>roof.h))roof=b;
            continue;
        }
        for(let s=-1;s<=1;s+=2){
            const x=c.x+dx*s,z=c.z+dz*s;
            const ox=x-clamp(x,b.left,b.right),oz=z-clamp(z,b.top,b.bottom);
            const d2=ox*ox+oz*oz;
            if(d2>=TIRE*TIRE)continue;
            if(d2>1e-8){
                const d=Math.sqrt(d2);impact(c,ox/d,oz/d,TIRE-d);
            }else{
                const gap=Math.min(x-b.left,b.right-x,z-b.top,b.bottom-z);
                if(gap===x-b.left)impact(c,-1,0,TIRE+gap);
                else if(gap===b.right-x)impact(c,1,0,TIRE+gap);
                else impact(c,0,gap===z-b.top?-1:1,TIRE+gap);
            }
        }
    }
    return roof;
}

// Find the deck the wheels could reach. The ramp backs are solid while a car
// dropping in from above can land at any point along the curved surface.
function floor(w,c,oldY,roof){
    let h=roof?.h||0;
    n.copy(UP);
    for(const r of w.arena.ramps){
        const x=c.x-r.x,z=c.z-r.z;
        const sin=Math.sin(r.a),cos=Math.cos(r.a);
        const s=x*sin-z*cos,l=x*cos+z*sin;
        const side=r.w*.5-Math.abs(l),end=r.d*.5-s;
        if(side<0||end<0||end>r.d)continue;
        const t=1-end/r.d,deck=r.h*t*t;
        if(deck<=h)continue;
        if(Math.max(c.y,oldY)<deck-.92){
            if(end<side)impact(c,sin,-cos,end+.05);
            else impact(c,cos*Math.sign(l),sin*Math.sign(l),side+.05);
            continue;
        }
        h=deck;
        const slope=2*r.h*t/r.d;
        n.set(-sin*slope,1,cos*slope).normalize();
    }
    return h;
}

function separate(c,cmd){
    const m=c.motion;
    kickOff(c);
    m.grace=.075;m.holdW=cmd.throttle>.15||cmd.pitch<-.15;
    if(c.id)m.holdW=true;
}
function grip(w,c,normal,cmd){
    const m=c.motion;
    if(c.grounded){
        // Parallel transport on a bank avoids adding launch energy each tick.
        rotation.setFromUnitVectors(m.n,normal);
        c.q.premultiply(rotation).normalize();
        vel.applyQuaternion(rotation).projectOnPlane(normal);
    }else{
        const fall=-vel.dot(normal);
        if(fall>1.6)emit(w,c,'land',fall);
        const headingBefore=c.a;
        orient(c);
        if(Math.abs(nose.y)<.9&&!m.flip)c.a=Math.atan2(nose.x,-nose.z);
        if(Math.abs(normal.y)<.15){
            const projection=nose.projectOnPlane(normal);
            if(projection.lengthSq()<.06)projection.copy(vel).projectOnPlane(normal);
            if(projection.lengthSq()<.06)projection.copy(UP);
            projection.normalize();
            right.crossVectors(projection,normal).normalize();
            c.q.setFromRotationMatrix(basis.makeBasis(right,normal,projection.negate()));
            c.a=headingBefore;
        }else pointUp(c.q,c.a,normal);
        // Carry a diagonal landing's momentum into a useful powerslide.
        if(up.dot(normal)<-.25&&!m.flip)vel.multiplyScalar(.69);
        vel.projectOnPlane(normal);
        m.spin.set(0,0,0);m.touchTime=0;m.releaseYaw=null;
        c.grounded=true;c.airTime=0;m.grace=0;
        resetFlip(c);
    }
    m.n.copy(normal);
    c.onWall=normal.y<.65;
    if(c.onWall&&cmd.jumpPressed)m.hold=0;
}

// Project the wheel center along the nearest vertical quarter-circle. Once
// the entire car crosses the wall lip, launch inward into the arena.
function bank(w,c,cmd,h){
    const {edge,bank:R,wallHeight}=w.arena;
    const m=c.motion, d=Math.max(Math.abs(c.x),Math.abs(c.z));
    if(!R||d<=edge-R||h>.01)return false;
    const xSide=Math.abs(c.x)>=Math.abs(c.z),sign=Math.sign(xSide?c.x:c.z);
    const u=d-(edge-R),v=Math.max(0,R-(c.y+1));
    const dist=Math.hypot(u,v),gap=R-1-dist;
    if(v>0)c.surfaceY=R-Math.sqrt(Math.max(0,R*R-u*u));
    else c.surfaceY=0;
    if(c.y>=wallHeight-1){
        if(c.onWall){
            separate(c,cmd);
            vel.addScaledVector(m.n,12);
            m.throwOff=.35;
            m.spin.set(0,0,0);
            c.a=m.releaseYaw=Math.atan2(vel.x,-vel.z);
        }
        return false;
    }
    if(gap>(c.grounded?.6:0))return false;
    n.set(xSide?-sign*u/dist:0,v/dist,xSide?0:-sign*u/dist);
    c.x+=n.x*(-gap);c.y+=n.y*(-gap);c.z+=n.z*(-gap);
    const toward=vel.dot(n);
    if(!c.grounded&&(toward>.35||m.throwOff>0||up.set(0,1,0).applyQuaternion(c.q).dot(n)<(n.y<.15?.57:.27))){
        if(toward<0)vel.addScaledVector(n,-1.45*toward);
        return false;
    }
    grip(w,c,n,cmd);
    c.surfaceY=Math.max(0,c.y+1-n.y);
    c.surfaceNormal.copy(n);
    return true;
}
function fieldClamp(w,c){
    const edge=w.arena.edge-1;
    c.x=clamp(c.x,-edge,edge);c.z=clamp(c.z,-edge,edge);
    if(Math.abs(c.x)>=edge&&c.x*vel.x>0)vel.x*=-.3;
    if(Math.abs(c.z)>=edge&&c.z*vel.z>0)vel.z*=-.3;
    c.y=Math.max(c.y,0);
    if(c.y>w.arena.ceiling-2){c.y=w.arena.ceiling-2;vel.y=Math.min(0,vel.y)}
}
function support(w,c,cmd,oldY){
    const m=c.motion;
    const roof=solids(w,c,oldY);
    const h=floor(w,c,oldY,roof);
    c.surfaceY=h;c.surfaceNormal.copy(n);
    const limit=w.arena.ceiling-2;
    if(c.y>=limit){
        c.y=limit;
        if(c.q&&up.set(0,1,0).applyQuaternion(c.q).y<-.7&&m.throwOff<=0){
            grip(w,c,DOWN,cmd);
            if(m.touchTime>.75){separate(c,cmd);vel.y=-2.5;m.throwOff=.5}
            return;
        }
        if(vel.y>0)vel.y*=-.34;
    }
    if(bank(w,c,cmd,h))return;
    n.copy(c.surfaceNormal);
    if(c.grounded&&c.y>h+.34)separate(c,cmd);
    const closing=vel.dot(n)<=0;
    if(c.grounded||(c.y<=h+.002&&closing)){
        c.y=h;
        grip(w,c,n,cmd);
    }else if(c.y<h)c.y=h;
}

function pads(w,c){
    const m=c.motion;
    if(c.y>1.3)return;
    let current=null;
    for(const p of w.arena.pads){
        if((c.x-p.x)**2+(c.z-p.z)**2<=p.r*p.r){
            current=p;
            if(p!==m.pad&&w.time>m.padTime){
                c.boost=c.stats.boost;c.boostReady=0;
                if(vel.lengthSq()<16)heading(vel,c.a).multiplyScalar(13);
                else vel.setLength(Math.min(c.stats.speed*1.46,vel.length()+10));
                m.padTime=w.time+.35;
                emit(w,c,'pad',vel.length());
            }
            break;
        }
    }
    m.pad=current;
}

// Called once per fixed simulation interval, including for AI cars.
export function moveCar(w,c,cmd,dt){
    const m=c.motion;
    m.impact.speed=0;
    m.throwOff=Math.max(0,m.throwOff-dt);
    readVelocity(c);
    const free=w.arena.practice&&!c.id;
    c.boosting=!!cmd.boost&&(free||c.boost>0&&c.boostReady<=w.time);
    c.boost=free?c.stats.boost:clamp(c.boost+dt*(c.boosting?-1:c.grounded?.43:.08),0,c.stats.boost);
    if(!c.boost)c.boostReady=w.time+1.32;
    jump(w,c,cmd,dt);
    if(c.grounded)drive(c,cmd,dt);else fly(c,cmd,dt);
    pads(w,c);
    vel.clampLength(0,Math.max(58,c.stats.speed*1.5));
    const oldY=c.y;
    c.x+=vel.x*dt;c.y+=vel.y*dt;c.z+=vel.z*dt;
    support(w,c,cmd,oldY);
    fieldClamp(w,c);
    writeVelocity(c);
    nose.set(0,0,-1).applyQuaternion(c.q);
    c.speed=c.grounded?vel.dot(nose):vel.length();
    const stalled=c.grounded&&Math.abs(cmd.throttle)>.55&&vel.lengthSq()<2.56;
    c.stuck=stalled?c.stuck+dt:0;
    return m.impact;
}

// Recheck the hull after inter-car impulses. This pass never grants a jump.
export function constrain(w,c){
    readVelocity(c);
    solids(w,c,c.y);
    fieldClamp(w,c);
    writeVelocity(c);
}
