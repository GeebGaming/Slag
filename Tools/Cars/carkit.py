"""Car pieces: a pressed-steel shell with real panel gaps, a glasshouse, wheels, bumpers and scrap armour."""
import kit
from kit import *
SLIM=.88   # the game draws tires this much smaller than the physics wheels (VehicleRig.Slim); keep both the same
WIDE={}    # extra tire width by wheel radius, for the cars whose tires are not the standard width
def half(r):
    """half the width of the drawn tire"""
    return .504*r*WIDE.get(r,1)
def shell(k, xs, top, sh, bot, wid, wheels, gaps=(), hood=None, trunk=None, mat='paint', crown=.03, tuck=.90, inner=.55, arch=.075, line=.055, nose=.1, tail=.08, wellmat='black'):
    """xs=(rear,front); top/sh/bot/wid: keys along x for the centre height, shoulder height, sill and half width. gaps: x of the door cuts. hood/trunk: x ranges of the lids."""
    x0,x1=xs; X=set(np.linspace(x0,x1,44 if kit.Q else 18).round(4)); g=.005
    lids=[q for q in (hood,trunk) if q]
    for x in list(gaps)+[q for l in lids for q in l]: X|={x-2*g,x-g,x,x+g,x+2*g} if kit.Q else {x-g,x,x+g}
    for i in range(6 if kit.Q else 4): t=i/(5 if kit.Q else 3); X|={x1-nose*(1-math.cos(t*math.pi/2)),x0+tail*(1-math.cos(t*math.pi/2))}
    X=sorted(X); X=[x for i,x in enumerate(X) if i==0 or x-X[i-1]>.0015]
    def section(x):
        W,T,S,B=interp(wid,x),interp(top,x),interp(sh,x),interp(bot,x); e=min((x1-x)/nose,(x-x0)/tail,1); e=math.sqrt(max(0,1-(1-max(0,e))**2)); q=.045*(1-e); W-=q*1.6; T-=q; S-=q; B+=q
        m=B+(S-B)*.55
        P=[(0,B),(W*.8,B),(W*tuck,B+.035),(W*.955,B+(m-B)*.45),(W,m),(W*.985,S-line),(W*.955,S-line*.55),(W*.945,S),(W*.86,S+(T-S)*.32),(W*.62,T-crown*.6),(W*.58,T-crown*.45),(0,T)]
        return P
    # one shared set of positions round the section, denser at the creases
    ref=section((x0+x1)/2); n=len(ref); U=set(); k_=3 if kit.Q else 1
    for i in range(n-1):
        for j in range(k_): U.add(round(i+j/k_,4))
    U.add(float(n-1)); lidu=9.45; 
    for d in (-.05,0,.05): U.add(round(lidu+d,4))
    U=sorted(U)
    def at(P,u):
        i=min(int(u),len(P)-2); t=u-i; a=P[max(i-1,0)]; b=P[i]; c=P[i+1]; d=P[min(i+2,len(P)-1)]; r=[]
        for q in (0,1):
            lo=.42; m1=(c[q]-a[q])/2*lo; m2=(d[q]-b[q])/2*lo; r.append((2*t**3-3*t*t+1)*b[q]+(t**3-2*t*t+t)*m1+(-2*t**3+3*t*t)*c[q]+(t**3-t*t)*m2)
        return r
    G=[]
    for x in X:
        P=section(x); row=[]
        for u in U:
            y,z=at(P,u); dip=0
            if any(abs(x-c)<g*1.1 for c in gaps) and 2.2<u<7.6: dip=.012
            for a,b in lids:
                if (abs(x-a)<g*1.1 or abs(x-b)<g*1.1) and u>=lidu-.01: dip=.012
                if a<=x<=b and abs(u-lidu)<.035: dip=.012
            row.append((x,y,z,dip,u))
        G.append(row)
    b=bmesh.new(); nu=len(U); R=[[None]*(2*nu-2) for _ in X]
    for i,row in enumerate(G):
        for j,(x,y,z,dip,u) in enumerate(row):
            if dip:
                a=G[i][max(j-1,0)]; c=G[i][min(j+1,nu-1)]; ty,tz=c[1]-a[1],c[2]-a[2]; l=math.hypot(ty,tz) or 1; y,z=y-tz/l*dip,z+ty/l*dip
                if u>8.5: z=row[j][2]-dip; y=row[j][1]
            y=max(y,0); R[i][j]=b.verts.new((x,y,z))
            if 0<j<nu-1: R[i][2*nu-2-j]=b.verts.new((x,-y,z))
    m=2*nu-2
    for i in range(len(X)-1):
        for j in range(m): b.faces.new((R[i][j],R[i][(j+1)%m],R[i+1][(j+1)%m],R[i+1][j]))
    for e in (0,-1): b.faces.new(R[e])
    bmesh.ops.triangulate(b,faces=[f for f in b.faces if len(f.verts)>4]); bmesh.ops.recalc_face_normals(b,faces=b.faces); was=b.calc_volume(signed=True)
    me=bpy.data.meshes.new('shell'); b.to_mesh(me); b.free(); ob=bpy.data.objects.new('shell',me); bpy.context.collection.objects.link(ob); mats=[bpy.data.materials.new('a'),bpy.data.materials.new('b')]; [me.materials.append(q) for q in mats]
    c=bmesh.new()
    for wx,wy,wr in wheels:
        if wy<0: continue
        for sgn in (1,-1):
            q=bmesh.ops.create_cone(c,cap_ends=True,segments=40 if kit.Q else 22,radius1=wr+arch,radius2=wr+arch,depth=1.4,matrix=Matrix.Translation((wx,sgn*(min(inner,abs(wy)-half(wr)-.03)+.7),wr+.0))@Matrix.Rotation(math.pi/2,4,'X'))
    for f in c.faces: f.material_index=1
    cm=bpy.data.meshes.new('cut'); c.to_mesh(cm); c.free(); [cm.materials.append(q) for q in mats]; co=bpy.data.objects.new('cut',cm); bpy.context.collection.objects.link(co)
    cuts=[co]
    for wx,wy,wr in wheels:   # room for the tire at full lock: the same tire, turned each way
        if wx<.6: continue
        rr=wr*SLIM+.045; cz=min([wr*SLIM+.085]+[min(interp(top,wx+u),interp(sh,wx+u))-.12-math.sqrt(rr*rr-u*u) for u in np.linspace(-.9*rr,.9*rr,13)])   # and never through the hood
        for turn in (28,-28,14,-14):
            c=bmesh.new(); h=half(wr)+.085; bmesh.ops.create_cone(c,cap_ends=True,segments=32 if kit.Q else 18,radius1=wr*SLIM+.045,radius2=wr*SLIM+.045,depth=h*2,matrix=Matrix.Translation((wx,wy,cz))@Matrix.Rotation(math.radians(turn),4,'Z')@Matrix.Rotation(math.pi/2,4,'X'))
            for f in c.faces: f.material_index=1
            cm=bpy.data.meshes.new('lock'); c.to_mesh(cm); c.free(); [cm.materials.append(q) for q in mats]; q=bpy.data.objects.new('lock',cm); bpy.context.collection.objects.link(q); cuts.append(q)
    for q in cuts: d=ob.modifiers.new('b','BOOLEAN'); d.object=q; d.operation='DIFFERENCE'; d.solver='MANIFOLD'
    dg=bpy.context.evaluated_depsgraph_get(); me2=bpy.data.meshes.new_from_object(ob.evaluated_get(dg)); [bpy.data.objects.remove(q) for q in [ob]+cuts]
    b=bmesh.new(); b.from_mesh(me2); now=b.calc_volume(signed=True); b.free(); assert .5*was<now<=was*1.001,('hull cut went wrong',was,now)
    k.mesh(me2,[mat,wellmat],32); return lambda x,u:(lambda p:V((x,p[0],p[1])))(at(section(x),u))
