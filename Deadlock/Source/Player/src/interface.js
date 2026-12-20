import {createArena} from './arena.js';
import {gatesFor} from './stunts.js';
import {signature} from './progression.js';
import {cars,perks,bosses} from './data.js';
import {price,unlocks,xpNeeded} from './progression.js';
import {mobile} from './controls.js';

const shapes={
    left:'<path d="M15 5l-7 7 7 7"/>',
    right:'<path d="M9 5l7 7-7 7"/>',
    flag:'<path d="M4 21V4m0 1c7-5 9 4 16-1v10c-7 5-9-4-16 1"/><path fill="currentColor" stroke="none" d="M5 5h5v5H5zm5 5h5v5h-5zm5-5h4v5h-4z"/>',
    go:'<path d="M3 4l7 8-7 8m10-16 7 8-7 8" stroke-width="3.2"/>',
    token:'<path d="M3 7l9-5 9 5v10l-9 5-9-5z"/><path d="M9 8h6l2 4-2 4H9l-2-4z" fill="currentColor" stroke="none"/>',
    gear:'<path d="M10 2h4l.8 2.6 2.2 1 2.6-.8 2 3.6-2 2v3.2l2 2-2 3.6-2.6-.8-2.2 1L14 22h-4l-.8-2.6-2.2-1-2.6.8-2-3.6 2-2v-3.2l-2-2 2-3.6 2.6.8 2.2-1z"/><circle cx="12" cy="12" r="3.2"/>',
    audio:'<path d="M3 9h4l5-5v16l-5-5H3zM16 8q4 4 0 8m3-11q7 7 0 14"/>',
    muted:'<path d="M3 9h4l5-5v16l-5-5H3zm13 0 6 6m0-6-6 6"/>',
    wrench:'<path d="M21 5a6 6 0 0 1-7.4 8L6 21a2.2 2.2 0 0 1-3-3l8-7.6A6 6 0 0 1 19 3l-4 4 2 2z"/>',
    help:'<circle cx="12" cy="12" r="9.5"/><path d="M9 9a3.1 3.1 0 1 1 5 2.5q-2 1.1-2 2.5m0 3h.01"/>',
    solo:'<circle cx="12" cy="7" r="3.5"/><path d="M5 20q0-7 7-7t7 7z"/>',
    team:'<circle cx="9" cy="8" r="3"/><path d="M2 20q0-6 7-6t7 6zM15 5a3 3 0 0 1 0 6m2 3q5 .4 5 6h-3"/>',
    back:'<path d="M21 12H3m8-8-8 8 8 8"/>',
    bolt:'<path d="M14 2 4 14h7l-1 8 10-13h-7z" fill="currentColor"/>',
    pause:'<path stroke-width="5" stroke-linecap="butt" d="M7.5 4v16m9-16v16"/>',
    shield:'<path d="M3 5l9-3 9 3q0 13-9 17Q3 18 3 5z"/><path d="M12 6v11"/>',
    shot:'<circle cx="12" cy="12" r="8"/><path d="M12 1v6m0 10v6M1 12h6m10 0h6"/>',
    lock:'<path d="M7 10V7a5 5 0 1 1 10 0v3M4 10h16v11H4zm8 4v3"/>',
    ram:'<path d="m3 18 9-13 9 13H3zM12 10v3m0 2h.1"/>',
    car:'<path d="M2 18v-6l3-7h14l3 7v6H2zm3 0v2m14-2v2M3 11h18M5 14h2m10 0h2"/>',
    arrow:'<path d="M3 12h18M13 4l8 8-8 8"/>'
};
export const icon=k=>'<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linejoin="round" stroke-linecap="round" aria-hidden="true">'+shapes[k]+'</svg>';
const B=(id,content,cls='',disabled=false,title='')=>`<button type="button" data-act="${id}" class="${cls}" ${disabled?'disabled':''} ${title?'aria-label="'+title+'" title="'+title+'"':''}>${content}</button>`;
export const num=n=>String(n).padStart(2,'0');
const logo='<div class="logo">DEAD<span>LOCK</span></div>';
const stripes='<i class="stripes"></i>';
const kicker=t=>'<div class="kicker">'+stripes+t+'</div>';
const names=['Machine gun','Shotgun','Rockets','Mortar','Mines','Cyclone'];
export const get=id=>document.getElementById(id);
const selector=['Street racer','Lightweight','Brawler','Armored','Heavyweight'];
const token=p=>'<strong class="token">'+icon('token')+p.currency+'</strong>';
export const available=(p,i)=>i<3||p.unlocks.includes(cars[i].name);
function home({selection:i,teams,profile:p,storage}){
    const c=cars[i], play=available(p,i);
    let stat=(label,value,n)=>`<div class="stat"><span>${label}</span><div><i style="width:${Math.min(100,n*100)}%"></i></div><b>${value}</b></div>`;
    return `<section id="home">
      <div class="top">
       ${B('arena',stripes+'<span>ARENA</span><i></i>'+courseLabels[p.course.layout]+' '+icon('right'),'track',false,'Customize arena')}
       <div class="sys">${B('garage',token(p),'bare',false,'Garage tokens')}${B('mute',icon(p.muted?'muted':'audio'),'sysbtn',false,p.muted?'Unmute':'Mute')}${B('settings',icon('gear'),'sysbtn',false,'Settings')}</div>
      </div>
      <div class="main">
       ${logo}
       <div class="tag">10 ROUNDS <i></i> 2 BOSSES <i></i> ONE LIFE</div>
       <div class="modes">${B('solo',icon('solo')+'Last car',teams?'':'active')}${B('teams',icon('team')+'Last team',teams?'active':'')}</div>
       ${B(play?'start':'garage',play?'Start run'+icon('go'):'Unlock vehicle'+icon('lock'),'primary start')}
       <div class="actions">${B('practice',icon('bolt')+'Free drive','link')}${B('garage' ,icon('wrench')+'Garage','link')}${B('help',icon('help')+'How to play','link')}</div>
      </div>
      ${p.checkpoint?B('continue',icon('flag')+'Resume · Round '+num(p.checkpoint.index),'checkpoint'):''}
      <div class="carbox">
        <div class="slidehead">
          ${B('prev',icon('left'),'slidebtn',false,'Previous vehicle')}
          <div><div class="cartype">${num(i+1)} / 05 &nbsp; <span>${play?selector[i]:'LOCKED'} · ${names[signature[i]]}</span></div><h2>${c.name}</h2></div>
          ${B('next',icon('right'),'slidebtn',false,'Next vehicle')}
        </div>
        <div class="bars">${stat('Hull',c.hp,c.hp/205)}${stat('Speed',Math.round(c.speed*3.6),c.speed/46)}${stat('Ram',c.ram.toFixed(2)+'×',c.ram/1.35)}</div>
      </div>
      <div class="career micro">BEST ROUND <b>${num(p.best)}</b> <i></i> WINS <b>${num(p.championships)}</b> ${storage?'':' / SAVING UNAVAILABLE'}</div>
      </section>`;
}
const header=(label,title,right='')=>`<div class="head"><div>${kicker(label)}<h1>${title}</h1></div>${right}</div>`;
const back=B('back',icon('back')+'Back','outline');
function settings({profile:p,state,practice}){
    const slider=(key,label,max=100,min=0)=>`<label>${label}<input aria-label="${label}" type="range" min="${min}" max="${max}" step="5" data-conf="${key}" value="${Math.round(p[key]*100)}"><output>${Math.round(p[key]*100)}%</output></label>`;
    const paused=state==='pause';
    return header('Driver setup',paused?'Paused':'Settings',B('mute',icon(p.muted?'muted':'audio')+(p.muted?'Muted':'Audio on'),'outline'))+
     `<div class="rows">${slider('master','Volume')}${slider('music','Music')}${slider('effects','Effects')}${slider('steering','Steering',150,50)}${B('camera',icon('car')+'Camera')}
     ${B('assist','Aim assist <b>'+(p.assist?'ON':'OFF')+'</b>')}${B('quality','Graphics <b>'+['Auto','Low','High'][p.quality]+'</b>')}${B('help',icon('help')+'Controls')}</div>
     ${paused&&!practice?'<p>Resume a saved run from the start of this round.</p>':''}<div class="bottom">${paused?(practice?B('home','Exit drive','outline'):B('abandon','End run','outline')+B('saveExit','Save round & exit','outline'))+B('resume','Resume '+icon('go'),'primary'):back+B('credits','Credits','link')}</div>`;
}
const courseLabels={hybrid:'Junction',foundry:'Foundry',park:'Stunt park',salvage:'Salvage yard'};
const views=['chase','target','hood'];
function choices(key,selected,pairs){
    return '<div class="choice">'+pairs.map(([value,name])=>B(key+':'+value,name,selected===value?'active':'')).join('')+'</div>';
}
const rowLabel=text=>'<div class="micro optionLabel">'+text+'</div>';
function arenaMenu({profile:p,run:r}){
    const c=p.course,a=createArena(c),edge=a.edge;
    a.gates=c.gates;
    const ring=gatesFor(a);
    const svg=`<svg class="blueprint" viewBox="-${edge} -${edge} ${edge*2} ${edge*2}" role="img" aria-label="Top view of the selected course">
        <defs><pattern id="asphalt" patternUnits="userSpaceOnUse" width="${a.pitch}" height="${a.pitch}"><path d="M${a.pitch} 0H0 V${a.pitch}" stroke="#364851" fill="none" stroke-width="1"/></pattern></defs>
        <rect x="-${edge}" y="-${edge}" width="${edge*2}" height="${edge*2}" rx="6" fill="url(#asphalt)" stroke="#94a8ad" stroke-width="4"/>
        ${a.blocks.map(b=>`<rect x="${b.x-b.w/2}" y="${b.z-b.d/2}" width="${b.w}" height="${b.d}" rx=".9" stroke="#859197" stroke-width=".5" fill="${b.cargo?'#af6841':'#52616a'}"/>`).join('')}
        ${a.ramps.map(l=>`<g transform="translate(${l.x},${l.z}) rotate(${l.a*180/Math.PI})"><rect x="-${l.w/2}" y="-${l.d/2}" width="${l.w}" height="${l.d}" fill="#f4662a"/><path d="M-3 2L0 -2L3 2" fill="none" stroke="#fff5dc" stroke-width="1.35"/></g>`).join('')}
        ${a.pads.map(b=>`<circle cx="${b.x}" cy="${b.z}" r="2.2" fill="#5ce4cd"/>`).join('')}
        ${ring.map(g=>`<circle cx="${g.x}" cy="${g.z}" r="3.1" fill="none" stroke="#ffd368" stroke-width="1.1"/>`).join('')}
        <path transform="translate(${a.spawns[0].x},${a.spawns[0].z})" d="M0 -5L4 4L0 2L-4 4Z" fill="#fff"/>
    </svg>`;
    return header('Arena setup',courseLabels[c.layout],B('defaults','Defaults','outline'))+
    `<div class="planner"><div class="diagram">${svg}<small>${edge*2} × ${edge*2} m &nbsp; / &nbsp; ${a.ramps.length} ramps &nbsp; / &nbsp; ${ring.length} rings</small></div>
    <div class="options">
    ${rowLabel('Layout')}${choices('layout',c.layout,Object.entries(courseLabels))}
    ${rowLabel('Arena width')}${choices('size',c.size,[['compact','152 m'],['standard','204 m'],['large','300 m']])}
    ${rowLabel('Ramps')}${choices('ramps',c.ramps,[[0,'Off'],[1,'Street'],[2,'Extreme']])}
    ${rowLabel('Stunts')}<div class="choice">${B('pads','Boost pads',c.pads?'active':'')}${B('gates','Stunt rings',c.gates&&c.ramps?'active':'',!c.ramps)}</div>
    ${r?'':rowLabel('Opening battle')+choices('opening',p.opening||'wipe',[['wipe','Derby'],['hold','Hold out'],['demo','Demolition']])}
    </div></div><div class="bottom">${B('back',icon('back')+'Done','primary')}${!r?B('practice',icon('bolt')+'Free drive','outline'):'<small>Applies next round</small>'}</div>`;
}
function cameraMenu({profile:p}){
    const lens=(key,label,min,max,step,unit)=>`<label>${label}<input aria-label="${label}" type="range" min="${min}" max="${max}" step="${step}" data-cam="${key}" data-unit="${unit}" value="${p[key]}"><output>${p[key]}${unit}</output></label>`;
    return header('Driver setup','Camera',B('camReset','Defaults','outline'))+
    choices('view',p.cameraMode,views.map(n=>[n,n]))+
    '<p>Chase follows your line. Target keeps a rival in view. Hood puts you behind the sights.</p>'+
    '<div class="rows">'+lens('distance','Follow distance',6,15,.5,' m')+lens('height','Height',2,8,.1,' m')+lens('fov','Field of view',55,95,1,'°')+lens('camera','Response',.5,1.6,.05,'×')+'</div>'+
    '<div class="bottom">'+back+B('shake','Impact shake · '+(p.shake?'on':'off'),'outline')+'</div>';
}
function route({run:r,profile:p}){
    const next=r.index+1,boss=bosses[next];
    const options=boss?[['boss','Boss duel',boss.callSign,'Hit the weak spot behind the rear armor. Jump over the shockwave.',25]]:
      [['wipe','Derby',r.teams?'Last team':'Last car','Eliminate every rival. Keep moving and use the buildings for cover.',25],
       ['hold','Hold out','Survive '+(next<=4?45:next<=8?53:61)+' sec','Keep one car alive until time runs out. Rivals keep returning.',45],
       ['demo','Demolition','Fuel depots','Destroy all three marked depots. Use gunfire, rockets or high-speed rams.',45]];
    return header('Round '+num(next)+'   /   '+courseLabels[p.course.layout],'Choose a route',B('arena',icon('flag')+'Arena','outline'))+
      `<div class="road">${Array.from({length:10},(_,i)=>'<i class="'+(i+1<next?'done':i+1===next?'now':'')+'">'+(bosses[i+1]?icon('ram'):num(i+1))+'</i>').join('')}</div>`+
      '<div class="cards">'+options.map(([id,label,title,desc,prize],i)=>B('route:'+id,`<div class="badge">${icon(['flag','shield','shot'][i])}${label}</div><h3>${title}</h3><p>${desc}</p><strong>+${prize} scrap${icon('right')}</strong>`,'card r'+[0,1,4][i])).join('')+
      (boss?B('route:bet',`<div class="badge">${icon('ram')}Promoter’s bet</div><h3>Double stakes</h3><p>Fight the same boss with 20% more hull and 10% more damage.</p><strong>+50 scrap${icon('right')}</strong>`,'card r4'):'')+'</div><div class="bottom">'+back+'<small>Win to collect the reward</small></div>';
}
function guide(){
    const row=(a,b,c)=>`<div><b>${a}</b><span>${b}</span><span>${c}</span></div>`;
    return header('Driver guide','How to play',back)+
    `<p>Survive ten rounds. If you wreck in Last Team, an ally can still win. Choose a route at each pit stop. Free drive lets you try every car with unlimited boost.</p>
    <section class="manual">${row('Action','Keyboard + mouse','Touch')}${row('Drive','W A S D or arrows','Drag the stick')}${row('Shoot','Aim + click or hold F','Hold Fire to auto-aim')}${row('Secondary','Right click or R','Alt')}${row('Boost / drift','Shift / X','Boost / Drift')}${row('Jump / dodge','Space, then Space + direction','Jump twice + stick')}${row('Pitch / turn','S up, W down, A / D turn','Pull back to climb')}${row('Air roll','Q / E','Roll L / R')}${row('Camera / rear','C / hold V','View / hold Rear')}${row('Reset / pause','T / Esc','Reset / pause icon')}</section>
    <p>To fly, jump, tip the nose up briefly and hold boost. On touch, slide from Jump to Boost while pulling back on the stick. Release forward after takeoff to control pitch. A second jump without steering lifts you higher. Jump off the walls and drive through gold rings to refill boost.</p>
    <p>Land after a long jump to send out a shockwave. Smash crates for loot and shoot barrels to damage nearby rivals. Aim the primary gun yourself for 30% extra damage. Your starting secondary gets a 15% bonus. Hit the boss’s red rear panel and escape its warning ring.</p>
    <div class="bottom">${back}</div>`;
}
function garage({profile:p}){
    return header('Persistent unlocks','Garage',token(p))+
    '<p>Earn tokens when a run ends. Buy a new vehicle or add a permanent blueprint to future upgrade draws.</p><div class="unlocks">'+unlocks.map((id,i)=>{
        const perk=perks.find(q=>q.id===id), owned=p.unlocks.includes(id);
        return B('unlock:'+i,icon(i<2?'car':'wrench')+`<div><strong>${perk?.title||id}</strong><small>${perk?.detail||'Vehicle · '+cars[i+3].hp+' HP'}</small></div><b>${owned?'Owned':'3 '+icon('token')}</b>`,'unlock'+(owned?' owned':''),owned||p.currency<3);
    }).join('')+'</div><div class="bottom">'+back+'</div>';
}
function draft({state,run:r,list,player:p}){
    const shop=state==='shop', kit=r.kit;
    const summary=`${Math.ceil(p.hp)} / ${Math.round(p.stats.hp)} HP &nbsp; · &nbsp; ${names[kit.primary]} + ${names[kit.secondary]||'Empty'} &nbsp; · &nbsp; ${kit.armor.reduce((s,v)=>s+v,0)} plates`;
    return header((r.index===r.completed?'Round '+num(r.index)+' cleared':'Level '+num(r.level)),shop?'Pit lane':'Choose an upgrade','<div class="scrap">'+r.scrap+' SCRAP</div>')+
        '<p class="build">'+summary+'</p><div class="cards">'+list.map((item,i)=>{
            if(!item)return '<div class="card sold">Installed</div>';
            const action=shop?price(item)+' scrap':'Install';
            const iconKey=({Armor:'shield',Hull:'shield',Guns:'shot',Engine:'bolt',Ram:'ram',Weapon:'shot'})[item.category]||'wrench';
            return B('part:'+i,`<div class="badge">${icon(iconKey)} ${['Common','Uncommon','Rare','Epic','Legendary'][item.rarity]}</div><h3>${item.title}</h3><p>${item.detail}</p><strong>${action}${icon('right')}</strong>`,'card r'+item.rarity,shop&&r.scrap<price(item));
        }).join('')+'</div>'+
        (shop?`<div class="bottom shop">${B('repair','+50 HP · 18','outline',r.scrap<18||p.hp>=p.stats.hp)}${B('replate','Replate · 12','outline',r.scrap<12||!kit.armor.some((v,i)=>v&&kit.integrity[i]<1))}${B('advance','Choose route '+icon('go'),'primary')}</div>`:
        `<div class="bottom">${B('reroll','Reroll · 10 scrap','outline',r.scrap<10)}<small>Choose one part · ${r.pending} left</small></div>`);
}
function result({run:r,earned}){
    const record=(label,v)=>'<div><strong>'+v+'</strong>'+label+'</div>';
    return header('Elimination series',r.won?'Champion':r.draw?'Draw':'Run over','<div class="scrap">+'+earned+' TOKENS</div>')+
     `<div class="record">${record('Rounds won',num(r.completed))}${record('Wrecks',r.kills)}${record('Damage',Math.round(r.dealt))}${record('Scrap',r.totalScrap)}</div><p>Spend tokens in the garage. Every new run starts with fresh armor and weapons.</p><div class="bottom">${B('home',icon('back')+'Menu','outline')}${B('garage',icon('wrench')+'Garage','outline')}${B('retry','Retry '+icon('go'),'primary')}</div>`;
}
export function drawMenu(app){
    const panel=get('screen');panel.hidden=false;
    const page=app.state;
    if(page==='home'){panel.innerHTML=home(app);return}
    if(['race','count'].includes(page)){panel.hidden=true;panel.innerHTML='';return}
    const views={arena:arenaMenu,camera:cameraMenu,route,garage,help:guide,
        replace:()=>header('Saved run','Start fresh?')+'<p>This replaces the saved round. Permanent garage unlocks are safe.</p><div class="bottom">'+back+B('replace','New run','primary')+'</div>', settings,pause:settings,draft,shop:draft,result,
        credits:()=>header('Overdrive','Deadlock')+'<p>Deadlock vehicles and city art meet Crash Crew’s arena designs, combat objectives and stunt driving. Original vehicles made in Blender. This edition uses Three.js, with a bundled Electron runtime on Windows.</p><p>AI tools used<br>OpenAI ChatGPT helped plan the game. OpenAI Codex helped create the models, audio, code, tests and build tools.</p><div class="bottom">'+back+'</div>',
        confirm:()=>header('Retire vehicle','End this run?')+'<p>Your run upgrades will reset. You will keep your earned tokens and unlocks.</p><div class="bottom">'+B('back','Keep driving','outline')+B('end','End run','primary')+'</div>'};
    panel.innerHTML='<div class="scrim"><div class="panel '+page+'">'+views[page](app)+'</div></div>';
}
const touchControl=(k,t)=>'<button data-hold="'+k+'" class="ctrl '+k+'">'+t+'</button>';
export function createHUD({run:r,goal,practice}){
    get('hud').innerHTML=`
    <div id="blood"></div>
    <div class="topleft"><b>${practice?'FREE <em>DRIVE</em>':(goal==='boss'?'BOSS':'ROUND')+' <em>'+num(r.index)+'</em> / 10'}</b><small id="alive"></small></div>
    <div class="status"><span id="hp"></span><div class="health"><i id="hbar"></i></div><div class="energy"><i id="nbar"></i></div><small id="boost"></small></div>
    <div class="ammo"><strong id="gun"></strong><span id="second"></span></div>
    <div class="xp"><i id="prog"></i></div>
    <div id="note" class="micro"></div>
    <canvas id="radar" width="360" height="360"></canvas>
    <div id="targets"></div><div id="reticle" hidden></div>
    <div id="boss"></div><div id="speed"></div>
    ${B('pause',icon('pause'),'pausebtn',false,'Pause')}
    <div class="camctrl">${B('view','View','mini',false,'Cycle camera')}${touchControl('rear','Rear')}${B('reset','Reset','mini',false,'Reset car')}</div>
    <div class="count" id="count"></div>
    <div class="pads">
      ${touchControl('stick','<i id="nub"></i>')}${touchControl('ccw','Roll L')}${touchControl('cw','Roll R')}${touchControl('jump','Jump')}${touchControl('boost','Boost')}${touchControl('drift','Drift')}${touchControl('fire','Fire')}${touchControl('alt','Alt')}
    </div>`;
    get('hud').classList.toggle('touch',mobile());
}
const pct=n=>Math.max(0,Math.min(1,n))*100+'%';
const label=(id,value)=>{if(get(id).textContent!==value)get(id).textContent=value};
const bar=(id,value)=>{const e=get(id); e.style.width=pct(value)};
export function updateHUD({player:p,battle:b,run:r,state,count,focus,notice,until,stunts,goal,practice,timer,props,cameraMode}){
    const w=p.weapons[0],alt=p.weapons[1];
    const ammo=gun=>gun.reload>0?'RELOAD '+gun.reload.toFixed(1):gun.ammo+' / '+gun.capacity;
    label('gun',names[w.kind]+'   '+ammo(w));
    label('second',alt?names[alt.kind]+'   '+ammo(alt):'No secondary');
    label('hp',Math.ceil(Math.max(0,p.hp))+' / '+Math.round(p.stats.hp)+' HP');
    bar('hbar',p.hp/p.stats.hp);bar('nbar',p.boost/p.stats.boost);bar('prog',r.xp/xpNeeded(r));
    label('boost',practice?'Unlimited boost':'Boost  '+p.boost.toFixed(1)+'s   /   LV '+num(r.level));
    const countOf=(n,name)=>n+' '+name+(n===1?'':'s');
    const tally=practice?countOf(stunts.total,'ring')+'  /  best air '+stunts.best.toFixed(1)+'s':
        (goal==='hold'?Math.ceil(timer)+'s left':goal==='demo'?countOf(props.left,'depot')+' left':
        countOf(b.cars.filter(c=>c.team!==0&&c.hp>0).length,'rival'))+'  /  '+r.kills+' KO';
    label('alive',tally);
    label('speed',Math.round(Math.hypot(focus.vx,focus.vy,focus.vz)*3.6)+' KM/H   ·   '+(focus.onWall?'WALL':focus.grounded?cameraMode:Math.round(focus.y)+' M'+(focus.canFlip?' · FLIP':'')));
    get('hud').classList.toggle('airborne',!p.grounded);
    get('blood').style.opacity=Math.min(.86,p.hurt*5+(p.hp<.24*p.stats.hp?.27:0));
    get('count').hidden=state!=='count';label('count',String(Math.max(1,Math.ceil(count))));
    get('hud').classList.toggle('inactive',p.hp<=0);
    const chief=b.cars[1]?.boss?b.cars[1]:null;
    label('boss',chief?bosses[r.index].callSign+' · '+Math.ceil(Math.max(0,chief.hp))+' HP':'');
    label('note',p.hp<=0?'SPECTATING ALLY':chief&&chief.pulse<=1.8?'PULSE   /   GET CLEAR':b.time<until?notice:'');
    const secondary=document.querySelector('.alt');secondary.classList.toggle('empty',!alt);
}
