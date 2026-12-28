import sys,math,random; sys.path.insert(0,"E:/CrashCrewUnreal/Blender"); sys.dont_write_bytecode=True
import bpy,bmesh,numpy as np; from mathutils import Vector as V, Matrix, Euler
import kit, guns
A=sys.argv[sys.argv.index('--')+1:]; H=A[0]; frames=A[1]; rnd=random.Random(3); FPS=30; N=250; sin,cos,rad=math.sin,math.cos,math.radians
kit.clear(); SC=bpy.context.scene; col=SC.collection
def tex(m,path,alpha=False):
    n=m.node_tree.nodes.new('ShaderNodeTexImage'); n.image=bpy.data.images.load(H+"/tex/"+path,check_existing=True); n.extension='CLIP' if alpha else 'EXTEND'; return n
def mat(name): m=bpy.data.materials.new(name); m.use_nodes=True; return m,m.node_tree.nodes['Principled BSDF'],m.node_tree.links
def painted(path,glow=.0,rough=.55,metal=.25):
    m,b,l=mat(path); t=tex(m,path); l.new(t.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=rough; b.inputs['Metallic'].default_value=metal; l.new(t.outputs[0],b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value=glow; return m
def flat(path,strength=1,alpha=True):
    m=bpy.data.materials.new('e'+path); m.use_nodes=True; n=m.node_tree.nodes; l=m.node_tree.links; n.clear(); t=tex(m,path,alpha); e=n.new('ShaderNodeEmission'); e.inputs[1].default_value=strength; l.new(t.outputs[0],e.inputs[0]); o=n.new('ShaderNodeOutputMaterial')
    if alpha: x=n.new('ShaderNodeBsdfTransparent'); mx=n.new('ShaderNodeMixShader'); l.new(t.outputs[1],mx.inputs[0]); l.new(x.outputs[0],mx.inputs[1]); l.new(e.outputs[0],mx.inputs[2]); l.new(mx.outputs[0],o.inputs[0]); m.surface_render_method='BLENDED'
    else: l.new(e.outputs[0],o.inputs[0])
    return m
def shader(name,q):   # kit colours, but rusty and scuffed
    k=name+str(q)[:40]; m=bpy.data.materials.get(k)
    if m: return m
    m,b,l=mat(k); nd=m.node_tree.nodes; c=[x**2.2 for x in q[0]]+[1]; co=nd.new('ShaderNodeTexCoord'); no=nd.new('ShaderNodeTexNoise'); no.inputs['Scale'].default_value=5; no.inputs['Detail'].default_value=9; no.inputs['Roughness'].default_value=.68; l.new(co.outputs['Object'],no.inputs['Vector']); r=nd.new('ShaderNodeValToRGB'); r.color_ramp.elements[0].position=.53; r.color_ramp.elements[1].position=.6; l.new(no.outputs[0],r.inputs[0])
    mx=nd.new('ShaderNodeMix'); mx.data_type='RGBA'; mx.inputs[6].default_value=c; mx.inputs[7].default_value=(.16,.052,.018,1); mu=nd.new('ShaderNodeMath'); mu.operation='MULTIPLY'; mu.inputs[1].default_value=0 if q[3] else .28 if name in('rubber','black') else .8; l.new(r.outputs[0],mu.inputs[0]); l.new(mu.outputs[0],mx.inputs[0]); l.new(mx.outputs[2],b.inputs['Base Color'])
    b.inputs['Roughness'].default_value=max(.34,1-q[1]*.9); b.inputs['Metallic'].default_value=q[2]*.75
    if q[3]: b.inputs['Emission Color'].default_value=c; b.inputs['Emission Strength'].default_value=q[3]*5
    return m
kit.shader=shader
def E(name,p=None,loc=(0,0,0)): o=bpy.data.objects.new(name,None); col.objects.link(o); o.parent=p; o.location=loc; return o
def put(k,p,scale=1,loc=(0,0,0),r=(0,0,0)):
    old=set(bpy.data.objects); k.show(); h=E('h',p,loc); h.scale=[scale]*3; h.rotation_euler=[rad(q) for q in r]
    for o in set(bpy.data.objects)-old-{h}: o.parent=h
    return h
def add(me,m,p,loc=(0,0,0),name='o'): o=bpy.data.objects.new(name,me); col.objects.link(o); o.parent=p; o.location=loc; me.materials.append(m) if m else None; return o
def quad(w,h,m,p,loc): me=bpy.data.meshes.new('q'); me.from_pydata([(-w/2,0,-h/2),(w/2,0,-h/2),(w/2,0,h/2),(-w/2,0,h/2)],[],[(0,1,2,3)]); u=me.uv_layers.new(); [setattr(u.data[i],'uv',q) for i,q in enumerate([(0,0),(1,0),(1,1),(0,1)])]; return add(me,m,p,loc)
STEEL=shader('steel',kit.M['raw']); 
def chain(a,b,p,s=.2,r=.034,m=STEEL):
    a,b=V(a),V(b); L=(b-a).length; n=max(1,round(L/s)); st=L/n; F=kit.frame(b-a,(0,1,0)); bm=bmesh.new()
    for i in range(n):
        c=a+(b-a)*((i+.5)/n); hl=st*.5+r*.85; w=st*.27; P=[]
        for k in range(20): t=k*math.tau/20; P.append(V((cos(t)*w,0,sin(t)*w+(hl-w)*(1 if sin(t)>=0 else -1))))
        R=F@Matrix.Rotation(rad(90*(i%2)+38),3,'Z'); rg=[]
        for k in range(20):
            d=(P[(k+1)%20]-P[k-1]).normalized(); u=V((0,1,0)); v=d.cross(u); rg.append([bm.verts.new(c+R@(P[k]+u*cos(j*math.tau/7)*r+v*sin(j*math.tau/7)*r)) for j in range(7)])
        for k in range(20):
            for j in range(7): bm.faces.new((rg[k][j],rg[k][(j+1)%7],rg[(k+1)%20][(j+1)%7],rg[(k+1)%20][j]))
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces); me=bpy.data.meshes.new('ch'); bm.to_mesh(me); bm.free(); me.shade_smooth(); return add(me,m,p)
def noise1(x,s): return sum(sin(x*f+s*f*1.7)*a for f,a in((3.1,.5),(7.3,.28),(17.9,.14),(41,.08)))
def panel(shape,tx,p,seed,W=4.05,Hh=2.7):
    """a piece of car body: outline from four curves, then dented"""
    nu,nv=110,80; bm=bmesh.new(); uv=bm.loops.layers.uv.new(); g=[]
    for j in range(nv+1):
        row=[]; v=j/nv
        for i in range(nu+1):
            u=i/nu; x=(u-.5)*2; z=(v-.5)*2; e=1
            if shape=='hood': w=1-.24*max(0,z*.5+.5)**1.7; X=x*w; Z=z+(.17*(1-x*x) if z>0 else -.02*(1-x*x)-.10*(abs(x)<.72)*max(0,1-(x/.72)**2)**.5)*abs(z)
            elif shape=='lid': k=2.75; q=(abs(x)**k+abs(z)**k)**(1/k); m=max(abs(x),abs(z)); s=m/q if q>1e-6 else 1; X=x*s*1.07; Z=z*s*1.2
            else: X=x+(.05*(1-z*z)*x if x>0 else -.16*z*x*x-.05); Z=z+((.12*(1-x*x)-.10*max(0,-x)**2) if z>0 else .62*max(0,(x-.45)/.55)**2)*max(0,abs(z)-.25)/.75
            # rounded corners and torn, bitten edges
            if shape!='lid':
                r=.16; ax,az=abs(X)-(1-r),abs(Z)-(1-r)
                if ax>0 and az>0:
                    d=math.hypot(ax,az)
                    if d>1e-6: s=max(ax,az)/d; X=math.copysign(1-r+ax*s,X); Z=math.copysign(1-r+az*s,Z)
            rim=max(abs(x),abs(z)); k=max(0,(rim-.8)/.2)**2; j1=noise1(x*4+z*3,seed)*.016*k; bite=.0
            for bx,bz,br in {'hood':[(.98,-.55,.09)],'lid':[(-1.0,.35,.09)],'door':[(-1.0,-.2,.09)]}[shape]:
                d=math.hypot((X-bx)*1.4,Z-bz)
                if d<br*2: q=(1-d/(br*2)); X-=math.copysign(q*br*.5,bx); Z-=math.copysign(q*br*.8,bz)
            X*=1-j1; Z*=1-j1*1.3; px,pz=X*W/2,Z*Hh/2
            y=-.10*(1-X*X)*(1-Z*Z)+.05*noise1(px*.9+pz*.6,seed+2)*(.35+k)+.03*noise1(pz*1.3-px*.4,seed+5)-.10*k*(shape=='hood')+.12*k*noise1(x*2+z*5,seed+9)
            row.append((bm.verts.new((px,y,pz)),(px/4.1+.5,pz/2.9+.5)))
        g.append(row)
    for j in range(nv):
        for i in range(nu):
            q=[g[j][i],g[j][i+1],g[j+1][i+1],g[j+1][i]]; f=bm.faces.new([a[0] for a in q]); f.smooth=True
            for l,a in zip(f.loops,q): l[uv].uv=a[1]
    me=bpy.data.meshes.new(shape); bm.to_mesh(me); bm.free(); o=add(me,painted(tx,.30),p); s=o.modifiers.new('s','SOLIDIFY'); s.thickness=.05; s.offset=1; return o
# ---- the crane beam
b=E('beam',None,(0,-1.9,-.52)); k=kit.Kit(); [k.box((0,0,z),(19,.9,.09),'rust') for z in (3.83,4.52)]; put(k,b); quad(17,.66,painted('beam.png',.22),b,(0,-.28,4.175))
k=kit.Kit(); [k.bolt((x,-.45,z),(0,-1,0),.045,'raw') for x in np.arange(-8.2,8.4,.55) for z in (3.83,4.52)]; put(k,b)
# ---- parts
def flail():
    k=kit.Kit(); k.lathe([(1*cos(t)*.62,abs(sin(t))*.62) for t in np.linspace(math.pi,0,19)],'dark',(0,0,0),(0,0,1),40)
    g=(1+5**.5)/2
    for d in [V(q).normalized() for q in [(0,s,t*g) for s in(1,-1) for t in(1,-1)]+[(s,t*g,0) for s in(1,-1) for t in(1,-1)]+[(t*g,0,s) for s in(1,-1) for t in(1,-1)]+[(a,b_,c) for a in(1,-1) for b_ in(1,-1) for c in(1,-1)]]:
        d=Matrix.Rotation(.4,3,'Y')@d; k.lathe([(.56,.19),(.62,.19),(.64,.15),(1.02,.0)],'raw',(0,0,0),d,16,30); [k.rivet(d*.6+kit.frame(d)@V((cos(a)*.23,sin(a)*.23,0)),d,.03) for a in (0,2.1,4.2)]
    k.lathe([(-.05,.0),(-.05,.16),(.12,.12),(.12,0)],'steel',(0,0,.62),(0,0,1)); return k
def tire():
    k=kit.Kit(); n=48; pr=[(-.30,.52),(-.33,.66),(-.34,.8),(-.30,.93),(-.22,.98),(.22,.98),(.30,.93),(.34,.8),(.33,.66),(.30,.52)]; k.lathe(pr,'rubber',(0,0,0),(0,1,0),n,40,cap=False)
    for i in range(30):
        a=i*math.tau/30
        for s in(-1,1): k.box((cos(a+.03*s)*.985,s*.14,sin(a+.03*s)*.985),(.075,.25,.10),'rubber',Matrix.Rotation(-a,3,'Y')@Matrix.Rotation(rad(22*s),3,'X'),.012)
    k.lathe([(-.31,.54),(-.33,.5),(-.25,.44),(-.12,.4),(.2,.4),(.31,.54)],'steel',(0,0,0),(0,1,0),40,cap=False)
    k.lathe([(-.16,0),(-.18,.1),(-.13,.13),(-.10,.2),(-.10,.42)],'raw',(0,0,0),(0,1,0),32,cap=False)
    for i in range(5):
        a=i*math.tau/5+.3; k.box((cos(a)*.27,-.15,sin(a)*.27),(.36,.09,.13),'raw',Matrix.Rotation(-a,3,'Y'),.025); k.bolt((cos(a+.63)*.17,-.12,sin(a+.63)*.17),(0,-1,0),.025)
    k.lathe([(-.12,.42),(-.12,0)],'dark',(0,.05,0),(0,1,0),32,cap=False); return k
X=[-5.75,-1.3,3.2]; PIV=3.8; RING=3.0; asm=[]
for i in range(3):
    piv=E(f'piv{i}',None,(X[i],0,PIV)); drop=E('drop',piv); sw2=E('sw2',drop,(0,0,RING-PIV)); spin=E('spin',drop,(0,0,0)); chain((0,0,5),(0,0,RING-PIV+.1),drop,.24,.042)
    k=kit.Kit(); k.lathe([(-.05,.13),(-.05,.19),(.05,.19),(.05,.13),(-.05,.13)],'steel',(0,0,0),(0,1,0),24,cap=False); k.lathe([(0,.0),(0,.1),(.2,.13),(.24,.06),(.24,0)],'yellow',(0,0,.14),(0,0,1)); put(k,sw2)
    s=['hood','lid','door'][i]; top=-2.6 ; sg=panel(s,f's{i}.png',sw2,i*3+1); sg.location=(0,-.25,-4.0); sg.scale=(.93,1,.97)
    cx={'hood':1.25,'lid':1.25,'door':1.35}[s]; zt=-4.0+1.18
    for q in(-1,1): chain((q*.08,0,-.14),(q*cx,-.3,zt),sw2,.2,.03); kk=kit.Kit(); kk.bolt((q*cx,-.42,zt),(0,-1,0),.075,'raw'); put(kk,sw2)
    spin.location=(0,0,RING-PIV-1.42)
    if i==0: put(flail(),spin,.86,(0,0,-.12)); chain((0,0,1.35),(0,0,.52),spin,.17,.036)
    elif i==1: put(tire(),spin,.86,(0,0,-.1)); chain((0,0,1.35),(0,0,.72),spin,.17,.036)
    else: put(guns.cannon(),spin,1.28,(-.35,0,-.62)); chain((0,0,1.3),(-.25,0,.28),spin,.17,.03)
    asm.append((piv,drop,sw2,spin,sg))
fire=flat('fire.png',2.6); fl=[]
for q,(x,z,s) in enumerate([(-.62,.55,1.5),(.05,.85,1.8),(.62,.5,1.4),(-.35,-.55,.75)]): o=quad(s,s*1.25,fire.copy(),asm[1][1],(x,(.75 if q<3 else -.55)-.02*q,RING-PIV-1.42+z+.1)); fl.append((o,q*17))
# ---- instruments
def dial(x,z,r,tx,m='raw',y=-.4):
    p=E('dial',None,(x,y,z)); k=kit.Kit(); k.lathe([(.12,r*1.02),(.12,r*1.17),(-.02,r*1.2),(-.09,r*1.12),(-.07,r*1.03),(.02,r*1.0)],m,(0,0,0),(0,1,0),64,cap=False); [k.bolt((cos(a)*r*1.12,-.08,sin(a)*r*1.12),(0,-1,0),.03,'steel') for a in (.6,2.2,3.9,5.5)]; put(k,p)
    me=bpy.data.meshes.new('d'); n=64; me.from_pydata([(cos(i*math.tau/n)*r,0,sin(i*math.tau/n)*r) for i in range(n)],[],[tuple(range(n))]); u=me.uv_layers.new(); [setattr(u.data[i],'uv',(cos(i*math.tau/n)*.5+.5,sin(i*math.tau/n)*.5+.5)) for i in range(n)]; add(me,painted(tx,.55,.5,0),p,(0,.03,0)); return p
d0=dial(-7.0,-3.72,.68,'d0.png'); needle=E('n',d0,(0,-.05,0)); k=kit.Kit(); k.raw([(-.03,0,-.12),(.03,0,-.12),(.008,0,.47),(-.008,0,.47)],[(0,1,2,3)],'hot'); k.lathe([(0,.09),(.06,.07),(.06,0)],'dark',(0,.0,0),(0,-1,0)); put(k,needle)
dial(-5.25,-3.78,.6,'d1.png'); keys=[dial(3.0,-3.72,.62,'k0.png','rust'),dial(4.65,-3.72,.62,'k1.png','rust')]
for j,(n,x) in enumerate((('rocketpods',-3.6),('cannon',-2.05))):
    put(getattr(guns,n)(),E('g',None,(x,-.3,-3.9)),.62,(-.15,0,0),(0,0,-28))
go=quad(2.7,.45,flat('go.png',1.3),None,(0,-1.2,-2.35))
# ---- key ring of builds
ring=E('ring',None,(6.95,-.1,3.7)); charms=[]; par=ring; y0=0
for i,(r,g) in enumerate([(.72,.55),(.62,.3),(.55,.28),(.5,.26)]):
    c=E('charm',par,(0,0,y0)); chain((0,0,0),(0,0,-g),c,.17,.03); k=kit.Kit(); n=21
    prof=[(cos(t*math.tau/84)*(r*(1+.045*cos(t*math.tau/84*n))),sin(t*math.tau/84)*(r*(1+.045*cos(t*math.tau/84*n)))) for t in range(84)]
    k.plate([(a,b_) for a,b_ in prof],.09,(0,.05,-g-r),Matrix(((1,0,0),(0,0,-1),(0,1,0))),'raw',.02); put(k,c); me=bpy.data.meshes.new('c'); m=64; me.from_pydata([(cos(q*math.tau/m)*r*.9,0,sin(q*math.tau/m)*r*.9) for q in range(m)],[],[tuple(range(m))]); u=me.uv_layers.new(); [setattr(u.data[q],'uv',(cos(q*math.tau/m)*.5+.5,sin(q*math.tau/m)*.5+.5)) for q in range(m)]; add(me,painted(f'c{i}.png',.35),c,(0,-.065,-g-r))
    charms.append(c); par=c; y0=-g-2*r+.02
# ---- light, camera, backdrop
w=bpy.data.worlds.new('w'); SC.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.16,.20,.30,1); w.node_tree.nodes['Background'].inputs[1].default_value=.9
bg=flat('bg.png',1,False); quad(16*1.62,9*1.62,bg,None,(0,12,0))
def light(t,loc,to,e,c,size=3): l=bpy.data.lights.new(t,t); l.energy=e; l.color=c; o=bpy.data.objects.new(t,l); col.objects.link(o); o.location=loc; o.rotation_euler=(V(to)-V(loc)).to_track_quat('-Z','Y').to_euler(); setattr(l,'size',size) if t=='AREA' else setattr(l,'shadow_soft_size',.4); return o
light('AREA',(-7,-9,8),(0,0,0),900,(1,.86,.68),4); light('AREA',(9,5,6),(0,0,1),1100,(.45,.65,1),3); light('AREA',(-9,5,1),(0,0,0),700,(1,.45,.18),3)
spots=[]
for i in range(3): o=light('SPOT',(X[i]-1.2,-7.5,5.5),(X[i],0,0),100,(1,.9,.72)); o.data.spot_size=rad(36); o.data.spot_blend=.7; spots.append(o)
fg=light('POINT',(X[1],-1.2,1.4),(0,0,0),60,(1,.42,.1)); boom=light('POINT',(X[1],-2.5,.5),(0,0,0),0,(1,.6,.25))
cd=bpy.data.cameras.new('c'); cd.lens=36*20/16; cam=bpy.data.objects.new('c',cd); col.objects.link(cam); cam.location=(0,-20,0); cam.rotation_euler=(rad(90),0,0); SC.camera=cam
# ---- sparks
sp=[]; me0=bpy.data.meshes.new('sp'); me0.from_pydata([(-.02,0,0),(.02,0,0),(0,0,.3),(0,0,-.1)],[],[(0,1,2),(0,1,3)]); me0.materials.append(shader('hot',((1,.62,.2),.3,0,3,0)))
def burst(f,x,z,n,v):
    for _ in range(n): a=rnd.uniform(.05,math.pi-.05); s=rnd.uniform(.35,1)*v; sp.append((f+rnd.randint(0,2),V((x+rnd.uniform(-.4,.4),-1.6,z)),V((cos(a)*s*1.3,-rnd.uniform(0,2),sin(a)*s)),rnd.randint(14,30)))
