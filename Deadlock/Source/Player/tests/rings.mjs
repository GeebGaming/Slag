import {makeFleet,newProfile,newRun} from '../src/progression.js';
import {Scene} from 'three';
import {Battle} from '../src/combat.js';
import {Props} from '../src/props.js';
import {Stunts} from '../src/stunts.js';
import {createArena} from '../src/arena.js';
import {rounds} from '../src/data.js';
import assert from 'node:assert/strict';
let hit=0,miss=0,firstFail=[];
for(const layout of ['hybrid','foundry','park','salvage'])
for(const size of ['compact','standard','large'])
for(const boost of [false,true])
for(let model=0;model<5;model++){
 const p=newProfile(),r=newRun(model,false,12),a=createArena({layout,size,practice:true});a.gates=true;
 const fleet=makeFleet(r,p,a),b=new Battle(fleet,rounds[0],a),c=fleet[0],scene=new Scene();
 const gates=new Stunts(scene,a),props=new Props(scene,b,'practice');
 assert.equal(fleet.length,1);assert(gates.gates.length>0);
 let maxY=0;
 for(let j=0;j<375;j++){
    b.step(1/120,{throttle:1,pitch:-1,turn:0,boost});
    props.update(1/120);
    maxY=Math.max(maxY,c.y);
    b.events.length=0;
    if(gates.update(c,b.time))break;
 }
 assert(c.hp===c.stats.hp&&c.boost===c.stats.boost);assert(maxY>3);
 if(gates.total)hit++;else{miss++;firstFail.push({layout,size,model,boost,maxY})}
 props.dispose();gates.dispose();
 assert.equal(scene.children.length,0);
}
console.log('Ring approaches',{hit,miss},firstFail.slice(0,5));assert.equal(hit,120);