def flare(k, wheels, wid, r=.085, w=.16, mat='trim', lo=-12, hi=192, bolts=True, th=.018):
    for wx,wy,wr in wheels:
        s=1 if wy>0 else -1; y=interp(wid,wx)*.93 if isinstance(wid,(list,tuple)) else wid; R=wr+r; P=[];U=[]
        n=24 if kit.Q else 12
        for i in range(n+1): a=math.radians(lo+(hi-lo)*i/n); P.append((wx+math.cos(a)*R,s*y,wr+math.sin(a)*R)); U.append((math.cos(a),0,math.sin(a)))
        d=1; prof=[(0,-.004),(0,th),(w*.8,th+.004),(w,th*.2),(w,-.03),(w-.014,-.03),(w-.02,-.004)]; k.sweep([(q*s,h) for q,h in prof],P,U,mat,ang=30)
        if bolts:
            for i in range(2,n,4): k.bolt(V(P[i])+V(U[i])*(th)+V((0,s*.03,0)),U[i],.011)
def glasshouse(k, belt, roof, sides, front=(.05,.95), back=(.08,.92), t0=.1, t1=.86, r=(.16,.14), mat='paint', dome=.035, glass='glass', bow=.05, roofmat=None, n=8, inset=.022):
    """belt and roof: (rear x, front x, half width, z). sides: window ranges from front to rear."""
    n=n if kit.Q else 4; cn=5 if kit.Q else 3; segs=[]; per=[]
    def ring(t):
        x0,x1,w,z=[a+(b-a)*t for a,b in zip(belt,roof)]; w+=bow*math.sin(t*math.pi)*.5; R=r[0]+(r[1]-r[0])*t; return x0,x1,w,z,R
    P=[]
    def side(kind,cuts):
        q={0,1}
        for a,b in cuts: q|={a,b,a+.012,b-.012}
        for i in range(9 if kit.Q else 5): q.add(i/(8 if kit.Q else 4))
        for f in sorted(q): P.append((kind,f))
    side('f',[front]); [P.append(('fr',i/cn)) for i in range(1,cn)]; side('r',sides); [P.append(('rb',i/cn)) for i in range(1,cn)]; side('b',[back]); [P.append(('bl',i/cn)) for i in range(1,cn)]; side('l',[(1-b,1-a) for a,b in sides]); [P.append(('lf',i/cn)) for i in range(1,cn)]
    def pt(q,t):
        x0,x1,w,z,R=ring(t); K,f=q; c=1.0
        if K=='f': return V((x1+c*.05*(1-(2*f-1)**2),w-R-(2*w-2*R)*f,z))
        if K=='b': return V((x0-c*.03*(1-(2*f-1)**2),-(w-R)+(2*w-2*R)*f,z))
        if K=='r': return V((x1-R-(x1-x0-2*R)*f,-w-.02*(1-(2*f-1)**2),z))
        if K=='l': return V((x0+R+(x1-x0-2*R)*f,w+.02*(1-(2*f-1)**2),z))
        cx,cy,a0={'fr':(x1-R,-w+R,0),'rb':(x0+R,-w+R,-90),'bl':(x0+R,w-R,180),'lf':(x1-R,w-R,90)}[K]; a=math.radians(a0-90*f); return V((cx+math.cos(a)*R,cy+math.sin(a)*R,z))
    T=sorted({0,t0,t0+.02,t1-.02,t1,1}|{i/n for i in range(n+1)}); m=len(P); g=[[pt(q,t) for q in P] for t in T]; v=[p for row in g for p in row]; wins=[('f',*front)]+[('b',*back)]+[('r',a,b) for a,b in sides]+[('l',1-b,1-a) for a,b in sides]
    def win(i,j):
        a,b=P[j],P[(j+1)%m]
        if a[0]!=b[0] or T[i]<t0-1e-6 or T[i+1]>t1+1e-6: return -1
        for h,(K,lo,hi) in enumerate(wins):
            if hi>lo and a[0]==K and a[1]>=lo-1e-6 and b[1]<=hi+1e-6: return h
        return -1
    body=[];cells={}
    for i in range(len(T)-1):
        for j in range(m):
            h=win(i,j)
            if h<0: body.append((i*m+j,i*m+(j+1)%m,(i+1)*m+(j+1)%m,(i+1)*m+j))
            else: cells.setdefault(h,[]).append((i,j))
    # roof: a shallow dome that rolls over at the edge
    top=g[-1]; cx=sum((p.x for p in top))/m; cr=[(.985,.012),(.95,.024),(.8,.024+dome*.5),(.5,.024+dome*.85),(.2,.024+dome)]; base=len(v); rv=list(top)
    for s_,h in cr: rv+=[V((cx+(p.x-cx)*s_,p.y*s_,p.z+h)) for p in top]
    rv.append(V((cx,0,top[0].z+.024+dome))); rf=[(a*m+j,a*m+(j+1)%m,(a+1)*m+(j+1)%m,(a+1)*m+j) for a in range(len(cr)) for j in range(m)]+[(len(cr)*m+j,len(cr)*m+(j+1)%m,len(rv)-1) for j in range(m)]
    b=bmesh.new(); vs=[b.verts.new(p) for p in v]; [b.faces.new([vs[q] for q in f]) for f in body]
    if (roofmat or mat)==mat:
        rr=vs[-m:]+[b.verts.new(p) for p in rv[m:]]; [b.faces.new([rr[q] for q in f]) for f in rf]
    b.normal_update(); c0=sum((V(p) for p in v),V())/len(v); 
    if sum((f.normal.dot(f.calc_center_median()-c0) for f in b.faces))<0: bmesh.ops.reverse_faces(b,faces=b.faces)
    k.bm(b,mat,30,fix=False)
    if (roofmat or mat)!=mat: k.raw(rv,rf,roofmat,30)
    out=[]
    for h,cs in cells.items():
        K=wins[h][0]; I=sorted({i for i,_ in cs}); J=sorted({j for _,j in cs}); i0,i1,j0,j1=I[0],I[-1]+1,J[0],J[-1]+1; a,b_,c=g[i0][j0],g[i0][j1%m],g[i1][j0]; nn=(b_-a).cross(c-a).normalized(); 
        if nn.dot(a-c0)<0: nn=-nn
        q=[[g[i][j%m]-nn*inset for j in range(j0,j1+1)] for i in range(i0,i1+1)]; w=len(q[0]); gv=[p for row in q for p in row]; k.raw(gv,[(i*w+j,i*w+j+1,(i+1)*w+j+1,(i+1)*w+j) for i in range(len(q)-1) for j in range(w-1)],glass,60,fix=False) if (gv[1]-gv[0]).cross(gv[w]-gv[0]).dot(nn)>0 else k.raw(gv,[(i*w+j,(i+1)*w+j,(i+1)*w+j+1,i*w+j+1) for i in range(len(q)-1) for j in range(w-1)],glass,60,fix=False)
        loop=[g[i0][j%m] for j in range(j0,j1+1)]+[g[i][j1%m] for i in range(i0+1,i1+1)]+[g[i1][j%m] for j in range(j1-1,j0-1,-1)]+[g[i][j0] for i in range(i1-1,i0,-1)]
        cen=sum(loop,V())/len(loop); L=len(loop); rb=[]
        for p in loop: di=(cen-p).normalized(); rb+=[p+nn*.004-di*.006,p+nn*.004+di*.006,p-nn*(inset+.004)+di*.016,p-nn*(inset+.012)]
        k.raw(rb,[(i*4+a_,((i+1)%L)*4+a_,((i+1)%L)*4+(a_+1)%4,i*4+(a_+1)%4) for i in range(L) for a_ in range(4)],'rubber',40); out.append((K,g[i0][j0],g[i0][j1%m],g[i1][j1%m],g[i1][j0],nn))
    return out
