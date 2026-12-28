import sys, os, json, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from carkit import *
from carkit import rim as rim_
HERE=os.path.dirname(os.path.abspath(__file__)); DATA={c['name']:c for c in json.load(open(HERE+'/cars.json'))}
def base(name, **kw):
    WIDE.clear(); WIDE.update({'SKIPJACK':{.6:1.3},'RONIN':{.44:1.1,.46:1.3},'DOZER':{.58:1.2},'KINGPIN':{.46:1.05},'FURNACE':{.42:.8,.6:1.45}}.get(name,{}))
    c=DATA[name]; k=Kit(**kw); k.c=c; k.w=[(w['p'][2],-w['p'][0],w['r']) for w in c['wheels']]; k.org={p['n']:(p['p'][2],-p['p'][0],p['p'][1]) for p in c['parts']}; k.org['Body']=(0,0,0); k.sock=(c['socket'][2],0,c['socket'][1]); k.pipes=[(p['p'][2],-p['p'][0],p['p'][1]) for p in c['pipes']]; return k
def wheels(k, w, rim='steel', cap='paint', spokes=5, lock=True, **_):
    """the tires are made in the game (Tread.cs); this is the wheel inside them"""
    globals()['rim_'](k,rim,cap,spokes,lock)
def plates(k, size, mat='steel', style=0):
    """the four bolt-on door plates that can be shot off"""
    for i in range(4):
        n=f'Plate_{i}'; k.at=n; x,y,z=k.org[n]; s=1 if y>0 else -1; L,H=size; y+=s*.09; x0,z0=x,z
        lo,hi,floor=x-L/2,x+L/2,0   # keep clear of the tires: end the plate short of them, or lift it over them when too little would be left
        for wx,wy,wr in k.w:
            if wy*s<0: continue
            reach=wr*SLIM+(.1 if wx>.6 else .03)
            if z-H/2>wr*SLIM*2+.1: continue
            if wx-reach<hi and wx>x+.12: hi=wx-reach
            elif wx+reach>lo and wx<x-.12: lo=wx+reach
            elif abs(wx-x)<=.12: floor=max(floor,wr*SLIM*2+.16)
        if hi-lo<L*.5: floor=max(wr*SLIM*2+.16 for _,_,wr in k.w); lo,hi=x-L/2,x+L/2
        if floor>z-H/2: H=min(H,.34); z=floor+H/2
        L=hi-lo; x=(lo+hi)/2
        k.plate([(-L/2,-H/2+.05),(-L/2+.05,-H/2),(L/2-.03,-H/2),(L/2,-H/2+.06),(L/2,H/2-.03),(L/2-.06,H/2),(-L/2+.02,H/2),(-L/2,H/2-.05)],.016,(x,y,z),Matrix(((1,0,0),(0,0,s),(0,1,0))) ,mat,.005)
        if style==0: [k.box((x+.0,y+s*.022,z+q*H*.24),(L*.74,.018,H*.09),'dark',bevel=.005) for q in (-1,0,1)]
        if style==1: k.raw([(x+u*L*.5+v_,y+s*(.0165),z+w*H*.3) for u,w,v_ in ((-.8,-1,0),(-.8,1,L*.16),(.62,1,L*.16),(.62,-1,0))],[(0,1,2,3)],'yellow',30) or [k.raw([(x+(-.8+i*.36)*L*.5+q,y+s*.0185,z+w*H*.3) for q,w in ((0,-1),(L*.16,1),(L*.25,1),(L*.09,-1))],[(0,1,2,3)],'black',30) for i in range(4)]
        for a in (-1,1):
            for b in (-1,1): k.bolt((x+a*(L/2-.055),y+s*.017,z+b*(H/2-.05)),(0,s,0),.015); k.cyl((x+a*(L/2-.055),y-s*.09,z+b*(H/2-.05)),(x+a*(L/2-.055),y,z+b*(H/2-.05)),.012,'dark',n=10)
    k.at='Body'
def ring(k, r=.42):
    x,_,z=k.sock; k.lathe([(-.06,r*1.12),(-.02,r*1.12),(-.008,r*1.08),(-.008,r*.9),(-.04,r*.88)],'dark',(x,0,z),(0,0,1),48); [k.bolt((x+math.cos(i*tau/12)*r,math.sin(i*tau/12)*r,z-.009),(0,0,1),.013) for i in range(12)]
def viper():
    """a stripped muscle car: long bonnet, blower, ducktail, big wing"""
    k=base('VIPER',paint=(.70,.045,.035),paint2=(.85,.83,.77)); W=[(-2.3,.93),(-1.9,1.03),(-1.4,1.08),(-.7,1.02),(.2,1.0),(1.1,1.08),(1.6,1.09),(2.1,1.0),(2.32,.9)]
    top=[(-2.32,1.02),(-1.9,1.05),(-1.3,1.03),(-.4,1.0),(.6,1.0),(1.4,.965),(2.0,.9),(2.32,.82)]; sh=[(-2.32,.95),(-1.9,1.03),(-1.4,1.05),(-.7,.95),(.4,.93),(1.1,1.0),(1.5,1.02),(1.95,.93),(2.32,.78)]; bot=[(-2.32,.46),(-1.9,.34),(-1,.3),(1,.3),(1.9,.33),(2.32,.42)]
    S=shell(k,(-2.32,2.3),top,sh,bot,W,k.w,gaps=(-.72,.62),hood=(.72,2.12),trunk=(-2.2,-1.5),inner=.77,arch=.06)
    flare(k,k.w,W,w=.23); under(k,k.w,-2.3,2.3,.26)
    w=glasshouse(k,(-1.55,.66,.86,.96),(-1.02,.02,.66,1.52),[(.04,.52),(.58,.93)],roofmat='paint',r=(.2,.17)); 
    # stripes
    for s in (1,-1):
        for a,b in ((.735,2.105),(-2.18,-1.52)): 
            P=[a+(b-a)*i/24 for i in range(25)]; v=[V((x,s*y,interp(top,x)+.0035-.0009*(y/.1))) for x in P for y in (.07,.15,.23)]; k.raw(v,[(i*3+j,i*3+j+1,(i+1)*3+j+1,(i+1)*3+j) for i in range(24) for j in range(2)],'paint2',60,fix=True)
    blower(k,(1.28,0,.96),.86)
    # nose: grille, lamps, splitter
    k.box((2.285,0,.68),(.06,1.42,.24),'black',bevel=.03,seg=3); [k.box((2.32,0,.59+i*.036),(.022,1.36,.011),'dark',bevel=.004) for i in range(6)]; [k.box((2.325,y,.68),(.02,.014,.22),'dark',bevel=.004) for y in (-.36,0,.36)]
    for s in (1,-1): k.lamp((2.325,s*.56,.69),(1,0,0),.082); k.lamp((2.325,s*.36,.69),(1,0,0),.06,'amber'); k.box((2.28,s*.8,.55),(.05,.16,.05),'amber',bevel=.012)
    k.plate([(-.98,0),(-.86,.2),(.86,.2),(.98,0),(.9,-.16),(-.9,-.16)],.022,(2.2,0,.35),Matrix(((0,1,0),(1,0,0),(0,0,1))),'trim'); [k.tube([(2.36,y,.36),(2.29,y,.52)],.01,'steel',8,1,False) for y in (-.6,.6)]
    # tail: lamps, plate, bumper, wing
    k.box((-2.305,0,.83),(.03,1.62,.15),'trim',bevel=.012); [k.box((-2.325,s*(.44+i*.13),.83),(.02,.105,.095),'tail',bevel=.012,seg=3) for s in (1,-1) for i in range(3)]; k.box((-2.33,0,.83),(.012,.34,.12),'white',bevel=.004)
    k.tube([(-2.2,-.95,.58),(-2.38,-.8,.58),(-2.4,0,.58),(-2.38,.8,.58),(-2.2,.95,.58)],.045,'steel',16); k.box((-2.27,0,.44),(.08,1.2,.13),'black',bevel=.02)
    for s in (1,-1):
        k.plate([(-.13,0),(.09,0),(.16,.36),(-.02,.36)],.014,(-1.98,s*.62,1.04),Matrix(((-1,0,0),(0,0,s),(0,1,0))),'dark'); k.plate([(-.24,-.09),(.2,-.06),(.22,.09),(-.2,.13)],.012,(-2.08,s*.985,1.42),Matrix(((-1,0,0),(0,0,s),(0,1,0))),'dark')
    a=[(.0,.0),(.1,.026),(.24,.03),(.36,.012),(.36,-.002),(.2,.008),(.05,-.012)]; k.sweep([(-q,h) for q,h in a],[(-1.92,-.98,1.41),(-1.92,.98,1.41)],(0,0,1),'dark',ang=30); k.box((-2.3,0,1.445),(.012,1.95,.05),'dark',rot(ry=-15),.003)
    # sides: mirrors, handles, side pipes, sill armour
    for s in (1,-1):
        k.tube([(.5,s*.84,1.0),(.52,s*.98,1.06)],.014,'dark',8,1,False); k.box((.51,s*1.06,1.1),(.07,.2,.12),'paint',bevel=.03,seg=4); k.box((.474,s*1.06,1.1),(.006,.17,.095),'glass',bevel=.002)
        k.box((-.52,s*1.0,.86),(.16,.03,.028),'chrome',bevel=.01,seg=3); pipe(k,[(1.02,s*.9,.45),(.86,s*1.06,.37),(.3,s*1.12,.34),(-.75,s*1.12,.34),(-.98,s*1.16,.35)],.05,'raw'); k.box((-.1,s*1.135,.37),(1.0,.02,.12),'dark',bevel=.006); [k.box((-.5+i*.1,s*1.148,.37),(.05,.012,.06),'black',bevel=.004) for i in range(9)]
        px,py,pz=k.pipes[0 if s*k.pipes[0][1]>0 else 1]; pipe(k,[(px+.6,py*.7,pz+.02),(px+.3,py,pz),(px,py,pz)],.045)
        for a in (.55,.38): k.lathe([(-.01,.012),(.01,.02),(.02,.02)],'chrome',(1.98,s*a,interp(top,1.98)),(0,0,1),12)
    # cage and window armour
    for K,a,b,c,d,nn in w:
        if K=='b': slats(k,a,b,c,d,6,'dark',nn)
        if K in 'rl' and a.x<-.3 and b.x<-.3: slats(k,a,b,c,d,4,'steel',nn)
    ring(k)
    # ram: a spiked beam
    k.at='Ram'; o=V(k.org['Ram']); k.box(o+V((.02,0,.02)),(.12,2.14,.2),'steel',bevel=.014); k.box(o+V((.085,0,.02)),(.02,2.0,.09),'dark',bevel=.005); k.row(o+V((.082,-1.0,.095)),o+V((.082,1.0,.095)),14,(1,0,0),.013)
    for i in range(8): y=-.92+i*1.84/7; k.lathe([(0,.06),(.012,.06),(.02,.045),(.3,.004),(.305,0)],'raw',o+V((.09,y,.02)),(1,0,-.06),16,40); k.weld([o+V((.092,y+math.cos(q*tau/10)*.06,.02+math.sin(q*tau/10)*.06)) for q in range(11)],.007)
    for s in (1,-1): k.box(o+V((-.08,s*.6,0)),(.2,.09,.13),'dark',bevel=.01); k.box(o+V((.03,s*1.05,.02)),(.18,.03,.3),'steel',bevel=.008); k.lathe([(0,.045),(.03,.045),(.03,.02),(0,.02)],'red',o+V((.09,s*.5,-.1)),(0,1,0),20,cap=False)
    wheels(k,.36,style='mud',rim='dark',cap='red',spokes=5,rear=dict(w=.42)); plates(k,(.6,.4)); return k

