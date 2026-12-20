"""Read live game assets, estimate paper ceilings, and audit round definitions.
Requires PyYAML. Run from the project root or beside it. No Unity runtime needed."""
from pathlib import Path
from math import sqrt,ceil
import yaml
root=next(p for p in [Path.cwd(),Path.cwd()/'Deadlock',Path(__file__).resolve().parent.parent,Path(__file__).resolve().parent.parent/'Deadlock'] if (p/'Assets/_Game/Resources').exists())
res=root/'Assets/_Game/Resources'
def info(path):return next(iter(yaml.safe_load('\n'.join(path.read_text().splitlines()[3:])).values()))
cars=[info(p)['stats'] for p in sorted((res/'Cars').glob('*.asset'))]
st=info(root/'ProjectSettings/TimeManager.asset')['Fixed Timestep']
guns={p.stem:info(p)['spec'] for p in (res/'Guns').glob('*.asset')}
rounds=sorted([info(p) for p in (res/'Rounds').glob('*.asset')],key=lambda r:r['number'])
assert len(cars)==5 and len(guns)==6 and [r['number'] for r in rounds]==list(range(1,11))
assert all(0<=r['skill']<=1 and (r['grid'] in (4,6,8) or r['boss']) for r in rounds)
assert [r['number'] for r in rounds if r['boss']]==[5,10]
for r in rounds:
 if r['boss']:
  boss=info(res/('Bosses/B%d.asset'%r['number']))
  base=cars[boss['model']]
  print('Boss %d before modifiers: %s HP'%(r['number'],base['hp']+boss['hp']))
print('Steady raw DPS ceilings at fixed timestep, all pellets hit, no armor, no pickups')
for name,g in sorted(guns.items()):
 n=g['rounds'];period=ceil((1/g['rate'])/st)*st
 cycle=(n-1)*period+max(g['reload'],period)
 print('%-12s %5.1f'%(name,n*g['pellets']*g['damage']/cycle))
assert st==.02
print('Effective HP and vs. 45m/s normal-speed front impact, no armor upgrades')
print('targets:',*[t['name'] for t in cars])
for a in cars:
 def damage(t):return min(.8*t["hp"],min(110,(45-8)**2*.060)*min(1.38,max(.65,sqrt(a['mass']/t['mass'])))*a["ram"])*(1-t['armor'])
 print('%-8s %5.1f'%(a['name'],a['hp']/(1-a['armor'])),*[round(damage(t)) for t in cars])
print('Validated ten round budgets, six guns, five classes and both boss definitions.')
pool=[info(p)['data'] for p in (res/'Perks').glob('*.asset')]
fresh=[p for p in pool if not p.get('locked') and not p.get('requires') and p['id']!='hail']
for kind,choices in [('level',fresh),('shop',[p for p in fresh if p['effect']!=3])]:
 weight=sum(p['weight'] for p in choices)
 secondary=sum(p['weight'] for p in choices if p['category']=='Secondary')
 print(f'Fresh profile {kind} first raw draw secondary odds: {secondary}/{weight} = {secondary/weight:.2%} before guarantees')
