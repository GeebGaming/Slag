import { guns, bosses } from './data.js';
import { createArena } from './arena.js';
import { initMotion, moveCar, constrain, kickOff, resetFlip } from './flight.js';

// Match the two axle spheres to the vehicle's rotated chassis. Heading zero points -Z.
const PI = Math.PI, DEG = PI/180, HULL = 1.2, AXLE = 1.07;
const clamp = (x, a, b) => Math.min(b, Math.max(a, x));
const distance = (a, b) => Math.hypot(a.x-b.x,a.z-b.z);
const range3 = (a,b) => Math.hypot(a.x-b.x,a.y-b.y,a.z-b.z);
const toward = (a, b) => Math.atan2(b.x - a.x, a.z - b.z);
const delta = (to, from) => Math.atan2(Math.sin(to - from), Math.cos(to - from));

function orient(c) {
  const {x,y,z,w}=c.q;
  c.fx = -2*(x*z+w*y); c.fy = 2*(w*x-y*z); c.fz = 2*(x*x+y*y)-1;
  c.ux = 2*(x*y-w*z); c.uy = 1-2*(x*x+z*z); c.uz = 2*(y*z+w*x);
}
function muzzle(c) {
  return {x:c.x+(c.ux??0), y:(c.y??0)+1+(c.uy??1), z:c.z+(c.uz??0)};
}
function inRamp(w,x,z,margin=0) {
  for (const p of w.ramps) {
    const dx=x-p.x,dz=z-p.z;
    if (Math.abs(dx*p.cos+dz*p.sin)<p.w*.5+margin &&
        Math.abs(dx*p.sin-dz*p.cos)<p.d*.5+margin) return true;
  }
  return false;
}

// Slab clipping. With a unit direction the result is metres, otherwise a fraction
// of a path. Navigation uses horizontal clearance, projectiles use solid 3D cover.
function wall(w,x,z,dx,dz,limit,pad=0,y=0,dy=0,threeD=false) {
  const edge = w.arena.edge - pad;
  if (dx) limit=Math.min(limit,((dx>0?edge:-edge)-x)/dx);
  if (dz) limit=Math.min(limit,((dz>0?edge:-edge)-z)/dz);
  if (threeD && dy) limit=Math.min(limit, ((dy>0?w.arena.ceiling-pad:pad)-y)/dy);
  if (limit<=0) return 0;
  const ix=1/(dx||1e-12), iz=1/(dz||1e-12);
  for (const r of w.bounds) {
    let a=(r.left-pad-x)*ix,b=(r.right+pad-x)*ix;
    let enter=Math.max(0,Math.min(a,b)), exit=Math.min(limit,Math.max(a,b));
    if (enter>exit) continue;
    a=(r.top-pad-z)*iz; b=(r.bottom+pad-z)*iz;
    enter=Math.max(enter,Math.min(a,b)); exit=Math.min(exit,Math.max(a,b));
    if (enter>exit) continue;
    if (threeD) {
      if (dy<0) enter=Math.max(enter,(r.h+pad-y)/dy);
      else if (y+dy*enter>r.h+pad) continue;
    }
    if (enter<=exit) limit=enter;
  }
  if (!threeD) return Math.max(0,limit);
  for (const r of w.ramps) {
    if (Math.min(y,y+limit*dy)>r.h+pad) continue;
    const px=x-r.x,pz=z-r.z;
    const s=px*r.sin-pz*r.cos+r.d*.5, ds=dx*r.sin-dz*r.cos;
    const across=px*r.cos+pz*r.sin, da=dx*r.cos+dz*r.sin;
    const a=(-r.w*.5-pad-across)/(da||1e-12),b=(r.w*.5+pad-across)/(da||1e-12);
    const k=(-pad-s)/(ds||1e-12),l=(r.d+pad-s)/(ds||1e-12);
    let enter=Math.max(0,Math.min(a,b),Math.min(k,l));
    let exit=Math.min(limit,Math.max(a,b),Math.max(k,l));
    if (enter>exit) continue;
    // The parabola is convex. If the whole segment is above both end
    // heights it is clear. Otherwise bisect to the first impact.
    const clearance=t=>y+dy*t-pad-r.h*clamp((s+ds*t)/r.d,0,1)**2;
    if (clearance(enter)<=0) { limit=enter; continue; }
    if (clearance(exit)>0) continue;
    for (let n=0;n<11;n++) {
      const mid=(enter+exit)*.5;
      if (clearance(mid)>0) enter=mid; else exit=mid;
    }
    limit=enter;
  }
  const bank=w.arena.bank;
  if (bank && Math.min(y,y+dy*limit)<bank+pad) {
    // The circular bank occupies the last few metres along each boundary.
    const inside=t=>{
      const rise=bank-y-dy*t;
      const offset=Math.max(Math.abs(x+dx*t),Math.abs(z+dz*t))-(w.arena.edge-bank);
      return offset>0 && rise>0 && offset*offset+rise*rise>(bank-pad)**2;
    };
    if (inside(limit)) {
      let lo=0,hi=limit;
      for (let n=0;n<10;n++) {
        const mid=(lo+hi)*.5;
        if (inside(mid)) hi=mid; else lo=mid;
      }
      limit=lo;
    }
  }
  return Math.max(0,limit);
}
const sight=(w,a,x,y,z)=>wall(w,a.x,a.z,x-a.x,z-a.z,1,0,a.y,y-a.y,true)>=.99999;
const hasSight=(w,a,b)=>sight(w,muzzle(a),b.x,(b.y||0)+1.13,b.z);
const open=(w,a,b,pad=0)=>wall(w,a.x,a.z,b.x-a.x,b.z-a.z,1,pad)>=1;
function clear(w,x,z,radius) {
  return Math.max(Math.abs(x),Math.abs(z))+radius < w.arena.edge-w.arena.bank &&
    !w.bounds.some(r=>x+radius>r.left&&x-radius<r.right&&z+radius>r.top&&z-radius<r.bottom);
}