# ---- shared fittings
def stripe(k, top, a, b, ys, mat='paint2'):
    for s in (1,-1):
        P=[a+(b-a)*i/20 for i in range(21)]; y0,y1=ys; k.raw([V((x,s*y,interp(top,x)+.0036-.0012*(y/.12))) for x in P for y in (y0,(y0+y1)/2,y1)],[(i*3+j,i*3+j+1,(i+1)*3+j+1,(i+1)*3+j) for i in range(20) for j in range(2)],mat,60)
def mirror(k, x, y, z, mat='paint'):
    for s in (1,-1): k.tube([(x,s*(y-.1),z-.1),(x,s*(y+.04),z-.03)],.014,'dark',8,1,False); k.box((x,s*(y+.11),z),(.07,.18,.14),mat,bevel=.03,seg=4); k.box((x-.036,s*(y+.11),z),(.006,.15,.11),'glass',bevel=.002)
def grille(k, x, z, w, h, n=6, bars=(), mat='dark', dirn=1):
    k.box((x-dirn*.02,0,z),(.06,w,h),'black',bevel=.02,seg=3); [k.box((x+dirn*.016,0,z-h/2+h*(i+.5)/n),(.022,w-.04,h/n*.36),mat,bevel=.004) for i in range(n)]; [k.box((x+dirn*.02,y,z),(.022,.016,h-.02),mat,bevel=.004) for y in bars]
    k.tube([(x+dirn*.012,-w/2,z-h/2),(x+dirn*.012,w/2,z-h/2),(x+dirn*.012,w/2,z+h/2),(x+dirn*.012,-w/2,z+h/2),(x+dirn*.012,-w/2,z-h/2)],.014,mat,8,1,False)
def tails(k, x, y, z, n=2, r=.055, box=None):
    for s in (1,-1):
        for i in range(n):
            if box: k.box((x,s*(y-i*(box[0]+.02)),z),(.03,*box),'tail',bevel=.012,seg=3); k.box((x+.012,s*(y-i*(box[0]+.02)),z),(.03,box[0]+.03,box[1]+.03),'dark',bevel=.01)
            else: k.lamp((x,s*(y-i*r*2.6),z),(-1,0,0),r,'tail')
def bar(k, x, y, z, bow=.12, r=.045, mat='steel'): q=1 if x>0 else -1; k.tube([(x-q*bow*1.6,-y,z),(x-q*.02,-y*.84,z),(x,0,z),(x-q*.02,y*.84,z),(x-q*bow*1.6,y,z)],r,mat,16)
def spikes(k, hw, n=8, L=.3):
    k.at='Ram'; o=V(k.org['Ram']); k.box(o+V((.02,0,.02)),(.12,hw*2,.2),'steel',bevel=.014); k.box(o+V((.085,0,.02)),(.02,hw*1.88,.09),'dark',bevel=.005); k.row(o+V((.082,-hw*.94,.095)),o+V((.082,hw*.94,.095)),14,(1,0,0),.013)
    for i in range(n): y=-hw*.86+i*hw*1.72/(n-1); k.lathe([(0,.06),(.012,.06),(.02,.045),(L,.004),(L+.005,0)],'raw',o+V((.09,y,.02)),(1,0,-.06),16,40); k.weld([o+V((.092,y+math.cos(q*tau/10)*.06,.02+math.sin(q*tau/10)*.06)) for q in range(11)],.007)
    for s in (1,-1): k.box(o+V((-.08,s*hw*.56,0)),(.2,.09,.13),'dark',bevel=.01); k.box(o+V((.03,s*(hw-.02),.02)),(.18,.03,.3),'steel',bevel=.008)
    k.at='Body'
def blade(k, hw, lo, hi, depth=.3, mat='paint', teeth=True, ribs=6):
    """a curved dozer blade: the push face, an edge that cuts, ribs behind"""
    k.at='Ram'; o=V(k.org['Ram']); H=hi-lo; f=lambda t:(depth*(.95-3.2*t*(1-t)*.62-.35*t)); A=[(f(i/14),lo+H*i/14) for i in range(15)]; prof=[(a,b) for a,b in A]+[(a-.03,b) for a,b in reversed(A)]
    k.sweep([(a,b) for a,b in prof],[o+V((0,-hw,0)),o+V((0,hw,0))],(0,0,1),mat,ang=28); a,b=A[0]; k.box(o+V((a+.012,0,b+.01)),(.05,hw*2+.02,.11),'raw',rot(ry=-24),.008); k.row(o+V((a+.03,-hw*.94,b+.03)),o+V((a+.03,hw*.94,b+.03)),12,(1,0,.4),.014)
    k.tube([o+V((A[-1][0]-.015,-hw,hi)),o+V((A[-1][0]-.015,hw,hi))],.028,'dark',12,1,False)
    for i in range(ribs): y=-hw*.86+i*hw*1.72/(ribs-1); k.plate([(A[j][0]-.03,A[j][1]) for j in range(0,15,2)]+[(-.02,hi-.1),(-.02,lo+.12)],.022,o+V((0,y,0)),Matrix(((1,0,0),(0,0,1),(0,1,0))),'dark',.003,1)
    for s in (1,-1): k.plate([(A[j][0]+.035,A[j][1]) for j in range(0,15,2)]+[(A[-1][0]-.06,hi),(-.0,lo+.05)],.024,o+V((0,s*hw-.012,0)),Matrix(((1,0,0),(0,0,1),(0,1,0))),mat,.004,1); k.cyl(o+V((-.16,s*hw*.5,lo+H*.55)),o+V((.02,s*hw*.5,lo+H*.55)),.035,'chrome'); k.box(o+V((-.12,s*hw*.5,lo+H*.3)),(.24,.1,.12),'dark')
    if teeth: [k.box(o+V((a+.07,-hw*.9+i*hw*1.8/8,b-.01)),(.13,.07,.035),'raw',rot(ry=20),.01) for i in range(9)]
    k.at='Body'
