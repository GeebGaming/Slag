import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from scipy.ndimage import gaussian_filter, zoom
R="C:/Users/John/Documents/Unity Creations/Crash Crew/Slag/"; F=R+"Assets/SlagBowl/Resources/Fonts/"; T=R+"Assets/SlagBowl/Resources/Tex/"; rng=np.random.default_rng(7)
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
def wrap(d,s,f,w):
    L=[];c=""
    for x in s.split():
        if d.textlength((c+" "+x).strip(),font=f)>w: L.append(c); c=x
        else: c=(c+" "+x).strip()
    return L+[c]
def stencil(base,draw):
    """paint put on by hand: slightly soft, worn through in places"""
    l=Image.new("RGBA",base.size,(0,0,0,0)); draw(ImageDraw.Draw(l)); a=np.array(l).astype(float); h,w=a.shape[:2]; wear=np.clip((noise(h,w,46,5)-.2)*9,1.0 if base.size[0]<600 else .8,1); a[...,3]*=wear
    s=Image.fromarray(np.stack([a[...,3]*0]*3+[a[...,3]*.75],-1).astype('uint8')).filter(ImageFilter.GaussianBlur(7)); base=base.convert("RGBA"); base.alpha_composite(s); base.alpha_composite(Image.fromarray(a.astype('uint8'))); return base.convert("RGB")
W,H=1640,1160; U=400
WHITE=(244,238,224); GOLD=(255,184,56)
def sign(name,paint,rank,rc,title,body,sets,unlock,own):
    im=metal(W,H,paint,.33); sh=Image.new("L",(W,H),0); ImageDraw.Draw(sh).rounded_rectangle((120,190,W-120,H-70),160,fill=150); sh=sh.filter(ImageFilter.GaussianBlur(80)); im=Image.composite(Image.new("RGB",(W,H),(17,14,12)),im,sh)
    def draw(d):
        y=108; f=txt(92); d.text((W/2-20 if own else W/2,y),rank,font=f,fill=rc,anchor="ra" if own else "ma"); 
        if own: d.text((W/2+20,y),own,font=f,fill=(205,196,180))
        y=205; f=big(196)
        while d.textlength(title,font=f)>W-300: f=big(f.size-4)
        d.text((W/2,y),title,font=f,fill=WHITE,anchor="ma"); y+=262
        f=txt(110); L=wrap(d,body,f,W-330)
        for q in L: d.text((W/2,y),q,font=f,fill=(232,225,210),anchor="ma"); y+=112
        y=H-150-len(sets)*98-(104 if unlock else 0)
        for n,c,have,of in sets:
            f=txt(92); tw=d.textlength(n,font=f); tot=tw+40+of*34+20; x=W/2-tot/2; d.text((x,y),n,font=f,fill=c); x+=tw+44
            for i in range(of):   # tally strokes, as if counted off with a paint brush
                k=c if i<have else WHITE if i==have else (110,102,92); d.line((x+10+rng.integers(-3,4),y+20,x+rng.integers(-3,4),y+92),fill=k,width=17); x+=34+(14 if i==2 else 0)
            y+=98
        if unlock:
            f=txt(94)
            while d.textlength(unlock,font=f)>W-330: f=txt(f.size-2)
            d.text((W/2,y+4),unlock,font=f,fill=GOLD,anchor="ma")
    stencil(im,draw).save(f"tex/{name}.png")
