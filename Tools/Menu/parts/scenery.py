"""Pictures of the scenery round the hanging parts: blender -b --factory-startup --python scenery.py -- <texture folder> <out folder> [names]"""
import sys,os,math; H0=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H0); sys.dont_write_bytecode=True
import bpy,bmesh,numpy as np; from mathutils import Vector as V, Matrix; import kit
A=sys.argv[sys.argv.index('--')+1:]; TX,OUT=A[0],A[1]; ONLY=A[2].split(',') if len(A)>2 else None; sin,cos,rad=math.sin,math.cos,math.radians; kit.clear(); SC=bpy.context.scene; col=SC.collection
def tex(m,path,alpha=False):
    n=m.node_tree.nodes.new('ShaderNodeTexImage'); n.image=bpy.data.images.load(TX+"/"+path,check_existing=True); n.extension='CLIP' if alpha else 'EXTEND'; return n
def mat(name): m=bpy.data.materials.new(name); m.use_nodes=True; return m,m.node_tree.nodes['Principled BSDF'],m.node_tree.links
def painted(path,glow=.0,rough=.55,metal=.25):
    m,b,l=mat(path); t=tex(m,path); l.new(t.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=rough; b.inputs['Metallic'].default_value=metal; l.new(t.outputs[0],b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value=glow; return m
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
def panel(shape,tx,p,seed,W=4.4,Hh=3.4):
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
            row.append((bm.verts.new((px,y,pz)),(px/5.1+.5,pz/4.1+.5)))
        g.append(row)
    for j in range(nv):
        for i in range(nu):
            q=[g[j][i],g[j][i+1],g[j+1][i+1],g[j+1][i]]; f=bm.faces.new([a[0] for a in q]); f.smooth=True
            for l,a in zip(f.loops,q): l[uv].uv=a[1]
    me=bpy.data.meshes.new(shape); bm.to_mesh(me); bm.free(); o=add(me,painted(tx,.30),p); s=o.modifiers.new('s','SOLIDIFY'); s.thickness=.05; s.offset=1; return o

w=bpy.data.worlds.new('w'); SC.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.30,.33,.42,1); w.node_tree.nodes['Background'].inputs[1].default_value=.5
def sun(rx,ry,rz,e,c): l=bpy.data.lights.new('s','SUN'); l.energy=e; l.color=c; l.angle=.05; o=bpy.data.objects.new('s',l); o.rotation_euler=(rad(rx),rad(ry),rad(rz)); col.objects.link(o)
sun(38,-28,0,3.2,(1,.9,.74)); sun(-70,30,0,2.2,(.5,.68,1)); sun(100,60,0,1.2,(1,.5,.2))
cd=bpy.data.cameras.new('c'); cd.type='ORTHO'; cam=bpy.data.objects.new('c',cd); col.objects.link(cam); cam.rotation_euler=(rad(90),0,0); SC.camera=cam
R=SC.render; R.engine='BLENDER_EEVEE'; SC.eevee.taa_render_samples=48; R.film_transparent=True; SC.view_settings.view_transform='Standard'; R.image_settings.color_mode='RGBA'
def shoot(name,x,z,w,h,ppu=200): R.resolution_x,R.resolution_y=round(w*ppu),round(h*ppu); cd.ortho_scale=max(w,h); cam.location=(x,-20,z); R.filepath=OUT+"/"+name+".png"; bpy.ops.render.render(write_still=True)
def on(n): return ONLY is None or n in ONLY
X0=0
def spot(): global_x[0]+=60; return global_x[0]
global_x=[0]
if on('panel'):
    for i,(sh,seed) in enumerate((('hood',1),('lid',4),('door',7),('lid',12),('hood',9),('door',15))):
        x=spot(); p=E('p',None,(x,0,0)); panel(sh,f'p{i}.png',p,seed); k=kit.Kit(); cx=1.35; [k.bolt((s*cx,-.12,1.28),(0,-1,0),.075,'raw') for s in (-1,1)]; [k.lathe([(0,.15),(.02,.14),(.025,0)],'dark',(s*cx,-.1,1.28),(0,-1,0),24) for s in (-1,1)]; put(k,p); shoot(f'menu_panel{i}',x,0,5.4,4.3)
if on('chain'): x=spot(); p=E('p',None,(x,0,0)); chain((0,0,-2.8),(0,0,2.8),p,.28,.045); shoot('menu_chain',x,0,.4,.56)
if on('hook'):
    x=spot(); p=E('p',None,(x,0,0)); k=kit.Kit(); k.lathe([(-.06,.16),(-.06,.235),(.06,.235),(.06,.16),(-.06,.16)],'steel',(0,0,0),(0,1,0),40,cap=False); k.lathe([(0,0),(0,.13),(.24,.17),(.3,.08),(.3,0)],'yellow',(0,0,.17),(0,0,1),32); put(k,p); shoot('menu_hook',x,.12,.64,.8)
if on('beam'):
    x=spot(); p=E('p',None,(x,0,0)); k=kit.Kit(); [k.box((0,0,z),(24,.9,.1),'rust') for z in (-.42,.42)]; [k.bolt((q,-.45,z),(0,-1,0),.05,'raw') for q in np.arange(-12.16,12.2,.64) for z in (-.42,.42)]; put(k,p)
    me=bpy.data.meshes.new('q'); me.from_pydata([(-5.6,0,-.38),(5.6,0,-.38),(5.6,0,.38),(-5.6,0,.38)],[],[(0,1,2,3)]); u=me.uv_layers.new(); [setattr(u.data[i],'uv',q) for i,q in enumerate([(0,0),(1,0),(1,1),(0,1)])]; add(me,painted('beam.png'),p,(0,-.28,0)); shoot('menu_beam',x,0,10.24,.96)
if on('cap'):
    for i in range(7):
        x=spot(); p=E('p',None,(x,0,0)); r=.56; k=kit.Kit(); n=21; prof=[(cos(t*math.tau/168)*r*(1+.05*cos(t*math.tau/168*n)),sin(t*math.tau/168)*r*(1+.05*cos(t*math.tau/168*n))) for t in range(168)]; k.plate(prof,.09,(0,.05,0),Matrix(((1,0,0),(0,0,-1),(0,1,0))),'raw',.025,3); k.lathe([(-.07,.05),(-.07,.09),(-.02,.09),(-.02,.05)],'steel',(0,0,.64),(0,1,0),20,cap=False); put(k,p)
        m=64; me=bpy.data.meshes.new('c'); vs=[(0,-.09,0)]+[(cos(q*math.tau/m)*r*.88,-.045,sin(q*math.tau/m)*r*.88) for q in range(m)]; me.from_pydata(vs,[],[(0,1+(q+1)%m,1+q) for q in range(m)]); u=me.uv_layers.new(); [setattr(u.data[l.index],'uv',(vs[l.vertex_index][0]/r/2+.5,vs[l.vertex_index][2]/r/2+.5)) for l in me.loops]; me.shade_smooth(); add(me,painted(f'c{i}.png'),p); shoot(f'menu_cap{i}',x,.06,1.32,1.44)
if on('bezel'):
    for n,m in (('menu_bezel','raw'),('menu_bezel2','rust')):
        x=spot(); p=E('p',None,(x,0,0)); r=.68; k=kit.Kit(); k.lathe([(.1,r*.99),(-.02,r*1.0),(-.08,r*1.05),(-.09,r*1.12),(-.02,r*1.19),(.1,r*1.18)],m,(0,0,0),(0,1,0),72,cap=False); [k.bolt((cos(a)*r*1.11,-.08,sin(a)*r*1.11),(0,-1,0),.032,'steel') for a in (.6,2.2,3.9,5.5)]; put(k,p); shoot(n,x,0,1.68,1.68)