def bullbar(k, hw, h, mat='steel', r=.035):
    k.at='Ram'; o=V(k.org['Ram']); [k.tube([o+V((-.14,-hw,z*.9)),o+V((.04,-hw*.86,z)),o+V((.07,0,z)),o+V((.04,hw*.86,z)),o+V((-.14,hw,z*.9))],r,mat,14) for z in (-h*.5,h*.5)]; [k.cyl(o+V((.05,y,-h*.5)),o+V((.05,y,h*.5)),r*.8,mat) for y in (-hw*.55,-hw*.2,hw*.2,hw*.55)]; k.box(o+V((-.05,0,0)),(.14,hw*1.1,h*.5),'dark'); k.lathe([(-.09,.04),(-.09,.06),(-.07,.045),(.07,.045),(.09,.06),(.09,.04)],'raw',o+V((.03,0,-.02)),(0,1,0),24); [k.lamp(o+V((.03,s*hw*.38,h*.5+.09)),(1,0,0),.06) for s in (1,-1)]; k.at='Body'
def guards(k, w, kinds='rl', n=4, mat='steel', skip=lambda a,b:False, net=False):
    for K,a,b,c,d,nn in w:
        if K in kinds and not skip(a,b): mesh_guard(k,a,b,c,d,nn,mat=mat) if net else slats(k,a,b,c,d,n,mat,nn)
def rack(k, x0, x1, y, z, stuff=True):
    k.tube([(x0,-y,z+.09),(x1,-y,z+.09),(x1,y,z+.09),(x0,y,z+.09),(x0,-y,z+.09)],.016,'dark',10,1,False); [k.cyl((x,-y,z+.02),(x,y,z+.02),.012,'dark',n=8) for x in np.linspace(x0,x1,5)]; [k.cyl((x,s*y,z-.05),(x,s*y,z+.09),.012,'dark',n=8) for x in (x0,x1) for s in (1,-1)]
def tail_pipes(k, bend=.4, r=.045):
    for x,y,z in k.pipes: pipe(k,[(x+bend+.35,y*.75,z+.02),(x+bend*.5,y,z),(x,y,z)],r)
def stack(k, x, y, z0, z1, r=.06):
    for s in (1,-1):
        k.tube([(x,s*(y-.2),z0-.1),(x,s*y,z0),(x,s*y,z0+.12),(x,s*y,z1-.12)],r*.8,'dark',18); k.cyl((x,s*y,z0+.2),(x,s*y,z1-.25),r*1.25,'steel',n=28)
        for i in range(7): z=z0+.27+i*(z1-z0-.6)/6; [k.box((x+math.cos(a)*r*1.24,s*y+math.sin(a)*r*1.24,z),(.008,.02,.045),'black',rot(rz=math.degrees(a)),.002,1) for a in np.linspace(0,tau,9)[:8]]
        pipe(k,[(x,s*y,z1-.16),(x-.02,s*y,z1-.06),(x-.08,s*y,z1)],r*.8,'dark')

ring,rack,stack=[tag(f,'keep') for f in (ring,rack,stack)]; stripe,grille,tails,bar=[tag(f,'move') for f in (stripe,grille,tails,bar)]
def skin(S, x, y):
    """the point on the bonnet at this distance from the middle"""
    return min((S(x,7+i*.05) for i in range(80)),key=lambda p:abs(p.y-y))
def slit(k, S, x0, x1, y0, y1, s):
    """a headlamp let into the bonnet: dark surround, two lights under a brow"""
    def patch(a,b,c,d,h,mat):
        n=8; v=[]
        for i in range(n+1):
            for j in range(n+1): p=skin(S,a+(b-a)*i/n+(c+(d-c)*j/n-y0)*-.25,c+(d-c)*j/n); v.append(V((p.x,s*(c+(d-c)*j/n),p.z+h)))
        w=n+1; k.raw(v,[(i*w+j,i*w+j+1,(i+1)*w+j+1,(i+1)*w+j) for i in range(n) for j in range(n)],mat,50)
    patch(x0,x1,y0,y1,.005,'black'); L=y1-y0; [patch(x0+.05,x1-.03,y0+L*(.08+i*.48),y0+L*(.44+i*.48),.011,'head') for i in (0,1)]
def jackal():
    """a stubby lifted 4x4 with a plough"""
    k=base('JACKAL',paint=(.82,.52,.05),paint2=(.1,.1,.11)); W=[(-1.8,.72),(-1.06,.80),(0,.76),(1.06,.8),(1.85,.72)]; top=[(-1.8,1.28),(0,1.27),(.6,1.27),(1.3,1.24),(1.86,1.15)]; sh=[(-1.8,1.2),(-1.06,1.3),(-.2,1.22),(.4,1.21),(1.06,1.3),(1.86,1.1)]; bot=[(-1.8,.62),(-1.2,.5),(1.2,.5),(1.86,.62)]
    shell(k,(-1.8,1.84),top,sh,bot,W,k.w,gaps=(-.45,.42),hood=(.62,1.72),crown=.02,inner=.42,arch=.06); flare(k,k.w,W,w=.34,r=.075); under(k,k.w,-1.8,1.8,.46,.3)
    w=glasshouse(k,(-1.45,.55,.7,1.24),(-1.2,.28,.6,1.76),[(.06,.47),(.54,.92)],r=(.13,.13)); guards(k,w,'rl',3,'dark',lambda a,b:a.x>-.2 or b.x>-.2); guards(k,w,'b',5,'dark'); ring(k,.36); stripe(k,top,.66,1.7,(.06,.24))
    grille(k,1.86,.95,.66,.26,1,(-.24,-.16,-.08,0,.08,.16,.24)); [k.lamp((1.86,s*.5,.98),(1,0,0),.095) for s in (1,-1)]; [k.lamp((1.86,s*.5,.8),(1,0,0),.035,'amber') for s in (1,-1)]; tails(k,-1.81,.6,1.0,1,0,(.13,.2)); bar(k,-1.94,.8,.72); mirror(k,.42,.74,1.36); tail_pipes(k)
    k.tube([(1.55,.52,1.2),(1.5,.6,1.35),(.55,.66,1.42),(.32,.64,1.86),(.2,.6,1.9)],.045,'dark',14); k.lathe([(0,.05),(.02,.1),(.1,.1),(.12,.06)],'dark',(.2,.6,1.88),(0,0,1),24)
    c=(-1.92,.28,1.12); k.at='W'; k.parts['W']=[]; wheel(k,.36,.2,style='mud',rim='dark',cap='steel',n=18); L=k.parts.pop('W'); k.at='Body'; R=np.array(((0,1,0),(-1,0,0),(0,0,1.)))
    k.parts['Body']+=[(q@R.T*np.array([-1,-1,1])*np.array([1,1,1])*1+np.array((c[0]-.02,0,c[2])),t,(n@R.T)*np.array([-1,-1,1]),m) for q,t,n,m in L]
    [k.lamp((.3+.0,y,1.84),(1,0,.0),.065,deep=.08) for y in (-.42,-.2,.2,.42)]; k.cyl((.24,-.52,1.8),(.24,.52,1.8),.018,'dark')
    blade(k,1.05,-.4,.42,.42); wheels(k,.5,style='mud',rim='yellow',cap='dark',spokes=6,n=20); plates(k,(.56,.36),'dark',1); return k
