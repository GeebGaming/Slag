"""Writes the game's car models: blender -b --factory-startup --python make.py -- VIPER,JACKAL|all [look]
Each file in Resources/Cars holds a full copy and a light one."""
import sys, os, time, struct; H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H)
import bpy, kit, carkit, cars, kits, scenery; cars.CARS.update(kits.KITS); S_=scenery.ITEMS; A=sys.argv[sys.argv.index('--')+1:]; OUT=H+'/../../Assets/SlagBowl/Resources/Cars'; os.makedirs(OUT,exist_ok=True)
NAMES=['paint','paint2']+[n for n in kit.M if n not in('paint','paint2')]
CARS=dict(cars.CARS); CARS.update(S_)
for n in (A[0].split(',') if A[0] not in('all','scenery') else S_ if A[0]=='scenery' else cars.CARS):
    t=time.time(); body=b''; info=[]
    for q in (1,0):
        kit.clear(); kit.Q=q; k=CARS[n](); n in S_ or carkit.clear(k); order=[p for p in k.parts if k.parts[p]]; P2=min(('white','black','yellow','flame','brass','canvas'),key=lambda x:sum((a-b)**2 for a,b in zip(kit.M[x][0],k.mats['paint2'][0]))); [m.__setitem__(slice(None),[P2 if y=='paint2' else y for y in m]) for p in order for _,_,_,m in k.parts[p]]; b,c=k.export(order,k.org,NAMES,20 if q else 12,getattr(k,'reach',.5),getattr(k,'floor',False)); body+=struct.pack('<i',len(b))+b; info.append(c)
    os.makedirs(OUT+'/../Scenery',exist_ok=True); open(f"{OUT+('/../Scenery' if n in S_ else '')}/{n.lower()}.bytes",'wb').write(b'SLC1'+struct.pack('<i',len(NAMES))+b''.join(struct.pack('<i',len(x))+x.encode() for x in NAMES)+body)
    print('MADE',n,info[0],'LIGHT',info[1],round(len(body)/1e6,2),'MB',round(time.time()-t,1),'s',flush=True)
    if 'look' in A:
        kit.clear(); kit.Q=1; k=CARS[n](); k.parts.pop('Rim',None); k.show(); kit.stage([(6.4,-5.2,2.6),(-6.2,5.0,3.0)],[(0,0,.8)]*2,H+f'/out/{n}_%d.png',50,(960,540),24)
    if 'count' in A:
        for q in (1,0): kit.clear(); kit.Q=q; k=CARS[n](); L=sorted(((len(t_),m[0],i) for i,(c,t_,_,m) in enumerate(k.parts['Body'])),reverse=True); print('MADE top',q,L[:14],len(L))
