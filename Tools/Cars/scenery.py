"""Props and arena pieces. x forward (Unity z), y to the side, z up, metres. Base on the ground at zero unless noted."""
import kit, random, math
from kit import *
from mathutils import noise
R=random.Random(5)
def u(a,b): return R.uniform(a,b)
def new(col=(.7,.2,.1), reach=.5, floor=False):
    R.seed(5); k=Kit(col); k.org={}; k.reach=reach; k.floor=floor; return k
def board(k, a, b, w, th, up, mat='plank', bev=.008, wob=.004):
    """a plank from a to b: w wide, th thick, up = the way its face looks"""
    a,b,n=V(a),V(b),V(up).normalized(); d=(b-a).normalized(); s=n.cross(d); r=Matrix((d,s,n)).transposed()@rot(u(-.4,.4),0,0); L=(b-a).length*u(.985,1)/2; W_=w*u(.94,1)/2; c=(a+b)/2+n*u(-wob,wob); X=[-L,-L*.7,0,L*.7,L]   # points along the plank, or the shade under its ends would spread over all of it
    v=[c+r@V((x,y,z)) for x in X for y,z in ((-W_,-th/2),(W_,-th/2),(W_,th/2),(-W_,th/2))]; k.raw(v,[(i*4+j,i*4+(j+1)%4,i*4+4+(j+1)%4,i*4+4+j) for i in range(4) for j in range(4)]+[(0,1,2,3),(16,17,18,19)],mat,40,min(bev,th*.4),1)

def cone():
    k=new((1,.4,.1)); k.box((0,0,.045),(.84,.84,.07),'rubber',None,.02,2); k.box((0,0,.085),(.7,.7,.03),'rubber',None,.012,1)
    for a in (-1,1):
        for b in (-1,1): k.box((a*.36,b*.36,.012),(.1,.1,.03),'rubber',None,.006,1)
    f=lambda z:.335-(z-.1)*.255
    P=[(.1,.36),(.125,.358),(.14,.335)]+[(z,f(z)) for z in (.3,.46,.47)]; k.lathe(P,'plain',(0,0,0),(0,0,1),28,40,cap=False)
    k.lathe([(.47,f(.47)+.008),(.475,f(.475)+.01),(.73,f(.73)+.01),(.735,f(.735)+.002)],'vinyl',(0,0,0),(0,0,1),28,40,cap=False); k.lathe([(.735,f(.735)),(.83,f(.83)),(.835,f(.835)+.009),(.93,f(.93)+.009),(.935,f(.935))],'plain',(0,0,0),(0,0,1),28,40,cap=False,mats=None)
    k.lathe([(.84,f(.84)+.012),(.925,f(.925)+.012)],'vinyl',(0,0,0),(0,0,1),28,40,cap=False); k.lathe([(.935,f(.935)),(1.14,.075),(1.17,.08),(1.19,.07),(1.19,.045),(1.12,.04),(1.12,0)],'plain',(0,0,0),(0,0,1),28,40,cap=False); return k

def barrier():
    k=new((.88,.26,.17))
    def striped(z,h,x):
        k.box((x,0,z),(.045,2.16,h),'white',None,.008,1); n=6; w=2.16/n
        for s in (-1,1):
            r=Matrix((V((0,s,0)),V((0,0,1)),V((s,0,0)))).transposed()
            for i in range(n):
                y=-1.08+(i+.1)*w; k.plate([(y,-h/2+.004),(y+w*.5,-h/2+.004),(min(y+w*.5+h*.45,1.075),h/2-.004),(min(y+h*.45,1.07),h/2-.004)],.004,(x+s*.0225,0,z),r,'paint',0)
    striped(.95,.32,0); striped(.52,.2,0)
    for y in (-.93,.93):
        for s in (-1,1): a,b=V((s*.42,y,.02)),V((s*.03,y,1.12)); d=(b-a).normalized(); k.sweep([(-.028,-.028),(.028,-.028),(.028,-.018),(-.018,-.018),(-.018,.028),(-.028,.028)],[a,b],(0,1,0),'steel'); k.box((s*.42,y,.02),(.16,.1,.03),'steel',None,.006,1)
        k.box((0,y,.3),(.62,.03,.045),'steel',None,.006,1); k.box((0,y,1.12),(.1,.07,.03),'steel',None,.006,1); k.bolt((.03,y,.95),(1,0,0),.018); k.bolt((-.03,y,.95),(-1,0,0),.018)
        k.box((0,y*.96,1.17),(.09,.15,.08),'dark',None,.015,2); k.lathe([(-.045,.0),(-.045,.085),(-.035,.1),(.035,.1),(.045,.085),(.055,0)],'amber',(0,y*.96,1.28),(1,0,0),24,40,cap=False); k.lathe([(-.03,.1),(-.03,.112),(.03,.112),(.03,.1)],'dark',(0,y*.96,1.28),(1,0,0),24,30,cap=False)
        k.box((u(-.03,.03),y,.1),(.5,.26,.13),'canvas',rot(0,0,u(-9,9)),.055,3); k.box((.02,y+.02,.2),(.42,.24,.11),'canvas',rot(0,0,u(-14,14)),.05,3)
    return k