// Road graph follows each arena's address grid. Cache the route tree for a
// destination only once someone pursues it. Links permit ramps in the launch
// direction and provide alternate paths around their tall back edges.
function drivable(w,a,b,pad) {
  if (!open(w,a,b,pad)) return false;
  for (const r of w.ramps) {
    const s=(a.x-r.x)*r.sin-(a.z-r.z)*r.cos;
    const v=(a.x-r.x)*r.cos+(a.z-r.z)*r.sin;
    const ds=(b.x-a.x)*r.sin-(b.z-a.z)*r.cos;
    if (ds>0 || s<r.d*.5 || s+ds>r.d*.5) continue;
    const dv=(b.x-a.x)*r.cos+(b.z-a.z)*r.sin;
    if (Math.abs(v+dv*(r.d*.5-s)/(ds||1e-12))<r.w*.5+pad) return false;
  }
  return true;
}
function roads(w) {
  const nodes=w.nodes=[], step=(w.arena.pitch||28)/2;
  const radius=Math.floor((w.arena.edge-3)/step);
  for (let i=-radius;i<=radius;i++) for (let j=-radius;j<=radius;j++) {
    const x=i*step,z=j*step;
    if (clear(w,x,z,2.6)&&!inRamp(w,x,z,1.5)) nodes.push({x,z,id:nodes.length,from:[]});
  }
  if (!nodes.length) nodes.push({x:w.cars[0].x,z:w.cars[0].z,id:0,from:[]});
  for (const a of nodes) for (const b of nodes) {
    if (a===b||Math.abs(a.x-b.x)>step*2||Math.abs(a.z-b.z)>step*2) continue;
    const d=distance(a,b);
    if (d<=step*2.24 && drivable(w,a,b,2.3)) b.from.push({id:a.id,d});
  }
  w.paths=[];
}
function routeTo(w,id) {
  if (w.paths[id]) return w.paths[id];
  const n=w.nodes.length, cost=new Float32Array(n).fill(Infinity), seen=new Uint8Array(n);
  const next=w.paths[id]=new Int16Array(n).fill(-1);
  cost[id]=0;next[id]=id;
  for (;;) {
    let min=Infinity,p=-1;
    for(let i=0;i<n;i++) if(!seen[i]&&cost[i]<min){p=i;min=cost[i]}
    if (p<0) break;
    seen[p]=1;
    for(const node of w.nodes[p].from) {
      if(min+node.d<cost[node.id]) {cost[node.id]=min+node.d;next[node.id]=p}
    }
  }
  return next;
}
function nearest(w,p,avoidCars=false) {
  let best,safe,bd=Infinity,sd=Infinity;
  for (const node of w.nodes) {
    const d=(node.x-p.x)**2+(node.z-p.z)**2;
    if(d>=sd||(avoidCars&&w.cars.some(c=>c!==p&&c.hp>0&&distance(c,node)<6)))continue;
    if(d<bd){best=node;bd=d}
    if(drivable(w,p,node,.35)){safe=node;sd=d}
  }
  return safe||best||w.nodes[0];
}
function detour(w,c,target) {
  if (drivable(w,c,target,2.3)) return target;
  const dest=nearest(w,target);
  let step=nearest(w,c);
  const path=routeTo(w,dest.id);
  for(let i=0;i<6&&step!==dest;i++){
    const next=w.nodes[path[step.id]];
    if(!next||!drivable(w,c,next,2.15))break;
    step=next;
  }
  return step;
}

function trace(w,owner,x,y,z,dx,dy,dz,range,radius=0) {
  let d=wall(w,x,z,dx,dz,range,radius,y,dy,true),victim=null;
  const r=HULL+radius;
  for(const car of w.cars) {
    if(car===owner||car.hp<=0)continue;
    for(let side=-AXLE;side<=AXLE;side+=AXLE*2) {
      const rx=car.x+car.fx*side-x, ry=car.y+1+car.fy*side-y, rz=car.z+car.fz*side-z;
      const p=rx*dx+ry*dy+rz*dz;
      if(p<-r||p>d+r)continue;
      const h2=r*r-rx*rx-ry*ry-rz*rz+p*p;
      if(h2<0)continue;
      const h=Math.sqrt(h2);
      if(p+h<0||p-h>=d)continue;
      d=Math.max(0,p-h);victim=car;
    }
  }
  const object=w.props?.trace(x,y,z,dx,dy,dz,d,radius);
  if(object){d=object.d;victim=null}
  return {d,victim,prop:object?.prop,x:x+dx*d,y:y+dy*d,z:z+dz*d};
}

