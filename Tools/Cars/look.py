import sys, os, time, importlib, traceback; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit; A=sys.argv[sys.argv.index('--')+1:]; mod=importlib.import_module(A[0]); L=getattr(mod,A[0].upper()); H=os.path.dirname(os.path.abspath(__file__))
for n in A[1].split(','):
    t=time.time(); kit.clear()
    try: k=L[n](); k.show()
    except Exception: print('FAILED',n); traceback.print_exc(limit=-3); continue
    print('MADE',n,sum(len(t_) for p in k.parts.values() for _,t_,_,_ in p),'triangles',round(time.time()-t,1),'s'); R=(800,450)
    if A[0]=='cars': z=.8 if n!='DOZER' else 1.4; q=1 if n!='DOZER' else 1.25; kit.stage([(6.4*q,-5.2*q,2.6*q),(-6.2*q,5.0*q,3.0*q)],[(0,0,z)]*2,H+f'/out/{n}_%d.png',50,R,24)
    elif A[0]=='people': kit.stage([(1.5,-.75,1.75)],[(0,0,1.45 if n!='sit' else 1.1)],H+f'/out/{n}_%d.png',50,(480,640),24)
    elif A[0]=='scenery': q,z={'container':(1.75,1.5),'ramp':(1.7,1.1),'barrier':(.5,.45),'drum':(.45,.7)}[n]; kit.stage([(6.4*q,-5.6*q,2.7*q),(-6.4*q,5.6*q,3.4*q)],[(0,0,z)]*2,H+f'/out/{n}_%d.png',45,(1200,675),32)
    else: kit.stage([(3.1,-2.7,1.9)],[(.3,0,.5)],H+f'/out/{n}_%d.png',50,R,24)