def slatbox(S, n, post, th, steel):
    k=new((.6,.45,.25)); h=S/2; e=h-th; k.box((0,0,h),(S-th*2.6,)*3,'black',None,0)
    for ax in range(4):
        r=rot(0,0,ax*90); q=lambda x,y,z:r@V((x,y,z)); N=q(1,0,0)
        for i in range(n):
            z=th*.8+(S-th*1.6)*(i+.5)/n
            if R.random()<.9 or i in(0,n-1): board(k,q(e-.012,-e+.01,z),q(e-.012,e-.01,z),(S-th*1.6)/n*.93,th,N,'plank' if R.random()<.8 else 'wood')
        for s in (-1,1):
            board(k,q(e+th*.6,s*(h-post*.55),.005),q(e+th*.6,s*(h-post*.55),S-.005),post,th*.8,N,'wood')
            for i in range(n): z=th*.8+(S-th*1.6)*(i+.5)/n; k.rivet(q(h-.002,s*(h-post*.55)+u(-.01,.01),z+u(-.02,.02)),N,.011,'dark')
        if ax%2==0: board(k,q(e+th*.55,-h+post*1.1,post*.9),q(e+th*.55,h-post*1.1,S-post*.9),post*.85,th*.7,N,'wood')
        else: board(k,q(e+th*.55,-h+post,S*.5),q(e+th*.55,h-post,S*.5),post*.85,th*.7,N,'wood')
    for i in range(n): y=-h+S*(i+.5)/n; board(k,(-h+.01,y,S-th*.5),(h-.01,y,S-th*.5),S/n*.94,th*.9,(0,0,1),'plank' if R.random()<.8 else 'wood')
    if steel:
        for a in (-1,1):
            for b in (-1,1):
                for z in (.02,S-.02):
                    s=1 if z<h else -1; c=V((a*(h+.004),b*(h+.004),z)); L=S*.15
                    k.box(c+V((-a*L/2,0,s*.05)),(L,.014,.1),'raw',None,.003,1); k.box(c+V((0,-b*L/2,s*.05)),(.014,L,.1),'raw',None,.003,1); k.box(c+V((0,0,s*L*.55)),(.07,.07,L*1.1),'raw',None,.006,1)
                    k.bolt(c+V((-a*L*.8,b*.006,s*.05)),(0,b,0),.014); k.bolt(c+V((a*.006,-b*L*.8,s*.05)),(a,0,0),.014)
    return k
def box(): return slatbox(.98,4,.12,.03,False)
def crate(): return slatbox(1.7,6,.17,.05,True)