def wheel(k, r, w, off=0, style='mud', rim='steel', cap='paint', spokes=5, lock=True, n=None, rr=.58):
    """modelled at zero with the outside toward +y"""
    d=(0,1,0); R=r*rr; h=w/2; n=n or 22; tr=r*.93 if style!='slick' else r*.99; o=(0,off-h,0)
    side=[(.0,R*.98),(.012,R*1.03),(.02,R*1.1),(-.012,R*1.2),(-.02,(R+tr)/2),(-.012,(R+tr)/2+.012),(-.014,tr*.92),(.02,tr*.965),(.05,tr)]; prof=side+[(w-a,q) for a,q in reversed(side)]
    k.lathe(prof,'rubber',o,d,72,28,cap=False); k.lathe([(-.017,(R+tr)/2*1.03),(-.0225,(R+tr)/2*1.05),(-.0225,(R+tr)/2*1.09),(-.016,(R+tr)/2*1.11)],'rubber',o,d,72,cap=False)
    def lug(a,y,sx,sy,yaw,z=r,hh=.05,sh=.7):
        A=Matrix.Rotation(a,3,'Y'); q=A@rot(rz=yaw); c=A@V((0,0,z-hh/2)); k.box(c+V((0,off+y,0)),(sx,sy,hh),'rubber',q,.007,1,(sh,.9))
    hh=r-tr+.02; c=tau*r/n
    if style=='mud':
        for i in range(n):
            a=i*tau/n
            for s in (-1,1): lug(a+(s*.25)*tau/n,s*h*.52,c*.5,h*.92,s*24,r,hh); lug(a+(s*.25+.5)*tau/n,s*(h*.86),c*.36,h*.36,0,r*.992,hh)
            for s in (-1,1): 
                A=Matrix.Rotation(a+(s*.25)*tau/n,3,'Y'); k.box(A@V((0,0,r*.9))+V((0,off+s*(h+.008),0)),(c*.42,.026,r*.11),'rubber',A,.006,1)
    elif style=='road':
        for i in range(n*2):
            a=i*tau/n/2
            for s in (-1,1): lug(a,s*h*.68,c*.4,h*.5,s*10,r,hh)
            lug(a+.25*tau/n,0,c*.42,h*.62,18,r,hh)
    elif style=='paddle':
        for i in range(n): lug(i*tau/n,0,.035,w*.86,0,r,hh+.02,.5); [lug((i+.5)*tau/n,s*h*.55,.03,h*.5,s*30,r*.985,hh) for s in (-1,1)]
    elif style=='truck':
        for i in range(n*2):
            for s in (-1,1): lug(i*tau/n/2,s*h*.76,c*.36,h*.4,0,r,hh)
            lug((i+.5)*tau/n/2,0,c*.3,h*.8,0,r,hh)
    f=off+h; dish=.075 if w>.35 else .05
    k.lathe([(0,R*.99),(-.004,R*.95),(-dish*.6,R*.88),(-dish,R*.84),(-w*.75,R*.8),(-w,R*.98)],rim,(0,f,0),d,56,30,cap=False); k.lathe([(-w+.01,R*.97),(-w+.03,R*.2)],'dark',(0,f,0),d,40,cap=False)
    k.lathe([(-w*.55,R*.7),(-w*.55+.014,R*.7),(-w*.55+.014,R*.3)],'steel',(0,f,0),d,40,cap=False)   # brake disc
    if lock:
        k.lathe([(-.004,R*.9),(.012,R*.9),(.018,R*.92),(.018,R*1.03),(.01,R*1.05),(-.004,R*1.05)],cap,(0,f,0),d,56,30,cap=False)
        for i in range(16): a=i*tau/16; k.bolt((math.cos(a)*R*.975,f+.017,math.sin(a)*R*.975),d,.0105)
    for i in range(spokes):
        a=i*tau/spokes; A=Matrix.Rotation(-a,3,'Y'); q=lambda x,z,y:A@V((x,0,z))+V((0,f+y,0)); y0=-dish; g=.13*R if spokes>5 else .2*R
        P=[q(-g,R*.2,y0+.03),q(g,R*.2,y0+.03),q(g*.75,R*.86,y0+.018),q(-g*.75,R*.86,y0+.018)]; Q=[p-V((0,.045,0)) for p in P]; k.raw(P+Q,[(0,1,2,3),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],rim,35,.008,2)
    k.lathe([(-dish-.02,R*.34),(-dish+.03,R*.33),(-dish+.04,R*.29),(-dish+.04,R*.2),(-dish+.075,R*.17),(-dish+.085,R*.13),(-dish+.085,0)],rim,(0,f,0),d,32,28,cap=False)
    for i in range(5): a=i*tau/5+.3; k.bolt((math.cos(a)*R*.255,f-dish+.04,math.sin(a)*R*.255),d,.013,'chrome',1)
