// All positions are shared by the renderer, collision code, radar and driving AI.
import {blocks as district} from './data.js';

const dimensions={compact:[76,20],standard:[102,28],large:[150,28]};
const PI=Math.PI;

function layoutBlocks(layout,p,outer){
    // Compact keeps the same intersections and side alleys with a tighter pitch.
    const s=p/28;
    const blocks=[];
    for(const b of district){
        if(!outer && (Math.abs(b.x)>80 || Math.abs(b.z)>80))continue;
        const ring=Math.abs(b.x)>80 || Math.abs(b.z)>80;
        if(layout==='foundry' || (layout==='hybrid' && ring)){
            blocks.push({...b,x:b.x*s,z:b.z*s,w:b.w*s,d:b.d*s,
                h:b.style===4?b.h:Math.round(b.h*(layout==='foundry'?.9:.66)*(.6+.4*s))});
        }
    }
    if(layout==='foundry')return blocks;
    function block(x,z,w,d,h,style,cargo=false){
        blocks.push({x:x*p,z:z*p,w:w*p,d:d*p,h,style,cargo});
    }
    for(const k of [-1,1]){
        if(layout==='hybrid'){
            // Corner workshops and loading bays leave room to bank around a flank.
            block(k*2,2,1.06,.99,k<0?12:16,k<0?1:3);
            block(k*2,-2,1.06,.99,k<0?15:11,k<0?2:0);
            block(k*2.2,0,.84,1.07,k<0?19:14,k<0?0:1);
            block(0,k*2,.96,.69,k<0?8:9,k<0?3:2);
            block(k*1.52,-k*.34,.22,.43,2.52,4,true);
            block(k*.53,k*.47,.46,.11,1.8,4);
        }else{
            // Stunt park. Staggered stacks give low sight breaks and flat landing decks.
            block(k*2,k*2,.96,.55,3.4,4,true);
            block(-k*2,k*2,.54,.88,2.7,4,true);
            block(k*2,0,.69,.98,4.7,4,true);
            block(k*.19,k*2,.88,.49,2.6,4,true);
            block(k*.46,-k*.36,.54,.09,1.34,4);
            if(outer){
                for(const j of [-4,-2,0,2,4]){
                    block(k*4,j,.83,.65,j?3.6:6,4,true);
                    if(Math.abs(j)<4)block(j,k*4,.65,.83,j?2.8:4,4,true);
                }
            }
        }
    }
    return blocks;
}

// Adaptation of Crash Crew's Salvage Yard. Dimensions are in the 72m yard's
// coordinates. The paired cans share a collider. A short gap after each lip
// gives the front axle time to clear the platform before meeting its edge.
function salvageYard(arena,intensity,padsEnabled){
    const {blocks,ramps,pads}=arena;
    const s=arena.pitch/20,outer=arena.size==='large';
    const solid=(x,z,w,d,h,extra)=>blocks.push({x:x*s,z:z*s,w:w*s,d:d*s,h,style:4,...extra});
    const can=(x,z,across,paint,layers=1,pair=false)=>{
        const w=pair?6.4:3.2;
        solid(x,z,across?12:w,across?w:12,3.2*layers,{cargo:true,paint,layers,pair});
    };
    const launch=(x,z,a,w,d,h)=>ramps.push({x:x*s,z:z*s,a,w:w*s,d:d*s,h:h*Math.sqrt(s)});
    const pad=(x,z)=>pads.push({x:x*s,z:z*s,r:2.35});
    solid(0,0,18,18,3.25,{platform:true});
    for(const k of [1,-1]){
        const a=k>0?0:PI;
        if(intensity){
            launch(-20*k,11*k,a,9.6,10.8,3.56);
            launch(0,19*k,a,10,14,4);
            launch(-19*k,0,k*PI/2,8.6,14,4);
            if(intensity===2)launch(0,(outer?92:59)*k,a+PI,32,11,4.95);
        }
        for(const j of [-1,1]){
            can(45.6*j,14*k,false,k+j+2,1,true);
            // Preserve the continuous +/-20m takeoff and landing lanes.
            can(30*j,46*k,true,k===j?4:2);
            can(30*j,53*k,true,j>0?3:1,k>0?1:2);
            can(44*j,53*k,true,j>0?5:0,k>0?2:1);
            can(61*j,56*k,false,k===j?2:0);
            if(intensity)launch(45.6*j,30*k,a,7.6,14,3.5);
            if(outer){
                can(83*j,31*k,false,k===j?4:1,2);
                can(31*j,83*k,true,k===j?5:0,1,true);
                can(78*j,78*k,true,k===j?3:2,2);
                if(intensity===2)launch(78*j,62*k,a+PI,9.6,16,5);
            }
        }
        solid(32*k,-24*k,5.8,3.6,2.83,{wreck:true});
        solid(-60*k,23*k,5.7,3.8,2.83,{wreck:true});
        if(padsEnabled){
            pad(-20*k,20*k);
            pad(0,46*k);
            pad(60*k,0);
            pad(-45.6*k,42*k);
            pad(-20*k,-52*k);
            if(outer){
                pad(60*k,75*k);pad(78*k,0);pad(-78*k,43*k);
            }
        }
    }
}