def bulwark():
    """an armoured cash van"""
    k=base('BULWARK',paint=(.06,.22,.58),paint2=(.8,.8,.78)); W=[(-2.45,1.0),(-1.7,1.13),(0,1.08),(1.7,1.13),(2.3,1.05),(2.5,.98)]; top=[(-2.45,1.36),(1.1,1.34),(1.9,1.3),(2.5,1.16)]; sh=[(-2.45,1.28),(0,1.28),(1.7,1.29),(2.5,1.08)]; bot=[(-2.45,.56),(-1.9,.44),(1.9,.44),(2.5,.56)]
    shell(k,(-2.45,2.48),top,sh,bot,W,k.w,gaps=(-.5,.32,1.1),hood=(1.45,2.36),crown=.02,arch=.06); flare(k,k.w,W,w=.24,r=.075); under(k,k.w,-2.4,2.4,.4)
    w=glasshouse(k,(-2.38,1.42,1.02,1.3),(-2.28,.86,.9,2.06),[(.05,.24),(.31,.5),(.57,.74),(.8,.95)],r=(.13,.12),t0=.16,t1=.78,bow=.03); guards(k,w,'rl',4,'steel',lambda a,b:a.x>.4 or b.x>.4); guards(k,w,'fb',net=True); ring(k)
    grille(k,2.5,.92,.9,.3,5,(-.22,.22)); [k.lamp((2.5,s*.66,.95),(1,0,0),.1) for s in (1,-1)]; [k.box((2.46,s*.87,.95),(.05,.1,.16),'amber',bevel=.012) for s in (1,-1)]; tails(k,-2.46,.86,1.05,1,0,(.12,.26)); bar(k,-2.6,1.05,.62,r=.055); mirror(k,1.2,1.04,1.46); tail_pipes(k)
    for s in (1,-1):
        k.box((-2.47,s*.42,1.2),(.02,.76,1.0),'paint',bevel=.01); [k.cyl((-2.49,s*.78,z),(-2.49,s*.78,z+.14),.022,'steel',n=12) for z in (.85,1.4)]; k.row((-2.3,s*1.075,.62),(1.0,s*1.09,.62),20,(0,s,0),.009,'steel',k.rivet); k.row((-2.2,s*1.0,1.33),(1.1,s*1.0,1.33),20,(0,s,.4),.009,'steel',k.rivet); k.box((-.1,s*1.12,.5),(2.1,.09,.06),'dark',bevel=.012)
    k.lathe([(0,.1),(.02,.12),(.03,.1),(.03,.0)],'steel',(-2.48,.12,1.2),(-1,0,0),24); [k.tube([(-2.5,.12,1.2),(-2.52,.12+math.cos(a)*.11,1.2+math.sin(a)*.11)],.012,'chrome',8,1,False) for a in (.4,2.5,4.6)]
    rack(k,-2.1,-.6,.7,2.12); [jerry(k,(-1.9+i*.2,.45,2.37),None,m) for i,m in enumerate(('red','canvas','red'))]; k.box((-1.6,-.3,2.28),(.7,.5,.26),'canvas',bevel=.06,seg=4); [k.box((-1.6+i*.42,-.3,2.29),(.04,.53,.28),'black',bevel=.02) for i in (-.5,.5)]
    k.box((.9,0,2.13),(.14,1.0,.08),'dark',bevel=.02); [k.box((.9,s*.32,2.2),(.13,.34,.09),q,bevel=.03,seg=3) for s,q in ((1,'tail'),(-1,'cyan'))]
    spikes(k,1.27,9); wheels(k,.42,style='truck',rim='steel',cap='dark',spokes=8); plates(k,(.6,.4)); return k
def oxide():
    """a six-wheel scrap hauler"""
    k=base('OXIDE',paint=(.68,.2,.04),paint2=(.8,.78,.7)); k.open=True; W=[(-2.68,.62),(-.3,.66),(-.1,.7),(.3,1.06),(1.8,1.1),(2.5,1.03),(2.72,.95)]; top=[(-2.68,1.18),(-.25,1.2),(-.05,1.42),(1.4,1.56),(2.0,1.5),(2.72,1.42)]; sh=[(-2.68,1.12),(-.25,1.14),(-.05,1.38),(1.8,1.48),(2.72,1.34)]; bot=[(-2.68,.86),(-.2,.84),(.1,.62),(1.1,.6),(2.4,.62),(2.72,.7)]
    F=[q for q in k.w if q[0]>0]; shell(k,(-2.68,2.68),top,sh,bot,W,F,gaps=(.16,1.02),hood=(1.72,2.56),crown=.02,arch=.07); flare(k,F,W,w=.24,r=.085); under(k,k.w,-2.6,2.6,.6,.45)
    w=glasshouse(k,(-.02,1.62,.98,1.46),(.08,1.36,.88,2.42),[(.12,.86)],r=(.12,.12),t0=.12,t1=.8,bow=.03); guards(k,w,'f',net=True); ring(k,.38); [k.box((1.38,0,2.46),(.36,1.7,.03),'dark',rot(ry=8),.01)]; [k.lamp((1.5,y,2.52),(1,0,0),.06,'amber') for y in (-.6,-.3,0,.3,.6)]
    grille(k,2.71,1.06,1.0,.5,8,(-.25,0,.25),'chrome'); [k.lamp((2.7,s*.74,1.1),(1,0,0),.11) for s in (1,-1)]; [k.lamp((2.7,s*.74,.86),(1,0,0),.05,'amber') for s in (1,-1)]; mirror(k,1.42,1.02,1.86,'dark'); stack(k,-.2,.84,1.3,2.68)
    # bed: planks, stakes, load of scrap
    [k.box((-1.5,y,1.3),(2.3,.2,.05),'wood',bevel=.01) for y in np.linspace(-.95,.95,9)]; [k.box((x,0,1.22),(.09,1.4,.1),'dark') for x in np.linspace(-2.5,-.5,5)]
    for s in (1,-1): [k.box((x,s*1.06,1.55),(.06,.05,.6),'rust') for x in np.linspace(-2.58,-.42,6)]; [k.box((-1.5,s*1.05,z),(2.26,.03,.15),'paint' if i%2 else 'rust',bevel=.006) for i,z in enumerate((1.45,1.64,1.8))]; tails(k,-2.72,.9,1.1,1,.06); k.box((-1.2,s*1.02,.98),(.02,.02,.02),'dark')
    [k.box((-2.62,0,z),(.03,2.08,.15),'rust',bevel=.006) for z in (1.45,1.64)]; k.lathe([(-.32,.28),(-.3,.3),(-.1,.3),(-.09,.315),(-.07,.3),(.07,.3),(.09,.315),(.1,.3),(.3,.3),(.32,.28)],'red',(-2.15,.5,1.66),(0,0,1),32); k.lathe([(-.32,.28),(-.3,.3),(.3,.3),(.32,.28)],'rust',(-2.1,-.45,1.62),(0,1,.0),32)
    rng=np.random.default_rng(3); [k.box((-.75-rng.random()*.9,rng.uniform(-.7,.7),1.45+rng.random()*.25),tuple(rng.uniform((.2,.15,.03),(.6,.5,.12))),str(rng.choice(['rust','steel','raw','paint','dark'])),rot(*rng.uniform(-40,40,3)),.01) for _ in range(16)]; [k.tube([(-1.5+rng.random()*.4,rng.uniform(-.7,.7),1.4),(-.8,rng.uniform(-.6,.6),2.0+rng.random()*.2)],.03,'rust',12,1,False) for _ in range(5)]
    tail_pipes(k); blade(k,1.35,-.42,.48,.42); wheels(k,.46,style='truck',rim='steel',cap='rust',spokes=8,n=24); plates(k,(.58,.38),'rust'); return k
def specter():
    """a low wedge: knife nose, louvred tail, glowing seams"""
    k=base('SPECTER',paint=(.02,.42,.34),paint2=(.1,.11,.12),shine=.88); W=[(-2.2,1.0),(-1.42,1.18),(-.4,1.04),(.4,1.04),(1.42,1.17),(2.0,1.02),(2.26,.84)]; top=[(-2.2,.98),(-1.4,.99),(-.6,.95),(.7,.86),(1.6,.72),(2.26,.52)]; sh=[(-2.2,.92),(-1.42,.96),(-.5,.86),(.5,.82),(1.42,1.0),(1.9,.74),(2.26,.48)]; bot=[(-2.2,.42),(-1.7,.27),(1.7,.24),(2.26,.32)]
    S=shell(k,(-2.2,2.24),top,sh,bot,W,k.w,gaps=(-.62,.5),hood=(1.0,2.02),trunk=(-2.1,-1.0),crown=.02,arch=.03,nose=.2,line=.04,inner=.86); flare(k,k.w,W,w=.12,r=.06,bolts=False); under(k,k.w,-2.1,2.0,.22,h=.24)
    w=glasshouse(k,(-1.35,1.0,.84,.86),(-.5,.22,.6,1.32),[(.05,.52),(.58,.86)],r=(.24,.18),dome=.03,bow=.04); guards(k,w,'b',7,'dark'); ring(k,.38)
    for s in (1,-1):
        slit(k,S,1.93,2.13,.46,.74,s); k.box((0,s*1.06,.29),(1.9,.05,.08),'trim',bevel=.015); k.box((0,s*1.088,.3),(1.8,.008,.014),'cyan',bevel=.002)
        k.plate([(-.1,0),(.1,0),(-.02,.36),(-.2,.36)],.016,(-1.95,s*.7,.98),Matrix(((1,0,0),(0,0,1),(0,1,0))),'dark'); k.plate([(-.26,-.1),(.2,-.06),(.22,.08),(-.22,.12)],.014,(-2.06,s*1.06,1.36),Matrix(((1,0,0),(0,0,1),(0,1,0))),'paint')
    k.sweep([(0,0),(-.1,.026),(-.26,.03),(-.4,.01),(-.2,.006)],[(-1.9,-1.06,1.34),(-1.9,1.06,1.34)],(0,0,1),'dark'); k.box((-2.21,0,.8),(.03,1.7,.1),'black',bevel=.012); k.box((-2.228,0,.8),(.012,1.62,.03),'tail',bevel=.004); [k.box((-1.7-i*.0,0,1.0),(.02,.02,.02),'dark') for i in range(1)]
    [k.box((-1.15-i*.13,0,1.0-.004*i),(.09,.9,.018),'dark',rot(ry=14),.005) for i in range(7)]; [k.plate([(0,0),(.36,0),(.3,.14),(0,.05)],.012,(-2.32,y,.3),Matrix(((1,0,0),(0,0,1),(0,1,0))),'dark') for y in (-.6,-.36,-.12,.12,.36,.6)]; k.box((2.18,0,.34),(.26,1.7,.022),'trim',rot(ry=2),.006); tail_pipes(k,.3,.055); mirror(k,.62,.88,1.0)
    spikes(k,1.2,7,.26); wheels(k,.34,style='road',rim='dark',cap='chrome',spokes=10,lock=False,rr=.68,rear=dict(w=.4)); plates(k,(.6,.38),'dark'); return k
