"""Use the Unity project's actual tuning, model exports and synthesized sounds."""
import base64, json, os, yaml
from pathlib import Path
base=Path(__file__).resolve().parent
R=base.parent/'Deadlock'/'Assets'/'_Game'/'Resources'
def rows(group):
    for f in sorted((R/group).glob('*.asset')):
        d=yaml.safe_load(f.read_text().split('\n',3)[3])['MonoBehaviour']
        yield {k:v for k,v in d.items() if not k.startswith('m_')}
def city():
    # Unity CityPlan.cs uses System.Random(312).
    values=[0]*56; previous=161803398-312; values[55]=previous; current=1
    mod=2147483647
    for i in range(1,55):
        n=21*i%55
        values[n]=current; current=(previous-current)%mod; previous=values[n]
    for _ in range(4):
        for i in range(1,56): values[i]=(values[i]-values[1+(i+30)%55])%mod
    pos=0; alt=21
    def rand(n):
        nonlocal pos,alt
        pos=pos%55+1;alt=alt%55+1;values[pos]=(values[pos]-values[alt])%mod
        return int(n*values[pos]/mod)
    result=[]
    def block(x,z,w,d,h,style):
        result.append(dict(x=x,z=z,w=w,d=d,h=h,style=style))
    for i in range(-2,3):
        for j in range(-2,3):
            if i==0 and j==0:continue
            x,z,style,h=i*56,j*56,rand(4),10+rand(26)
            if abs(i)+abs(j)==3:
                for s in (-1,1):
                    if abs(i)==2:block(x,z+s*12,36,12,h+s*4,style)
                    else:block(x+s*12,z,12,36,h+s*4,style)
            elif abs(i)==abs(j)==1:block(x+i*8.64,z,18.72,36,12,style)
            else:block(x,z,36,36,h,style)
    for s in (-1,1):
        for z in (9,-9):block(s*13,z,9,2,1.7,4)
    return result
def js(**args):
    return '// Generated from Deadlock Unity assets by export_data.py\n' + ''.join('export const '+k+'='+json.dumps(v,separators=(',',':'))+';\n' for k,v in args.items())
data=dict(cars=[v['stats'] for v in sorted(rows('Cars'),key=lambda v:v['model'])],guns=sorted([g['spec'] for g in rows('Guns')],key=lambda g:g['kind']),rounds=sorted(rows('Rounds'),key=lambda r:r['number']),perks=[p['data'] for p in rows('Perks')],bosses={10 if b['callSign']=='THE COMPACTOR' else 5:b for b in rows('Bosses')},bodies=[json.loads((R/'Bodies'/f'{i}.json').read_text()) for i in range(5)],blocks=city(),recipes=list(rows('Recipes')))
assert [len(v) for v in data.values()]==[5,6,10,41,2,5,36,1]
(base/'src/data.js').write_text(js(**data))
(base/'src/sounds.js').write_text(js(clips={f.stem:base64.b64encode(f.read_bytes()).decode() for f in sorted((R/'Sound').glob('*.wav'))}))
print('Exported',[(k,len(v)) for k,v in data.items()])