def rim(k, rim='steel', cap='paint', spokes=5, lock=True, face='dark'):
    """the wheel inside the tire, outside toward +y. Drawn for a tire of radius .5 and half width .24; the game stretches it to fit."""
    old=k.at; k.at='Rim'; R=.5*.605; f=.225; d=(0,1,0); dish=.085; w=.4
    k.lathe([(-.004,R*1.0),(.012,R*1.02),(.018,R*.985),(.004,R*.93),(-dish*.7,R*.87),(-dish-.05,R*.84),(-.2,R*.82)],rim,(0,f,0),d,40,30,cap=False); k.lathe([(-.2,R*.84),(-.19,R*.2)],'black',(0,f,0),d,24,cap=False)
    k.lathe([(-.17,R*.66),(-.155,R*.66),(-.155,R*.3)],'raw',(0,f,0),d,24,cap=False); k.box((-R*.5,f-.15,R*.25),(R*.28,.05,R*.42),'red',rot(ry=25),.012)   # brake disc and caliper
    if lock:
        k.lathe([(.0,R*.88),(.02,R*.89),(.026,R*.93),(.024,R*1.03),(.008,R*1.06)],cap,(0,f,0),d,40,30,cap=False)
        for i in range(12): a=i*tau/12; k.bolt((math.cos(a)*R*.975,f+.024,math.sin(a)*R*.975),d,.0135)
    for i in range(spokes):
        a=i*tau/spokes; A=Matrix.Rotation(-a,3,'Y'); q=lambda x,z,y:A@V((x,0,z))+V((0,f+y,0)); g=.1*R if spokes>9 else .13*R if spokes>5 else .2*R
        P=[q(-g,R*.16,-dish+.05),q(g,R*.16,-dish+.05),q(g*.8,R*.88,-dish*.35),q(-g*.8,R*.88,-dish*.35)]; B=[p-V((0,.05,0)) for p in P]; k.raw(P+B,[(0,1,2,3),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],rim,35,.012,1)
    k.lathe([(-dish,R*.36),(-dish+.045,R*.34),(-dish+.055,R*.29),(-dish+.055,R*.2),(-dish+.085,R*.17),(-dish+.095,R*.12),(-dish+.095,0)],rim if spokes<12 else cap,(0,f,0),d,20,28,cap=False)
    for i in range(5): a=i*tau/5+.3; k.bolt((math.cos(a)*R*.25,f-dish+.055,math.sin(a)*R*.25),d,.017,'chrome',1)
    k.at=old