def mastodon():
    """a six-wheel armoured carrier"""
    k=base('MASTODON',paint=(.34,.31,.14),paint2=(.75,.72,.6),shine=.42); W=[(-2.72,1.05),(-2,1.22),(0,1.22),(1.85,1.22),(2.5,1.1),(2.78,.95)]; top=[(-2.72,1.6),(1.2,1.6),(1.9,1.5),(2.78,1.2)]; sh=[(-2.72,1.5),(1.6,1.48),(1.95,1.44),(2.78,1.1)]; bot=[(-2.72,.9),(-2.2,.55),(2.0,.55),(2.78,.86)]
    shell(k,(-2.72,2.74),top,sh,bot,W,k.w,gaps=(.55,1.2),hood=(1.7,2.5),crown=.01,arch=.06,nose=.16,line=.08); flare(k,k.w,W,w=.22,r=.07); under(k,k.w,-2.6,2.6,.5)
    w=glasshouse(k,(-2.55,1.5,1.06,1.52),(-2.3,.86,.86,2.16),[(.05,.2),(.28,.42),(.5,.64),(.72,.88)],front=(.08,.92),r=(.1,.1),t0=.3,t1=.74,bow=.0,dome=.015); guards(k,w,'rlb',2,'paint'); guards(k,w,'f',4,'paint'); ring(k,.44)
    for s in (1,-1): k.lamp((2.72,s*.72,1.06),(1,0,0),.09); k.tube([(2.76,s*.72-.13,.95),(2.86,s*.72-.13,1.06),(2.76,s*.72-.13,1.18)],.012,'dark',8); k.tube([(2.76,s*.72+.13,.95),(2.86,s*.72+.13,1.06),(2.76,s*.72+.13,1.18)],.012,'dark',8); k.row((-2.5,s*1.2,1.42),(1.4,s*1.2,1.42),22,(0,s,0),.011); k.box((-1.2,s*1.1,1.66),(1.5,.2,.2),'canvas',bevel=.05,seg=3); [k.box((x,s*1.1,1.66),(.04,.22,.22),'black',bevel=.02) for x in (-1.7,-1.2,-.7)]; k.tube([(1.0,s*1.2,1.7),(1.0,s*1.27,1.74),(-.1,s*1.27,1.74),(-.1,s*1.2,1.7)],.016,'dark',8,2)
    grille(k,2.74,.99,.8,.2,3); tails(k,-2.74,.9,1.2,1,.06); k.box((-2.73,0,1.2),(.03,1.1,.62),'paint',bevel=.02); k.lathe([(0,.13),(.03,.13),(.03,.0)],'dark',(-2.74,.3,1.25),(-1,0,0),20); jerry(k,(-2.84,-.75,1.25),None,'canvas'); jerry(k,(-2.84,.75,1.25),None,'canvas'); rack(k,-2.2,-1.0,.7,2.2); k.box((-1.6,.2,2.32),(.8,.7,.22),'canvas',bevel=.07,seg=4); k.tube([(-2.3,-.7,2.1),(-2.35,-.72,3.0)],.008,'dark',6,1,False); [k.lathe([(0,.27),(.03,.28),(.06,.25),(.07,0)],'paint',(.45,s*.5,2.18),(0,0,1),28) for s in (1,)]; tail_pipes(k,r=.055)
    for y in (-.42,-.21,0,.21): k.lathe([(0,.04),(.17,.04),(.18,.03)],'dark',(1.32,y,1.92),(.8,0,.5),14)
    blade(k,1.48,-.4,.48,.42); wheels(k,.48,style='truck',rim='paint',cap='paint',spokes=6,n=24); plates(k,(.6,.4),'dark'); return k
def skipjack():
    """a tube-frame sand rail: no bodywork to speak of, engine hanging off the back"""
    k=base('SKIPJACK',paint=(.3,.62,.04),paint2=(.1,.1,.11)); k.open=True; T=lambda P,r=.028,m='dark',q=1: [k.tube([(x,s*y,z) for x,y,z in P],r,m,12,q,q>1) for s in (1,-1)]
    W=[(-.9,.5),(-.4,.56),(.4,.54),(1.2,.4),(1.95,.27)]; top=[(-.9,.98),(-.2,.96),(.4,1.0),(1.1,.99),(1.95,.82)]; sh=[(-.9,.92),(.4,.93),(1.2,.9),(1.95,.76)]; bot=[(-.9,.54),(1.0,.52),(1.95,.62)]; shell(k,(.18,1.95),top,sh,bot,W,[],hood=(.6,1.7),crown=.03,nose=.12,tail=.02)
    k.box((-.35,0,.56),(1.3,1.0,.05),'dark'); [k.box((-.35,s*.53,.7),(1.24,.03,.34),'paint',bevel=.012) for s in (1,-1)]
    T([(.95,.5,.98),(.52,.58,1.08),(.1,.56,1.86),(-.72,.56,1.9),(-1.15,.5,1.2),(-1.95,.34,.95)],.032,'paint',4); T([(1.7,.34,.6),(.6,.6,.52),(-.9,.6,.52),(-1.95,.34,.7),(-1.95,.34,.95)],.032,'dark',4); T([(.52,.58,1.08),(.4,.6,.52)]); T([(-.72,.56,1.9),(-.8,.6,.52)]); T([(-.72,.56,1.9),(-1.85,.36,.9)]); T([(.1,.56,1.86),(-.8,.6,1.0)],.022); T([(-.8,.6,1.0),(.45,.59,.86)],.022)
    for x,z in ((.1,1.86),(-.72,1.9),(-.3,1.895)): k.cyl((x,-.56,z),(x,.56,z),.03,'dark')
    k.plate([(-.5,-.46),(.5,-.46),(.5,.46),(-.5,.46)],.016,(-.4,0,1.93),rot(),'dark'); ring(k,.38); k.cyl((-.4,0,1.93),(-.4,0,1.98),.4,'dark',n=40)
    for y in (-.26,.26): k.box((-.42,y,.74),(.5,.42,.14),'black',bevel=.05,seg=4); k.box((-.68,y,1.08),(.14,.42,.62),'black',rot(ry=-12),.05,4); k.box((-.76,y,1.44),(.11,.24,.18),'black',rot(ry=-12),.04,4); [k.box((-.625,y+q*.11,1.1),(.02,.05,.5),'red',rot(ry=-12),.006) for q in (-1,1)]
    k.lathe([(-.013,.155),(0,.17),(.013,.155),(0,.14),(-.013,.155)],'black',(.2,.26,1.12),(-.9,0,.42),32,cap=False); k.cyl((.2,.26,1.12),(.55,.26,.95),.02,'dark'); [k.tube([(.2,.26,1.12),(.2+math.sin(a)*.07,.26+math.cos(a)*.15,1.12+math.sin(a)*.14)],.01,'steel',8,1,False) for a in (.3,2.8,4.7)]
    # engine
    k.box((-1.45,0,.82),(.62,.46,.4),'dark',bevel=.04,seg=3); [k.box((-1.45+i*.07,s*.29,.98),(.02,.24,.26),'raw',rot(rx=-s*35),.004,1) for i in range(-4,5) for s in (1,-1)]; [k.box((-1.45,s*.38,1.12),(.6,.13,.06),'red',rot(rx=-s*35),.015) for s in (1,-1)]; k.lathe([(0,.06),(.14,.06),(.15,.16),(.24,.16),(.25,.12),(.25,0)],'chrome',(-1.45,0,1.02),(0,0,1),32); k.lathe([(0,.18),(.03,.2),(.05,.18),(.05,.06)],'steel',(-1.78,0,.85),(-1,0,0),32)
    for s in (1,-1): k.tube([(-1.25,s*.42,.85),(-1.5,s*.52,.7),(-1.9,s*.45,.95),(-2.05,s*.3,1.35)],.045,'raw',16,6); pipe(k,[(-1.95,s*.38,1.15),(-2.03,s*.32,1.3),(-2.1,s*.3,1.5)],.05,'raw')
    for (x,y,r) in k.w:
        s=1 if y>0 else -1; f=1 if x>0 else -1; a=.2 if x>0 else .3
        for dx,z in ((.18,r-.06),(-.18,r-.06),(.12,r+.14),(-.12,r+.14)): k.tube([(x,s*(abs(y)-half(r)-.03),z),(x+dx,s*a,z+.06)],.022,'steel',10,1,False)
        k.shock((x-.05,s*(abs(y)-half(r)-.16),r),(x-.12*f,s*(a+.12),r+.62 if x>0 else r+.6),.055,'yellow')
        if x>0: k.sweep([(-.17,0),(.17,0),(.17,.014),(-.17,.014)],[(x+math.cos(t)*(r+.08),y+s*.03,r+math.sin(t)*(r+.08)) for t in np.linspace(.2,2.7,18)],[(math.cos(t),0,math.sin(t)) for t in np.linspace(.2,2.7,18)],'paint')
    [k.lamp((1.93,s*.26,.98),(1,0,0),.09) for s in (1,-1)]; k.cyl((1.86,-.3,.96),(1.86,.3,.96),.016,'dark'); [k.lamp((.16,y,1.98),(1,0,0),.075) for y in (-.45,-.15,.15,.45)]; [k.lamp((-1.97,s*.34,1.02),(-1,0,0),.045,'tail') for s in (1,-1)]; k.tube([(-.7,.55,1.9),(-.95,.6,2.9)],.007,'dark',6,1,False); k.plate([(0,0),(-.3,.05),(-.22,.12),(-.32,.2),(0,.2)],.006,(-.9,.6,2.62),Matrix(((1,0,0),(0,0,1),(0,1,0))),'red')
    bullbar(k,.6,.3); wheels(k,.36,style='mud',rim='chrome',cap='paint',spokes=5,n=18,rear=dict(w=.56,style='paddle',n=16)); plates(k,(.66,.28),'dark',1); return k
