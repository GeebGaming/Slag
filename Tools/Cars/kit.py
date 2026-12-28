"""Hard-surface kit for the Slag Bowl cars. x forward, y to the side, z up, metres."""
Q=1  # 1: the car you drive and look at; 0: the light copy for traffic (fewer sides, no bolts)
import bpy, bmesh, math, struct, numpy as np
from mathutils import Vector as V, Matrix, Quaternion
from mathutils.bvhtree import BVHTree
tau = math.tau
# colour (sRGB), shine, metal, glow, paint mask
M = {
 'paint': None, 'paint2': None,
 'steel': ((.42,.43,.45),.62,.9,0,0), 'dark': ((.13,.135,.145),.5,.75,0,0), 'gun': ((.2,.21,.23),.62,.9,0,0), 'chrome': ((.78,.79,.81),.9,1,0,0), 'raw': ((.5,.48,.45),.45,.85,0,0),
 'rust': ((.36,.19,.11),.2,.2,0,0), 'black': ((.035,.036,.04),.35,0,0,0), 'rubber': ((.055,.055,.057),.22,0,0,0), 'trim': ((.06,.062,.068),.5,.1,0,0), 'glass': ((.03,.045,.055),.95,.1,0,0),
 'copper': ((.72,.41,.24),.7,.95,0,0), 'brass': ((.72,.56,.28),.7,.95,0,0), 'head': ((1,.93,.76),.9,0,.85,0), 'tail': ((1,.1,.05),.8,0,.55,0), 'amber': ((1,.5,.08),.8,0,.45,0), 'white': ((.82,.81,.77),.6,0,0,0),
 'heal': ((.1,1,.3),.5,0,.8,0), 'nitro': ((.06,.25,.8),.8,.2,0,0),
 'flame': ((.93,.34,.04),.6,0,0,0), 'yellow': ((.86,.58,.07),.55,0,0,0), 'red': ((.62,.07,.05),.6,0,0,0), 'canvas': ((.32,.29,.2),.08,0,0,0), 'wood': ((.35,.23,.14),.2,0,0,0), 'hot': ((1,.42,.08),.3,0,.9,0), 'cyan': ((.2,.85,1),.6,0,.9,0), 'violet': ((.62,.25,1),.6,0,.9,0), 'void': ((.004,.004,.006),.96,0,0,0),
 'concrete': ((.56,.545,.52),.12,0,0,0), 'bark': ((.27,.2,.145),.08,0,0,0), 'clay': ((.55,.32,.2),.16,0,0,0), 'plank': ((.52,.37,.22),.12,0,0,0), 'vinyl': ((.86,.85,.8),.3,0,0,0), 'plain': ((.35,.45,.2),.1,0,0,0),
}
def r_(r): return r(.5) if callable(r) else r
def rot(rx=0, ry=0, rz=0): return Matrix.Rotation(math.radians(rz),3,'Z') @ Matrix.Rotation(math.radians(ry),3,'Y') @ Matrix.Rotation(math.radians(rx),3,'X')
def frame(d, up=(0,0,1)):
    d = V(d).normalized(); u = V(up); 
    if abs(d.dot(u)) > .98: u = V((1,0,0))
    s = u.cross(d).normalized(); return Matrix((s, d.cross(s), d)).transposed()   # columns: side, up, along
def sides(r): return max(6 if Q else 5, int((8+r*70 if r<.2 else 22+(r-.2)*20)*(1 if Q else .6)))
def smooth_path(P, n=6):
    P = [V(p) for p in P]
    if len(P) < 3: return P
    Q = [P[0]*2-P[1]]+P+[P[-1]*2-P[-2]]; out = []
    for i in range(1, len(Q)-2):
        a,b,c,d = Q[i-1:i+3]
        for k in range(n): t=k/n; out.append(.5*((2*b)+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3))
    return out+[P[-1]]