function event(w,type,c,data={}) {
  w.events.push({type, x:c.x, y:(c.y||0)+1, z:c.z, id:c.id, ...data});
}
function syncWeapons(c) {
  const kinds = c.kit.secondary == null ? [c.kit.primary] : [c.kit.primary,c.kit.secondary];
  c.weapons.length = kinds.length;
  for (let i = 0; i < kinds.length; i++) {
    const kind = kinds[i], gun = guns[kind], capacity = gun.rounds + c.stats.ammo;
    let m = c.weapons[i];
    if (!m || m.kind !== kind) {
      m = c.weapons[i] = {kind, capacity, ammo:capacity, reload:0, ready:0, reloadMax:0};
    }
    if (capacity !== m.capacity) {
      m.ammo = clamp(m.ammo + capacity - m.capacity, 0, capacity);
      m.capacity = capacity;
    }
    m.reloadMax = Math.max(.1,gun.reload * c.stats.reload);
  }
}

function drive(w,c,cmd,dt) {
  const air=c.airTime;
  const contact=moveCar(w,c,cmd,dt);
  orient(c);
  // A long flight arms a landing blast. Ground contact consumes the charge.
  if(!c.id && air>.55 && c.grounded && !c.onWall && w.time>=c.shockReady) {
    c.shockReady=w.time+2.5;
    const radius=9,amount=30*c.stats.damage;
    event(w,'shockwave',c,{y:c.y,owner:c,amount,radius});
    for(const other of w.cars){
      if(other.hp<=0||other.team===c.team)continue;
      const d=range3(c,other);
      if(d>=radius||!hasSight(w,c,other))continue;
      const falloff=1-.7*d/radius;
      const kick=6*falloff*clamp(1600/other.stats.mass,.5,1.3);
      knock(other,(other.x-c.x)*kick/Math.max(1,d),kick*.85,(other.z-c.z)*kick/Math.max(1,d));
      hurt(w,other,c,amount*falloff,c,'blast');
    }
  }
  if(contact.speed>8&&w.time>c.nextCrash){
    event(w,'crash',c,{amount:contact.speed});
    c.nextCrash=w.time+.55;
    const damage=Math.min(16,.009*Math.max(0,contact.speed-16)**2);
    if(damage>.5)hurt(w,c,null,damage,{x:c.x-contact.nx,y:c.y+1,z:c.z-contact.nz},'wall');
  }
  if(contact.speed>4&&c.id)c.brain.next=0;
  if(c.stuck>3.8&&w.time>=c.recoverReady)recover(w,c);
}

function recover(w,c) {
  const at=nearest(w,c,true);
  c.x=at.x;c.y=0;c.z=at.z;
  const dest=w.cars[c.brain?.victim]||{x:0,z:0};
  c.a=c.aim=toward(c,detour(w,c,dest));
  c.vx=c.vy=c.vz=c.speed=c.stuck=c.turn=c.aimPitch=0;
  initMotion(c);orient(c);
  c.recoverReady=w.time+8;
  if(c.brain){
    c.brain.next=c.brain.back=0;
    c.brain.markX=c.x;c.brain.markZ=c.z;c.brain.markTime=w.time;
  }
}

function knock(c,dx,dy,dz) {
  if(dy>4||(c.onWall&&Math.abs(dx)+Math.abs(dz)>4))kickOff(c);
  c.vx+=dx;c.vy+=dy;c.vz+=dz;
  if(c.grounded&&!c.onWall)c.vy=Math.max(c.vy,0);
}

function carContact(w,a,b) {
  if(Math.abs(a.x-b.x)>4.6||Math.abs(a.z-b.z)>4.6||Math.abs(a.y-b.y)>4.6)return;
  let near=4*HULL*HULL,nx=0,ny=0,nz=0;
  for(let sa=-AXLE;sa<=AXLE;sa+=2*AXLE) for(let sb=-AXLE;sb<=AXLE;sb+=2*AXLE){
    const x=b.x+sb*b.fx-a.x-sa*a.fx,y=b.y+sb*b.fy-a.y-sa*a.fy,z=b.z+sb*b.fz-a.z-sa*a.fz;
    if(x*x+y*y+z*z<near){near=x*x+y*y+z*z;nx=x;ny=y;nz=z}
  }
  if(near>=4*HULL*HULL)return;
  const d=Math.sqrt(near);
  if(!d)nx=1;else{nx/=d;ny/=d;nz/=d}
  const share=b.stats.mass/(a.stats.mass+b.stats.mass),sep=2*HULL-d+.004;
  const liftA=!a.grounded&&nx*a.ux+ny*a.uy+nz*a.uz<-.73;
  const liftB=!b.grounded&&nx*b.ux+ny*b.uy+nz*b.uz>.73;
  a.x-=nx*sep*share;a.z-=nz*sep*share;
  b.x+=nx*sep*(1-share);b.z+=nz*sep*(1-share);
  if(!a.grounded)a.y=Math.max(0,a.y-ny*sep*(b.grounded?1:share));
  if(!b.grounded)b.y=Math.max(0,b.y+ny*sep*(a.grounded?1:1-share));
  const intoA=a.vx*nx+a.vy*ny+a.vz*nz,intoB=-(b.vx*nx+b.vy*ny+b.vz*nz);
  const velocity=intoA+intoB;
  if(velocity<=0)return;
  const impulse=velocity*1.48,pop=velocity>16?Math.min(10,velocity*.18):0;
  knock(a,-nx*impulse*share,-ny*impulse*share+(intoB>intoA?pop:0),-nz*impulse*share);
  knock(b,nx*impulse*(1-share),ny*impulse*(1-share)+(intoA>=intoB?pop:0),nz*impulse*(1-share));
  if(a.contacts[b.id]>w.time)return;
  // A wheel-first meeting in flight refreshes a second jump or directional dodge.
  if(liftA||liftB) {
    const rider=liftA?a:b;
    resetFlip(rider);
    event(w,'reset',rider);
    a.contacts[b.id]=w.time+.55;
  }
  if(velocity<8)return;
  a.contacts[b.id]=w.time+.55;
  event(w,'crash',a,{x:(a.x+b.x)*.5,y:1+(a.y+b.y)*.5,z:(a.z+b.z)*.5,amount:velocity});
  if(a.team===b.team)return;
  function impact(car,other,front,speed,stomp){
    const power=Math.min(110,.063*(velocity-8)**2);
    const ratio=clamp(Math.sqrt(car.stats.mass/other.stats.mass),.65,1.38);
    const share=clamp(speed/velocity,0,1);
    const raw=power*ratio*car.stats.ram*(stomp?1.4:.44+.56*Math.max(front,0))*(.38+.62*share);
    return Math.min(other.stats.hp*.8,raw);
  }
  const ab=impact(a,b,a.fx*nx+a.fy*ny+a.fz*nz,intoA,liftA);
  const ba=impact(b,a,-b.fx*nx-b.fy*ny-b.fz*nz,intoB,liftB);
  hurt(w,b,a,ab,a,'ram');hurt(w,a,b,ba,b,'ram');
}