def ronin():
    """a drift coupe: wide arches, deep skirts, towering wing"""
    k=base('RONIN',paint=(.52,.04,.5),paint2=(.92,.9,.86),shine=.88); W=[(-2.3,.92),(-1.45,1.04),(-.4,.96),(.5,.96),(1.45,1.03),(2.1,.94),(2.44,.78)]; top=[(-2.3,1.02),(-1.5,1.04),(-.6,.98),(.7,.95),(1.6,.87),(2.44,.7)]; sh=[(-2.3,.97),(-1.45,1.05),(-.5,.93),(.6,.91),(1.45,1.07),(1.95,.86),(2.44,.64)]; bot=[(-2.3,.44),(-1.8,.32),(1.8,.3),(2.44,.36)]
    S=shell(k,(-2.3,2.42),top,sh,bot,W,k.w,gaps=(-.55,.68),hood=(.95,2.2),trunk=(-2.22,-1.72),crown=.02,arch=.045,nose=.18,inner=.79); flare(k,k.w,W,w=.2,r=.06,mat='paint'); under(k,k.w,-2.2,2.2,.26,h=.34)
    w=glasshouse(k,(-1.85,.98,.8,.94),(-1.05,.06,.6,1.4),[(.05,.5),(.56,.84)],r=(.22,.18),dome=.03); guards(k,w,'b',net=True); ring(k,.38); stripe(k,top,1.0,2.18,(.0,.1)); stripe(k,top,-2.2,-1.74,(.0,.1))
    k.box((1.5,0,.905),(.5,.6,.04),'dark',rot(ry=5),.012); [k.box((1.32+i*.09,0,.935-i*.008),(.05,.54,.012),'black',rot(ry=25),.003) for i in range(5)]
    for s in (1,-1): slit(k,S,2.1,2.3,.42,.72,s); k.box((0,s*1.02,.3),(1.95,.1,.14),'trim',bevel=.03,seg=3); k.box((0,s*1.1,.24),(1.8,.14,.018),'dark',bevel=.005); [k.lathe([(-.01,.075),(0,.085),(.01,.075)],'dark',(-2.32,s*(.5+i*.2),.86),(-1,0,0),28,cap=False) for i in (0,1)]; [k.lamp((-2.31,s*(.5+i*.2),.86),(-1,0,0),.066,'tail') for i in (0,1)]; k.plate([(-.1,0),(.1,0),(-.05,.46),(-.2,.46)],.016,(-1.98,s*.5,1.02),Matrix(((1,0,0),(0,0,1),(0,1,0))),'steel'); k.plate([(-.3,-.16),(.22,-.1),(.24,.1),(-.24,.14)],.014,(-2.14,s*1.0,1.46),Matrix(((1,0,0),(0,0,1),(0,1,0))),'paint')
    k.sweep([(0,0),(-.12,.03),(-.3,.034),(-.46,.012),(-.24,.006)],[(-1.94,-1.0,1.46),(-1.94,1.0,1.46)],(0,0,1),'paint'); grille(k,2.44,.48,1.1,.16,3); k.box((2.4,0,.31),(.34,1.8,.022),'dark',bevel=.006); [k.plate([(0,0),(.4,0),(.34,.16),(0,.05)],.012,(-2.42,y,.32),Matrix(((1,0,0),(0,0,1),(0,1,0))),'dark') for y in (-.45,-.22,0,.22,.45)]; tail_pipes(k,.3,.06); mirror(k,.62,.84,1.04)
    k.at='Ram'; o=V(k.org['Ram']); [k.box(o+V((.05,0,z)),(.09,1.86,.05),'dark',bevel=.012) for z in (-.09,.07)]; [k.cyl(o+V((-.1,y,z)),o+V((.04,y,z)),.022,'steel') for y in (-.6,.6) for z in (-.09,.07)]; [k.box(o+V((.06,y,-.01)),(.05,.03,.2),'steel',bevel=.006) for y in np.linspace(-.9,.9,7)]; k.lathe([(0,.05),(.022,.05),(.022,.028),(0,.028)],'red',o+V((.13,.5,-.09)),(0,1,0),24,cap=False); k.at='Body'
    wheels(k,.36,style='road',rim='white',cap='chrome',spokes=6,lock=False,rr=.68,rear=dict(w=.42)); plates(k,(.98,.26),'dark',1); return k
