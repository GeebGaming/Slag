"""From project root: blender -b -t 3 --python Tools/Art/build_cars.py
Build the five chassis. Wheels, plating and turrets are separate Unity parts.
Source coordinates are metres, Y up and Z forward. Blender stores X,Z,Y.
"""
import bpy, json, math, itertools
from mathutils import Vector
from pathlib import Path
root=Path(__file__).resolve().parents[2]
out=root/'Assets/_Game/Resources/Bodies'
out.mkdir(exist_ok=True,parents=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
colors=['F35A24','212935','28485F','8698A1','FFE8BC','FC3828','F5B232']
materials=[]
for i,code in enumerate(colors):
    mat=bpy.data.materials.new(['Livery','Charcoal','Visor','Metal','Ivory','Stop','Amber'][i])
    mat.diffuse_color=tuple((v/255)**2.2 for v in bytes.fromhex(code))+(1.0,)
    materials.append(mat)

def prism(a,b,paint,edges=None):
    # Orient every face independently against its convex component's centroid.
    i=len(points)
    points.extend(Vector(v) for v in a+b)
    mid=sum(points[i:],Vector())/(len(a)*2)
    n=len(a)
    def face(seq,material):
        ids=[idx+i for idx in seq]
        x,y,z=[points[idx] for idx in ids[:3]]
        if (y-x).cross(z-x).dot(x-mid)<0: ids.reverse()
        faces.append(ids);mats.append(material);centers.append(mid)
    face(range(n),paint);face(range(n,n*2),paint)
    for j in range(n):
        k=(j+1)%n
        face([j,k,k+n,j+n],edges[j] if edges else paint)

def body(lo,hi,paint,cut=.1,edges=None):
    # Horizontal octagonal rings with chamfered corners.
    def ring(row):
        y,w,rear,nose=row
        c=min(cut,w*.38,(nose-rear)*.28)
        return [(x,y,z) for x,z in [(-w+c,rear),(w-c,rear),(w,rear+c),(w,nose-c),(w-c,nose),(-w+c,nose),(-w,nose-c),(-w,rear+c)]]
    prism(ring(lo),ring(hi),paint,edges)

def bar(a,b,width,color,depth=None,sides=4):
    a=Vector(a);b=Vector(b);d=(b-a).normalized()
    base=Vector((1,0,0)) if abs(d.x)<.9 else Vector((0,1,0))
    u=d.cross(base).normalized(); v=u.cross(d)
    if sides==4:
        offsets=[(u*s*width+v*t*(depth or width))*.5 for s,t in [(1,1),(1,-1),(-1,-1),(-1,1)]]
    else:
        offsets=[(u*math.cos(j*math.tau/sides)+v*math.sin(j*math.tau/sides))*width*.5 for j in range(sides)]
    prism([a+o for o in offsets],[b+o for o in offsets],color)

def box(x,y,z,dx,dy,dz,color):
    bar((x,y,z-dz*.5),(x,y,z+dz*.5),dy,color,dx)

def cab(bottom,top,half,small,back,front,rback,rfront,posts):
    body((bottom,half,back,front),(top,small,rback,rfront),2,.135,[2,0,2,0,2,0,2,0])
    body((top-.025,small+.046,rback-.07,rfront+.07),(top+.065,small-.015,rback-.02,rfront+.02),0)
    for s in (-1,1):
        for z in posts:bar((s*half,bottom,z),(s*small,top,z),.09,1,.11)
        bar((s*(half-.1),bottom+.035,front-.02),(s*(small-.1),top,rfront),.074,1)
        box(s*min(1.01,half+.088),bottom+.045,front-.3,.21,.10,.16,1)
        box(s*min(1.022,half+.098),bottom+.045,front-.389,.18,.072,.02,3)
    box(0,(top+1.89)/2,.02,.81,1.89-top,.67,1)
    box(0,1.886,0,1,.06,.8,3)

def shared(k):
    body((.36,.69,-1.96,1.99),(.74,.85,-2.08,2.08),1)
    for s in [-1,1]:
        box(s*.9,.594,0,.28,.217,1.94,1)
        box(s*.994,.612,0,.127,.068,1.8,3)
        for z in [-1.5,1.5]:
            # Octagonal fender lips leave the outer face of each wheel free.
            arc=[(-.59,.57),(-.52,.86),(-.31,1.051),(.31,1.051),(.52,.86),(.59,.57)]
            for (dz,y),(dz2,y2) in zip(arc,arc[1:]):
                bar((s*1.016,y,z+dz),(s*1.016,y2,z+dz2),.114,1,.197)
            box(s*.925,1.125,z,.38,.115,.84,0)
        box(s*1.034,.825,-.27,.045,.056,.25,3)
        for i in range(3):
            bar((s*1.029,.83,.31+i*.13),(s*1.029,1.023,.40+i*.13),.055,1,.045)
        bar((s*.626,.495,-1.95),(s*.626,.495,-2.245),.185,3,sides=8)
        bar((s*.626,.495,-2.243),(s*.626,.495,-2.254),.13,1,sides=8)
    for end in (-1,1):
        box(0,.625,end*2.14,2.02,.206,.173,1)
        box(0,.65,end*2.223,1.68,.092,.048,3)
        box(0,.929,end*2.15,1.91,.36,.119,1)
        for j in (-1,1):
            for x in [.594,.82]:
                box(x*j,.96,end*2.219,.19,.113,.044,4 if end>0 else 5)
            box(.899*j,.821,end*2.22,.116,.035,.028,6)
            box(.44*j,.644,end*2.207,.125,.254,.077,1)
        for y in [.82,.90,.98,1.06]:
            box(0,y,end*2.22,.78,.032,.037,3)
    box(0,.914,-2.245,.37,.148,.019,6)
    for i in [-1,0,1]:box(.08*i,.91,-2.257,.042,.076,.005,1)

def car(k):
    shared(k)
    if k==0:
        body((.638,1.01,-2.095,2.094),(1.14,1.04,-2.14,2.148),0)
        body((1.12,1,-2.12,2.105),(1.22,.91,-2.09,1.72),0)
        cab(1.191,1.704,.969,.755,-1.63,1.035,-.855,.306,[-.38])
        for s in [-1,1]:
            box(s*.199,1.232,1.356,.222,.025,1.397,4)
            box(s*.199,1.232,-1.805,.222,.025,.54,4)
            box(s*.775,1.33,-1.986,.085,.256,.218,1)
            box(s*1.05,1.491,-2,.088,.21,.337,0)
            box(s*.575,1.236,1.35,.248,.057,.432,1)
            for i in range(3):box(s*.575,1.27,1.22+i*.114,.236,.028,.041,3)
        box(0,1.464,-2.003,2.094,.097,.271,1)
    elif k==1:
        body((.575,.761,-1.99,2.026),(1.043,.848,-2.12,2.111),0)
        body((1.02,.73,-.994,1.94),(1.214,.61,-.926,.99),6)
        cab(1.045,1.696,.81,.596,-1.028,.858,-.627,.313,[0])
        for s in [-1,1]:
            for z in [-1,1]:
                bar((s*.615,1.728,z*.45-.15),(s*.887,.932,z*1.92),.102,1,sides=6)
                bar((s*.79,1.018,z*.77),(s*.72,1.736,z*.44-.14),.085,6)
            for z in [-1,1]:
                bar((s*.978,.719,z*.875),(s*.891,1.069,-z*.721),.096,6)
            for i in range(3):
                bar((s*.411,1.042,-1.416-i*.185),(s*.615,1.399,-1.41-i*.185),.133,3,sides=6)
        box(0,1.154,-1.607,.69,.265,.753,1)
        for i in range(5):box(0,1.321,-1.9+i*.155,.71,.053,.065,3)
        box(0,1.454,-2.03,2.04,.097,.215,6)
        for s in [-1,1]:box(s*.774,1.25,-2,.11,.432,.16,1)
    elif k==2:
        body((.634,1.02,-2.126,2.102),(1.148,1.032,-2.112,2.115),0)
        body((1.114,1,-.61,2.156),(1.33,.949,-.573,1.856),0)
        cab(1.307,1.796,.942,.836,-.615,1.213,-.581,.746,[.13])
        box(0,1.167,-1.331,1.877,.076,1.512,1)
        for i in range(-4,5):box(i*.188,1.22,-1.363,.05,.038,1.34,3)
        for s in [-1,1]:
            box(s*.942,1.263,-1.32,.187,.286,1.6,0)
            box(s*.937,1.413,-1.32,.179,.041,1.611,1)
            bar((s*.738,1.73,-.705),(s*.738,1.272,-1.205),.11,3,sides=6)
        box(0,1.251,-2.023,1.88,.205,.132,0)
        box(0,1.386,1.565,.813,.124,.533,1)
        box(0,1.398,1.84,.66,.048,.024,3)
    elif k==3:
        body((.622,1.024,-2.125,2.121),(1.287,1.05,-2.121,2.106),0)
        cab(1.254,1.795,.991,.858,-2.08,1.228,-1.912,.706,[-1.195,-.276])
        for s in [-1,1]:
            box(s*.747,1.892,-.682,.085,.086,2.26,1)
            for i in range(4):box(s*1.061,.77+i*.072,.014,.035,.032,1.563,1)
        for i in range(3):box(0,1.931,-.691-i*.437,1.561,.05,.074,3)
        for i in range(3):box(0,1.321,1.434+i*.137,.863,.062,.059,1)
        for i in range(4):box(0,1.344+i*.111,-2.065+i*.029,1.627,.04,.067,1)
    else:
        body((.58,1.012,-2.131,2.14),(1.228,1.065,-2.106,2.145),0)
        body((1.191,1.064,-.549,2.146),(1.407,1.05,-.532,2.075),0)
        cab(1.394,1.819,1.032,.99,-.453,2.082,-.413,1.848,[.393])
        bar((0,1.395,2.088),(0,1.829,1.85),.059,1)
        box(0,1.841,1.856,1.994,.102,.286,1)
        for i in range(-2,3):box(i*.339,1.859,2.005,.215,.074,.036,6)
        for s in [-1,1]:
            bar((s*.94,1.035,-.751),(s*.94,1.957,-.751),.19,3,sides=8)
            bar((s*.94,1.912,-.751),(s*.94,1.984,-.751),.208,1,sides=8)
            box(s*.76,1.316,-1.474,.331,.246,1.093,1)
            for i in [-1,1]:box(s*.76,1.343,-1.474+.34*i,.343,.258,.072,3)
            box(s*.92,1,2.202,.111,.662,.096,3)
        for i in range(5):box(0,1.041+i*.067,2.211,1.05,.051,.073,1)
        for i in range(-4,5):box(.1*i,1.213,2.244,.03,.285,.03,3)
        box(0,1.319,-1.49,1.13,.231,1.186,1)
        for i in range(6):box(0,1.446,-1.972+i*.163,1.064,.041,.088,3)

for k,name in enumerate(['Muscle','Buggy','Pickup','SUV','Hauler']):
    points=[];faces=[];mats=[];centers=[]
    car(k)
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata([(v.x,v.z,v.y) for v in points],[],[list(reversed(f)) for f in faces])
    for m in materials:mesh.materials.append(m)
    for p,col in zip(mesh.polygons,mats):p.material_index=col
    mesh.update();mesh.calc_loop_triangles()
    model=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(model)
    model.location.x=(k-2)*3
    xyz=[];tri=[];paint=[]
    for v in mesh.vertices: xyz.extend(round(t,5) for t in (v.co.x,v.co.z,v.co.y))
    for t in mesh.loop_triangles:
        ids=list(reversed(t.vertices[:]))
        a,b,c=[Vector(xyz[i*3:i*3+3]) for i in ids]
        assert (b-a).cross(c-a).dot(a-centers[t.polygon_index])>0,(name,t.index)
        tri.extend(ids);paint.append(t.material_index)
    assert len(paint)<=3500
    assert max(abs(v) for v in xyz[::3])<1.121,max(abs(v) for v in xyz[::3])
    assert max(abs(v) for v in xyz[2::3])<=2.261,max(abs(v) for v in xyz[2::3])
    print(name,len(points),'vertices',len(paint),'triangles')
    (out/f'{k}.json').write_text(json.dumps(dict(xyz=xyz,tri=tri,paint=paint),separators=(',',':'))+'\n')
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Tools/Art/Bodies.blend'),compress=True)