function hurt(w,c,source,raw,origin,type) {
  if ((w.arena.practice && !c.id) || c.hp<=0 || raw <= .01 || (source && source !== c && source.team === c.team)) return;
  // Resolve the attack in chassis space so plates still work during a roll.
  const dx=origin.x-c.x,dz=origin.z-c.z,dy=origin.y+(origin.q?1:0)-c.y-1;
  const fwd=c.fx*dx+c.fy*dy+c.fz*dz,up=c.ux*dx+c.uy*dy+c.uz*dz;
  const side=(c.fy*c.uz-c.fz*c.uy)*dx+(c.fz*c.ux-c.fx*c.uz)*dy+(c.fx*c.uy-c.fy*c.ux)*dz;
  const face=up>Math.max(Math.abs(side),Math.abs(fwd)) ? 4 :
    Math.abs(side)>Math.abs(fwd) ? (side>0?3:2) : (fwd>0?0:1);
  if (c.kit.perks.dynamo && c.boosting) raw *= .5;
  if (c.boss) {
    // The exposed red panel enables a fast kill even against the final truck.
    const protection = w.round.number===10 ? .19 : .29;
    raw *= protection * (face === 1 ? 3.8 : 1);
  } else if (source?.boss) {
    if (type !== 'pulse') raw *= type === 'ram' ? .26 : .14;
  } else if (source) {
    // A gentler first round lets the player learn the controls under fire.
    if (source.id) raw *= c.id === 0 ? (.24+.29*w.round.skill)*w.incoming : .47;
    else if (type !== 'ram') raw *= .64;
    // Team fire converges on one target, so throttle the combined damage.
    if (w.teams) raw *= .72;
    if (w.round.number>5) raw *= .86;
  }
  function plate(i) {
    const tier = c.kit.armor[i], fraction = c.kit.integrity[i];
    if (tier <= 0 || fraction <= 0) return;
    const absorbed = Math.min(72*tier*fraction,raw*(.25+.1*(tier-1)));
    c.kit.integrity[i] = Math.max(0,fraction-absorbed/(72*tier));
    raw -= absorbed;
  }
  plate(face);
  if (face!==4 && (type === 'blast' || type === 'pulse')) plate(4);
  const amount = Math.min(c.hp, raw * (1-c.stats.armor) * (1-c.stats.resist));
  if (amount <= .01) return;
  c.hp -= amount; c.hurt = .16;
  const by = source ? source.id : -1;
  event(w,'hit',c,{by,amount,ram:type==='ram'});
  if (c.hp>0) return;
  c.hp = c.vx = c.vy = c.vz = c.speed = c.flash = 0;
  c.boosting = c.drifting = false;
  event(w,'blast',c,{radius:6});
  event(w,'kill',c,{by});
  for (let i=0;i<2;i++) {
    if (i && Math.random() >= .7) continue;
    const sign = i ? 1 : -1;
    const x=c.x-Math.cos(c.a)*4*sign,z=c.z-Math.sin(c.a)*4*sign;
    const p=clear(w,x,z,1)&&!inRamp(w,x,z,1) ? {x,z} : nearest(w,c);
    const item = {x:p.x,z:p.z,type:i ? ['repair','ammo','boost'][Math.floor(Math.random()*3)] : 'scrap'};
    w.pickups.push(item);
  }
}

function playerAim(w,c,cmd,from) {
  const manual=Number.isFinite(cmd.aim), heading=manual?cmd.aim:c.a;
  const pitch=manual&&Number.isFinite(cmd.aimPitch)?cmd.aimPitch:0;
  let best=-Infinity,target=null;
  const depots=w.props?.depots;
  const n=w.cars.length;
  for(let i=0;i<n+(depots?.length||0);i++){
    const depot=i>=n,other=depot?depots[i-n]:w.cars[i];
    if(other.hp<=0||(!depot&&other.team===c.team))continue;
    const d=range3(c,other),yaw=Math.abs(delta(toward(from,other),heading));
    const elevation=Math.atan2(other.y+1.08-from.y,distance(from,other));
    const angle=Math.hypot(yaw*Math.cos(elevation),pitch-elevation);
    const hovered=manual&&(depot?cmd.aimDepot===other:cmd.aimTarget===other.id);
    if(d>120||(!hovered&&manual&&(!cmd.assist||angle>16*DEG+Math.atan2(2,d))))continue;
    const held=depot?c.lockDepot===other:c.lock===other.id;
    const score=(hovered?1000:manual?-angle*115:Math.cos(yaw)*24)-d*.55+(held?8:0)+(depot&&!manual?28:0);
    if(score>best&&hasSight(w,c,other)){best=score;target=other}
  }
  c.lockDepot=target&&depots?.includes(target)?target:null;
  c.lock=target&&!c.lockDepot?target.id:null;
  return target?{yaw:toward(from,target),pitch:Math.atan2(target.y+1.08-from.y,distance(from,target))}:
    {yaw:heading,pitch};
}

