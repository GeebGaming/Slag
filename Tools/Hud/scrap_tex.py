"""Flat pictures for the scrap-metal fight display and main menu.  python scrap_tex.py <texture folder for scrap.py> <Resources/Tex>   Needs numpy, scipy and pillow. Then run scrap.py in Blender."""
import sys,os,math; HERE=os.path.dirname(os.path.abspath(__file__)); src=open(HERE+"/../Menu/parts/scenery_tex.py").read(); exec(src[:src.index("import sys,os; O=")])
O,OUT=sys.argv[1],sys.argv[2]; os.makedirs(O,exist_ok=True)
def sign(n,w,h,c,rust=.33,dark=.30,inset=.10):
    """car paint, sooty in the middle so that white paint reads on it"""
    im=metal(w,h,c,rust); q=int(h*inset); sh=Image.new("L",(w,h),0); ImageDraw.Draw(sh).rounded_rectangle((q*1.3,q,w-q*1.3,h-q),h//3,fill=206); sh=sh.filter(ImageFilter.GaussianBlur(h*.07)); Image.composite(Image.new("RGB",(w,h),tuple(int(v*dark) for v in c)),im,sh).save(f"{O}/{n}.png")
sign("sign",1300,560,(66,92,98)); sign("tag",1000,560,(74,84,58)); [sign("tag%d"%i,1000,560,c) for i,c in enumerate(((112,44,32),(58,84,96),(112,92,52),(72,84,56)))]; sign("boss",2600,380,(122,44,30),.4)
for n,c in(("strip0",(84,82,76)),("strip1",(66,92,98)),("strip2",(104,92,62)),("stripgo",(178,66,28))): sign(n,1300,300,c,.36,.46 if n=="stripgo" else .34,.12)
for i,c in enumerate([(88,70,54),(74,80,78),(96,62,44)]): metal(1100,1100,c,.62).save(f"{O}/fender{i}.png")
metal(2400,200,(82,70,56),.55).save(O+"/rail.png"); metal(500,500,(236,234,228),.20).save(O+"/capw.png")

S=768; yy,xx=np.mgrid[0:S,0:S]; u=(xx-S/2+.5)/(S/2); v=(yy-S/2+.5)/(S/2); r=np.hypot(u,v)
def out(n,rgb,a): Image.fromarray((np.clip(np.dstack([rgb if rgb.ndim==3 else np.dstack([rgb]*3),a]),0,1)*255).astype('uint8')).save(f"{OUT}/{n}.png")
def worn(im,amount=.5):
    a=np.array(im).astype(float)/255; n=noise(S,S,34,5); return a*np.clip((n-.16-amount*.22)*9,.25,1)
# the face of every dial: soot, a little rust creeping in from the rim
n=noise(S,S,240,6); f=noise(S,S,40,4); base=np.array([.066,.060,.054])*(.75+.6*n)[...,None]; ru=np.clip((n*.6+f*.4+np.clip(r-.55,0,1)*1.05-.80)*9,0,1)[...,None]; base=base*(1-ru)+np.array([.27,.125,.055])*(.55+.7*f)[...,None]*ru; base*=(1-.45*np.clip(r-.72,0,1)/.28)[...,None]; out("hud_face",base,np.clip((.985-r)*S/3,0,1))
W=(255,255,255,255)
def paint(draw): im=Image.new("L",(S*2,S*2),0); draw(ImageDraw.Draw(im)); return im.resize((S,S),Image.LANCZOS)
def pt(a,k): a=math.radians(a); return S+math.sin(a)*k*S,S-math.cos(a)*k*S
def ticks(d,a0,a1,n,big,r0,r1,r2,w,skip=lambda i:False):
    for i in range(n+1):
        if skip(i): continue
        a=a0+(a1-a0)*i/n; b=i%big==0; d.line([pt(a,r0),pt(a,r2 if b else r1)],fill=255,width=w*2 if b else w)
# speedometer: 0 to 140 over 270 degrees, the last part red
def nums(d,red):
    for i in range(8):
        if (i>=6)!=red: continue
        t=str(i*20); x,y=pt(-135+270*i/7,.60); d.text((x,y),t,font=big(150 if i<5 else 128),fill=255,anchor="mm")
for red in(False,True): im=paint(lambda d:(ticks(d,-135,135,28,4,.90,.80,.745,11,lambda i:(i>=23)!=red),nums(d,red))); out("hud_speed_red" if red else "hud_speed",np.ones((S,S)),worn(im))
im=paint(lambda d:[d.ellipse((S-S*q,S-S*q,S+S*q,S+S*q),outline=255,width=7) for q in(.34,.68)]+[d.line([pt(a,.06),pt(a,.94)],fill=255,width=5) for a in(0,90,180,270)]); out("hud_grid",np.ones((S,S)),worn(im,.9))
# the car on the armor dial, sprayed through a stencil
c=Image.open(OUT+"/ui_car_top.png").convert("RGBA").resize((S,S),Image.LANCZOS).split()[3]; a=np.array(c).astype(float)/255; a=np.where(a>.6,a,a*1.15); sp=rng.random((S,S)); soft=gaussian_filter(a,5); out("hud_stencil",np.ones((S,S)),np.clip(worn(Image.fromarray((a*255).astype('uint8')),.35)+(soft*(1-a)*.5>sp*.55)*.35,0,1))
# old glass: smears, dust in the lower edge, scratches, one crack
g=noise(S,S,300,5); sm=gaussian_filter(noise(S,S,70,4),(3,16)); al=np.clip((sm-.52)*.42,0,.10)+np.clip(r-.62,0,1)**2*.55*f*np.clip(v+.55,0,1); L=Image.new("L",(S,S),0); d=ImageDraw.Draw(L)
for i in range(26): x,y=rng.integers(0,S,2); q=rng.normal(size=2)*70; d.line((x,y,x+q[0],y+q[1]),fill=int(rng.integers(20,62)),width=1)
sh=np.clip(1-np.hypot(u+.38,(v+.50)*1.25)/.55,0,1)**1.6*.15; al=al+np.array(L)/255+sh; out("hud_dirt",np.array([.86,.80,.70])*np.ones((S,S,1)),np.clip(al,0,.6)*np.clip((.97-r)*S/3,0,1))
def crack(sx,sy,seed):
    q=np.random.default_rng(seed); L=Image.new("L",(S*2,S*2),0); d=ImageDraw.Draw(L)
    for k in range(7):
        a=q.uniform(0,math.tau); x,y=sx*S*2,sy*S*2; w=5
        for j in range(int(q.integers(5,14))): nx=x+math.cos(a)*q.uniform(24,64); ny=y+math.sin(a)*q.uniform(24,64); d.line((x,y,nx,ny),fill=int(255-j*12),width=max(1,int(w))); a+=q.normal()*.38; x,y=nx,ny; w*=.86
    return np.array(L.resize((S,S),Image.LANCZOS))/255.
out("hud_crack",np.array([.95,.92,.86])*np.ones((S,S,1)),crack(.76,.24,5)*.62*np.clip((.97-r)*S/3,0,1))
# a brushed smear of soot to put text on
h,w=128,512; a=noise(h,w,60,5); X=np.linspace(-1,1,w)[None]; Y=np.linspace(-1,1,h)[:,None]; m=np.clip((1-np.abs(X)**3-(.1+.2*a))*5,0,1)*np.clip((1-np.abs(Y)**2.4-(.05+.42*a))*4,0,1); im=np.dstack([np.full((h,w),.050),np.full((h,w),.044),np.full((h,w),.040),m*.9]); Image.fromarray((im*255).astype('uint8')).save(OUT+"/hud_smear.png")
