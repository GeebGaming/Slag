"""Torn signs, scrap corners, bezels and buttons of the fight display and main menu, in the same metal as the hanging parts.
blender -b --factory-startup --python scrap.py -- <texture folder made by scrap_tex.py> <Resources/Tex> [names]     Everything is drawn at 95.6 picture units a metre, like Tools/Menu/parts/scenery.py."""
import sys,os,math; H=os.path.dirname(os.path.abspath(__file__)); D=sys.argv[sys.argv.index('--')+1:]; WANT=D[2].split(',') if len(D)>2 else None; sys.argv=sys.argv[:sys.argv.index('--')]+['--',D[0],D[1],'none']; sys.path.insert(0,os.path.join(H,'../Menu/parts'))
from scenery import *
import random; tau=math.tau; FR=Matrix(((1,0,0),(0,0,-1),(0,1,0)))
def want(n): return WANT is None or n in WANT
def torn(edge,tx,p,seed,W,Hh,dent=1.,flat=False,glow=.30):
    """a torn sheet of car body. edge(angle) gives how far out it reaches, 1 = the edge of a W x Hh box; painted with tx over that box"""
    nr,na=46,300; bm=bmesh.new(); uv=bm.loops.layers.uv.new(); g=[]
    for j in range(nr+1):
        row=[]; k=j/nr
        for i in range(na):
            a=i*tau/na; x,z=edge(a); rough=1+(noise1(a*5.5,seed)*.022+noise1(a*17,seed+3)*.012)*k**4; X,Z=x*k*rough*W/2,z*k*rough*Hh/2; rim=max(0,(k-.80)/.20)**2; y=dent*(.045*noise1(X*1.1+Z*.7,seed+2)+.028*noise1(Z*1.9-X*.6,seed+5)-.10*rim*(.55+.45*noise1(a*3,seed+7))+.07*rim*noise1(a*9,seed+9)); row.append((bm.verts.new((X,y,Z)),(X/(W*1.06)+.5,Z/(Hh*1.06)+.5)))
        g.append(row)
    for j in range(nr):
        for i in range(na):
            q=[g[j][i],g[j][(i+1)%na],g[j+1][(i+1)%na],g[j+1][i]]
            try: f=bm.faces.new([a[0] for a in (q if j else q[1:])])
            except ValueError: continue
            f.smooth=True
            for l,a in zip(f.loops,q if j else q[1:]): l[uv].uv=a[1]
    bmesh.ops.remove_doubles(bm,verts=[r[0] for r in g[0]],dist=1e-4); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); me=bpy.data.meshes.new('torn'); bm.to_mesh(me); bm.free(); me.shade_smooth(); o=add(me,painted(tx,glow),p); s=o.modifiers.new('s','SOLIDIFY'); s.thickness=.05; s.offset=0; return o
def slab(k,seed,skew=.05,bites=()):
    """a rounded box that nobody cut straight"""
    g=random.Random(seed); c=[g.uniform(-skew,skew) for _ in range(4)]
    def e(a):
        x,z=cos(a),sin(a); m=(abs(x)**k+abs(z)**k)**(-1/k); x*=m; z*=m; z*=1+c[0]*x+c[1]*(x*x-.4); x*=1+c[2]*z+c[3]*.6*(z*z-.4); q=1
        for b,w,d in bites: t=((a-b+math.pi)%tau-math.pi)/w; q-=d*max(0,1-t*t)
        return x*q,z*q
    return e
def holes(p,at,y=-.10):
    k=kit.Kit()
    for x,z in at: k.bolt((x,y-.02,z),(0,-1,0),.06,'raw'); k.lathe([(0,.115),(.02,.11),(.025,0)],'dark',(x,y,z),(0,-1,0),24)
    put(k,p)