def dozer():
    """a wheel loader with a cab like a bunker"""
    k=base('DOZER',paint=(.85,.52,.03),paint2=(.1,.1,.1),shine=.55); W=[(-2.3,.84),(-1.5,.92),(.4,.84),(1.6,.8),(2.35,.72)]; top=[(-2.3,1.5),(-.3,1.52),(.0,1.78),(1.8,1.74),(2.35,1.6)]; sh=[(-2.3,1.42),(-.3,1.44),(.0,1.68),(1.8,1.64),(2.35,1.5)]; bot=[(-2.3,.82),(2.35,.82)]
    shell(k,(-2.3,2.32),top,sh,bot,W,k.w,inner=.8,arch=.1,gaps=(-.1,.95),hood=(.15,1.95),crown=.02,line=.07); under(k,k.w,-2.3,2.3,.62,.5); w=glasshouse(k,(-1.95,-.18,.9,1.52),(-1.98,-.12,.88,2.76),[(.08,.44),(.52,.92)],front=(.06,.94),r=(.1,.1),t0=.32,t1=.9,bow=.0,dome=.03); guards(k,w,'fb',net=True); guards(k,w,'rl',3,'dark',lambda a,b:a.x>-1 or b.x>-1); ring(k,.44)
    k.box((-1.05,0,2.8),(2.2,2.06,.05),'paint',bevel=.02); [k.lamp((.1,y,2.9),(1,0,-.1),.085) for y in (-.8,-.52,.52,.8)]; [k.lathe([(0,.07),(.03,.07),(.04,.055),(.13,.05),(.15,0)],'amber',(-1.95,s*.85,2.83),(0,0,1),24) for s in (1,-1)]
    for s in (1,-1):
        [k.box((.6,s*(.83),1.12+i*.085),(1.0,.05,.03),'black',rot(rx=-s*25),.006) for i in range(6)]
        for x,y,r in [q for q in k.w if q[1]*s>0]: k.sweep([(-.3,0),(.3,0),(.3,.02),(-.3,.02)],[(x+math.cos(t)*(r+.1),s*1.1,r+math.sin(t)*(r+.1)) for t in np.linspace(.35,2.8,18)],[(math.cos(t),0,math.sin(t)) for t in np.linspace(.35,2.8,18)],'paint',bevel=.005)
        k.tube([(1.0,s*.98,1.36),(1.75,s*1.0,1.5),(2.45,s*1.0,1.3)],.085,'paint',16,6); k.cyl((.9,s*.98,1.15),(1.7,s*1.0,1.32),.06,'dark'); k.cyl((1.6,s*1.0,1.3),(2.4,s*1.0,1.46),.034,'chrome'); k.lathe([(-.11,.1),(.11,.1)],'dark',(1.0,s*.98,1.36),(0,1,0),24); [k.box((-.76,s*1.06,.78+i*.2),(.3,.16,.03),'dark',bevel=.006) for i in range(3)]; k.tube([(-.42,s*1.02,1.0),(-.42,s*1.06,1.9)],.016,'dark',8,1,False)
        k.box((-1.9,s*.98,1.3),(.7,.24,.3),'dark',bevel=.03)
    pipe(k,[(.55,.4,1.7),(.55,.4,2.3),(.55,.4,2.62),(.48,.4,2.78)],.06,'dark'); k.cyl((.55,.4,1.85),(.55,.4,2.4),.095,'steel'); k.lathe([(0,.07),(.2,.07),(.22,.13),(.4,.13),(.42,.08),(.43,0)],'dark',(.55,-.4,1.74),(0,0,1),28); k.box((1.1,0,1.79),(.5,.6,.03),'chrome',bevel=.01); grille(k,2.33,1.18,1.1,.5,8,(-.3,0,.3)); tails(k,-2.33,.72,1.2,1,.06); k.box((-2.36,0,.92),(.12,1.7,.34),'dark',bevel=.03); k.row((-2.42,-.7,.98),(-2.42,.7,.98),7,(-1,0,0),.02); [k.lamp((2.32,s*.62,1.5),(1,0,0),.07) for s in (1,-1)]; tail_pipes(k)
    blade(k,1.54,-.86,.72,.62,ribs=8); wheels(k,.52,style='mud',rim='yellow',cap='dark',spokes=8,n=18); plates(k,(1.12,.5),'dark',1); return k
def furnace():
    """a chopped hot rod with its engine out in the open and fire painted down the side"""
    k=base('FURNACE',paint=(.05,.05,.056),paint2=(.95,.36,.04),shine=.9); k.open=True; W=[(-2.55,.7),(-1.55,.98),(-.7,.92),(.1,.8),(.35,.5),(1.4,.42),(2.42,.36)]; top=[(-2.55,1.0),(-1.6,1.24),(-.4,1.2),(.2,1.18),(1.4,1.12),(2.42,1.08)]; sh=[(-2.55,.9),(-1.55,1.24),(-.5,1.1),(.2,1.08),(1.4,1.02),(2.42,1.0)]; bot=[(-2.55,.6),(-1.8,.5),(2.42,.52)]
    R=[q for q in k.w if q[0]<0]; shell(k,(-2.55,.42),top,sh,bot,W,R,gaps=(-.72,.12),trunk=(-2.42,-1.95),crown=.05,arch=.04,nose=.04,tail=.2); flare(k,R,W,w=.3,r=.06,mat='paint',bolts=False)
    w=glasshouse(k,(-1.85,.12,.78,1.16),(-1.62,-.32,.64,1.61),[(.08,.5),(.58,.9)],r=(.2,.18),t0=.14,t1=.8,dome=.03,bow=.03); guards(k,w,'rl',2,'dark',lambda a,b:a.x>-.9 or b.x>-.9); ring(k,.4); under(k,R,-2.4,.4,.5,.4)
    for s in (1,-1):
        k.box((1.35,s*.36,.56),(2.3,.08,.14),'dark',bevel=.012); k.tube([(.4,s*.42,.62),(1.65,s*.56,.44)],.026,'chrome',10,1,False); k.lamp((2.2,s*.52,.98),(1,0,0),.12,ring='chrome',deep=.14); k.tube([(2.12,s*.52,.9),(2.1,s*.36,.8)],.02,'chrome',8,1,False)
        for i in range(4): x=.72+i*.24; k.tube([(x,s*.24,.96),(x,s*.46,.98),(x-.03,s*.6,.86),(x-.12,s*.66,.7),(x-.3,s*.68,.6)],.036,'raw',14,5)
        pipe(k,[(1.3,s*.68,.58),(.6,s*.8,.5),(-.4,s*1.02,.46),(-.72,s*1.08,.46)],.07,'chrome',.14)
        fy=.9*s; k.sweep([(-.13,0),(.13,0),(.12,.016),(-.12,.016)],[(1.65+math.cos(t)*.5,fy,.42+math.sin(t)*.5) for t in np.linspace(.5,2.6,16)],[(math.cos(t),0,math.sin(t)) for t in np.linspace(.5,2.6,16)],'paint'); k.tube([(1.65,s*.5,.86),(1.65,fy,.9)],.014,'chrome',8,1,False)
    k.box((1.12,0,.78),(1.0,.4,.44),'dark',bevel=.03); [k.box((1.12,s*.26,1.0),(1.0,.14,.12),'chrome',rot(rx=-s*30),.03,4) for s in (1,-1)]; blower(k,(1.08,0,1.02),1.0); k.lathe([(-.06,.2),(-.06,.3),(-.02,.32),(.02,.3),(.02,.2)],'black',(1.78,0,.86),(1,0,0),32,cap=False); [k.box((1.78,math.cos(a)*.14,.86+math.sin(a)*.14),(.02,.09,.26),'red',rot(rx=math.degrees(a)+90),.004) for a in np.linspace(0,tau,7)[:6]]
    k.box((2.18,0,.86),(.2,.6,.62),'chrome',bevel=.07,seg=5); k.box((2.27,0,.84),(.06,.48,.5),'black',bevel=.03); [k.box((2.3,y,.84),(.02,.014,.48),'chrome',bevel=.003) for y in np.linspace(-.21,.21,11)]; k.lathe([(0,.045),(.03,.05),(.05,.03),(.1,.0)],'red',(2.18,0,1.17),(0,0,1),20)
    k.tube([(1.65,-.66,.42),(1.7,-.4,.36),(1.7,.4,.36),(1.65,.66,.42)],.035,'chrome',14); [k.shock((1.68,s*.5,.4),(1.55,s*.36,.72),.045,'red') for s in (1,-1)]; tails(k,-2.52,.55,.86,1,.06); bar(k,-2.64,.7,.66,r=.035,mat='chrome'); tail_pipes(k,.3,.05); mirror(k,.05,.82,1.26,'chrome')
    k.lathe([(-.42,.15),(-.38,.2),(.38,.2),(.42,.15)],'red',(-2.2,0,1.2),(0,1,0),32); [k.lathe([(-.02,.205),(.02,.205),(.02,.215),(-.02,.215)],'chrome',(-2.2,y,1.2),(0,1,0),32) for y in (-.22,.22)]
    bullbar(k,.82,.26,'chrome',.028); wheels(k,.3,style='road',rim='chrome',cap='red',spokes=5,lock=False,rr=.66,rear=dict(w=.56,style='slick',rr=.6)); plates(k,(.84,.28),'dark'); return k
