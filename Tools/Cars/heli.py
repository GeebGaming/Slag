"""Turns the store pack's helicopters into the game's own mesh files, with the same paint, chips and rust as the cars.
blender -b --factory-startup --python heli.py -- [folder with Heli_1..3.fbx] [output folder] [look]
The pack is Low Poly Helicopters Pack Free (Pavan Ganti, Unity Asset Store). Its files and the ones made here stay out of git."""
import sys, os, math, struct; H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H)
import bpy, bmesh, kit, numpy as np
from mathutils import Vector as V
A=sys.argv[sys.argv.index('--')+1:]; SRC,OUT=os.path.abspath(A[0]),os.path.abspath(A[1]); os.makedirs(OUT,exist_ok=True)
NAMES=['paint','paint2']+[n for n in kit.M if n not in('paint','paint2')]
# file, scale, where the middle of the game's helicopter sits on the model (x forward, z up), paint for the test picture
SET={'news':(3,1.08,(.15,0,1.42),(.16,.27,.42)), 'crane':(1,.30,(5.6,0,5.9),(.62,.25,.07)), 'attack':(2,.80,(.1,0,1.75),(.23,.25,.21))}

IMG=None
def finish(name, part, c, p):
    """palette colour and place (model metres) to one of the game's surfaces"""
    r,g,b=c; hi,lo=max(c),min(c); x,z=p.x,p.z
    if hi-lo>25:
        if b==hi: return 'paint'
        if r==hi and g<60 and name!='crane': return 'red'
        return ('steel' if z<2.2 and hi<140 else 'paint') if name=='crane' else 'yellow'
    if part!='Body': return 'white' if lo>180 else 'gun' if part=='hub' else 'dark'
    if lo>200: return 'white'
    if name=='crane': return 'glass' if 90<hi<110 and x>9.2 and z>4.9 else 'rubber' if hi in range(45,56) and z<2.2 else 'steel'
    if name=='news': return 'glass' if hi<50 and lo>30 and x>1.1 and z>1.05 else 'paint' if b-r>8 else 'steel' if z<.85 and hi<75 else 'gun'
    if hi<12 and x>1.8 and z>1.45 or 28<hi<35 and x>2.4 and z>1.8 and abs(p.y)<.85: return 'glass'
    if z<.5 and abs(p.y)<1.3: return 'rubber' if hi<40 else 'steel'
    if abs(p.y)>2 and z<1.2: return 'gun'
    if 1.2<abs(p.y): return 'steel'
    return 'paint'
def load(name):
    global IMG; n,S,at,paint=SET[name]; at=V(at); kit.clear(); bpy.ops.import_scene.fbx(filepath=f'{SRC}/Heli_{n}.fbx'); IMG=bpy.data.images.load(f'{SRC}/Textures/PaletteTextureDiffuse.png'); W,Hh=IMG.size; px=np.array(IMG.pixels[:]).reshape(Hh,W,4)
    k=kit.Kit(paint); k.open=True; k.org={}; to=lambda w:V((-w.y,w.x,w.z))
    for o in [o for o in bpy.context.scene.objects if o.type=='MESH']:
        part={'Body':'Body','Rotor_Back':'Tail','Rotor':'Rotor','Rotor_Twin_Lower':'Rotor','Rotor_Twin_Upper':'Rotor2'}[o.name]; k.at=part; M=o.matrix_world.copy(); org=(to(M.translation)-at)*S if part!='Body' else V((0,0,0)); k.org[part]=org
        b=bmesh.new(); b.from_mesh(o.data); uv=b.loops.layers.uv.active; mats=[]
        flip=M.to_3x3().determinant()<0
        for f in b.faces:
            u=sum((l[uv].uv for l in f.loops),V((0,0)))/len(f.loops); c=px[min(Hh-1,int(u.y%1*Hh)),min(W-1,int(u.x%1*W)),:3]*255; p=to(M@f.calc_center_median()); m=finish(name,part,[int(q) for q in c],p)
            if m not in mats: mats.append(m)
            f.material_index=mats.index(m)
        for v in b.verts: v.co=(to(M@v.co)-at)*S
        if flip: bmesh.ops.reverse_faces(b,faces=b.faces)
        bmesh.ops.remove_doubles(b,verts=b.verts,dist=.0002); b.normal_update()
        # loose pieces one by one, so each gets a tone of its own and only solid ones are bevelled
        b.faces.ensure_lookup_table(); seen=set(); groups=[]
        for f in b.faces:
            if f in seen: continue
            st=[f]; seen.add(f); g=[]
            while st:
                q=st.pop(); g.append(q)
                for e in q.edges:
                    for r in e.link_faces:
                        if r not in seen: seen.add(r); st.append(r)
            groups.append(g)
        for g in groups:
            vs={}; d=bmesh.new()
            for f in g:
                for v in f.verts:
                    if v not in vs: vs[v]=d.verts.new(v.co)
            for f in g:
                try: d.faces.new([vs[v] for v in f.verts]).material_index=f.material_index
                except ValueError: pass
            if all(len(e.link_faces)==2 for e in d.edges): bmesh.ops.recalc_face_normals(d,faces=d.faces)   # half of the mirrored parts come inside out
            d.normal_update(); size=max((max(v.co[i] for v in d.verts)-min(v.co[i] for v in d.verts)) for i in range(3))
            if kit.Q and size>.45 and not (name=='news' and part=='Tail'):
                bmesh.ops.dissolve_limit(d,angle_limit=math.radians(1.5),verts=d.verts,edges=d.edges,delimit={'MATERIAL'}); d.normal_update()
                e=[x for x in d.edges if len(x.link_faces)==2 and x.is_contiguous and x.calc_face_angle(0)>math.radians(24)]
                thin=min((max(v.co[i] for v in d.verts)-min(v.co[i] for v in d.verts)) for i in range(3)); w=min(.028 if part=='Body' else .008,thin*.22)
                if e and w>.002: bmesh.ops.bevel(d,geom=e,offset=w,segments=1,profile=.6,affect='EDGES',clamp_overlap=True,material=-1)
                bmesh.ops.triangulate(d,faces=[f for f in d.faces if len(f.verts)>4])
                if part=='Body':   # shade is worked out at the points, so big plain faces need some in the middle
                    for _ in range(4):
                        L=[x for x in d.edges if x.calc_length()>.42]
                        if not L: break
                        bmesh.ops.subdivide_edges(d,edges=L,cuts=1,use_grid_fill=True); bmesh.ops.triangulate(d,faces=[f for f in d.faces if len(f.verts)>4])
            k.bm(d,mats,30,False)
        b.free()
    k.at='Body'; return k