def clear(k):
    """drops the small parts (rivets, bolts, louvres) that would sit inside a tire"""
    out=[]
    for p in k.parts['Body']:
        v=np.array([tuple(q) for q in p[0]],float); lo,hi=v.min(0),v.max(0); hit=False
        if max(hi-lo)<.2:
            c=(lo+hi)/2
            for wx,wy,wr in k.w: hit|=abs(c[1]-wy)<half(wr)+.03 and math.hypot(c[0]-wx,c[2]-wr*SLIM)<wr*SLIM+(.06 if wx>.6 else .02)
        if not hit: out.append(p)
    n=len(k.parts['Body'])-len(out); k.parts['Body'][:]=out; return n
def under(k, wheels, x0, x1, z, w=.42, h=.46):
    for s in (1,-1): k.box(((x0+x1)/2,s*w,z+.03),(x1-x0-.3,.09,.1),'dark',bevel=.01)
    for x in sorted({q[0] for q in wheels}):
        r=[q for q in wheels if q[0]==x][0]; k.cyl((x,-abs(r[1])+half(r[2])+.06,r[2]),(x,abs(r[1])-half(r[2])-.06,r[2]),.04,'dark'); k.lathe([(-.13,.05),(-.09,.11),(0,.135),(.09,.11),(.13,.05)],'dark',(x,.0,r[2]),(0,1,0),24)
        in_=abs(r[1])-half(r[2]); b=1 if x<0 else -1   # springs and arms stay inside the circle the tire turns in
        for s in (1,-1): k.shock((x-.04,s*(in_-.17),r[2]+.02),(x-.0,s*(in_-.2),r[2]+h)); k.tube([(x,s*(in_-.02),r[2]-.03),(x+.1*b,s*(in_-.2),r[2]-.03),(x+.75*b,s*max(.12,in_-.32),r[2]-.02)],.022,'steel',10,3,False)
    k.tube([(x1-.7,0,z+.12),(0,0,z+.1),(x0+.8,0,z+.12)],.04,'steel',14)
