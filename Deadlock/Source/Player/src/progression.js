// The Unity resource catalogue supplies vehicle baselines, mods, parts and rounds.
import {createArena} from './arena.js';
import {cars, perks, rounds, bosses, recipes} from './data.js';

export const unlocks = ['SUV','Hauler','road_salt','dynamo','scavenger','afterburner','chain_drive','laminate'];

export const cameraDefaults={cameraMode:'chase',camera:1,distance:9.5,height:4.7,fov:69,shake:false};
export const courseDefaults={layout:'hybrid',size:'compact',ramps:1,pads:true,gates:true};
export const signature=[2,4,2,3,3];

export function newProfile() {
  return {
    version:2, currency:0, attempts:0, championships:0, best:0, kills:0,
    unlocks:[], achievements:[], master:.8, music:.28, effects:.7,
    steering:1, ...cameraDefaults, assist:true, quality:0, course:{...courseDefaults}
  };
}

export function unlock(profile, id) {
  if (!unlocks.includes(id) || profile.unlocks.includes(id) || profile.currency < 3) return false;
  profile.currency -= 3;
  profile.unlocks.push(id);
  return true;
}

function starter() {
  return {primary:0, secondary:null, armor:[0,0,0,0,0], integrity:[0,0,0,0,0], perks:{}};
}

export function newRun(model, teams, seed = Math.floor(Math.random()*4294967296)) {
  return {
    seed, rng:seed, model, teams, index:1, goal:'wipe', kit:{...starter(),secondary:signature[model]}, unlocked:[], health:null,
    level:1, xp:0, pending:0, scrap:0, totalScrap:0, dealt:0, taken:0, ramDamage:0,
    kills:0, shots:0, hits:0, loot:0, placement:0, completed:0, seconds:0, won:false, paid:false
  };
}

// Keep AI equipment and draft randomness independent of the graphics frame rate.
function roll(run, limit) {
  run.rng = (Math.imul(1664525, run.rng) + 1013904223) >>> 0;
  return Math.floor((run.rng / 4294967296) * limit);
}

export function xpNeeded(run) { return 44 + 14 * run.level; }

export function xp(run, amount) {
  if (!Number.isFinite(amount) || amount <= 0) return 0;
  run.xp += amount;
  const before = run.level;
  while (run.xp >= xpNeeded(run)) {
    run.xp -= xpNeeded(run);
    run.level++;
    run.pending++;
  }
  return run.level - before;
}

export function payout(profile, run) {
  if (run.paid) return 0;
  run.paid = true;
  const tokens = 1 + Math.floor(run.completed/2) + Math.floor(run.kills/3) + (run.won ? 4 : 0);
  profile.currency += tokens;
  profile.attempts++;
  profile.kills += run.kills;
  profile.best = Math.max(run.index, profile.best);
  if (run.won) profile.championships++;
  if (run.kills > 0 && !profile.achievements.includes('First wreck')) profile.achievements.push('First wreck');
  if (run.won && !profile.achievements.includes('Champion')) profile.achievements.push('Champion');
  return tokens;
}

const weapon = 1, plate = 2, repair = 3;
const catalog = new Map(perks.map(p => [p.id,p]));
const salvage = {id:'scrap', title:'Sell parts', detail:'Collect 30 scrap', rarity:0, category:'Salvage'};

function eligible(kit, p, unlocked) {
  if (!(p.weight > 0) || (p.locked && !unlocked.includes(p.id))) return false;
  if ((kit.perks[p.id] || 0) >= p.cap) return false;
  if ((p.requires && !kit.perks[p.requires]) || (p.excludes && kit.perks[p.excludes])) return false;
  if (p.effect === weapon) {
    if (p.choice === 0 && kit.primary === 5) return false;
    return p.choice !== (p.choice < 2 ? kit.primary : kit.secondary);
  }
  return p.effect !== plate || kit.armor[p.choice] < 3;
}

function weighted(run, pool) {
  let ticket = roll(run, pool.reduce((sum,p) => sum + p.weight, 0));
  return pool.find(p => (ticket -= p.weight) < 0);
}

export function offers(run, profile, shop=false) {
  run.unlocked = profile.unlocks.slice();
  const kit = run.kit;
  const pool = perks.filter(p => eligible(kit,p,run.unlocked) && (!shop || p.effect !== repair));
  const result = [];
  function draw(choices) {
    const chosen = weighted(run,choices);
    if (!chosen) return;
    result.push(chosen);
    pool.splice(pool.indexOf(chosen),1);
  }
  // Give the first pit stop a real choice between firepower and protection.
  if (!shop && run.completed === 1 && run.index === 1) {
    draw(pool.filter(p => p.effect === weapon && p.choice >= 2));
    if (!kit.armor.some(Boolean)) draw(pool.filter(p => p.effect === plate));
  }
  while (pool.length && result.length < 3) draw(pool);
  if (!shop && result.length < 3) result.push(salvage);
  return result;
}

export function price(p) { return 20 + p.rarity*8; }

function equip(kit,p) {
  kit.perks[p.id] = (kit.perks[p.id] || 0) + 1;
  if (p.effect === weapon) kit[p.choice < 2 ? 'primary' : 'secondary'] = p.choice;
  if (p.effect === plate) {
    kit.armor[p.choice]++;
    kit.integrity[p.choice] = 1;
  }
  for (const recipe of recipes) {
    if (kit.primary === recipe.from && kit.perks[recipe.first] >= recipe.required && kit.perks[recipe.second]) {
      kit.primary = recipe.to;
    }
  }
}