def tire():
    k=new(); r=.62; h=.17; d=(0,0,1); R0=.34; tr=.585
    side=[(-h*.55,R0),(-h*.8,R0+.01),(-h*.86,R0+.035),(-h*.98,R0+.07),(-h*1.0,.46),(-h*.93,.525),(-h*.70,.572),(-h*.45,tr)]; k.lathe(side+[(-a,q) for a,q in reversed(side)]+[(h*.3,R0+.03),(0,R0+.05),(-h*.3,R0+.03),side[0]],'rubber',(0,0,0),d,40,30,cap=False)
    k.lathe([(-h*.99,.42),(-h*1.03,.425),(-h*1.03,.44),(-h*.99,.445)],'rubber',(0,0,0),d,40,cap=False); k.lathe([(h*.99,.42),(h*1.03,.425),(h*1.03,.44),(h*.99,.445)],'rubber',(0,0,0),d,40,cap=False)
    n=18
    for i in range(n):
        a=i*tau/n
        for s in (-1,1): A=Matrix.Rotation(a+s*tau/n/4,3,'Z'); k.box(A@V((r-.03,0,s*h*.30)),(.055,.125,h*.6),'rubber',A@rot(s*20,0,0),.008,1); k.box(A@V((r-.058,0,s*h*.72)),(.05,.09,.06),'rubber',A@rot(0,s*-38,0),.008,1)
    return k