def slats(k, a, b, c, d, n, mat='steel', nn=None, th=.016, w=.55):
    """armour strips over a window; corners a b (bottom) c d (top)"""
    a,b,c,d=map(V,(a,b,c,d))
    for i in range(n):
        t=(i+.5)/n; p,q=a.lerp(d,t),b.lerp(c,t); o=(p+q)/2+nn*.03; u=(q-p).normalized(); L=(q-p).length; up=nn.cross(u); R=Matrix((u,up,nn)).transposed(); hh=(d-a).length/n*w; k.box(o,(L+.05,hh,th),mat,R,.004,2)
        for s in (-1,1): k.bolt(o+u*s*(L/2+.0)+nn*th/2,nn,.011)
def mesh_guard(k, a, b, c, d, nn, step=.08, r=.008, mat='steel', off=.03):
    if not kit.Q: return slats(k,a,b,c,d,4,'dark',nn,w=.42)   # thin wire sparkles from far away
    a,b,c,d=[V(p)+nn*off for p in (a,b,c,d)]; k.tube([a,b,c,d,a],.012,mat,8,1,False); n=max(2,int((b-a).length/step)); m=max(2,int((d-a).length/step))
    for i in range(1,n): k.cyl(a.lerp(b,i/n),d.lerp(c,i/n),r,mat,n=6,bevel=.001)
    for i in range(1,m): k.cyl(a.lerp(d,i/m),b.lerp(c,i/m),r,mat,n=6,bevel=.001)