def rot_y(a): return Matrix.Rotation(rad(a),3,"Y")
def P(): x=spot(); return x,E('p',None,(x,0,0))
if want('hud_sign'): x,p=P(); torn(slab(5,3,.05,((5.6,.10,.07),(2.7,.10,.05))),'sign.png',p,3,4.45,1.62); holes(p,((-1.75,.52),(1.75,.50))); shoot('hud_sign',x,0,4.8,2.0)
if want('hud_tag'): x,p=P(); torn(slab(4.4,8,.06,((3.4,.14,.05),(5.3,.10,.06))),'tag.png',p,8,3.35,1.52); holes(p,((-1.38,-.52),(1.40,.50))); shoot('hud_tag',x,0,3.7,1.9)
if want('hud_boss'): x,p=P(); torn(slab(9,5,.03,((.12,.05,.02),(3.0,.05,.02))),'boss.png',p,5,9.5,1.12); holes(p,((-4.35,.32),(4.35,.32),(-4.35,-.30),(4.35,-.30))); shoot('hud_boss',x,0,10,1.45)
for i in range(4):
    if want('menu_tag%d'%i): x,p=P(); torn(slab(4.6+i*.3,41+i*5,.06,((3.4+i*.5,.12,.05),(5.3-i*.4,.10,.06),(1.2+i*.3,.08,.04))),'tag%d.png'%i,p,41+i*5,3.35,1.52); holes(p,((-1.15,.56),(1.15,.56))); shoot('menu_tag%d'%i,x,0,3.7,1.9)
for i,n in enumerate(('strip0','strip1','strip2','stripgo')):
    if want('menu_'+n): x,p=P(); torn(slab(7,20+i*3,.05,((.35+i*.2,.10,.04),(3.4-i*.2,.10,.04))),n+'.png',p,20+i*7,4.5,.92,.8); holes(p,((-2.05,0),(2.05,0)),-.08); shoot('menu_'+n,x,0,4.8,1.2)
# scrap round the dials: reaches past the corner of the screen, and is ragged on the side that faces the fight. sx, sz: which way the corner lies
for n,sx,sz,sd,tx in(('hud_scrap_bl',-1,-1,4,0),('hud_scrap_br',1,-1,9,2),('hud_scrap_tr',1,1,15,1)):
    if not want(n): continue
    x,p=P(); g=random.Random(sd); lob=[(g.uniform(.03,.10),i+2,g.uniform(0,tau)) for i in range(5)]
    def edge(a):
        c,s=cos(a),sin(a); t=max(0,c*sx,s*sz); r=.80+sum(q*sin(m*a+f) for q,m,f in lob)*.55; r+=(2.0-r)*max(0,min(1,(t-.80)/.2))**.8; m=1.02/max(abs(c),abs(s)); r=min(r,m); return c*r,s*r
    torn(edge,f'fender{tx}.png',p,sd,4.5,4.5,1.2,glow=.12); k=kit.Kit(); q=[(cos(a)*1.72,sin(a)*1.72) for a in(.35,1.35,2.5,3.6,4.6,5.6)]; [k.bolt((a,-.14,b),(0,-1,0),.055,'raw') for a,b in q if a*sx<1.2 or b*sz<1.2]; put(k,p); shoot(n,x,0,4.5,4.5)
if want('hud_rail'):
    x,p=P(); k=kit.Kit(); [k.box((0,0,z),(24,.6,.09),'rust') for z in(-.27,.27)]; [k.bolt((q,-.3,z),(0,-1,0),.036,'raw') for q in np.arange(-12.16,12.2,.64) for z in(-.27,.27)]; put(k,p); me=bpy.data.meshes.new('q'); me.from_pydata([(-5.6,0,-.24),(5.6,0,-.24),(5.6,0,.24),(-5.6,0,.24)],[],[(0,1,2,3)]); u=me.uv_layers.new(); [setattr(u.data[i],'uv',q) for i,q in enumerate([(0,0),(1,0),(1,1),(0,1)])]; add(me,painted('rail.png',.12),p,(0,-.18,0)); shoot('hud_rail',x,0,10.24,.64)
