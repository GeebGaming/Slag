import numpy as np,sys
from concurrent.futures import ProcessPoolExecutor
D=r"C:/Users/John/Documents/Unity Creations/Crash Crew/Slag/DevBridge/tires/"
names=['old']+['step%d'%i for i in range(5)]; W=72
def load(n):
    V=[];F=[]
    for l in open(D+n+'.txt'):
        p=l.split(); (V if p[0]=='v' else F).append(p[1:])
    V=np.array(V,float);F=np.array(F,int);P=V[:,:3][F];N=V[:,3:6][F];U=V[:,6][F][:,0]
    a=np.linalg.norm(np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]),axis=1); r=np.random.default_rng(1); k=r.choice(len(F),160000,p=a/a.sum()); b=r.random((160000,2)); b=np.where(b.sum(1,keepdims=True)>1,1-b,b); w=np.stack([1-b.sum(1),b[:,0],b[:,1]],1)[:,:,None]
    n_=(N[k]*w).sum(1); n_/=np.linalg.norm(n_,axis=1,keepdims=True)+1e-9
    cols=np.array([int(c,16) for c in ['123245','171d26','3383dd','343e51','38d1b1','485569','948650','b6c4cc','e73329','f9ac13','ff3311','ff6328','ffda85','fff2cc','0','0']]); g=((cols>>8)&255)/255.
    return (P[k]*w).sum(1),n_,g[np.clip((U[k]*16).astype(int),0,15)]
def job(a):
    name,view=a; P,N,C=load(name); eye=np.array({'behind':[1.2,1.46,-4],'side':[3.5,.56,-1]}[view],float); f=-eye/np.linalg.norm(eye); r=np.cross([0,1,0],f); r/=np.linalg.norm(r); u=np.cross(f,r); L=np.array([-.31,.67,-.67]); L/=np.linalg.norm(L); H=L-f; H/=np.linalg.norm(H); S=[]
    for i in range(180):
        t=np.radians(i*2); c,s=np.cos(t),np.sin(t); R=np.array([[1,0,0],[0,c,-s],[0,s,c]]); p=P@R.T; n=N@R.T; z=p@f; x=((p@r)/.52*.5+.5)*W; y=((p@u)/.52*.5+.5)*W; fr=(n@f)<.05
        ix=x.astype(int); iy=y.astype(int); ok=fr&(ix>=0)&(ix<W)&(iy>=0)&(iy<W); id=iy[ok]*W+ix[ok]; zz=z[ok]; zb=np.full(W*W,9.); np.minimum.at(zb,id,zz); keep=zz<zb[id]+.012
        sh=C[ok]*(.35+1.0*np.clip(n[ok]@L,0,1))+.12*np.clip(n[ok]@H,0,1)**20; num=np.bincount(id[keep],sh[keep],W*W); den=np.bincount(id[keep],minlength=W*W); S.append(np.where(den>0,num/np.maximum(den,1),.6))
    S=(np.clip(np.array(S),0,1)**(1/2.2)*255).astype(np.float32); d=[np.abs(S-np.roll(S,-k,0)).mean() for k in range(91)]; e=np.array(d); m=e[5:]; j=m.argmin()+5
    return '%-6s %-5s change at 2/6/10/14/26/40/80 deg: '%(view,name)+' '.join('%.2f'%d[k] for k in(1,3,5,7,13,20,40))+' | most %.2f | least past 10 deg %.2f = %d%% at %d deg'%(e.max(),m.min(),100*m.min()/e.max(),j*2)
if __name__=='__main__':
    with ProcessPoolExecutor(6) as x:
        for l in x.map(job,[(n,v) for v in('behind','side') for n in names]): print(l)