def interp(keys, x):
    """smooth, never overshoots"""
    from bisect import bisect
    X=[k[0] for k in keys]; Y=[k[1] for k in keys]; n=len(X)
    if x<=X[0]: return Y[0]
    if x>=X[-1]: return Y[-1]
    d=[(Y[i+1]-Y[i])/(X[i+1]-X[i]) for i in range(n-1)]; m=[d[0]]+[0 if d[i-1]*d[i]<=0 else 2*d[i-1]*d[i]/(d[i-1]+d[i]) for i in range(1,n-1)]+[d[-1]]
    i=bisect(X,x)-1; h=X[i+1]-X[i]; t=(x-X[i])/h
    return (1+2*t)*(1-t)**2*Y[i]+t*(1-t)**2*h*m[i]+t*t*(3-2*t)*Y[i+1]+t*t*(t-1)*h*m[i+1]

class Kit:
    def __init__(s, paint=(.6,.1,.08), paint2=None, shine=.78):
        s.parts = {}; s.at = 'Body'; s.keep = set(); s.move = set(); s.cab = None; s.open = False; s.mats = dict(M); s.mats['paint'] = (paint, shine, .15, 0, 1); s.mats['paint2'] = (paint2 or (.8,.79,.74), .6, 0, 0, 0)
    def mesh(s, me, mat, ang=35):
        mats = [mat] if isinstance(mat, str) else mat; me.set_sharp_from_angle(angle=math.radians(ang)); me.calc_loop_triangles(); nv=len(me.vertices); co=np.empty(nv*3); me.vertices.foreach_get('co',co); co=co.reshape(-1,3)
        nt=len(me.loop_triangles); vi=np.empty(nt*3,int); me.loop_triangles.foreach_get('vertices',vi); li=np.empty(nt*3,int); me.loop_triangles.foreach_get('loops',li); mi=np.empty(nt,int); me.loop_triangles.foreach_get('material_index',mi)
        cn=np.empty(len(me.loops)*3); me.corner_normals.foreach_get('vector',cn); cn=cn.reshape(-1,3)
        s.parts.setdefault(s.at,[]).append((co, vi.reshape(-1,3), cn[li].reshape(-1,3,3), [mats[min(i,len(mats)-1)] for i in mi])); bpy.data.meshes.remove(me)
    def bm(s, b, mat, ang=35, fix=True):
        if fix: bmesh.ops.recalc_face_normals(b, faces=b.faces)
        me=bpy.data.meshes.new('t'); b.to_mesh(me); b.free(); s.mesh(me, mat, ang)
    def raw(s, v, f, mat, ang=35, bevel=0, seg=2, fix=True, bang=30):
        b=bmesh.new(); vs=[b.verts.new(p) for p in v]
        for q in f:
            try: b.faces.new([vs[i] for i in q])
            except ValueError: pass
        if bevel and (Q or bevel>.012):
            seg=min(seg,1 if bevel<.02 or not Q else 2); b.normal_update(); bmesh.ops.recalc_face_normals(b, faces=b.faces); e=[x for x in b.edges if len(x.link_faces)==2 and x.calc_face_angle(0)>math.radians(bang)]
            bmesh.ops.bevel(b, geom=e, offset=bevel, segments=seg, profile=.6, affect='EDGES', clamp_overlap=True)
        s.bm(b, mat, ang, fix)
    # ---- shapes
    def box(s, c, size, mat, r=None, bevel=.012, seg=2, taper=(1,1), shear=0):
        x,y,z=[q/2 for q in size]; r=r or Matrix.Identity(3); v=[]
        for k in (-1,1):
            tx,ty = taper if k>0 else (1,1)
            for a,b in ((-1,-1),(1,-1),(1,1),(-1,1)): v.append(r@V((a*x*tx+(shear if k>0 else 0), b*y*ty, k*z))+V(c))
        s.raw(v,[(0,1,2,3),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],mat,40,min(bevel,min(size)*.45),seg)
    def lathe(s, prof, mat, o=(0,0,0), d=(1,0,0), n=32, ang=32, cap=True, mats=None, arc=None):
        """prof: (along, radius) pairs"""
        F=frame(d); o=V(o); b=bmesh.new(); rings=[]; big=max(r for _,r in prof); n=min(n,sides(big))
        for a,r in prof: rings.append([b.verts.new(o+F@V((math.cos(i*tau/n)*r, math.sin(i*tau/n)*r, a))) for i in range(n)] if r>1e-5 else [b.verts.new(o+F@V((0,0,a)))])
        for k in range(len(rings)-1):
            p,q=rings[k],rings[k+1]; mi=mats[k] if mats else 0
            for i in range(n):
                j=(i+1)%n
                f = (p[i],p[j],q[j],q[i]) if len(p)>1 and len(q)>1 else (p[0],q[j],q[i]) if len(q)>1 else (p[i],p[j],q[0]) if len(p)>1 else None
                if f: b.faces.new(f).material_index=mi
        if cap:
            for q in (rings[0],rings[-1]):
                if len(q)>1: b.faces.new(q)
        s.bm(b, mat, ang)
    def cyl(s, a, b, r, mat, r2=None, n=24, bevel=.006):
        a,b=V(a),V(b); L=(b-a).length; r2=r if r2 is None else r2; e=min(bevel,L*.4,r*.4,r2*.4); s.lathe([(0,r-e),(e*.3,r-e*.3),(e,r),(L-e,r2),(L-e*.3,r2-e*.3),(L,r2-e)],mat,a,b-a,n)
    def tube(s, P, r, mat, n=12, k=6, smooth=True, cap=True):
        n=min(n,(5 if r_(r)<.018 else 6 if r_(r)<.03 else 8 if r_(r)<.06 else 12) if Q else (4 if r_(r)<.03 else 6)); k=max(2,min(k,4 if Q else 2))
        P=smooth_path(P,k) if smooth else [V(p) for p in P]; b=bmesh.new(); rings=[]; F=None
        for i,p in enumerate(P):
            d=(P[min(i+1,len(P)-1)]-P[max(i-1,0)]).normalized()
            if F is None: F=frame(d)
            else: F=F.col[2].rotation_difference(d).to_matrix()@F
            R=r(i/(len(P)-1)) if callable(r) else r; rings.append([b.verts.new(p+F@V((math.cos(j*tau/n)*R,math.sin(j*tau/n)*R,0))) for j in range(n)])
        for p,q in zip(rings,rings[1:]):
            for i in range(n): b.faces.new((p[i],p[(i+1)%n],q[(i+1)%n],q[i]))
        if cap: b.faces.new(rings[0]); b.faces.new(rings[-1])
        s.bm(b,mat,40)
    def sweep(s, prof, P, up, mat, closed=False, bevel=0, ang=35):
        if len(P)==2 and not closed and (V(P[1])-V(P[0])).length>.6:   # shading is worked out at the points, so a long straight piece needs some away from its ends
            a_,b_=V(P[0]),V(P[1]); L_=(b_-a_).length; P=[a_.lerp(b_,t) for t in ([0,.05/L_,.2/L_,.5,1-.2/L_,1-.05/L_,1] if Q else [0,.12/L_,.5,1-.12/L_,1])]
        """prof: closed polygon of (side, up) offsets carried along P; up: one vector or one for each point"""
        P=[V(p) for p in P]; v=[]; n=len(prof); m=len(P)
        for i,p in enumerate(P):
            d=(P[(i+1)%m if closed else min(i+1,m-1)]-P[(i-1)%m if closed else max(i-1,0)]).normalized(); u=V(up[i] if isinstance(up,list) else up); u=(u-d*u.dot(d)).normalized(); w=d.cross(u); v+=[p+w*a+u*b for a,b in prof]
        f=[(i*n+j,i*n+(j+1)%n,((i+1)%m)*n+(j+1)%n,((i+1)%m)*n+j) for i in range(m if closed else m-1) for j in range(n)]
        if not closed: f+=[tuple(range(n)),tuple((m-1)*n+j for j in range(n))]
        s.raw(v,f,mat,ang,bevel)
    def plate(s, poly, th, o, r, mat, bevel=.006, seg=2, ang=35):
        """flat polygon in (a,b), thickness along the third axis of r"""
        r=r if isinstance(r,Matrix) else frame(r); o=V(o); n=len(poly); v=[o+r@V((a,b,h)) for h in (0,th) for a,b in poly]
        s.raw(v,[tuple(range(n)),tuple(range(n,2*n))]+[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)],mat,ang,bevel,seg)
    def bolt(s, p, d, r=.014, mat='steel', h=.6):
        if not Q: return
        F=frame(d); p=V(p); v=[]; prof=[(-.004,1.2),(r*h*1.1,1.1),(r*h*1.5,.75)]
        for a,q in prof: v+=[p+F@V((math.cos(i*tau/6)*q*r,math.sin(i*tau/6)*q*r,a)) for i in range(6)]
        s.raw(v,[(k*6+i,k*6+(i+1)%6,k*6+6+(i+1)%6,k*6+6+i) for k in range(2) for i in range(6)]+[tuple(range(12,18))],mat,25)
    def rivet(s, p, d, r=.01, mat='steel'): Q and s.lathe([(-.002,r),(r*.6,r*.65),(r*.75,0)],mat,p,d,6,60,cap=False)
    def row(s, a, b, n, d, r=.012, mat='steel', f=None):
        a,b=V(a),V(b)
        for i in range(n): (f or s.bolt)(a.lerp(b,i/max(1,n-1)),d,r,mat)
    def weld(s, P, r=.008, mat='raw'):
        if not Q: return
        P=[V(p) for p in P]; L=sum((b-a).length for a,b in zip(P,P[1:])); n=max(4,int(L/(r*3))); W=[]
        for i in range(n+1):
            t=L*i/n
            for a,b in zip(P,P[1:]):
                l=(b-a).length
                if t<=l+1e-6: W.append(a.lerp(b,min(1,t/l) if l else 0)); break
                t-=l
        s.tube(W,lambda t:r*(.8+.35*abs(math.sin(t*n*1.6))),mat,6,1,False)
    def spring(s, a, b, R, r, turns, mat, n=8):
        a,b=V(a),V(b); F=frame(b-a); L=(b-a).length; q=9 if Q else 5; turns=turns if Q else turns*.7; k=int(turns*q); s.tube([a+F@V((math.cos(i/q*tau)*R,math.sin(i/q*tau)*R,L*i/k)) for i in range(k+1)],r,mat,5 if Q else 3,1,False)
    def shock(s, a, b, r=.045, mat='red'):
        a,b=V(a),V(b); s.cyl(a,a.lerp(b,.55),r*.55,'dark',n=16); s.cyl(a.lerp(b,.5),b,r*.32,'chrome',n=16); s.spring(a.lerp(b,.12),a.lerp(b,.92),r,r*.2,6,mat)
    def lamp(s, c, d, r, mat='head', ring='dark', deep=.05):
        d=V(d).normalized(); s.lathe([(-deep,r*.8),(-deep,r*1.12),(.012,r*1.16),(.02,r*1.1),(.012,r),(-.004,r*.98)],ring,c,d,32,30,cap=False); s.lathe([(-.004,r),(.004,r*.85),(.012,r*.5),(.015,0)],mat,c,d,32,60,cap=False); s.lathe([(-deep,r*.8),(-deep-.01,0)],ring,c,d,24,cap=False)
    # ---- finish
    def bake(s, name, rays=20, solo=False):
        """join a part, then work out exposed edges and sheltered corners"""
        L=s.parts[name]; co=[];tri=[];nor=[];mat=[];o=0
        for c,t,n,m in L: co.append(c); tri.append(t+o); nor.append(n); mat+=m; o+=len(c)
        return np.concatenate(co),np.concatenate(tri),np.concatenate(nor),mat
    def stays(s, i):
        """does this piece stay on the car when a hood, trunk or fender is torn off?"""
        if i in s.keep: return True
        if i in s.move: return False
        c=s.parts['Body'][i][0]; lo,hi=c.min(0),c.max(0); m=(lo+hi)/2
        return s.open or bool(s.cab and s.cab[0]-.05<m[0]<s.cab[1]+.05 and lo[2]>s.cab[2]-.03)
    def export(s, order, origin, names, rays=20, reach=.5, floor=False):
        """order: part names; parts are modelled in place and written about their own zero.
        Every point carries: how open it is to the sky, how exposed its edge is, and a tone of its own piece, so the game can wear the paint."""
        J={}; allv=[];allt=[];o=0
        for k in order:
            c,t,n,m=s.bake(k); J[k]=(c,t,n,m)
            if k.startswith('Rim'): continue
            allv.append(c); allt.append(t+o); o+=len(c)
        if floor: allv.append(np.array([(-40,-40,-.02),(40,-40,-.02),(40,40,-.02),(-40,40,-.02)],float)); allt.append(np.array([(0,1,2),(0,2,3)])+o)
        tree=BVHTree.FromPolygons(np.concatenate(allv).tolist(),np.concatenate(allt).tolist(),all_triangles=True,epsilon=0); rng=np.random.default_rng(4); out=bytearray(struct.pack('<i',len(order))); total={}
        dirs=rng.normal(size=(rays,3)); dirs/=np.linalg.norm(dirs,axis=1)[:,None]
        for k in order:
            c,t,n,m=J[k]; tr=tree if not k.startswith('Rim') else BVHTree.FromPolygons(c.tolist(),t.tolist(),all_triangles=True,epsilon=0)
            piece=np.concatenate([np.full(len(q[1]),i) for i,q in enumerate(s.parts[k])]); tone=rng.random(piece.max()+1)
            nv=len(c); vn=np.zeros((nv,3)); np.add.at(vn,t.ravel(),n.reshape(-1,3)); vn/=np.maximum(np.linalg.norm(vn,axis=1),1e-9)[:,None]
            e=np.concatenate([t[:,[0,1]],t[:,[1,2]],t[:,[2,0]]]); d=c[e[:,0]]-c[e[:,1]]; l=np.maximum(np.linalg.norm(d,axis=1),1e-6); cu=np.zeros(nv); w=np.zeros(nv); W=1/np.maximum(l,.004)
            np.add.at(cu,e[:,0],(vn[e[:,0]]*d).sum(1)/l*W); np.add.at(w,e[:,0],W); np.add.at(cu,e[:,1],-(vn[e[:,1]]*d).sum(1)/l*W); np.add.at(w,e[:,1],W); edge=np.clip((cu/np.maximum(w,1e-9)-.04)*3,0,1)
            # only narrow faces are edges; the wide face next to one stays clean
            A,B,C=c[t[:,0]],c[t[:,1]],c[t[:,2]]; area=np.linalg.norm(np.cross(B-A,C-A),axis=1); long=np.maximum.reduce([np.linalg.norm(B-A,axis=1),np.linalg.norm(C-B,axis=1),np.linalg.norm(A-C,axis=1)]); thin=np.clip(1.6-area/np.maximum(long,1e-6)/.035,.12,1)
            ce=edge[t]*thin[:,None]
            q=np.round(c/.025).astype(int); _,first,inv=np.unique(np.concatenate([q,np.round(vn*1.5).astype(int)],1),axis=0,return_index=True,return_inverse=True); inv=inv.ravel(); ao=np.empty(len(first))
            for a,i in enumerate(first):
                N=vn[i]; P=V(c[i]+N*.006); hit=0.; g=dirs+N*1.02
                for r in g:
                    h=tr.ray_cast(P,V(r),reach)
                    if h[0] is not None: hit+=1-h[3]/reach
                ao[a]=1-hit/rays
            ao=ao[inv]; org=np.array(origin.get(k,(0,0,0))); idx=t.ravel(); P=c[idx]-org; N=n.reshape(-1,3); mi=np.array([names.index(x) for x in m]).repeat(3)
            if k=='Body': f_=np.array([s.stays(i) for i in range(len(s.parts[k]))]); mi=mi+128*f_[piece].repeat(3)
            row=np.column_stack([-P[:,1],P[:,2],P[:,0],np.round(np.column_stack([-N[:,1],N[:,2],N[:,0]])*126),mi,np.round(ao[idx]*255),np.round(ce.ravel()*15)*17,np.round(tone[piece].repeat(3)*255)]); key=np.round(row*np.array([4096]*3+[1]*7)).astype(np.int64); _,f,inv=np.unique(key,axis=0,return_index=True,return_inverse=True); inv=inv.ravel().reshape(-1,3)[:,[0,2,1]]
            nm=k.encode(); R=row[f]; out+=struct.pack('<i',len(nm))+nm+struct.pack('<3f',-org[1],org[2],org[0])+struct.pack('<ii',len(f),inv.size)+R[:,:3].astype('<f4').tobytes()+R[:,3:6].astype('i1').tobytes()+R[:,6:].astype('u1').tobytes()+inv.astype('<u2' if len(f)<65536 else '<i4').tobytes(); total[k]=(len(inv),len(f))
        return bytes(out),total
    def show(s, off=(0,0,0)):
        """put everything in the scene for a test picture"""
        for k in s.parts:
            c,t,n,m=s.bake(k); me=bpy.data.meshes.new(k); me.from_pydata((c+np.array(off)).tolist(),[],t.tolist()); names=sorted(set(m)); me.polygons.foreach_set('material_index',[names.index(x) for x in m])
            for x in names: me.materials.append(shader(x,s.mats[x]))
            me.polygons.foreach_set('use_smooth',[True]*len(t)); me.normals_split_custom_set(n.reshape(-1,3).tolist()); bpy.context.collection.objects.link(bpy.data.objects.new(k,me))

