import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from scipy.ndimage import gaussian_filter, zoom
R="C:/Users/John/Documents/Unity Creations/Crash Crew/Slag/"; F=R+"Assets/SlagBowl/Resources/Fonts/"; T=R+"Assets/SlagBowl/Resources/Tex/"; rng=np.random.default_rng(11)
def big(s): return ImageFont.truetype(F+"Anton.ttf",int(s))
def txt(s):
    f=ImageFont.truetype(F+"BigShoulders.ttf",int(s))
    try: f.set_variation_by_axes([800]+[72]*(len(f.get_variation_axes())-1))
    except Exception: pass
    return f
def noise(h,w,cell,oc=4):
    a=np.zeros((h,w)); k=1
    for o in range(oc):
        c=max(2,cell/2**o); n=rng.random((int(h/c)+3,int(w/c)+3)); a+=k*zoom(n,(c),order=1)[:h,:w] if c>=2 else 0; k*=.55
    a-=a.min(); return a/a.max()
def metal(w,h,paint,rust=.5):
    p=np.array(paint)/255.; n=noise(h,w,260,6); m=noise(h,w,60,4); a=np.ones((h,w,3))*p; a*=(.82+.3*noise(h,w,400,3))[...,None]
    ys=np.linspace(0,1,h)[:,None]; xs=np.linspace(0,1,w)[None]; e=np.minimum(np.minimum(xs,1-xs)*w/h,np.minimum(ys,1-ys)*1.); edge=np.exp(-e/.06)
    v=n*.7+m*.3+edge*.34; t=1-rust*.62
    chip=np.clip((v-t+.05)*40,0,1)[...,None]; ru=np.clip((v-t)*40,0,1)[...,None]
    a=a*(1-chip)+np.array([.55,.52,.47])*chip; g=noise(h,w,30,4)[...,None]; rc=np.array([.30,.13,.055])*(1-g)+np.array([.62,.29,.10])*g; a=a*(1-ru)+rc*ru
    d=gaussian_filter(noise(h,w,24,3),(26,1)); a*=(.86+.28*d/d.max())[...,None]
    im=Image.fromarray((np.clip(a,0,1)*255).astype('uint8')); dr=ImageDraw.Draw(im,'RGBA')
    for i in range(46):
        x,y=rng.integers(0,w),rng.integers(0,h); q=rng.normal(size=2)*90; dr.line((x,y,x+q[0]*1.6,y+q[1]*.6),fill=(225,215,200,int(rng.integers(25,85))),width=int(rng.integers(1,3)))
    return im

import sys,os; O=sys.argv[1]; os.makedirs(O,exist_ok=True); W,H=1320,1020
for i,c in enumerate([(66,92,98),(112,48,32),(140,104,38),(74,84,58),(58,72,104),(104,96,86)]):
    im=metal(W,H,c,.33); sh=Image.new("L",(W,H),0); ImageDraw.Draw(sh).rounded_rectangle((90,130,W-90,H-60),130,fill=214); sh=sh.filter(ImageFilter.GaussianBlur(62)); Image.composite(Image.new("RGB",(W,H),tuple(int(v*.30) for v in c)),im,sh).save(f"{O}/p{i}.png")
b=metal(3300,300,(176,122,22),.46); b.save(O+"/beam.png")
for i,c in enumerate([(214,150,30),(196,62,28),(30,130,160),(74,132,36),(122,72,170),(48,92,176),(190,44,70)]): metal(500,500,c,.26).save(f"{O}/c{i}.png")
R="C:/Users/John/Documents/Unity Creations/Crash Crew/Slag/Assets/SlagBowl/Resources/Tex/"; fs=np.array(Image.open(R+"fx_firesheet.png").convert("RGBA")).astype(float)/255; r,g=fs[...,0],fs[...,1]; v=np.clip(np.minimum(r,g)*1.3+g*.35,0,1); o=np.stack([np.clip(v*2.6,0,1),np.clip(v*1.5-.18,0,1)**1.2,np.clip(v*1.6-.95,0,1),np.clip(v*2.2,0,1)],-1); Image.fromarray((o*255).astype('uint8')).resize((1024,1024),Image.LANCZOS).save(O+"/../menu_fire.png")