def kingpin():
    """an old armoured limousine: chrome, gold and tail fins"""
    k=base('KINGPIN',paint=(.03,.032,.042),paint2=(.78,.55,.16),shine=.94); W=[(-2.95,.82),(-1.9,1.0),(-.6,.95),(.8,.95),(1.95,1.0),(2.6,.92),(2.9,.8)]; top=[(-2.95,.98),(-2.2,1.05),(-1.2,1.06),(.9,1.06),(1.9,1.03),(2.9,.96)]; sh=[(-2.95,1.0),(-2.3,1.08),(-1.2,1.0),(.8,.99),(1.9,1.045),(2.9,.9)]; bot=[(-2.95,.5),(-2.3,.42),(2.3,.42),(2.9,.5)]
    shell(k,(-2.92,2.88),top,sh,bot,W,k.w,gaps=(-1.18,-.12,.95),hood=(1.25,2.74),trunk=(-2.82,-2.0),crown=.04,arch=.05,nose=.14,inner=.78); flare(k,k.w,W,w=.1,r=.055,mat='chrome',bolts=False,th=.012); under(k,k.w,-2.8,2.8,.36)
    w=glasshouse(k,(-1.95,1.2,.84,1.02),(-1.6,.55,.68,1.6),[(.04,.24),(.29,.47),(.52,.7),(.75,.93)],r=(.18,.16),dome=.035); guards(k,w,'rl',2,'dark',lambda a,b:-1.3>min(a.x,b.x)); ring(k,.4); G='brass'
    for s in (1,-1):
        [k.tube(q,.012,G,8) for q in ([(2.8,s*.86,.84),(2.5,s*.92,.826)],[(1.38,s*.985,.768),(.9,s*.965,.74),(-.6,s*.965,.74),(-1.34,s*.99,.762)],[(-2.46,s*.93,.815),(-2.85,s*.86,.84)])]; k.plate([(0,0),(-.95,.02),(-1.12,.3),(-1.02,.32),(-.5,.14)],.03,(-1.9,s*.86-.015,1.05),Matrix(((1,0,0),(0,0,1),(0,1,0))),'paint',.01); [k.lathe([(0,.045),(.05,.042),(.1,.02),(.115,0)],'tail',(-3.0+.02,s*.86,1.24-i*.12),(-1,0,.1),20) for i in (0,1)]
        k.lamp((2.93,s*.62,.84),(1,0,0),.11,ring='chrome',deep=.16); k.lamp((2.93,s*.62,.62),(1,0,0),.05,'amber',ring=G,deep=.12); k.tube([(2.55,s*.72,1.0),(2.55,s*.72,1.36)],.007,G,8,1,False); k.plate([(0,0),(-.2,.02),(-.2,.11),(0,.13)],.005,(2.55,s*.72,1.22),Matrix(((1,0,0),(0,0,1),(0,1,0))),'red',.001); [k.box((x,s*.965,.9),(.17,.03,.028),G,bevel=.01,seg=3) for x in (-1.05,.02)]; k.box((0,s*1.02,.46),(2.5,.14,.03),'dark',bevel=.01); k.tube([(-1.2,s*1.02,1.28),(.55,s*1.0,1.28)],.0,'dark') if 0 else None
        k.lathe([(-.1,.3),(-.08,.33),(.06,.33),(.09,.3),(.09,.2)],'paint',(1.12,s*.9,.86),(0,1,0),40) if 0 else None
    k.box((2.84,0,.8),(.12,.72,.5),G,bevel=.04,seg=4); k.box((2.9,0,.79),(.04,.62,.42),'black',bevel=.02); [k.box((2.92,y,.79),(.03,.018,.42),G,bevel=.005) for y in np.linspace(-.27,.27,10)]; k.lathe([(0,.03),(.03,.022),(.05,.012),(.12,.03),(.17,.0)],G,(2.72,0,1.02),(.25,0,1),16)
    k.tube([(-1.5,-.62,1.655),(.42,-.62,1.655),(.42,.62,1.655),(-1.5,.62,1.655),(-1.5,-.62,1.655)],.018,G,10,1,False); [k.cyl((x,s*.62,1.6),(x,s*.62,1.655),.014,G,n=10) for x in (-1.5,-.54,.42) for s in (1,-1)]; k.box((-2.94,0,.62),(.1,1.6,.12),'chrome',bevel=.04,seg=4); [k.lathe([(0,.07),(.05,.065),(.1,.0)],'chrome',(-2.98,s*.5,.62),(-1,0,0),24) for s in (1,-1)]; k.box((-2.95,0,.86),(.02,.4,.14),'white',bevel=.006); mirror(k,1.12,.88,1.16,'chrome'); tail_pipes(k,.3,.045); stripe(k,top,1.3,2.7,(.0,.012),G)
    k.at='Ram'; o=V(k.org['Ram']); k.sweep([(-.05,-.1),(.05,-.1),(.05,-.04),(.02,0),(.05,.04),(.05,.1),(-.05,.1)],[o+V((-.12,-.98,0)),o+V((-.02,-.86,0)),o+V((.04,-.4,0)),o+V((.04,.4,0)),o+V((-.02,.86,0)),o+V((-.12,.98,0))],(0,0,1),G,bevel=.008); [k.lathe([(0,.08),(.05,.078),(.12,.04),(.15,0)],G,o+V((.08,y,0)),(1,0,0),28) for y in (-.5,.5)]; [k.box(o+V((.06,s*.24,.02)),(.07,.05,.44),G,bevel=.02,seg=3) for s in (1,-1)]; k.at='Body'
    wheels(k,.34,style='road',rim='chrome',cap='brass',spokes=16,lock=False,rr=.66); plates(k,(1.3,.3),'dark'); return k
def engine():
    """the V8 you see when a hood is gone; its middle is where the hood was"""
    k=Kit(); k.org={'Body':(0,0,0)}
    k.box((0,0,-.1),(.64,.34,.26),'dark',bevel=.03,seg=3); k.box((0,0,.04),(.58,.2,.07),'raw',bevel=.02)
    for s in (1,-1):
        R=rot(rx=-s*38); k.box((0,s*.2,.02),(.62,.17,.15),'raw',R,.02); k.box((0,s*.255,.105),(.6,.15,.07),'red',R,.028,4); [k.bolt((x,s*.275,.142),R@V((0,0,1)),.014) for x in (-.2,0,.2)]; [k.box((x,s*.26,.135),(.02,.1,.03),'chrome',R,.004) for x in (-.25,-.1,.1,.25)]
        for i in range(4):
            x=-.225+i*.15; k.tube([(x,s*.27,-.04),(x,s*.37,-.06),(x-.03,s*.4,-.16),(x-.1,s*.39,-.26)],.026,'raw',12,5); k.tube([(x,s*.24,.15),(x+.02,s*.16,.21),(.24,s*.07,.16)],.008,'black',6,4)
        k.tube([(.27,s*.38,-.27),(-.4,s*.38,-.28)],.036,'raw',14,1)
    k.lathe([(0,.07),(.05,.07),(.055,.15),(.065,.165),(.13,.165),(.14,.15),(.14,.05),(.155,.03),(.16,0)],'chrome',(-.02,0,.075),(0,0,1),36); k.lathe([(.075,.167),(.12,.167)],'white',(-.02,0,.075),(0,0,1),36,cap=False)
    for y,z,r in ((0,-.13,.09),(.15,.03,.05),(-.16,.0,.06),(0,.05,.045)): k.lathe([(0,r*.5),(0,r),(.012,r*.86),(.024,r),(.024,r*.5)],'steel',(.34,y,z),(1,0,0),24)
    k.tube([(.353,-.215,.0),(.353,-.04,.09),(.353,.03,.09),(.353,.19,.04),(.353,.07,-.19),(.353,-.05,-.2),(.353,-.215,.0)],.008,'rubber',6,3,False); [k.box((.385,math.cos(a)*.1,-.06+math.sin(a)*.1),(.012,.07,.17),'dark',rot(rx=math.degrees(a)+90),.003) for a in np.linspace(0,tau,6)[:5]]
    k.box((.47,0,-.06),(.05,.66,.34),'black',bevel=.012); k.box((.47,0,.13),(.08,.7,.05),'steel',bevel=.015); k.lathe([(0,.035),(.02,.04),(.03,.0)],'red',(.47,.2,.155),(0,0,1),16); k.tube([(.46,.22,.1),(.38,.2,.16),(.3,.08,.13)],.026,'rubber',12,5); k.tube([(.46,-.24,-.16),(.36,-.2,-.18),(.3,-.1,-.12)],.026,'rubber',12,5)
    k.box((-.36,.32,.0),(.17,.2,.18),'black',bevel=.012); [k.cyl((-.36,.32+q*.06,.09),(-.36,.32+q*.06,.115),.014,'red' if q>0 else 'steel',n=10) for q in (1,-1)]; k.tube([(-.36,.38,.11),(-.25,.34,.16),(-.1,.12,.2)],.009,'red',6,4); k.cyl((-.36,-.32,-.05),(-.36,-.32,.09),.05,'canvas',n=16)
    return k
CARS={f.__name__.upper():f for f in (viper,jackal,bulwark,oxide,specter,mastodon,skipjack,ronin,dozer,furnace,kingpin,engine)}
