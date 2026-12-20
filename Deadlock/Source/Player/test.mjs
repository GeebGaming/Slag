import assert from 'node:assert/strict';
import {Battle} from './src/combat.js';
import {rounds,blocks,perks,guns,cars} from './src/data.js';
import {newProfile,newRun,payout,unlock,makeFleet,xp,offers,grant} from './src/progression.js';
assert.deepEqual([rounds.length,cars.length,blocks.length,perks.length,guns.length],[10,5,36,41,6]);
let seed=20261220;
const originalRandom=Math.random;
Math.random=()=>((seed=(Math.imul(seed,1664525)+1013904223)>>>0)/4294967296);
let steps=0,hits=0,roundCount=0;
for(const teams of [false,true]) for(let test=0;test<5;test++){
    const p=newProfile(),r=newRun(test,teams,test*9+17);
    for(let round=1;round<=10;round++){
        r.index=round;r.health=null;
        const fleet=makeFleet(r,p);
        assert.equal(fleet.length,rounds[round-1].grid);
        assert.equal(fleet[1].boss,round===5||round===10);
        assert.equal(fleet.filter(c=>c.team===0).length,teams?fleet.length/2:1);
        for(const car of fleet){
            assert.ok(!blocks.some(b=>Math.abs(car.x-b.x)<b.w/2+2&&Math.abs(car.z-b.z)<b.d/2+2));
            assert.ok(car.hp>0&&car.hp<=car.stats.hp);
        }
        const battle=new Battle(fleet,rounds[round-1]);
        const driver=fleet[0];
        for(let t=0;t<4800;t++){
            battle.step(1/120,{turn:Math.sin(t/220),throttle:.53,boost:t%1380<72,fire:true,alt:true,aim:null,drift:false,assist:true});
            steps++;
            for(const e of battle.events){
                if(e.type==='hit')hits++;
                if(e.type==='kill')assert.equal(fleet[e.id].hp,0);
            }
            battle.events.length=0;
            for(const c of fleet){
                assert.ok(Number.isFinite(c.hp+c.x+c.z+c.a+c.aim+c.speed));
                assert.ok(c.hp>=0&&c.hp<=c.stats.hp&&Math.abs(c.x)<150&&Math.abs(c.z)<150);
            }
            if(driver.hp<=0||!fleet.some(c=>c.team!==0&&c.hp>0))break;
        }
        r.completed++;roundCount++;xp(r,90);
        const list=offers(r,p);
        assert.ok(list.length>0&&list.length===new Set(list.map(q=>q.id)).size);
        if(round===1)assert.ok(list.some(q=>q.effect===1&&q.choice>=2)&&list.some(q=>q.effect===2));
        assert.ok(grant(r,driver,list[0]));
    }
    r.won=true;assert.equal(payout(p,r),10);assert.equal(payout(p,r),0);
    assert.ok(unlock(p,'SUV'));assert.ok(!unlock(p,'SUV'));assert.equal(p.currency,7);
}
Math.random=originalRandom;
assert.ok(hits>100);
console.log('Verified '+roundCount+' independent round setups, '+steps+' physics steps and '+hits+' damage events.');