def shader(name, q):
    key=name+str(q); m=bpy.data.materials.get(key[:60])
    if m: return m
    m=bpy.data.materials.new(key[:60]); m.use_nodes=True; b=m.node_tree.nodes['Principled BSDF']; c=[x**2.2 for x in q[0]]+[1]; b.inputs['Base Color'].default_value=c; b.inputs['Roughness'].default_value=1-q[1]*.92; b.inputs['Metallic'].default_value=q[2]; b.inputs['Coat Weight'].default_value=q[4]; b.inputs['Coat Roughness'].default_value=.05
    if q[3]: b.inputs['Emission Color'].default_value=c; b.inputs['Emission Strength'].default_value=q[3]*6
    return m
def stage(cam, look, path, lens=45, res=(1280,720), samples=40):
    S=bpy.context.scene; me=bpy.data.meshes.new('g'); me.from_pydata([(-60,-60,0),(60,-60,0),(60,60,0),(-60,60,0)],[],[(0,1,2,3)]); me.materials.append(shader('floor',((.45,.44,.42),.15,0,0,0))); bpy.context.collection.objects.link(bpy.data.objects.new('g',me))
    w=bpy.data.worlds.new('w'); S.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.42,.55,.75,1); w.node_tree.nodes['Background'].inputs[1].default_value=.9
    l=bpy.data.lights.new('s','SUN'); l.energy=4.5; l.angle=.02; o=bpy.data.objects.new('s',l); o.rotation_euler=(math.radians(42),math.radians(12),math.radians(-35)); bpy.context.collection.objects.link(o)
    S.render.engine='CYCLES'; import addon_utils; addon_utils.enable('cycles'); P=bpy.context.preferences.addons['cycles'].preferences
    try:
        P.compute_device_type='OPTIX'; P.get_devices()
        for d in P.devices: d.use=d.type=='OPTIX'
        S.cycles.device='GPU'
    except Exception: pass
    S.cycles.samples=samples; S.cycles.use_denoising=True; S.render.resolution_x,S.render.resolution_y=res; S.view_settings.view_transform='AgX'
    for i,(c,t) in enumerate(zip(cam,look)):
        k=bpy.data.cameras.new('c'); k.lens=lens; o=bpy.data.objects.new('c',k); o.location=c; o.rotation_euler=(V(t)-V(c)).to_track_quat('-Z','Y').to_euler(); bpy.context.collection.objects.link(o); S.camera=o; S.render.filepath=path%i; bpy.ops.render.render(write_still=True)
def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)

def tag(f, to):
    """marks everything this function adds to the body: keep = stays when panels come off, move = goes with them"""
    def g(k,*a,**w):
        n=len(k.parts.get('Body',())); r=f(k,*a,**w); getattr(k,to).update(range(n,len(k.parts.get('Body',())))); return r
    return g
