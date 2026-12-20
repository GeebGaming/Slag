import {createArena} from '../src/arena.js';
import {initMotion,moveCar,constrain,kickOff,resetFlip} from '../src/flight.js';
import {makeCar} from '../src/progression.js';
import {Vector3} from 'three';
import assert from 'node:assert/strict';
let car,w;
const DT=1/120;
const forward=()=>new Vector3(0,0,-1).applyQuaternion(car.q);
const up=()=>new Vector3(0,1,0).applyQuaternion(car.q);
function setup(arena={},attrs={},model=0){
 const ar=createArena(arena);
 if(!arena.layout){
   ar.edge=100;ar.blocks=[];ar.ramps=[];ar.pads=[];ar.spawns=[{x:0,z:0,a:0}];
 }
 w={arena:ar,events:[],time:0,bounds:ar.blocks.map(b=>({left:b.x-b.w/2,right:b.x+b.w/2,top:b.z-b.d/2,bottom:b.z+b.d/2,h:b.h}))};
 car=Object.assign(makeCar(model),ar.spawns[0],{boostReady:0},attrs);
 initMotion(car);
}
function step(cmd={}){
 w.time+=DT;
 const input={turn:0,throttle:0,drift:false,jump:false,boost:false,jumpPressed:false,pitch:-(cmd.throttle||0),roll:0,...cmd};
 const impact=moveCar(w,car,input,DT);
 constrain(w,car);
 const {y,x,z,vx,vy,vz,q,speed,a}=car;
 assert(Number.isFinite(y+x+z+speed+vx+vy+vz+a+q.length()));
 assert(Math.abs(q.length()-1)<.001);
 assert(Math.max(Math.abs(x), Math.abs(z))<=w.arena.edge-1+.001);
 assert(y>=-.001&&y<=w.arena.ceiling-2+.001);
 return impact;
}
function dump(){
 const {x,y,z,a,vx,vy,vz,grounded,onWall,canFlip}=car;
 console.log([w.time,x,y,z,a,vx,vy,vz,...forward().toArray()].map(v=>v.toFixed(2)).join(' '),grounded?'gr':'air',onWall?'wall':'',canFlip?'canFlip':'')
}
if(process.argv[2]==='wall'){
 setup({}, {z:-76,vz:-24});
 for(let t=0;t<480;t++){
  step({throttle:1,jumpPressed:t===+process.argv[3]});
  if(t%6===0)dump();
 }
 process.exit();
}
if(process.argv[2]==='ramp'){
 setup({layout:'hybrid'});
 for(let t=0;t<500;t++){
  step({throttle:1});
  if(t%12===0)dump();
 }
 console.log(w.events);
 process.exit();
}
if(process.argv[2]==='jump'){
 setup();
 for(let t=0;t<600;t++){
  step({throttle:t<45?-1:0,jumpPressed:t===0,jump:t<23,boost:t<200});
  if(t%12===0)dump();
 }
 console.log(w.events);
 process.exit();
}
for (const press of [false,true]){
 for (const mode of ['single','double','left','right','forward','back','diag','roll']){
 setup();
 let max=0;
 for(let t=0;t<440;t++){
   const d=mode==='right'||mode==='diag'?1:mode==='left'?-1:0;
   const f=mode==='forward'||mode==='diag'?1:mode==='back'?-1:0;
   step({jumpPressed:t===0||mode!=='single'&&t===30,jump:t<22&&press,turn:t===30?d:0,throttle:t===30?f:0,roll:t===30&&mode==='roll'?1:0});
   max=Math.max(max,car.y);
 }
 console.log('press',press,mode,max.toFixed(2),car.x.toFixed(2),car.z.toFixed(2),w.events.map(e=>e.type).join(','));
 assert(car.grounded&&car.y===0);
 assert(up().y>.99);
 assert(w.events.filter(e=>e.type==='jump'||e.type==='flip').length===(mode==='single'?1:2));
 }
}
let maxHeight=0,wallFound=0,flipRefilled=0;
for(const layout of ['hybrid','park','foundry','salvage'])for(const size of ['compact','standard','large'])for(const boost of [false,true])for(const pads of [false,true])for(let i=0;i<5;i++){
 setup({layout,size,pads}, {}, i);
 let bestHeight=0,launched=false,air=false,wall=false;
 for(let t=0;t<450;t++){
   const grounded=car.grounded;
   step({throttle:1,boost});
   if(grounded&&!car.grounded&&!launched){
      if(layout==='salvage')console.log(layout,size,i,car.z,car.vy);else assert(car.z<0&&car.z>-12);assert(car.vy>10);launched=true;
   }
   if(car.airTime>1.4&&car.canFlip)flipRefilled++;
   bestHeight=Math.max(bestHeight,car.y);
   if(car.onWall)wall=true;
 }
 assert(launched);maxHeight=Math.max(maxHeight,bestHeight);assert(bestHeight>6);if(wall)wallFound++;
}
console.log('Ramp',maxHeight,wallFound,flipRefilled);
for(const speed of [5,15,25,38,50]){
 setup({}, {z:-91,vz:-speed});
 let stuck=false;
 for(let t=0;t<480;t++){
   const old=car.onWall;
   step({throttle:1,jumpPressed:old&&!stuck});
   if(old&&!stuck){
      assert(!car.grounded);assert(car.vz>-speed);stuck=true;
   }
 }
 assert(stuck);
}
console.log('Wall jumps OK');
setup({}, {z:0,y:11.2,vy:-23});
w.bounds=[{left:-5,right:5,top:-5,bottom:5,h:10}];
for(let t=0;t<60;t++)step();
assert(car.grounded);assert(car.y===10);
for(let t=0;t<240;t++)step({throttle:1});
assert(car.y===0);
console.log('Roof OK');
for(const layout of ['hybrid','park','foundry','salvage'])for(const size of ['compact','standard','large']){
 setup({layout,size,ramps:2,practice:true});
 let ctrl={};
 for(let t=0;t<30000;t++){
   if(t%60===0)ctrl={turn:Math.random()*2-1,throttle:Math.random()>.2?1:-1,drift:Math.random()>.8,jumpPressed:Math.random()>.78,roll:Math.random()>.75?1:0,boost:Math.random()>.45};
   step(ctrl);ctrl.jumpPressed=false;
 }
 console.log('Fuzz',layout,size,'OK');
}
// Ceiling sticks on tire-first contact and drops with a spare flip.
setup({}, {y:51.8,vy:18});
car.q.setFromAxisAngle(new Vector3(0,0,1),Math.PI);
step();step();
assert(car.grounded&&car.onWall&&car.y===52);
for(let i=0;i<95;i++)step();
assert(!car.grounded&&car.canFlip&&car.vy<0);
console.log('Ceiling OK');
// Near touchdown, directional second jump turns into a wave dash.
setup({}, {y:.45,vy:-8});
step({jumpPressed:true,throttle:1});
for(let i=0;i<10;i++)step();
assert(car.grounded&&car.vz<-14&&car.canFlip);
console.log('Wave dash OK');
// Hold clock for powered jump, double jump unavailable after 1.35 seconds.
setup();
for(let i=0;i<166;i++)step({jumpPressed:i===0,jump:true});
assert(!car.grounded&&!car.canFlip);
step({jumpPressed:true});
assert(w.events.length===1);
console.log('Airborne flip timer OK');
// Air steer and coast
for (const axis of ['roll','pitch','turn']){
 setup({practice:true},{y:21});
 for(let i=0;i<44;i++)step({[axis]:1});
 if(axis==='turn')assert(forward().x>.79);
 if(axis==='pitch')assert(forward().y>.8);
 if(axis==='roll')assert(up().x>.9);
}
console.log('Air axes OK');
setup({practice:true});
for(let i=0;i<150;i++)step({jumpPressed:i===0,jump:i<23,throttle:i<42?-1:0,boost:true});
assert(car.vy>24&&car.y>21);
assert(car.boost===car.stats.boost);
console.log('Flight OK');
for(let side=0;side<4;side++){
 const a=side*Math.PI*.5;
 setup({}, {z:-76*Math.cos(a),x:76*Math.sin(a),a,vz:-24*Math.cos(a),vx:24*Math.sin(a)});
 let wall=false,air=false;
 for(let i=0;i<480;i++){
   step({throttle:1});
   wall ||= car.onWall;
   air ||= !car.grounded;
 }
 assert(wall&&air&&car.grounded&&Math.cos(a-car.a)<-.999);
}
console.log('Wall lip recovery OK');