function attack(w,c,cmd,dt) {
  syncWeapons(c);
  if(!cmd)return;
  const from=muzzle(c);
  const bot=c.id?(c.lockDepot||w.cars[c.lock]):null;
  const aim=c.id?{yaw:cmd.aim,pitch:bot?Math.atan2(bot.y+1.05-from.y,distance(from,bot)):0}:playerAim(w,c,cmd,from);
  c.aim=delta(c.aim+clamp(delta(aim.yaw,c.aim),-dt*9,dt*9),0);
  c.aimPitch+=clamp(aim.pitch-c.aimPitch,-dt*8,dt*8);
  for(let i=0;i<c.weapons.length;i++){
    const m=c.weapons[i],g=guns[m.kind];
    m.ready=Math.max(0,m.ready-dt);
    if(m.reload>0){
      m.reload=Math.max(0,m.reload-dt);
      if(!m.reload)m.ammo=m.capacity;
    }
    if(!(i===0?cmd.fire:cmd.alt)||m.ready>1e-6||m.reload>0||m.ammo<=0)continue;
    if(m.kind!==4&&(Math.abs(delta(aim.yaw,c.aim))>.25||Math.abs(aim.pitch-c.aimPitch)>.25))continue;
    if(m.kind===4&&wall(w,c.x,c.z,-Math.sin(c.a),Math.cos(c.a),3,.2,c.y+.5,0,true)<3)continue;
    m.ready=1/(g.rate*c.stats.rate);
    if(--m.ammo===0)m.reload=m.reloadMax;
    c.flash=.06;
    event(w,'shot',c,{kind:m.kind,y:from.y});
    let yaw=c.aim,pitch=c.aimPitch,flight=g.speed?g.range/g.speed:0;
    const target=c.lockDepot||w.cars[c.lock];
    if(target&&i===1&&g.speed){
      const lead=Math.min(1,range3(c,target)/g.speed)*(c.id?w.round.skill*.73:.9);
      const pred={x:target.x+lead*target.vx,z:target.z+lead*target.vz};
      const y=Math.max(target.surfaceY||0,target.y+lead*target.vy-(target.grounded?0:8*lead*lead));
      yaw+=clamp(delta(toward(from,pred),yaw),-.7,.7);
      pitch=Math.atan2(y+1.1-from.y,distance(from,pred));
      if(m.kind===3)flight=clamp(Math.hypot(distance(from,pred),y+1.1-from.y)/g.speed,.16,flight);
    }
    // A manually aimed primary and each chassis's native secondary reward
    // different play styles. The two bonuses never stack on a single shot.
    const manual=!i&&!c.id&&Number.isFinite(cmd.aim);
    const signature=i===1&&m.kind===c.signature&&c.team===w.cars[0].team;
    const amount=g.damage*c.stats.damage*(manual?1.3:signature?1.15:1);
    const count=g.pellets*(i===0?c.stats.barrels:1);
    for(let shot=0;shot<count;shot++){
      const a=yaw+(Math.random()*2-1)*DEG*g.spread;
      const angle=clamp(pitch+(Math.random()*2-1)*DEG*g.spread*.58,-PI/2,PI/2);
      const dx=Math.sin(a)*Math.cos(angle),dy=Math.sin(angle),dz=-Math.cos(a)*Math.cos(angle);
      if(g.blast>0){
        const mine=m.kind===4,gravity=mine?20:m.kind===3?18:0;
        const origin=mine?{x:c.x-3*Math.sin(c.a),y:c.y+.5,z:c.z+3*Math.cos(c.a)}:from;
        const life=mine?18:flight;
        w.projectiles.push({...origin,a,pitch:angle,kind:m.kind,life,duration:life,gravity,
          owner:c,vx:dx*g.speed,vy:dy*g.speed+gravity*flight*.5,vz:dz*g.speed,amount});
      }else{
        const hit=trace(w,c,from.x,from.y,from.z,dx,dy,dz,g.range);
        if(hit.victim)hurt(w,hit.victim,c,amount,from,'gun');
        if(hit.prop)w.props.damage(hit.prop,c,amount);
        const start=Math.min(1.45,hit.d);
        event(w,'tracer',c,{x:from.x+start*dx,y:from.y+start*dy,z:from.z+start*dz,
          tx:hit.x,ty:hit.y,tz:hit.z,color:c.team===w.cars[0].team?0xffed96:0xff7155});
      }
    }
  }
}