def jerry(k, c, r=None, mat='red', s=1):
    r=r or Matrix.Identity(3); c=V(c); k.box(c,(.16*s,.34*s,.44*s),mat,r,.03*s,4); [k.tube([c+r@V((.082*s,q*.12*s,-.16*s)),c+r@V((.082*s,-q*.12*s,.14*s))],.012*s,mat,8,1,False) for q in (-1,1)]; [k.tube([c+r@V((x*s,-.1*s,.21*s)),c+r@V((x*s,-.09*s,.27*s)),c+r@V((x*s,.06*s,.27*s)),c+r@V((x*s,.07*s,.21*s))],.012*s,mat,8,3) for x in (-.04,0,.04)]; k.cyl(c+r@V((0,.12*s,.2*s)),c+r@V((0,.15*s,.29*s)),.03*s,'steel',n=16)
def pipe(k, P, r=.045, mat='steel', tip=.1):
    k.tube(P,r,mat,20,8); a,b=V(P[-2]),V(P[-1]); d=(b-a).normalized(); k.lathe([(-tip,r*1.0),(-tip,r*1.25),(0,r*1.3),(.004,r*1.22),(0,r*1.1),(-tip*.9,r*1.02)],'chrome',b,d,24,30,cap=False); k.lathe([(-tip*.8,r*1.05),(-tip*.8-.002,0)],'black',b,d,24,cap=False)