// Order follows the Unity Stat enum. Compute from base values every time so that
// modifier order and round transitions cannot compound existing upgrades.
const limits = [
  ['hp',1,600], ['mass',650,4300], ['speed',22,65], ['accel',12,45],
  ['steering',70,190], ['grip',4,15], ['armor',0,.55], ['boost',1,9],
  ['ram',.5,2.8], ['damage',.5,2.6], ['rate',.5,2], ['reload',.36,1.5],
  ['ammo',0,40], ['barrels',1,3], ['resist',0,.45], ['brake',16,65], ['reverse',8,29]
];

function statsFor(model,kit,extraHP=0) {
  const base = cars[model];
  const values = limits.map(([key]) => [base[key],1,1]);
  const plates = kit.armor.reduce((n,tier) => n + tier,0);
  values[0][0] += extraHP;
  values[1][0] += 75 * plates;
  values[2][1] -= .018 * plates;
  for (const [id,count] of Object.entries(kit.perks)) {
    for (const {stat,op,value} of catalog.get(id).mods) {
      if (op === 2) values[stat][2] *= (1+value) ** count;
      else values[stat][op] += value*count;
    }
  }
  const stats = {...base};
  limits.forEach(([key,min,max],i) => {
    const [flat,add,mult] = values[i];
    stats[key] = Math.max(min, Math.min(max, flat*add*mult));
  });
  return stats;
}

export function grant(run,car,p) {
  if (!p || car.id !== 0 || run.kit !== car.kit) return false;
  if (p.id === 'scrap') {
    run.scrap += 30;
    run.totalScrap += 30;
    return true;
  }
  p = catalog.get(p.id);
  if (!p || !eligible(run.kit,p,run.unlocked)) return false;
  equip(run.kit,p);
  const before = car.stats;
  car.stats = statsFor(car.model,run.kit);
  const increase = Math.max(0,car.stats.hp-before.hp) + (p.effect === repair ? 45 : 0);
  if (car.hp > 0) {
    car.hp = Math.min(car.stats.hp,car.hp+increase);
    run.health = car.hp;
  } else if (run.health > 0) {
    // Team victory can leave the player spectating a destroyed chassis.
    run.health = Math.min(car.stats.hp,run.health+increase);
  }
  car.boost = Math.min(car.stats.boost, car.boost + Math.max(0,car.stats.boost-before.boost));
  return true;
}

export function makeCar(model, kit=starter(), boss=null) {
  const stats = statsFor(model,kit,boss?.hp || 0);
  return {
    id:0, team:0, model, color:0xff5c12, name:boss?.callSign || stats.name,
    x:-28,z:27,a:0,aim:0,stats,hp:stats.hp,kit,boss:!!boss,
    vx:0,vz:0,speed:0,boost:stats.boost,boosting:false,drifting:false,
    flash:0,hurt:0,turn:0
  };
}

function botKit(run,budget,boss) {
  const kit = starter();
  if (budget > 0) {
    kit.armor[0] = Math.min(3,1+Math.floor(budget/3));
    kit.integrity[0] = 1;
  }
  if (budget > 1) {
    kit.primary = roll(run,2);
    kit.secondary = 2 + roll(run,3);
  }
  const preferred = boss ? 'Ram' : ['Ram','Guns','Armor','Hull'][roll(run,4)];
  for (let i=0;i<budget;i++) {
    const pool = perks.filter(p => p.effect !== repair && p.effect !== weapon && eligible(kit,p,unlocks));
    const candidates = [];
    while (candidates.length < 3 && pool.length) {
      const part = weighted(run,pool);
      candidates.push(part);
      pool.splice(pool.indexOf(part),1);
    }
    if (candidates.length) equip(kit,candidates.find(p => p.category === preferred) || candidates[0]);
  }
  if (boss) {
    kit.armor[0] = 3;
    kit.primary = boss.primary;
    kit.secondary = boss.alt;
  }
  return kit;
}

const rivals = [0xe63848,0xafd739,0xae69f3,0xff477d,0xfbd35b,0x428dff,0xf23b4b];
export function makeFleet(run,profile,arena=createArena({layout:'foundry',size:'large'})) {
  run.unlocked = profile.unlocks.slice();
  const round = rounds[run.index-1];
  const boss = round.boss ? bosses[run.index] : null;
  const raid = ['hold','demo'].includes(run.goal);
  const size = arena.practice?1:boss?2:raid&&!run.teams?Math.min(5,round.grid):round.grid;
  const fleet = [];
  for (let i=0;i<size;i++) {
    const team = run.teams ? Number(i >= size/2) : i;
    const model = i === 0 ? run.model : boss ? boss.model : roll(run, Math.min(5,round.budget+2));
    const car = i === 0 ? makeCar(model,run.kit) : makeCar(model,botKit(run,round.budget,boss),boss);
    car.id = i;
    car.team = raid && team !== 0 ? 1 : team;
    car.signature=signature[model];
    if (i === 0) car.hp = Math.min(car.stats.hp,run.health ?? car.stats.hp);
    else car.color = team === 0 ? 0x28dfc0 : rivals[i-1];
    const slot = run.teams && size>1 ? i%(size/2)+team*4 : [0,4,1,5,2,6,3,7][i];
    Object.assign(car,arena.spawns[slot]);
    car.aim = car.a;
    fleet.push(car);
  }
  return fleet;
}