function projectiles(w,dt) {
  for(let i=w.projectiles.length-1;i>=0;i--){
    const p=w.projectiles[i],g=guns[p.kind];
    const t=Math.min(p.life,dt);
    p.life-=dt;
    let detonate=p.life<=0;
    if(p.kind===4){
      if(!p.resting){
        p.vy-=p.gravity*t;
        const fall=-p.vy*t;
        const allowed=wall(w,p.x,p.z,0,0,fall,.22,p.y,-1,true);
        p.y-=allowed;
        if(allowed<fall)p.resting=true;
      }
      if(p.life<17.45)for(const c of w.cars){
        if(c.hp>0&&c.team!==p.owner.team&&range3(c,p)<3.3&&sight(w,p,c.x,c.y+1,c.z)){
          detonate=true;break;
        }
      }
    }else{
      const vy=p.vy-p.gravity*t*.5;
      const speed=Math.hypot(p.vx,vy,p.vz),reach=speed*t;
      const hit=trace(w,p.owner,p.x,p.y,p.z,p.vx/speed,vy/speed,p.vz/speed,reach,.22);
      p.x=hit.x;p.z=hit.z;p.y=hit.y;p.vy-=p.gravity*t;
      p.pitch=Math.atan2(p.vy,Math.hypot(p.vx,p.vz));
      if(hit.prop||hit.victim||hit.d+1e-6<reach)detonate=true;
    }
    if(!detonate)continue;
    w.projectiles.splice(i,1);
    event(w,'blast',p,{y:p.y,radius:g.blast,owner:p.owner,amount:p.amount});
    for(const c of w.cars){
      if(c.hp<=0||(c!==p.owner&&c.team===p.owner.team))continue;
      const dx=c.x-p.x,dy=c.y+1-p.y,dz=c.z-p.z,d=Math.hypot(dx,dy,dz);
      if(d>=g.blast||!sight(w,p,c.x,c.y+1,c.z))continue;
      const scale=1-d/g.blast;
      const push=13*scale/Math.max(d,1);
      knock(c,dx*push,Math.max(0,dy)*push+3.8*scale,dz*push);
      hurt(w,c,p.owner,p.amount*(1-.88*d/g.blast)*(c===p.owner ? .32 : 1),p,'blast');
    }
  }
}

function pulse(w,c,dt) {
  const chief = bosses[w.round.number];
  c.pulse -= dt;
  if (c.pulse<=1.8 && c.pulse+dt>1.8) event(w,'danger',c,{radius:c.radius});
  if (c.pulse>0) return;
  c.pulse = c.hp/c.stats.hp<=chief.threshold ? 4 : 7;
  event(w,'blast',c,{radius:c.radius});
  for (const car of w.cars) {
    // Damage follows the warning ring. A well-timed jump clears its leading edge.
    if (car.team!==c.team && car.hp>0 && Math.abs(car.y-c.y)<2.5 &&
        distance(c,car)<c.radius && hasSight(w,c,car))
      hurt(w,car,c,chief.pulseDamage,c,'pulse');
  }
}

function useful(c,p) {
  return p.type==='repair' ? c.hp<c.stats.hp*.68 :
    p.type==='boost' ? c.boost<1 : p.type==='ammo' && c.weapons.some(m=>m.ammo<Math.min(4,m.capacity));
}
function loot(w) {
  for (let i=w.respawns.length-1;i>=0;i--) {
    const p = w.respawns[i];
    if (p.when<=w.time) { w.respawns.splice(i,1); w.pickups.push(p); }
  }
  for (let i=w.pickups.length-1;i>=0;i--) {
    const p = w.pickups[i];
    for (const c of w.cars) {
      if (c.hp<=0 || c.y>1.9 || Math.abs(c.x-p.x)>3.4 || distance(c,p)>3.4 || !open(w,p,c)) continue;
      if (c.id && !useful(c,p)) continue;
      let amount = 0;
      if (p.type==='scrap') amount = 9+Math.floor(Math.random()*9);
      if (p.type==='boost') { if (c.boost===c.stats.boost) continue; c.boost=c.stats.boost; c.boostReady=0; }
      if (p.type==='repair') {
        if (c.hp>=c.stats.hp) continue;
        amount=Math.min(c.stats.hp*.2,c.stats.hp-c.hp);
        c.hp+=amount;
      }
      if (p.type==='ammo') {
        if (c.weapons.every(m=>m.ammo===m.capacity)) continue;
        for (const m of c.weapons) { m.ammo = m.capacity; m.reload = 0; }
      }
      event(w,'pickup',c,{what:p.type,amount});
      w.pickups.splice(i,1);
      if (p.permanent) { p.when = w.time+22; w.respawns.push(p); }
      break;
    }
  }
}

function select(w,c) {
  const brain = c.brain;
  let best = -Infinity, foe = null;
  const depots=c.team===w.cars[0].team?w.props?.depots:null;
  if(brain.depot?.hp>0 && depots?.includes(brain.depot) && brain.lockUntil>w.time)return brain.depot;
  for (const other of w.cars) {
    if (other.hp<=0 || other.team===c.team) continue;
    if (other.id === brain.victim && brain.lockUntil > w.time) return other;
    const d = range3(c,other);
    const rating = -d + 23*(1-other.hp/other.stats.hp) + (hasSight(w,c,other)?41:0)
      + (other.id===brain.victim?19:0) + (d<guns[c.kit.primary].range?10:0);
    if (rating>best) { best=rating; foe=other; }
  }
  // Give allies a route to the objective, even between reinforcement waves.
  // A nearby attacker can still take priority over a distant fuel tank.
  let depot=null;
  if(depots) for(const tank of depots){
    if(tank.hp<=0)continue;
    const d=range3(c,tank);
    const rating=55-d+(hasSight(w,c,tank)?50:0)+(brain.depot===tank?19:0);
    if(rating>best){best=rating;foe=depot=tank}
  }
  brain.depot=depot;
  if (foe) {
    brain.victim = depot?-1:foe.id; brain.lockUntil = w.time+.72;
  }
  return foe;
}

