import {Props} from '../src/props.js';
import {makeCar} from '../src/progression.js';
import {Battle} from '../src/combat.js';
import {createArena} from '../src/arena.js';
import {Scene} from 'three';
import {strict as assert} from 'node:assert';
let cases=0,positions=0,fail=0,min=999;
const scene=new Scene(),dt=1/120;
function play(layout='hybrid',size='compact',ramps=2,pads=true,number=1,goal='demo'){
 const arena=createArena({layout,size,ramps,pads}),c=makeCar(0);
 Object.assign(c,arena.spawns[0]);
 const b=new Battle([c],{number,skill:.5},arena);
 const props=new Props(scene,b,goal);
 return {b,c,props};
}
for(const layout of ['hybrid','foundry','park','salvage'])for(const size of ['compact','standard','large'])for(const ramps of [0,1,2])for(const pads of [true,false])for(let number=1;number<=10;number++){
 const {b,c,props}=play(layout,size,ramps,pads,number);
 cases++;
 if(props.left!==3){if(fail++<3)console.log('FAIL',layout,size,ramps,pads,number,props.left,props.items.length)}
 min=Math.min(min,props.items.length);
 for(const p of props.items){
  positions++;
  assert(b.bounds.every(r=>p.x+p.w<r.left||p.x-p.w>r.right||p.z+p.d<r.top||p.z-p.d>r.bottom));
  assert(b.arena.spawns.every(s=>Math.hypot(p.x-s.x,p.z-s.z)>9));
  assert(b.arena.pads.every(s=>Math.hypot(p.x-s.x,p.z-s.z)>s.r+1.5));
  assert(b.ramps.every(r=>Math.abs((p.x-r.x)*r.sin-(p.z-r.z)*r.cos)>r.d*.5+Math.max(p.w,p.d)||Math.abs((p.x-r.x)*r.cos+(p.z-r.z)*r.sin)>r.w*.5+Math.max(p.w,p.d)));
  assert(props.trace(p.x,12,p.z,0,-1,0,22)?.prop===p);
  assert(props.trace(p.x-2-p.w,p.h*.6,p.z,1,0,0,2.5)?.prop===p||p.kind==='barrel');
 }
 props.dispose();assert(!b.props);assert(!scene.children.length);
}
console.log({cases,positions,fail,min});assert.equal(fail,0);
{
 const {b,c,props}=play();
 const depot=props.depots[0],init=depot.hp;
 props.damage(depot,{team:1},500);assert.equal(init,depot.hp);
 props.damage(depot,{id:1,team:0},5);assert.equal(init-5,depot.hp);
 c.x=depot.x;c.z=depot.z+3.7;
 const cmd={turn:0,throttle:0,fire:true};
 let pickups=0;
 for(let i=0;i<650;i++){
  b.step(dt,cmd);props.update(dt);
  if(i===0)assert.equal(c.lockDepot,depot);
  pickups+=b.events.filter(e=>e.type==='pickup').length;
  b.events.length=0;
  if(props.left<3){console.log('destroyed via aimed primary',i);break}
 }
 assert.equal(props.left,2);
 assert.equal(pickups,1);
 const depot2=props.depots[0];
 c.x=depot2.x;c.z=depot2.z+3.7;c.vz=c.vx=c.vy=c.y=0;c.hp=c.stats.hp;
 c.kit.secondary=2;
 for(let i=0;i<480;i++){
  b.step(dt,{turn:0,throttle:0,alt:true});props.update(dt);
  b.events.length=0;
  if(props.left<2){console.log('destroyed via aimed rockets',i);break}
 }
 assert.equal(props.left,1);
 const depot3=props.depots[0];
 c.x=depot3.x;c.z=depot3.z+3.5;c.vz=-46;c.vx=c.vy=c.y=0;
 const hp=depot3.hp;props.update(dt);assert(depot3.hp<hp);
 b.events.push({type:'shockwave',x:depot3.x,y:0,z:depot3.z,radius:9,amount:200,owner:c});
 props.update(dt);assert.equal(props.left,0);
 props.dispose();
}
{
 const {b,c,props}=play('park','standard',2,true,3,'wipe');
 assert.equal(props.left,0);
 const barrels=props.items.filter(p=>p.kind==='barrel'),crates=props.items.filter(p=>p.kind==='crate');
 const p=barrels[0];c.x=p.x;c.z=p.z+2.5;c.vz=-15;
 props.update(dt);
 assert(!p.hp);assert(!barrels[1].hp);assert(c.hp<c.stats.hp);
 b.events.length=0;
 c.x=crates[0].x;c.z=crates[0].z;c.hp=60;
 props.update(dt);assert.equal(c.hp,83);assert.equal(crates[0].hp,0);
 c.x=crates[1].x;c.z=crates[1].z;c.hp=125;
 props.update(dt);assert(b.events.some(e=>e.what==='scrap'&&e.amount>0));
 props.dispose();
}
console.log('Done');