BL=(110,196,255); OR=(255,120,72); GR=(138,220,70); CY=(112,205,255)
if __name__=="__main__":
    sign("s0",(66,92,98),"RARE",BL,"WRECKING FLAIL","Tow a spiked ball. The faster it swings, the harder it hits",[("WRECKING BALL",OR,2,6)],"UNLOCKS: ramming gives 12 turbo","GOT 1")
    sign("s1",(112,48,32),"RARE",BL,"SCORCHED TIRES","Turbo leaves a trail of fire",[("SIDEWAYS",CY,2,6),("DIRTY TRICKS",GR,3,6)],"UNLOCKS: +25% damage after a drift","GOT 1")
    sign("s2",(140,104,38),"WEAPON",(120,232,170),"SIEGE CANNON","+35% damage and one more charge",[("LEVEL",(120,232,170),1,4)],"","LEVEL 1")
    b=metal(6800,330,(176,122,22),.5); b=stencil(b,lambda d:(d.text((640,165),"FIGHT WON",font=big(250),fill=(24,19,14),anchor="lm"),d.text((1780,170),"ARMOR +8%.  PICK ONE PART TO BOLT ON",font=txt(150),fill=(24,19,14),anchor="lm"))); b.save("tex/beam.png")
    def face(name,f,s=700):
        n=noise(s,s,200,5); a=np.stack([20+18*n,18+15*n,16+12*n],-1); im=Image.fromarray(a.astype('uint8')); f(ImageDraw.Draw(im)); im.save(f"tex/{name}.png")
    def arm(d):
        import math
        for i in range(41):
            t=math.radians(225-i*270/40); c=(235,70,50) if i<10 else WHITE; r=300; k=54 if i%4==0 else 28; d.line((350+r*math.cos(t),350-r*math.sin(t),350+(r-k)*math.cos(t),350-(r-k)*math.sin(t)),fill=c,width=12 if i%4==0 else 6)
        d.text((350,555),"249",font=big(130),fill=WHITE,anchor="mm"); d.text((350,225),"ARMOR",font=txt(74),fill=(190,180,165),anchor="mm")
    face("d0",arm)
    def scr(d):
        d.text((350,170),"SCRAP",font=txt(90),fill=GOLD,anchor="mm")
        for i,c in enumerate("0145"): x=95+i*130; d.rounded_rectangle((x,250,x+120,480),16,fill=(8,7,6)); d.text((x+60,362),c,font=big(180),fill=GOLD if i else (90,72,44),anchor="mm")
    face("d1",scr)
    def key(a,b): 
        def f(d): d.text((350,290),a,font=big(150),fill=WHITE,anchor="mm"); d.text((350,465),b,font=txt(110),fill=GOLD,anchor="mm")
        return f
    face("k0",key("REROLL","15 SCRAP")); face("k1",key("SKIP","+20 SCRAP"))
    for i,(n,c,v) in enumerate([("BULLET|STORM",(214,150,30),"4/6"),("DIRTY|TRICKS",(74,132,36),"3/6"),("WRECKING|BALL",(176,58,30),"2/3"),("SIDE|WAYS",(36,104,156),"2/3")]):
        im=metal(500,500,c,.28)
        def f(d):
            p,q=n.split("|"); d.text((250,96),p,font=txt(88),fill=WHITE,anchor="mm"); d.text((250,186),q,font=txt(88),fill=WHITE,anchor="mm"); d.text((250,345),v,font=big(180),fill=WHITE,anchor="mm")
        stencil(im,f).save(f"tex/c{i}.png")
    p=Image.new("RGBA",(1200,200),(0,0,0,0)); d=ImageDraw.Draw(p); d.text((600,100),"BOLT IT ON",font=big(150),fill=(255,176,48),anchor="mm"); p.save("tex/go.png")
    g=Image.open(R+"DevBridge/arena_built1.jpg").convert("RGB").crop((0,0,958,538)).resize((1920,1080),Image.LANCZOS); a=np.array(g).astype(float); a=gaussian_filter(a,(6,6,0)); a=a*.5*np.array([1.05,.95,.82])+np.linspace(4,26,1080)[:,None,None]*np.array([1,.62,.4]); a+=rng.normal(size=a.shape[:2])[...,None]*2.2; Image.fromarray(np.clip(a,0,255).astype('uint8')).save("tex/bg.png")
    fs=np.array(Image.open(T+"fx_firesheet.png").convert("RGBA")).astype(float)/255; q=fs[:256*3,:256*3]; print("fire channels",fs.reshape(-1,4).mean(0),fs.reshape(-1,4).max(0))
    r,gn=fs[...,0],fs[...,1]; v=np.clip(np.minimum(r,gn)*1.3+gn*.35,0,1); o=np.stack([np.clip(v*2.6,0,1),np.clip(v*1.5-.18,0,1)**1.2,np.clip(v*1.6-.95,0,1),np.clip(v*2.2,0,1)],-1); Image.fromarray((o*255).astype('uint8')).save("tex/fire.png")
    S=Image.new("RGB",(1640,1500)); [S.paste(Image.open(f"tex/s{i}.png").resize((820,580)),(i%2*820,i//2*580)) for i in range(3)]; [S.paste(Image.open(f"tex/{n}.png").resize((270,270)),(820+(i%3)*272,580+i//3*272)) for i,n in enumerate(["d0","d1","k0","k1","c0","c2"])]; S.paste(Image.open("tex/beam.png").resize((1640,80)),(0,1200)); S.save("tex_sheet.png")