def can():
    k=new(); n=56 if kit.Q else 28; b=bmesh.new(); prev=None
    for z,r,w in ((.02,.40,0),(.07,.405,0),(.10,.41,1),(.55,.44,1),(1.0,.468,1),(1.03,.47,0),(1.08,.475,0)):
        ring=[]
        for i in range(n):
            a=i*tau/n; q=r+(w*(.012 if i//2%2 else -.012)); dent=.07*math.exp(-((a-1.2)/.35)**2-((z-.62)/.2)**2); ring.append(b.verts.new((math.cos(a)*(q-dent),math.sin(a)*(q-dent),z)))
        if prev: [b.faces.new((prev[i],prev[(i+1)%n],ring[(i+1)%n],ring[i])) for i in range(n)]
        prev=ring
    k.bm(b,'steel',50); k.lathe([(0,.38),(0,.42),(.03,.425),(.04,.405)],'raw',(0,0,0),(0,0,1),28,cap=False); k.lathe([(1.06,.47),(1.06,.495),(1.09,.5),(1.1,.48)],'raw',(0,0,0),(0,0,1),28,cap=False)
    q=(.05,-.04,.998); k.lathe([(-.05,.5),(-.05,.522),(.01,.525),(.025,.51),(.03,.45),(.075,.4),(.1,.25),(.108,0)],'steel',(0,0,1.11),q,32,34,cap=False); k.lathe([(.055,.41),(.075,.415),(.075,.38)],'raw',(0,0,1.11),q,32,cap=False); k.tube([(-.1,0,1.2),(-.1,0,1.27),(.1,0,1.27),(.1,0,1.2)],.016,'dark',8,3)
    for s in (-1,1): k.tube([(-.1,s*.45,.82),(-.1,s*.53,.8),(-.09,s*.54,.72),(.09,s*.54,.72),(.1,s*.53,.8),(.1,s*.45,.82)],.014,'raw',6,2); k.box((0,s*.46,.82),(.26,.02,.05),'raw',None,.004,1)
    return k

def pot():
    k=new(); P=[(0,0),(0,.27),(.02,.3),(.06,.3),(.1,.32),(.25,.43),(.42,.515),(.55,.52),(.68,.47),(.78,.37),(.84,.3),(.88,.29),(.91,.32),(.95,.37),(.985,.385),(1.0,.37),(.99,.33),(.93,.27),(.85,.25),(.8,.2),(.8,0)]
    k.lathe(P,'clay',(0,0,0),(0,0,1),36,40,cap=False)
    for z,r in ((.36,.492),(.6,.512)): k.lathe([(z-.012,r-.004),(z-.008,r+.012),(z+.008,r+.012),(z+.012,r-.004)],'clay',(0,0,0),(0,0,1),36,40,cap=False)
    k.lathe([(.4,.514),(.41,.517),(.55,.528),(.57,.522)],'canvas',(0,0,0),(0,0,1),36,60,cap=False)
    for i in range(14): a=i*tau/14; k.box((math.cos(a)*.525,math.sin(a)*.525,.48),(.012,.075,.075),'clay',rot(0,0,math.degrees(a))@rot(45,0,0),.003,1)
    for s in (-1,1): k.tube([(0,s*.3,.88),(0,s*.45,.93),(0,s*.55,.82),(0,s*.49,.66)],.032,'clay',10,5)
    return k

def barrel():
    k=new((.85,.2,.12)); r=.545; H=1.4
    P=[(.05,r-.03),(.015,r-.015),(0,r-.01),(0,r+.008),(.03,r+.01),(.045,r-.008)]
    for z in (.47,.93): P+=[(z-.045,r-.006),(z-.02,r+.024),(z+.02,r+.024),(z+.045,r-.006)]
    P+=[(H-.045,r-.008),(H-.03,r+.01),(H,r+.008),(H,r-.012),(H-.015,r-.018),(H-.055,r-.03)]; k.lathe(P,'paint',(0,0,0),(0,0,1),40,40,cap=False); k.lathe([(H-.055,r-.03),(H-.05,.3),(H-.044,.28),(H-.044,0)],'paint',(0,0,0),(0,0,1),40,30,cap=False); k.lathe([(.05,r-.03),(.05,0)],'dark',(0,0,0),(0,0,1),24,cap=False)
    k.cyl((.3,0,H-.06),(.3,0,H-.005),.06,'steel',n=12); k.box((.3,0,H-.002),(.1,.02,.014),'dark',None,.003,1); k.cyl((-.33,.1,H-.06),(-.33,.1,H-.015),.034,'brass',n=10)
    k.lathe([(.56,r+.001),(.562,r+.004),(.838,r+.004),(.84,r+.001)],'yellow',(0,0,0),(0,0,1),40,40,cap=False)
    for i in range(10): a=i*tau/10; q=rot(0,0,math.degrees(a)); k.box(q@V((r+.002,0,.7)),(.012,.12,.3),'black',q@rot(33,0,0),0)
    for a in (.5,.5+math.pi): q=rot(0,0,math.degrees(a)); k.box(q@V((r-.002,0,1.16)),(.02,.2,.2),'white',q@rot(45,0,0),.004,1); k.box(q@V((r+.006,0,1.16)),(.014,.16,.16),'red',q@rot(45,0,0),0)
    return k

def letters(k, text, at, size, side, mat='white'):
    """painted lettering on a side wall, middle of the text at 'at'"""
    c=bpy.data.curves.new('t','FONT'); c.body=text; c.size=size*1.35; c.align_x='CENTER'; c.align_y='CENTER'; c.resolution_u=2 if kit.Q else 1; c.offset=.012*size; c.space_character=1.06; o=bpy.data.objects.new('t',c); bpy.context.collection.objects.link(o); bpy.context.view_layer.update()
    me=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); R3=Matrix((V((-side,0,0)),V((0,0,1)),V((0,side,0)))).transposed(); me.transform(R3.to_4x4()); me.transform(Matrix.Translation(V(at))); bpy.data.objects.remove(o); k.mesh(me,mat,30)
def container(variant=0):
    k=new((.7,.3,.2),1.0,True); W=1.6; H=3.2; L=6; R.seed(9+variant); dents=[(u(-4.5,4.5),R.choice((-1,1)),u(.8,2.5),u(.5,1.1),u(.05,.1)) for _ in range(3+variant*3)]
    def wall(along,out,length,zlo,zhi,at,pitch=.4,deep=.055,side=0):
        a,o=V(along),V(out); n=int(length/pitch); p=length/n; pts=[]
        for i in range(n): x=-length/2+i*p; pts+=[(x,0),(x+p*.3,0),(x+p*.5,-deep),(x+p*.8,-deep)]
        pts.append((length/2,0)); zs=[zlo+(zhi-zlo)*i/(6 if kit.Q else 1) for i in range((7 if kit.Q else 2))]; v=[]
        for z in zs:
            for x,d in pts:
                dd=sum(-t[4]*math.exp(-((x-t[0])/t[3])**2-((z-t[2])/t[3])**2) for t in dents if side and t[1]==side); v.append(a*x+o*(at+d+dd)+V((0,0,z)))
        m=len(pts); fs=[(j*m+i,j*m+i+1,(j+1)*m+i+1,(j+1)*m+i) for j in range(len(zs)-1) for i in range(m-1)]
        if a.cross(V((0,0,1))).dot(o)<0: fs=[q[::-1] for q in fs]
        k.raw(v,fs,'paint',50,0,fix=False)
    wall((1,0,0),(0,1,0),2*L-.3,.17,H-.13,W-.03,side=1); wall((1,0,0),(0,-1,0),2*L-.3,.17,H-.13,W-.03,side=-1); wall((0,1,0),(-1,0,0),2*W-.3,.17,H-.15,L-.03)
    k.box((0,0,H-.075),(2*L-.2,2*W-.2,.03),'paint',None,0); [k.box((x,0,H-.05),(.3,2*W-.42,.035),'paint',None,.012,1) for x in [-5.5+i*.61 for i in range(19)]]; k.box((0,0,.15),(2*L-.2,2*W-.2,.05),'dark',None,0)
    for s in (-1,1):
        k.box((0,s*(W-.06),.09),(2*L-.3,.12,.17),'paint',None,.012,1); k.box((0,s*(W-.05),H-.08),(2*L-.3,.1,.12),'paint',None,.012,1)
        for x in (-1.1,1.1): k.box((x,s*(W+.001),.085),(.36,.02,.115),'black',None,0)   # fork pockets
        for e in (-1,1):
            k.box((e*(L-.09),s*(W-.09),H/2),(.18,.18,H-.3),'paint',None,.015,1)
            for z in (.085,H-.085): k.box((e*(L-.09),s*(W-.09),z),(.19,.19,.17),'raw',None,.012,1); k.box((e*(L-.09),s*(W+.004),z),(.09,.012,.07),'black',None,0); k.box((e*(L+.004),s*(W-.09),z),(.012,.06,.09),'black',None,0)
    for e in (-1,1): k.box((e*(L-.07),0,.09),(.14,2*W-.36,.17),'paint',None,.012,1); k.box((e*(L-.07),0,H-.09),(.14,2*W-.36,.16),'paint',None,.012,1)
    X=L-.05
    for s in (-1,1):   # doors
        c=s*.715; k.box((X-.02,c,H/2),(.05,1.38,H-.4),'paint',None,.01,1)
        for i in range(5): k.box((X+.012,c,.42+i*.59),(.03,1.2,.36),'paint',None,.013,1)
        for y in (c-.38,c+.32):
            k.cyl((X+.07,y,.12),(X+.07,y,H-.12),.022,'steel',n=8)
            for z in (.2,.85,1.7,2.4,H-.2): k.box((X+.05,y,z),(.06,.1,.06),'raw',None,.008,1)
            k.box((X+.085,y+s*.17,1.15),(.02,.36,.04),'steel',None,.006,1); k.box((X+.06,y+s*.32,1.15),(.05,.05,.12),'raw',None,.006,1)
        for z in (.35,1.1,2.0,2.85): k.box((X+.03,s*(W-.2),z),(.05,.14,.13),'raw',None,.01,1)
        k.box((X+.015,s*.02,H/2),(.05,.035,H-.42),'rubber',None,0)
    k.box((X+.045,.72,2.62),(.02,.5,.26),'white',None,.002,1)
    # painted numbers and a faded company mark
    def mark(x,y,z,w,h,mat='white'): s=1 if y>0 else -1; k.box((x,s*(W-.026),z),(w,.012,h),mat,None,0)
    for s in (-1,1):
        name,small=(('SLAGLINE','HAULING SINCE THE CRASH'),('KRUSH & CO','WE BUY WRECKS'))[variant]
        letters(k,('SLGU 408213','KCOU 771902')[variant],(4.35*s*-1,s*(W-.024),2.56),.26,s); letters(k,'42G1',(4.95*s*-1,s*(W-.024),2.24),.2,s)
        letters(k,name,(.35*s*-1 if variant==0 else 0,s*(W-.024),1.55),(.95,.8)[variant],s); letters(k,small,(.35*s*-1 if variant==0 else 0,s*(W-.024),.82),.24,s)
    if variant:
        for x,s,z,w,h in ((2.2,1,.9,1.3,.9),(-3.6,-1,1.1,.9,1.1),(3.4,-1,.7,1.1,.7)): k.box((x,s*(W-.012),z),(w,.02,h),'rust',rot(0,u(-4,4),0),.004,1); [k.bolt((x+a*w*.42,s*(W+.0),z+b*h*.4),(0,s,0),.02) for a in (-1,0,1) for b in (-1,1)]
    return k
def container2(): return container(1)

def lamp(h):
    k=new((.3,.33,.36),.8,True); k.box((0,0,.2),(.7,.7,.4),'concrete',None,.05,2); k.box((0,0,.42),(.46,.46,.04),'raw',None,.006,1); [k.cyl((a*.17,b*.17,.4),(a*.17,b*.17,.5),.022,'steel',n=6) for a in (-1,1) for b in (-1,1)]
    k.lathe([(.44,.15),(.6,.13),(h*.5,.11),(h*.5+.03,.125),(h*.5+.12,.125),(h*.5+.15,.095),(h-.1,.075),(h+.12,.07),(h+.15,0)],'paint',(0,0,0),(0,0,1),10,30,cap=False)
    for i in range(4): q=rot(0,0,i*90+45); k.plate([(0,0),(.12,0),(0,.35)],.02,q@V((.1,0,.44))+q@V((0,.01,0)),Matrix((q@V((1,0,0)),V((0,0,1)),q@V((0,-1,0)))).transposed(),'paint',0)
    k.box((.13,0,1.35),(.12,.22,.36),'raw',None,.012,1); k.box((.195,0,1.35),(.01,.16,.28),'yellow',None,0); k.tube([(.12,0,1.53),(.13,0,1.8),(.11,0,2.1)],.018,'dark',6,2)
    k.box((0,0,h+.02),(.09,2.5,.09),'paint',None,.012,1)
    for s in (-1,1):
        k.tube([(0,s*.08,h-.75),(0,s*.8,h-.02)],.024,'paint',6,1,False); k.box((0,s*1.1,h+.0),(.62,1.0,.14),'dark',None,.03,1); [k.box((0,s*1.1+q*.11,h+.1),(.5,.02,.1),'dark',None,0) for q in range(-4,5)]; k.box((.0,s*1.1,h-.08),(.68,1.06,.05),'raw',None,.01,1)
    return k
def lamp9(): return lamp(9)
def lamp14(): return lamp(14)

def krail():
    """road barrier: 3 m of it along x, 1.1 wide, 1.25 high"""
    k=new((.98,.69,.22),.6,True); L=1.47; pr=[(.53,0),(.53,.09),(.5,.13),(.30,.42),(.215,1.2),(.18,1.25)]; sec=pr+[(-y,z) for y,z in reversed(pr)]; X=[-L,-L+.04,-.9,-.3,.3,.9,L-.04,L]; v=[(x,y*(.965 if abs(x)==L else 1),z) for x in X for y,z in sec]; n=len(sec)
    k.raw(v,[(i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j) for i in range(len(X)-1) for j in range(n)]+[tuple(range(n)),tuple((len(X)-1)*n+j for j in range(n))],'concrete',30,.018,1)
    a,b=V((0,.30,.42)),V((0,.215,1.2)); up=(b-a).normalized()
    for s in (-1,1):
        U=V((0,up.y*s,up.z)); N=V((0,up.z*s,-up.y)); r=Matrix((V((1,0,0)),U,N)).transposed(); o=V((0,.30*s,.42))+U*.02
        if r.determinant()<0: r=Matrix((V((-1,0,0)),U,N)).transposed()
        k.plate([(-L+.06,.12),(L-.06,.12),(L-.06,.7),(-L+.06,.7)],.006,o,r,'paint',0)
        for i in range(5): x=-1.32+i*.56; k.plate([(x,.125),(x+.27,.125),(min(x+.55,1.4),.695),(x+.28,.695)],.009,o,r,'black',0)
        for x in (-.75,.75): k.box((x,s*.5,.05),(.34,.1,.1),'black',None,0)
        k.box((0,s*.262,1.0),(.06,.04,.1),'amber',None,.006,1)
    for x in (-.8,.8): k.tube([(x-.09,0,1.22),(x-.08,0,1.33),(x+.08,0,1.33),(x+.09,0,1.22)],.016,'raw',6,3)
    for s in (-1,1): [k.tube([(s*L,-.08,z),(s*(L+.05),-.05,z),(s*(L+.05),.05,z),(s*L,.08,z)],.016,'raw',6,2) for z in (.35,.9)]
    return k

# ---- stone and green things. 'plain' takes the colour the game asks for and never rusts
def boulder(seed):
    k=new(reach=.3); b=bmesh.new(); bmesh.ops.create_icosphere(b,subdivisions=4 if kit.Q else 2,radius=.5); o=V((seed*7.3,seed*3.1,1.7)); R.seed(seed+40)
    cuts=[(V((u(-1,1),u(-1,1),u(-.5,1))).normalized(),u(.31,.43)) for _ in range(9)]
    for v in b.verts:
        p=v.co.copy(); d=p.normalized(); r=.5*(1+.34*noise.noise(d*1.4+o)+.10*noise.noise(d*3.4+o)); q=d*r
        for n,c in cuts:
            t=q.dot(n)-c
            if t>0: q-=n*t*.94
        q+=d*(.022*noise.noise(d*8+o)+.009*noise.noise(d*19+o)); q.z*=.78; v.co=q*1.12
    k.bm(b,'plain',34); return k
def spray(k, spots, size, mat='plain', droop=.2, flat=.35):
    """leaf clumps: small bent kites lying like shingles on the crown. The light on them follows the crown, so it stays soft"""
    co=[];tr=[];no=[]
    for p,n in spots:
        n=(n+V((u(-1,1),u(-1,1),u(-1,1)))*flat).normalized(); t=n.cross(V((u(-1,1),u(-1,1),u(-1,1)))).normalized(); w=n.cross(t); s=size*u(.65,1.3); o=len(co); g=(n*.75+(p-k.mid).normalized()*.6+V((0,0,.25))).normalized()
        for a,b,c in ((-1,0,-droop),(-.25,.52,0),(-.25,-.52,0),(.45,.4,.02),(.45,-.4,.02),(1.05,0,-droop*1.3)): co.append(p+t*a*s+w*b*s+n*(c*s+.04*s)); 
        tr+=[(o,o+2,o+1),(o+1,o+2,o+4),(o+1,o+4,o+3),(o+3,o+4,o+5)]; no+=[[g]*3]*4
    co=np.array([tuple(x) for x in co]); tr=np.array(tr); a,b,c=co[tr[:,0]],co[tr[:,1]],co[tr[:,2]]; N=np.array([[tuple(x) for x in q] for q in no]); bad=(np.cross(b-a,c-a)*N[:,0]).sum(1)<0; tr[bad]=tr[bad][:,[0,2,1]]
    k.parts.setdefault(k.at,[]).append((co,tr,N,[mat]*len(tr)))
def blob(k, c, r, seed, n, size, squash=.82):
    c=V(c); b=bmesh.new(); bmesh.ops.create_icosphere(b,subdivisions=2 if kit.Q else 1,radius=1); o=V((seed*5.1,2.2,seed)); f=lambda d:r*(1+.4*noise.noise(d*1.7+o)+.14*noise.noise(d*4+o)); sq=V((1,1,squash))
    for v in b.verts: d=v.co.normalized(); q=d*f(d)*.93; v.co=c+V((q.x,q.y,q.z*squash))
    k.bm(b,'plain',180); n=n if kit.Q else n//3; G=math.pi*(3-5**.5); S=[]
    for i in range(n): z=1-2*(i+.5)/n; q=(1-z*z)**.5; d=V((math.cos(i*G)*q,math.sin(i*G)*q,z)); p=d*f(d); S.append((c+V((p.x,p.y,p.z*squash)),V((d.x,d.y,d.z/squash)).normalized()))
    k.mid=c; spray(k,S,size*(1 if kit.Q else 1.75))
def crown(seed):
    k=new(reach=.35); R.seed(seed+60); blob(k,(0,0,0),.44,seed,300,.062)
    for i in range(4): a=i*1.7+seed; blob(k,(math.cos(a)*.3,math.sin(a)*.3,u(-.1,.2)),u(.17,.25),seed+i+9,90,.055)
    return k
def tree(seed):
    k=new(reach=1.6,floor=True); R.seed(seed+80); H=10; lean=V((u(-.5,.5),u(-.5,.5),0)); top=V((lean.x,lean.y,H*.62)); P=[V((0,0,-.3)),V((lean.x*.2,lean.y*.1,H*.2)),V((lean.x*.8,lean.y*.6,H*.42)),top]
    k.tube(P,lambda t:.5*(1-t)**1.3+.2+(.28*max(0,1-t*9)),'bark',12,5)
    for i in range(5): a=i*tau/5+u(-.3,.3); k.tube([V((math.cos(a)*.25,math.sin(a)*.25,.55)),V((math.cos(a)*.75,math.sin(a)*.75,.12)),V((math.cos(a)*1.25,math.sin(a)*1.25,-.12))],lambda t:.2*(1-t)+.05,'bark',7,3)
    n=5+seed%2; blob(k,(lean.x,lean.y,H*.78),u(2.0,2.3),seed,300,.4)
    for i in range(n):
        a=i*tau/n+u(-.25,.25); d=u(1.9,2.5); z=H*u(.53,.7); c=V((lean.x+math.cos(a)*d,lean.y+math.sin(a)*d,z)); k.tube([V((lean.x*.7,lean.y*.6,H*.36)),V((c.x*.5,c.y*.5,z-1.0)),c],lambda t:.17*(1-t)+.05,'bark',7,3); blob(k,c,u(1.25,1.65),seed*7+i,150,.38)
    return k
def pine(seed):
    k=new(reach=1.2,floor=True); R.seed(seed+90); H=14; k.tube([(0,0,-.3),(0,0,H*.5),(u(-.2,.2),0,H*.97)],lambda t:.42*(1-t)+.04,'bark',10,3); L=15 if kit.Q else 9
    for i in range(L):
        t=i/(L-1); z=H*(.13+.83*t); r=(H*.225)*(1-t)**.85+.22; n=max(5,int((17 if kit.Q else 9)*(1-t*.6))); co=[];tr=[];no=[]
        for j in range(n):
            a=j*tau/n+i*.7+u(-.12,.12); q=r*u(.8,1.1); d=V((math.cos(a),math.sin(a),0)); w=V((-d.y,d.x,0)); wd=q*tau/n*.62+.08; dz=-q*u(.34,.5); o=len(co); Z=V((0,0,z+u(-.15,.15)))
            for x,y,h in ((.05,0,.0),(.42,-.75,-.16),(.42,.75,-.16),(.5,0,.06),(.8,-.62,-.62),(.8,.62,-.62),(.86,0,-.42),(1.08,0,-1)): co.append(Z+d*q*x+w*wd*y+V((0,0,-dz*h)))
            tr+=[(o,o+3,o+1),(o,o+2,o+3),(o+1,o+3,o+6),(o+1,o+6,o+4),(o+3,o+2,o+5),(o+3,o+5,o+6),(o+4,o+6,o+7),(o+6,o+5,o+7)]; g=(d*.75+V((0,0,.8))).normalized(); no+=[[g]*3]*8
            tr+=[(o,o+1,o+4),(o,o+4,o+7),(o,o+7,o+5),(o,o+5,o+2)]; no+=[[(d*.6-V((0,0,.7))).normalized()]*3]*4
        co=np.array([tuple(x) for x in co]); tr=np.array(tr); N=np.array([[tuple(x) for x in q] for q in no]); a,b,c=co[tr[:,0]],co[tr[:,1]],co[tr[:,2]]; bad=(np.cross(b-a,c-a)*N[:,0]).sum(1)<0; tr[bad]=tr[bad][:,[0,2,1]]; k.parts.setdefault('Body',[]).append((co,tr,N,['plain']*len(tr)))
    return k

ITEMS={f.__name__.upper():f for f in (cone,barrier,box,crate,tire,can,pot,barrel,container,container2,lamp9,lamp14,krail)}
for i in range(5): ITEMS[f'BOULDER{i}']=lambda i=i:boulder(i)
for i in range(3): ITEMS[f'CROWN{i}']=lambda i=i:crown(i)
for i in range(3): ITEMS[f'TREE{i}']=lambda i=i:tree(i)
for i in range(2): ITEMS[f'PINE{i}']=lambda i=i:pine(i)