def blower(k, c, s=1):
    """a big supercharger with two scoops"""
    x,y,z=c; k.box((x,y,z+.05*s),(.62*s,.36*s,.1*s),'dark',bevel=.015); k.box((x,y,z+.2*s),(.5*s,.3*s,.2*s),'chrome',bevel=.05,seg=4); [k.box((x+i*.055*s,y,z+.2*s),(.016*s,.32*s,.17*s),'chrome',bevel=.005) for i in range(-4,5)]
    k.box((x,y,z+.33*s),(.42*s,.24*s,.07*s),'dark',bevel=.012)
    for i in (-1,1): k.lathe([(0,.075*s),(.05*s,.075*s),(.06*s,.09*s),(.1*s,.09*s),(.11*s,.075*s)],'chrome',(x+i*.1*s,y,z+.36*s),(0,0,1),28); k.lathe([(0,.1*s),(0,.03*s)],'red',(x+i*.1*s,y,z+.475*s),(0,0,1),24)
    k.box((x+.02*s,y,z+.5*s),(.36*s,.3*s,.09*s),'dark',bevel=.03,seg=3,taper=(.85,.9)); k.box((x+.2*s,y,z+.5*s),(.02*s,.24*s,.055*s),'black',bevel=.004)
    k.lathe([(-.02*s,.09*s),(-.02*s,.1*s),(.05*s,.1*s),(.05*s,.09*s)],'steel',(x+.31*s,y,z+.2*s),(1,0,0),32); k.lathe([(-.02*s,.06*s),(-.02*s,.07*s),(.05*s,.07*s),(.05*s,.06*s)],'steel',(x+.31*s,y,z-.02*s),(1,0,0),32)
    [k.box((x+.33*s,y+q*.085*s,z+.09*s),(.045*s,.012*s,.23*s),'rubber',bevel=.003) for q in (-1,1)]
    for q in (-1,1):
        for i in range(4): xx=x+(-.24+i*.15)*s; k.tube([(xx,y+q*.17*s,z+.02*s),(xx-.02*s,y+q*.3*s,z+.03*s),(xx-.06*s,y+q*.36*s,z+.13*s)],.03*s,'raw',14,5); k.lathe([(0,.03*s),(.02*s,.034*s),(.02*s,.024*s),(-.03*s,.022*s)],'raw',(xx-.06*s,y+q*.36*s,z+.13*s),(-.1,q*.3,.9),14,cap=False)
def _cab(k, belt, *a, **w): k.cab=(belt[0],belt[1],belt[3]); return _glass(k,belt,*a,**w)
_glass=glasshouse; glasshouse=tag(_cab,'keep'); slats,mesh_guard,under,blower,jerry=[tag(f,'keep') for f in (slats,mesh_guard,under,blower,jerry)]; shell,flare=[tag(f,'move') for f in (shell,flare)]