# ---- the motion, worked out frame by frame
def sel(f): return -1 if f<44 else 0 if f<82 else 1 if f<126 else 2 if f<162 else 1
INST=200; th=[.0]*3; om=[.0]*3; t2=[.0]*3; o2=[.0]*3; z=[7.5,8.5,9.5]; vz=[0]*3; near=[0.]*3; spa=[-.5,-.3,-.55]; ct=[0.]*4; co_=[0.]*4; prev=-1; land=[0]*3; dt=1/FPS/4; off=[V((0,0,0)) for _ in range(3)]
key=lambda o,p,f,**k:o.keyframe_insert(p,frame=f,**k)
burstf=[]
for f in range(1,N+1):
    s=sel(f)
    if s!=prev:
        for i in range(3): om[i]+=(.04 if i==s else -.018*(1 if i%2 else -1)); o2[i]+=.13 if i==s else -.06
        prev=s
    if f==INST:
        for i in (0,2): om[i]+=.2*(-1 if i==0 else 1); o2[i]+=.9
        for j in range(4): co_[j]+=1.0-.3*j
        burst(f,X[1],1.5,90,8); burst(f,X[1],-.4,40,6)
    for _ in range(4):
        for i in range(3):
            if f>=6+i*7:
                goal=0 if not(f>INST+12 and i!=1) else 7.5; a=(goal-z[i])*(95 if goal==0 else 9)-vz[i]*(9 if goal==0 else 3); a=max(a,-60); vz[i]+=a*dt; z[i]+=vz[i]*dt
                if z[i]<0.02 and not land[i]: land[i]=f; vz[i]*=.6; om[i]+=.06*(-1)**i; o2[i]-=.3*(-1)**i; burst(f,X[i],3.6,22,4.5); [co_.__setitem__(j,co_[j]+.12) for j in range(4)]
            a1=-4.6*sin(th[i])-.75*om[i]; om[i]+=a1*dt; th[i]+=om[i]*dt; a2=-13*t2[i]-2.3*o2[i]-a1*.4; o2[i]+=a2*dt; t2[i]+=o2[i]*dt; near[i]+=((1 if i==s else 0)-near[i])*7*dt
        for j in range(4): a=-(9+4*j)*ct[j]-.75*co_[j]+(-3*co_[j-1]*.25 if j else 0); co_[j]+=a*dt; ct[j]+=co_[j]*dt
    for i,(piv,drop,sw2,spin,sg) in enumerate(asm):
        idle=.012*sin(f*.055+i*2); piv.rotation_euler=(0,th[i]+idle,.0); piv.location=(X[i]*(1-.085*near[i]),-1.5*near[i],PIV); drop.location=(0,0,z[i]); sw2.rotation_euler=(.03*sin(f*.07+i),t2[i],.05*sin(f*.045+i*1.3)); spa[i]+=(.012+.0*near[i]); a=(.62+.25*near[i])*sin(f*.05+i*1.9)+(0 if i!=0 else f*.03); spin.rotation_euler=(0,0,a if i!=2 else a*.8-.3)
        if i==1 and f>=INST:
            q=(f-INST)/FPS; drop.location=(0,0,0); spin.location=(0,-1.0*q*4,RING-PIV-1.42+1.2*q-13*q*q); spin.rotation_euler=(q*7,q*3,a); sw2.location=(.8*q,0,RING-PIV+.8*q-10*q*q); sw2.rotation_euler=(-q*2,t2[i]+q*1.5,q); key(spin,'location',f); key(sw2,'location',f)
        elif i==1 and f==INST-1: key(spin,'location',f); key(sw2,'location',f)
        for o,p in((piv,'rotation_euler'),(piv,'location'),(drop,'location'),(sw2,'rotation_euler'),(spin,'rotation_euler')): key(o,p,f)
        spots[i].location.x=X[i]-1.2; spots[i].data.energy=90+2600*near[i]; key(spots[i].data,'energy',f)
    for j,c in enumerate(charms): c.rotation_euler=(0,ct[j]+.02*sin(f*.06+j),.22*sin(f*.05+j*1.1)); key(c,'rotation_euler',f)
    needle.rotation_euler=(0,rad(-135+270*(.60+.083*min(1,max(0,(f-30)/25)))+1.2*sin(f*1.3)*(f%50<8)),0); key(needle,'rotation_euler',f)
    vis=s>=0 and f<INST; go.location=(X[s]*.93 if vis else 50,-2.0,-2.62+.03*sin(f*.25)); key(go,'location',f)
    boom.data.energy=4200*max(0,1-(f-INST)/9)**2 if f>=INST else 0; key(boom.data,'energy',f); fg.data.energy=(70+40*sin(f*.9)+25*sin(f*2.3)) if f<INST+10 else 0; key(fg.data,'energy',f)
    sh=.09*max(0,1-(f-INST)/14) if f>=INST else 0; cam.location=(sin(f*2.1)*sh,-20,cos(f*2.7)*sh); key(cam,'location',f)
    for o,k0 in fl:
        n=int(f*1.1+k0)%64; nt=o.active_material.node_tree; mp=nt.nodes.get('mp')
        if not mp: mp=nt.nodes.new('ShaderNodeMapping'); mp.name='mp'; mp.inputs['Scale'].default_value=(1/8.05,1/8.05,1); uvn=nt.nodes.new('ShaderNodeUVMap'); nt.links.new(uvn.outputs[0],mp.inputs[0]); [nt.links.new(mp.outputs[0],q.inputs[0]) for q in nt.nodes if q.type=='TEX_IMAGE']
        mp.inputs['Location'].default_value=(n%8/8+.0004,1-(n//8+1)/8+.0004,0); mp.inputs['Location'].keyframe_insert('default_value',frame=f)
        o.scale=[1 if f<INST else 0]*3; key(o,'scale',f)
for f0,p,v,life in sp:
    o=add(me0,None,None,(0,0,50)); key(o,'location',max(0,f0-1))
    for q in range(life+1):
        t=q/FPS; vv=v+V((0,0,-11*t)); o.location=p+v*t+V((0,0,-5.5*t*t)); o.rotation_euler=(0,math.atan2(vv.x,vv.z),0); k=1-q/life; o.scale=(k,1,k*(.4+vv.length*.12)); [key(o,p_,f0+q) for p_ in('location','rotation_euler','scale')]
for a in bpy.data.actions:
    for lay in a.layers:
        for st in lay.strips:
            for cb in st.channelbags:
                for fc in cb.fcurves:
                    for kp in fc.keyframe_points: kp.interpolation='CONSTANT'
R=SC.render; R.engine='BLENDER_EEVEE'; SC.eevee.taa_render_samples=24; R.resolution_x,R.resolution_y=1600,900; SC.view_settings.view_transform='Standard'; R.image_settings.file_format='PNG'; R.image_settings.compression=5; SC.frame_end=N
print("tris",sum(len(o.data.polygons) for o in bpy.data.objects if o.type=='MESH'),"landed",land)
if '-' in frames: a,b_=map(int,frames.split('-')); SC.frame_start,SC.frame_end=a,b_; R.filepath=H+"/f/"; bpy.ops.render.render(animation=True)
else:
    for f in map(int,frames.split(',')): SC.frame_set(f); R.filepath=H+f"/t{f}.png"; bpy.ops.render.render(write_still=True)
