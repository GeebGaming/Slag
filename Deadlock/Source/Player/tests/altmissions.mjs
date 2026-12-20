import assert from 'node:assert/strict';
import {Battle} from '../src/combat.js';
import {makeFleet,newRun,newProfile,makeCar,grant,offers} from '../src/progression.js';
import {rounds} from '../src/data.js';
import {createArena} from '../src/arena.js';
import {initMotion} from '../src/flight.js';
const step=1/120, neutral={throttle:0, turn:0, drift:false, boost:false, jump:false,jumpPressed:false,roll:0,pitch:0,fire:false,alt:false,aim:null,assist:true};
let seed=1999;
Math.random=()=>(seed=(Math.imul(seed,1664525)+1013904223)>>>0)/4294967296;
function make(round=1,teams=false,opts={},goal='demo',model=0){
    const p=newProfile(),r=newRun(model,teams),arena=createArena(opts);
    if(round>1){
        const player=makeFleet(r,p,arena)[0];
        for(let i=1;i<round;i++){
            r.index=i;r.completed=i;
            const p1=offers(r,p),p2=offers(r,p);
            grant(r,player,p1[0]);grant(r,player,p2[1]);
            r.health=null;
        }
    }
    r.goal=goal;r.index=round;const cars=makeFleet(r,p,arena);
    const w=new Battle(cars,rounds[round-1],arena);return w;
}
function range(m=0){
    const w=make(1,false,{},'demo',m),[c,f]=w.cars;w.cars.length=2;
    w.bounds.length=w.ramps.length=w.pickups.length=w.arena.pads.length=0;
    Object.assign(c,{x:0,y:0,z:5,a:0,aim:0});
    Object.assign(f,{x:0,y:0,z:-10,id:1,team:1,a:Math.PI,aim:Math.PI});
    initMotion(c);initMotion(f);
    f.brain.intent={...neutral,aim:Math.PI};f.brain.next=120;
    return [w,c,f];
}
function gains(data){
    const [w,c,f]=range();
    w.step(step,{...neutral,fire:true,...data});
    return f.stats.hp-f.hp;
}
assert(Math.abs(gains({aim:0})/gains({})-1.3)<1e-5);
for(let i=0;i<5;i++){
 let [w,c,f]=range(i);
 w.step(step,{...neutral,alt:true});
 assert(Math.abs(w.projectiles[0].amount-[58,80,58,65,65][i]*1.15*c.stats.damage)<1e-5);
}
{
 let [w,c,f]=range();
 f.z=1;c.y=.08;c.vy=-20;initMotion(c);c.airTime=.7;
 w.step(step,neutral);
 assert(w.events.some(e=>e.type==='shockwave'));
 assert(f.hp<f.stats.hp);
 c.y=.08;c.vy=-20;initMotion(c);c.airTime=.7;
 w.step(step,neutral);
 assert.equal(w.events.filter(e=>e.type==='shockwave').length,1);
 c.hp=30;
 w.pickups.push({x:c.x,z:c.z,type:'repair',permanent:true});
 w.step(step,neutral);assert.equal(c.hp,30+.2*c.stats.hp);
 assert.equal(w.respawns[0].when,w.time+22);
}
for(const teams of [true,false]){
 let w=make(3,teams),dead=w.cars.at(-1),model=dead.model;
 assert(!w.reinforce());
 dead.hp=0;dead.vy=30;dead.weapons[0].ammo=0;dead.lock=0;dead.kit.integrity.fill(0);
 w.cars[0].contacts[dead.id]=99;w.time=99;
 let c=w.reinforce();
 assert(c===dead);
 assert.equal(c.model,model);assert.equal(c.hp,c.stats.hp);assert.equal(c.vy,0);assert.equal(c.lock,null);
 assert(c.weapons[0].ammo===c.weapons[0].capacity);assert(c.brain.start>w.time);
 assert.equal(w.cars[0].contacts[c.id],0);
 assert(!w.cars.some(a=>a!==c&&Math.hypot(a.x-c.x,a.z-c.z)<20));
 if(teams){w.cars[1].hp=0;assert(!w.reinforce())}
}
console.log('Manual 1.30x, signature 1.15x, shockwave cooldown/impact, 20% repair, 22s timer, hostile-only reinforcement identity and state passed');
if(process.argv[2]==='smalls')process.exit(0);
const {Props}=await import('../src/props.js');
const T=await import('three');
{
 let w=make(1,true),[p,ally]=w.cars;
 const scene=new T.Scene(),props=new Props(scene,w,'demo');
 assert(w.props===props);
 let depot=w.props.depots[0],prev=depot.hp;
 w.bounds.length=w.ramps.length=w.pickups.length=w.arena.pads.length=0;
 w.cars.length=2;
 Object.assign(p,{x:depot.x,y:0,z:depot.z+10,a:0,aim:0});initMotion(p);
 ally.hp=0;
 for(let i=0;i<16;i++){w.step(step,{...neutral,fire:true});props.update(step)}
 assert(p.lockDepot===depot);assert(depot.hp<prev);
 p.hp=0;ally.hp=ally.stats.hp;prev=depot.hp;
 Object.assign(ally,{x:depot.x,y:0,z:depot.z+10,a:0,aim:0});initMotion(ally);
 for(let i=0;i<240;i++){w.step(step,neutral);props.update(step)}
 assert(depot.hp<prev);
 props.dispose();
 console.log('Player and ally depot attacks passed');
}
let wins=0,demos=0,reinf=0,times=0,count=0;
for(const layout of ['hybrid','park','foundry','salvage'])for(const size of ['compact','standard','large'])for(const teams of [false,true])for(const goal of ['demo','hold']){
 const n=(count%4)*2+1,round=n===5?6:n;
 let w=make(round,teams,{layout,size},goal,0),[p]=w.cars;
 let scene=new T.Scene(),props=new Props(scene,w,goal);
 let nextwave=6;
 const cmd={...neutral,throttle:.8,fire:true,alt:true};
 const until=goal==='hold'?(round<=4?45:53):110;
 while(w.time<until){
   const lock=p.lockDepot||w.cars[p.lock];
   cmd.alt=!!lock&&Math.hypot(p.x-lock.x,p.y-lock.y,p.z-lock.z)>10;
   cmd.turn=.54*Math.cos(.75*w.time);
   cmd.jump=cmd.jumpPressed=Math.random()<.0013;cmd.boost=w.time%3<.5;
   w.step(step,cmd);props.update(step);
   for (const car of w.cars){
    assert(Number.isFinite(car.x+car.y+car.z+car.vx+car.vy+car.vz+car.hp+car.q.w+car.aim+car.aimPitch));
    assert(Math.max(Math.abs(car.x),Math.abs(car.z))<w.arena.edge);
   }
   w.events.length=0;
   if(!w.cars.some(c=>c.team===0&&c.hp>0))break;
   if(goal==='demo'&&props.left===0){wins++;demos++;break}
   if(w.time>=nextwave){if(w.reinforce())reinf++;nextwave+=6}
 }
 if(w.time>=until){if(goal==='hold')wins++;else times++}
 console.log(layout,size,teams,goal,round,Math.round(w.time),props.left,Math.round(p.hp));
 props.dispose();count++;
}
console.log({count,wins,demos,reinf,times});
