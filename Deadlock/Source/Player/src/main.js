import {createArena} from './arena.js';
import {Stunts} from './stunts.js';
import {Props} from './props.js';
import {rounds} from './data.js';
import {Battle} from './combat.js';
import {World} from './world.js';
import {newProfile,cameraDefaults,courseDefaults,unlock,unlocks,newRun,makeFleet,xp,payout,grant,price,offers} from './progression.js';
import {get,drawMenu,createHUD,updateHUD,available} from './interface.js';
import {input,pollPad,setupInput,clear,mobile} from './controls.js';
import {sound,wake,mix} from './audio.js';

const preset=window.DEADLOCK_COURSE;
const key='deadlock.foundry.1'+(preset?'.'+JSON.stringify(preset):'');
const profile=newProfile(), app={state:'home',profile,selection:0,teams:false,storage:true};
try {
    const saved=JSON.parse(localStorage.getItem(key));
    if(saved?.version===2&&Array.isArray(saved.unlocks))Object.assign(profile,saved);
} catch{app.storage=false}
profile.course={...courseDefaults,...(preset||{}),...(!preset||profile.presetSaved?profile.course:{})};
if(preset)profile.presetSaved=true;
app.cameraMode=profile.cameraMode;
function save(){
    try{localStorage.setItem(key,JSON.stringify(profile));app.storage=true}
    catch{app.storage=false}
}
const world=new World(profile),step=1/120;
let elapsed=0,samples=0,last=0,accum=0,dirty=true,history=[],beforePause,afterDraft,freezeUntil=0;
const live=()=>['count','race'].includes(app.state);
function show(state){
    if(app.state!==state)clear();
    app.state=state;dirty=true;
    document.body.classList.toggle('play',live());
    drawMenu(app);
}
function go(page){history.push(app.state);show(page)}
function cleanup(){
    app.stunts?.dispose();app.props?.dispose();
    app.stunts=app.props=null;app.lookBack=false;
}
function home(){
    cleanup();app.practice=false;

    history=[];app.run=app.player=app.battle=app.focus=null;
    world.home(app.selection);show('home');
}
function notice(text,t=1.4){app.notice=text;app.until=app.battle.time+t}
function cycle(step){
    app.selection=(app.selection+step+5)%5;world.home(app.selection);show('home');
}
function round(){
    cleanup();history=[];accum=0;
    const r=app.run, level={...rounds[r.index-1]};
    const arena=createArena({...profile.course,practice:app.practice});
    arena.gates=profile.course.gates;
    app.goal=app.practice?'practice':level.boss?'boss':r.goal;
    app.timer=r.index<=4?45:r.index<=8?53:61;
    app.nextWave=6;
    if(!app.practice){
        // Save at the gate, before the fleet consumes run RNG. Free drive never overwrites a campaign.
        profile.checkpoint=JSON.parse(JSON.stringify(r));save();
    }
    const cars=makeFleet(r,profile,arena);
    if(r.bet)for(const car of cars)if(car.team!==0){
        car.hp=car.stats.hp=Math.round(car.stats.hp*1.20);car.stats.damage*=1.10;
    }
    app.battle=new Battle(cars,level,arena);
    app.focus=app.player=cars[0];app.count=3;app.list=[];app.until=-1;
    world.start(cars,arena);
    app.stunts=new Stunts(world.scene,arena);
    app.props=new Props(world.scene,app.battle,app.goal);
    createHUD(app);show(app.practice?'race':'count');
    sound(level.boss?'Danger':'Tick');
    if(app.practice)notice(mobile()?'Jump, pull back and boost':'Space, then hold S briefly and boost',4);
    else if(level.boss)notice('Hit the red rear panel',4);
    else if(app.goal==='demo')notice('Destroy the marked depots',4);
    else if(app.goal==='hold')notice('Survive the reinforcements',4);
    else if(r.index===1)notice(mobile()?'Hold FIRE to auto-aim':'Hold F to fire   /   Space to jump',3.6);
}
function launch(practice=false){
    app.practice=practice;
    app.run=newRun(app.selection,app.teams);
    app.run.goal=profile.opening||'wipe';round()
}
function camera(mode){
    const modes=['chase','target','hood'];
    app.cameraMode=profile.cameraMode=mode||modes[(modes.indexOf(app.cameraMode)+1)%3];
    if(live())notice(app.cameraMode+' camera',1);
    save();
}
function reset(){
    if(!live()||app.player.hp<=0)return;
    const p=app.player,b=app.battle;
    if(!app.practice&&p.recoverReady>b.time){notice('Reset in '+Math.ceil(p.recoverReady-b.time)+'s');return}
    b.reset(p);notice('Back on track',1);
}
function draft(next){
    afterDraft=next;app.list=offers(app.run,profile);
    freezeUntil=performance.now()+250;
    show('draft');sound('Upgrade');
}
function shop(){
    app.list=offers(app.run,profile,true);show('shop');
}
function end(won){
    delete profile.checkpoint;app.run.won=won;app.earned=payout(profile,app.run);
    save();history=[];show('result');sound(won?'Win':'Lose');
}
function pause(){if(live()){beforePause=app.state;show('pause')}}
function use(id){
    const [act,arg]=id.split(':'), index=Number(arg), r=app.run, p=app.player, state=app.state;
    const refresh=()=>show(state);
    sound('Tick',.13);
    switch(act){
        case 'solo':case 'teams':app.teams=act==='teams';refresh();break;
        case 'mute':profile.muted=!profile.muted;save();refresh();break;
        case 'arena':case 'camera':case 'settings':case 'garage':case 'credits':case 'help':go(act);break;
        case 'prev':case 'next':cycle(act==='prev'?-1:1);break;
        case 'practice':launch(true);break;
        case 'start':case 'retry':
            if(available(profile,app.selection)){
                if(profile.checkpoint)go('replace');else launch();
            }break;
        case 'replace':launch();break;
        case 'continue':
            if(profile.checkpoint){
                app.practice=false;app.run=JSON.parse(JSON.stringify(profile.checkpoint));
                app.teams=app.run.teams;app.selection=app.run.model;round();
            }break;
        case 'saveExit':save();home();break;
        case 'reset':reset();break;
        case 'view':camera(arg);if(!live())refresh();break;
        case 'camReset':Object.assign(profile,cameraDefaults);camera('chase');refresh();break;
        case 'shake':profile.shake=!profile.shake;save();refresh();break;
        case 'opening':profile.opening=arg;save();refresh();break;
        case 'layout':case 'ramps':case 'size':
            profile.course[act]=act==='ramps'?index:arg;save();refresh();break;
        case 'pads':case 'gates':
            profile.course[act]=!profile.course[act];save();refresh();break;
        case 'defaults':
            profile.course={...courseDefaults,...(preset||{})};profile.opening='wipe';save();refresh();break;
        case 'back':show(history.pop()||'home');break;
        case 'home':home();break;
        case 'unlock':
            if(unlock(profile,unlocks[index])){save();sound('Upgrade');refresh()}break;
        case 'pause':pause();break;
        case 'resume':show(beforePause);break;
        case 'abandon':go('confirm');break;
        case 'end':end(false);break;
        case 'assist':profile.assist=!profile.assist;save();refresh();break;
        case 'quality':profile.quality=(profile.quality+1)%3;save();world.res=1;world.resize();refresh();break;
        case 'reroll':
            if(state==='draft'&&r.scrap>=10){r.scrap-=10;draft(afterDraft)}
            break;
        case 'part': {
            const item=app.list[index];
            if(!item)break;
            if(state==='draft'&&performance.now()>freezeUntil&&grant(r,p,item)){
                r.pending--;
                if(r.pending>0)draft(afterDraft);
                else if(afterDraft==='shop')shop();
                else {show('race');notice(item.title+' installed')}
            }else if(state==='shop'&&r.scrap>=price(item)&&grant(r,p,item)){
                r.scrap-=price(item);app.list[index]=null;sound('Upgrade');refresh();
            }
            break;
        }
        case 'repair':
            if(r.scrap>=18&&p.hp<p.stats.hp){
                p.hp=r.health=Math.min(p.hp+50,p.stats.hp);r.scrap-=18;refresh();sound('Pickup')
            }break;
        case 'replate':
            if(r.scrap>=12){
                r.kit.integrity=r.kit.armor.map(v=>v>0?1:0);r.scrap-=12;refresh();sound('Pickup')
            }break;
        case 'advance':go('route');break;
        case 'route':
            if(state!=='route')break;
            r.health=p.hp;r.index++;r.goal=arg==='bet'?'wipe':arg;r.bet=arg==='bet';
            round();break;
    }
}
function handleKey(k){
    if(live()&&k==='KeyC')camera();
    if(live()&&k==='KeyT')reset();
    if(k==='Escape'){
        if(live())pause();
        else if(app.state==='pause')use('resume');
        else if(history.length)use('back');
        else if(app.state==='result')home();
        return;
    }
    if(k==='Enter'&&document.activeElement?.matches('button[data-act]')){
        document.activeElement.click();return
    }
    if(app.state==='home'){
        if(['ArrowLeft','KeyA'].includes(k))use('prev');
        if(['ArrowRight','KeyD'].includes(k))use('next');
        if(k==='Enter')use(available(profile,app.selection)?'start':'garage');
    }
    if(['draft','shop'].includes(app.state)&&/^Digit[123]$/.test(k))use('part:'+(+k.slice(-1)-1));
}
function event(e){
    const r=app.run,p=app.player;
    world.event(e);
    const atten=1/(1+.035*Math.hypot(e.x-app.focus.x,e.z-app.focus.z));
    switch(e.type){
        case 'hit':
            if(e.by===0&&e.id!==0){r.dealt+=e.amount;if(e.ram)r.ramDamage+=e.amount;else r.hits++;xp(r,.15*e.amount)}
            if(e.id===0)r.taken+=e.amount;
            break;
        case 'kill':
            if(e.by===0&&e.id!==0){
                r.kills++;xp(r,32);
                if(p.hp>0&&p.kit.perks.scavenger)p.hp=Math.min(p.stats.hp,p.hp+20);
                notice('Wreck confirmed  +32 XP');
            }
            break;
        case 'jump':case 'flip':if(!e.id)sound('Launch',.23);break;
        case 'pad':if(!e.id)sound('Pickup',.28);break;
        case 'shockwave':sound('Blast',.35*atten);break;
        case 'danger':sound('Danger');break;
        case 'blast':sound('Blast',.9*atten);break;
        case 'crash':sound('Crash',atten*.55);break;
        case 'pickup':
            if(!e.id){
                r.loot++;
                if(e.what==='scrap'){r.scrap+=e.amount;r.totalScrap+=e.amount}
                notice(e.what==='scrap'?'+'+e.amount+' SCRAP':e.what+' collected');sound('Pickup');
            }break;
        case 'shot':
            if(!e.id)r.shots++;
            sound([0,5].includes(e.kind)?'Shot':'Launch',atten*.4);break;
    }
}
function tick(cmd){
    const r=app.run,b=app.battle,p=app.player;
    if(app.state==='count'){
        const prev=Math.ceil(app.count);
        app.count-=step;
        if(app.count<=0){
            app.state='race';sound('Start');
        }else if(Math.ceil(app.count)!==prev)sound('Tick');
        return;
    }
    b.step(step,cmd);r.seconds+=step;app.props.update(step);
    if(p.hp>0&&app.stunts.update(p,b.time)){
        p.boost=p.stats.boost;p.boostReady=0;
        if(!app.practice){r.scrap+=8;r.totalScrap+=8}
        sound('Pickup');notice(app.practice?'Ring '+app.stunts.total+'  /  clean pass':'Full boost   +8 scrap');
    }
    for(const e of b.events)event(e);
    b.events.length=0;
    if(app.practice)return;
    const alive=new Set(b.cars.filter(c=>c.hp>0).map(c=>c.team));
    if(!alive.has(0)){
        r.draw=!alive.size;r.placement=alive.size+1;end(false);return;
    }
    const hold=app.goal==='hold',demo=app.goal==='demo';
    if(hold)app.timer=Math.max(0,app.timer-step);
    const cleared=hold?app.timer<=0:demo?app.props.left===0:alive.size===1;
    if(!cleared&&(hold||demo)&&b.time>=app.nextWave){
        b.reinforce();app.nextWave=b.time+6;
    }
    if(cleared){
        const prize=r.bet?50:hold||demo?45:25;
        r.placement=1;r.completed++;r.scrap+=prize;r.totalScrap+=prize;
        if(p.hp<=0)p.hp=Math.ceil(p.stats.hp*.35);
        r.health=p.hp;xp(r,40);r.pending++;
        if(r.index===rounds.length)end(true);else draft('shop');
        return;
    }
    if(app.focus.hp<=0)app.focus=b.cars.find(c=>c.hp>0&&c.team===0);
    if(p.hp>0&&r.pending>0)draft('race');
}
function frame(now){
    const dt=last?Math.min(.15,(now-last)*.001):.016;
    last=now;
    // Ignore menu transitions, stalls and isolated slow frames. On mobile,
    // keep the DOM overlay and pointer hit boxes at full CSS resolution.
    if(app.state==='race'&&profile.quality===0&&dt>0){
        elapsed+=dt;samples++;
        if(elapsed>=2.6){
            const fps=samples/elapsed;
            const scale=Math.max(.60,Math.min(1,world.res+(fps<28?-.14:fps>55?.05:0)));
            if(scale!==world.res){world.res=scale;world.resize()}
            elapsed=0;samples=0;
        }
    }else {elapsed=0;samples=0}
    pollPad();
    const driving=live();
    if(driving){
        accum+=dt;
        if(accum>=step){
            const cmd=input(world.cam,app.player,profile,app.battle);
            app.lookBack=cmd.lookBack;
            while(accum>=step&&live()){tick(cmd);cmd.jumpPressed=false;accum-=step}
        }
        if(!live())accum=0;
        else updateHUD(app);
    }
    if(driving||dirty||app.state==='home'){
        world.draw(app,dt,live());
        dirty=false;
    }
    mix(app.player,app.state==='race');
    if(!get('load').hidden)get('load').hidden=true;
    requestAnimationFrame(frame);
}
setupInput({userAction:()=>wake(profile),hotkey:handleKey,change:()=>get('hud').classList.toggle('touch',mobile())});
document.addEventListener('click',e=>{
    const b=e.target.closest('button[data-act]');
    if(b&&!b.disabled)use(b.dataset.act);
});
document.addEventListener('input',e=>{
    const s=e.target;
    if(s.dataset.cam){
        profile[s.dataset.cam]=Number(s.value);
        s.nextElementSibling.textContent=s.value+s.dataset.unit;save();return;
    }
    if(!s.dataset.conf)return;
    profile[s.dataset.conf]=Number(s.value)/100;
    s.nextElementSibling.textContent=s.value+'%';save();
});
addEventListener('blur',()=>{clear();pause()});
addEventListener('resize',()=>{dirty=true});
document.addEventListener('visibilitychange',()=>{if(document.hidden){clear();pause()}});
home();
if(__QA__)window.qa={app,world,tick,use,step,show,round};
requestAnimationFrame(frame);