export function createArena(settings={}){
    const layout=['hybrid','park','foundry','salvage'].includes(settings.layout)?settings.layout:'hybrid';
    const size=['compact','standard','large'].includes(settings.size)?settings.size:'compact';
    const [edge,p]=dimensions[size],outer=size==='large';
    const bank=7,wallHeight=28,ceiling=54;
    const blocks=layout==='salvage'?[]:layoutBlocks(layout,p,outer);
    const ramps=[],pads=[],spawns=[];
    // A mirrored grid supports both free-for-all and team layouts. Start zero
    // points directly at the first take-off. Wingmen have separate approaches.
    for(const k of [1,-1]){
        const start=k===1?0:PI;
        spawns.push({x:-k*p,z:k*p*1.42,a:start},
            {x:k*p,z:k*p,a:start-PI/2},
            {x:-k*p*3,z:k*p*2.04,a:start},
            {x:k*p*3,z:k*p*1.86,a:start});
    }
    const intensity=[0,1,2].includes(settings.ramps)?settings.ramps:1;
    const arena={layout,size,pitch:p,edge,bank,wallHeight,ceiling,blocks,ramps,pads,spawns,practice:!!settings.practice};
    if(layout==='salvage'){
        salvageYard(arena,intensity,settings.pads!==false);
        return arena;
    }
    function kick(x,z,a,power=1){
        const w=p===20?9.6:11.6,d=p===20?14.5:18;
        ramps.push({x:x*p,z:z*p,a,w,d,h:d*(layout==='park'?.36:.32)*power});
    }
    // Launched cars have a clear road all the way to the opposite bank.
    if(intensity){
        for(const k of [1,-1]){
            const a=k===1?0:PI;
            kick(-k,0,a);
            if(layout!=='foundry'||intensity===2)kick(2*k,k,-k*PI/2,.84);
            if(intensity===2){
                kick(-2*k,k,k*PI/2,.84);
                kick(-3*k,0,a,.93);
            }
            if(layout==='park')kick(k,2*k,a+PI,.85);
            if(outer)kick(-3*k,4*k,a,.98);
            if(outer && intensity===2)kick(-4*k,-3*k,k*PI/2);
        }
    }
    if(settings.pads!==false){
        const add=(x,z)=>pads.push({x:x*p,z:z*p,r:2.35});
        for(const k of [1,-1]){
            add(-k,.81*k);
            add(0,-k);
            add(3*k,k);
            add(-3*k,k);
            add(-k,-2.72*k);
            if(outer){
                add(k,4*k);
                add(-3*k,3*k);
                add(4*k,k);
                add(-4.84*k,-k);
            }
        }
    }
    return arena;
}