if want('hud_bezel'):
    x,p=P(); r=1.36; k=kit.Kit(); k.lathe([(.2,r*.985),(-.03,r*.995),(-.13,r*1.03),(-.17,r*1.075),(-.13,r*1.125),(-.02,r*1.155),(.2,r*1.15)],'raw',(0,0,0),(0,1,0),120,cap=False); k.lathe([(-.05,r*1.13),(-.09,r*1.15),(-.07,r*1.185),(.1,r*1.185)],'rust',(0,0,0),(0,1,0),120,cap=False)
    [k.bolt((cos(a)*r*1.08,-.17,sin(a)*r*1.08),(0,-1,0),.045,'steel') for a in(.45,1.5,2.75,3.7,5.65)]; a=4.72; k.lathe([(0,.05),(.01,.045),(.012,0)],'void' if 'void' in kit.M else 'black',(cos(a)*r*1.08,-.165,sin(a)*r*1.08),(0,-1,0),16)
    for a in(2.2,5.2): R=Matrix.Rotation(-a,3,'Y'); k.box((cos(a)*r*1.09,-.12,sin(a)*r*1.09),(.36,.20,.20),'rust',R,.03); [k.bolt((cos(a+q)*r*1.09,-.22,sin(a+q)*r*1.09),(0,-1,0),.03,'raw') for q in(-.045,.045)]
    k.weld([V((cos(q)*r*1.03,-.14,sin(q)*r*1.03)) for q in np.linspace(.75,1.25,9)],.022); put(k,p); shoot('hud_bezel',x,0,3.36,3.36)
if want('hud_mirror'):
    x,p=P(); k=kit.Kit(); W,Hh,c=2.86,.99,.42; pts=[]
    for cx,cz,a0 in((W-c,Hh-c,0),(-W+c,Hh-c,90),(-W+c,-Hh+c,180),(W-c,-Hh+c,270)): pts+=[(cx+cos(rad(a0+t))*c,0,cz+sin(rad(a0+t))*c) for t in range(0,91,10)]
    # P goes anticlockwise as seen from the front, so side = outward
    k.sweep([(-.10,.10),(-.09,-.08),(0,-.14),(.09,-.10),(.13,.02),(.12,.12)],[V(q) for q in pts],V((0,1,0)),'raw',True,0,40); k.box((0,.02,Hh+.12),(.9,.16,.16),'rust',bevel=.03); [k.bolt((a,-.09,Hh+.12),(0,-1,0),.04,'steel') for a in(-.32,.32)]; k.box((-W+.2,-.12,-Hh+.16),(.42,.10,.22),'rust',rot_y(38),.03); k.weld([V((1.0,-.15,-Hh-.02)),V((1.7,-.15,-Hh+.02)),V((2.1,-.14,-Hh-.01))],.025); put(k,p); shoot('hud_mirror',x,0,6.2,2.5)
if want('hud_clamp'):
    x,p=P(); k=kit.Kit(); k.box((0,.30,0),(.62,.10,2.5),'rust',bevel=.03)
    for z,s in((1.02,1),(-1.02,-1)): k.lathe([(-.16*s,.0),(-.16*s,.46),(-.12*s,.50),(.02*s,.50),(.06*s,.46),(.12*s,.44),(.20*s,.30),(.22*s,0)],'raw',(0,0,z),(0,0,1),48,cap=False); k.lathe([(-.05,.505),(-.05,.54),(.05,.54),(.05,.505)],'rust',(0,0,z-.04*s),(0,0,1),48,cap=False); k.bolt((.0,-.52,z-.04*s),(0,-1,0),.05,'steel')
    k.tube([(0,0,1.2),(.02,0,1.42),(.34,0,1.45),(.42,.1,1.1)],.07,'black',12,8); put(k,p); shoot('hud_clamp',x,.1,1.3,2.9)
if want('menu_capw'):
    x,p=P(); r=.56; k=kit.Kit(); n=21; prof=[(cos(t*tau/168)*r*(1+.05*cos(t*tau/168*n)),sin(t*tau/168)*r*(1+.05*cos(t*tau/168*n))) for t in range(168)]; k.plate(prof,.09,(0,.05,0),FR,'raw',.025,3); put(k,p); shoot('menu_capring',x,0,1.32,1.32)
    x,p=P(); m=64; me=bpy.data.meshes.new('c'); vs=[(0,-.09,0)]+[(cos(q*tau/m)*r*.90,-.045,sin(q*tau/m)*r*.90) for q in range(m)]; me.from_pydata(vs,[],[(0,1+(q+1)%m,1+q) for q in range(m)]); u=me.uv_layers.new(); [setattr(u.data[l.index],'uv',(vs[l.vertex_index][0]/r/2+.5,vs[l.vertex_index][2]/r/2+.5)) for l in me.loops]; me.shade_smooth(); add(me,painted('capw.png',.45),p); shoot('menu_capw',x,0,1.32,1.32)
