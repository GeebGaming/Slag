"""blender -b --factory-startup --python build.py -- <out folder> <first>/<step> [look folder]   writes one <id>.bytes per part, and a small picture of each when a look folder is given"""
import sys, os, struct, traceback; sys.dont_write_bytecode=True; H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H)
import bpy, numpy as np, kit, parts
A=sys.argv[sys.argv.index('--')+1:]; first,step=map(int,A[1].split('/')) if '/' in A[1] else (0,1); names=sorted(parts.P)[first::step] if '/' in A[1] else A[1].split(','); tmp=f"{A[0]}/_{os.getpid()}.ccm"
for n in names:
    try:
        kit.clear(); k=parts.P[n](); k.parts={'P':sum(k.parts.values(),[])}; k.export(tmp,['P'],{},rays=14,reach=.7); b=open(tmp,'rb').read(); o=8; q=struct.unpack_from('<i',b,o)[0]; o+=4+q+12; nv,ni=struct.unpack_from('<ii',b,o); o+=8
        r=np.frombuffer(b,'<f4',nv*15,o).reshape(nv,15); t=np.frombuffer(b,'<i4',ni,o+nv*60).reshape(-1,3).copy(); p=np.stack([r[:,2],r[:,1],-r[:,0]],1); m=np.stack([r[:,5],r[:,4],-r[:,3]],1)
        lo,hi=p.min(0),p.max(0); p=p-(lo+hi)/2; w=hi-lo; s=min(2.3/w[0],1.95/w[2] if 0 else 1.95/w[1],1/ (np.linalg.norm(p,axis=1).max()/1.32)); p=p*s; top=p[:,1].max()
        c=np.cross(p[t[:,1]]-p[t[:,0]],p[t[:,2]]-p[t[:,0]]); flip=(c*m[t].sum(1)).sum(1)<0; t[flip]=t[flip][:,::-1]
        u8=lambda x:np.clip(np.round(x*255),0,255).astype('u1'); V=np.zeros(nv,[('p','<f4',3),('n','i1',4),('c','u1',4),('d','u1',4)]); V['p']=p; V['n'][:,:3]=np.clip(np.round(m*127),-127,127); V['c'][:,:3]=u8(r[:,6:9]); V['c'][:,3]=u8(r[:,9]); V['d']=u8(np.stack([r[:,10],r[:,11],r[:,13],r[:,14]],1))
        open(f"{A[0]}/{n}.bytes",'wb').write(struct.pack('<iif',nv,ni,float(top))+V.tobytes()+t.astype('<i4').tobytes()); print('MADE',n,nv,ni//3)
        if len(A)>2: k.show(); [setattr(x,'scale',[s]*3) or setattr(x,'location',[-v*s for v in ((lo+hi)/2)[[0,2,1]]]) for x in bpy.data.objects if x.type=='MESH']; S=bpy.context.scene; W=bpy.data.worlds.new('w'); S.world=W; W.use_nodes=True; W.node_tree.nodes['Background'].inputs[0].default_value=(.2,.24,.32,1); L=lambda e,ro:(lambda o:(setattr(o,'rotation_euler',[kit.math.radians(v) for v in ro]),bpy.context.collection.objects.link(o)))(bpy.data.objects.new('s',(lambda l:(setattr(l,'energy',e),l)[1])(bpy.data.lights.new('s','SUN')))); L(4,(48,0,-35)); L(2,(-60,20,150)); cd=bpy.data.cameras.new('c'); cd.type='ORTHO'; cd.ortho_scale=2.9; cam=bpy.data.objects.new('c',cd); bpy.context.collection.objects.link(cam); R=kit.rot(rx=78,rz=22); cam.location=R@kit.V((0,0,9)); cam.rotation_euler=R.to_euler(); S.camera=cam; S.render.engine='BLENDER_EEVEE'; S.eevee.taa_render_samples=12; S.render.resolution_x=S.render.resolution_y=300; S.view_settings.view_transform='Standard'; S.render.filepath=f"{A[2]}/{n}.png"; bpy.ops.render.render(write_still=True)
    except Exception: print('FAILED',n); traceback.print_exc(limit=-3)
if os.path.exists(tmp): os.remove(tmp)