function route(w,c,foe,d,visible) {
  const brain = c.brain;
  let goal = foe, best = 40;
  for (const p of w.pickups) {
    if (!useful(c,p)) continue;
    const range = distance(c,p);
    if (range<best && open(w,c,p,1.8)) { best=range; goal=p; }
  }
  if (goal === foe && visible && !c.boss) {
    // Marksmen drive past rather than ram. Scavengers break contact at low HP.
    const escape = brain.style===2 && c.hp < c.stats.hp*.4 && w.time>brain.nextEscape;
    if (escape || (brain.style===1 && d<17 && w.time>brain.nextEscape)) {
      let best = -Infinity;
      for (const point of w.nodes) {
        const dist = distance(c,point);
        if (dist>55 || dist<10 || !open(w,c,point,2.5)) continue;
        const value = distance(point,foe) - dist*.34 + Math.cos(c.a-toward(c,point))*24;
        if (value>best) { brain.escape=point; best=value; }
      }
      brain.escapeUntil = w.time+1.7;
      brain.nextEscape = w.time+8;
    }
    if (brain.escape && w.time<brain.escapeUntil) goal=brain.escape;
    else if (brain.style!==0 && d<24) {
      const a = toward(c,foe), side = c.id%2 ? -10 : 10;
      const point = {x:foe.x+Math.cos(a)*side, z:foe.z+Math.sin(a)*side};
      if (open(w,c,point,2.5)) goal=point;
    }
  }
  return detour(w,c,goal);
}

function decide(w,c) {
  const brain=c.brain, skill=w.round.skill;
  if (w.time<brain.next) {
    brain.intent.jumpPressed=false;
    brain.intent.jump=w.time<brain.holdJump;
    return brain.intent;
  }
  brain.next = w.time + .21 - .12*skill + Math.random()*.025;
  const foe = select(w,c);
  const cmd = brain.intent = {turn:0,throttle:0,pitch:0,roll:0,aim:c.a,jump:false,jumpPressed:false};
  if (!foe) { c.lock=c.lockDepot=null;return cmd; }
  const d = range3(c,foe), visible = hasSight(w,c,foe);
  const goal = route(w,c,foe,d,visible);
  const angle = delta(toward(c,goal),c.a), angleSize = Math.abs(angle);
  const ahead = wall(w,c.x,c.z,Math.sin(c.a),-Math.cos(c.a),55,1.55);
  const corner = Math.min(1,angleSize/1.6);
  let desired = c.stats.speed*(.69+.17*skill)*(1-.82*corner);
  if (goal!==foe) desired = Math.min(desired,7+distance(c,goal)*.7);
  desired = Math.min(desired, Math.max(5,Math.sqrt(ahead*2*c.stats.brake*.65)));
  cmd.turn = clamp(angle/.56,-1,1);
  cmd.throttle = c.speed > desired + 1 ? -.86 : 1;
  cmd.drift = (angleSize>1.05 && c.speed>5) || (ahead<9 && c.speed>9);
  cmd.boost = angleSize<.13 && ahead>35 && distance(c,goal)>48 && c.boost>1;
  if (ahead<3.8 && Math.abs(cmd.turn)<.5) cmd.turn = c.id%2 ? 1:-1;

  // Short reverse turn at a dead end. A second watchdog handles cars wedged
  // together that can still move a little but haven't reached the next street.
  if (w.time > brain.back && (c.stuck>.55 || (ahead<2.45 && c.speed<3 && c.speed>=0))) {
    brain.reverse = cmd.turn>=0 ? -1 : 1;
    brain.back = w.time+.86;
    c.stuck=0;
  }
  if (w.time<brain.back) {
    cmd.throttle=-1; cmd.turn=brain.reverse; cmd.boost=false; cmd.drift=false;
  }
  if (Math.hypot(c.x-brain.markX,c.z-brain.markZ)>8 || visible) {
    brain.markX=c.x; brain.markZ=c.z; brain.markTime=w.time;
  } else if (w.time-brain.markTime>5 && w.time>c.recoverReady) {
    recover(w,c);
  }

  // Hop out of danger or over a low obstacle. Don't hold steering hard in
  // flight: it turns the entire car, not just its wheels.
  if (c.onWall || (c.grounded && w.time>brain.leap &&
      ((c.speed>10 && ahead<7 && angleSize<.5) ||
       (visible && d<14 && w.time>2.5 && Math.random()<.025+.025*skill)))) {
    brain.leap=w.time+3.8;brain.holdJump=w.time+.105;
    cmd.jump=true;cmd.jumpPressed=true;
  }
  if (!c.grounded || c.onWall) {
    cmd.turn=clamp(angle*.46,-.42,.42);
    cmd.boost=!c.onWall && c.airTime<.39 && angleSize<.16 && ahead>22 && c.boost>.4;
    cmd.drift=false;
    cmd.pitch=0;
  }
  const gun = guns[c.kit.primary];
  const noise = (Math.random()*2-1) * DEG * (5.6-4.15*skill);
  cmd.aim = toward(muzzle(c),foe) + noise;
  c.lockDepot = visible ? brain.depot : null;
  c.lock = visible&&!c.lockDepot ? foe.id : null;
  if (visible && w.time>brain.start) {
    const rage = c.boss && c.hp<c.stats.hp*.5;
    const salvo = !c.boss || w.time%3.5 < (rage ? 2.55 : 1.9);
    cmd.fire = salvo && d<gun.range && (rage || Math.random() < .58+.38*skill);
    if (c.kit.secondary!=null) {
      const alt = guns[c.kit.secondary];
      cmd.alt = alt.kind===4 ? d<21 && Math.cos(c.a-cmd.aim)<-.1 :
        d>alt.blast+1 && d<alt.range && (!c.boss || !salvo) && Math.random()<.13+.28*skill;
    }
  }
  return cmd;
}