def gun(k, tip, top, x0):
    """six barrels under the chin, hung from a bracket"""
    x,y,z=tip; k.cyl((x0,y,z),(x-.75,y,z),.17,'gun',n=16); k.cyl((x0-.12,y,z),(x0+.02,y,z),.12,'steel',n=12)
    for i in range(6): a=i*math.tau/6; o=V((0,math.cos(a)*.085,math.sin(a)*.085)); k.cyl(V((x-.8,y,z))+o,V((x,y,z))+o,.027,'steel',n=8)
    for q in (x-.55,x-.1): k.cyl((q,y,z),(q+.06,y,z),.128,'dark',n=16)
    k.box((x0+.3,y,(z+top)/2),(.34,.16,max(.05,top-z)),'gun'); k.box((x0+.25,y+.2,z+.04),(.5,.2,.26),'rust'); k.tube([(x0+.4,y+.26,z+.12),(x0+.5,y+.3,z+.25),(x0+.35,y+.2,top)],.045,'brass',8)
def patches(k, L):
    """welded scrap plates with bolts at the corners"""
    for c,s,r,m in L:
        k.box(c,s,m,r,.008,1); c=V(c)
        for a in (-1,1):
            for b in (-1,1): k.bolt(c+r@V((a*(s[0]/2-.05),b*(s[1]/2-.05),s[2]/2)),r@V((0,0,1)),.02,'steel')
def news():
    k=load('news'); gun(k,(3.05,0,-1.02),-.82,1.3); return k
def crane():
    k=load('crane'); gun(k,(3.2,0,-1.42),-1.22,1.45); return k
def attack(): return load('attack')
if __name__=='__main__':
    for n,f in (('news',news),('crane',crane),('attack',attack)):
        body=b''; info=[]
        for q in (1,0):
            kit.Q=q; k=f(); order=[p for p in ('Body','Rotor','Rotor2','Tail') if k.parts.get(p)]; b,c=k.export(order,{p:tuple(k.org.get(p,(0,0,0))) for p in order},NAMES,20 if q else 12,.7); body+=struct.pack('<i',len(b))+b; info.append(c)
            if q:
                print('MADE',n,'parts at',{p:[round(x,2) for x in k.org[p]] for p in order}); C=np.concatenate([c for c,*_ in k.parts['Body']]); print('MADE',n,'body from',C.min(0).round(2),'to',C.max(0).round(2))
                if n=='attack': P=[c for c,t,_,m in k.parts['Body'] if m[0]=='gun' and c[:,2].max()<-.4 and abs(c[:,1]).min()>1]; print('MADE pods',[(c.min(0).round(2).tolist(),c.max(0).round(2).tolist()) for c in P][:8])
        open(f'{OUT}/{n}.bytes','wb').write(b'SLC1'+struct.pack('<i',len(NAMES))+b''.join(struct.pack('<i',len(x))+x.encode() for x in NAMES)+body); print('MADE',n,info[0],'LIGHT',info[1],round(len(body)/1e6,2),'MB',flush=True)
        if 'look' in A: kit.Q=1; k=f(); k.show(off=(0,0,2.2)); kit.stage([(9,-8,3.6),(-9,8,5)],[(-1,0,2)]*2,f'{OUT}/../{n}_%d.png',42,(960,540),24)