function prepareCar(w,c) {
  initMotion(c);orient(c);
  c.lock=c.lockDepot=null; c.weapons=[]; c.contacts=[]; c.stuck=0; c.recoverReady=0;
  c.nextCrash=0; c.boostReady=0; c.shockReady=0;
  syncWeapons(c);
  if (c.boss) { c.pulse=6; c.radius=bosses[w.round.number].radius; }
  if (c.id) c.brain = {
    victim:-1,depot:null,next:0,leap:w.time+1,holdJump:0,back:0,lockUntil:0,nextEscape:0,
    markX:c.x,markZ:c.z,markTime:w.time,
    start:w.time+1.55-w.round.skill+.24*Math.random(),
    style:c.boss ? 0 : Math.floor(Math.random()*4)
  };
}

export class Battle {
  constructor(cars,round,arena=createArena({size:'large',layout:'foundry'})) {
    this.arena=arena;
    this.ramps=arena.ramps.map(r=>({...r,sin:Math.sin(r.a),cos:Math.cos(r.a)}));
    this.cars = cars;
    this.round = round;
    this.teams = cars.some(c => c.id !== 0 && c.team === cars[0].team);
    // Solo missions put the whole gang on one driver. Reduce incoming damage
    // further once that gang carries both guns and explosives.
    this.incoming=!this.teams && cars.length>2 && cars.slice(1).every(c=>c.team===cars[1].team) ?
      (round.budget>1 ? .48 : .92)/Math.sqrt(cars.length-1) : 1;
    this.time = 0;
    this.events = []; this.projectiles = []; this.pickups = []; this.respawns = [];
    this.bounds = arena.blocks.map(b=>({h:b.h,left:b.x-b.w*.5,right:b.x+b.w*.5,top:b.z-b.d*.5,bottom:b.z+b.d*.5}));
    roads(this);
    for (const c of cars) prepareCar(this,c);
    // Keep items on a drivable surface and away from spawn positions and pads.
    const slots=this.nodes.filter(n=>arena.pads.every(p=>distance(p,n)>p.r+1)&&cars.every(c=>distance(c,n)>7));
    const count=Math.min(slots.length,Math.round(arena.edge/11)+2);
    for(let i=0;i<count;i++){
      const n=slots[Math.floor((i*slots.length/count+round.number*5)%slots.length)];
      this.pickups.push({x:n.x,z:n.z,type:['repair','ammo','boost'][i%3],permanent:true});
    }
  }
  visible(a,b) { return hasSight(this,a,b); }
  reset(c=this.cars[0]) { recover(this,c); }
  damage(car,owner,amount,origin,cause='blast') {
    const before=car.hp;
    hurt(this,car,owner,amount,origin,cause);
    return before-car.hp;
  }
  reinforce() {
    const allies=this.cars[0].team;
    const reserves=this.cars.filter(c=>c.team!==allies&&c.hp<=0);
    if(!reserves.length)return null;
    const c=reserves[Math.floor(Math.random()*reserves.length)];
    let spawn,best=-Infinity;
    for(const p of this.arena.spawns){
      let score=Infinity;
      for(const other of this.cars){
        if(other.hp<=0)continue;
        const d=distance(p,other);
        // Stay clear of any vehicle, favor the far side from living allies.
        score=Math.min(score,other.team===allies?d:d*3);
      }
      if(score>best){best=score;spawn=p}
    }
    if(!spawn)return null;
    c.x=spawn.x;c.z=spawn.z;c.a=c.aim=spawn.a;
    c.y=c.vx=c.vy=c.vz=c.hurt=c.flash=0;
    c.hp=c.stats.hp;c.boost=c.stats.boost;
    c.kit.integrity=c.kit.armor.map(tier=>tier?1:0);
    prepareCar(this,c);
    for(const other of this.cars){
      other.contacts[c.id]=0;
      if(other.lock===c.id)other.lock=null;
      if(other.brain?.victim===c.id){other.brain.victim=-1;other.brain.next=0}
    }
    return c;
  }
  step(dt,controls) {
    this.time += dt;
    for (const c of this.cars) {
      c.hurt = Math.max(0,c.hurt-dt);
      c.flash = Math.max(0,c.flash-dt);
      if (c.hp<=0) continue;
      const cmd = c.id ? decide(this,c) : controls;
      drive(this,c,cmd,dt);
    }
    for (let i=0;i<this.cars.length;i++) {
      const a = this.cars[i];
      for (let j=i+1; j<this.cars.length && a.hp>0; j++) {
        const b = this.cars[j];
        if (b.hp>0) carContact(this,a,b);
      }
      if (a.hp>0) constrain(this,a);
    }
    for (const c of this.cars) {
      if (c.hp<=0) continue;
      attack(this,c,c.id ? c.brain.intent : controls,dt);
      if (c.boss) pulse(this,c,dt);
    }
    projectiles(this,dt);
    loot(this);
  }
}
