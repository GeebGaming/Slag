"""Before and after sheet: python beforeafter.py out.jpg name:old.jpg:new.jpg ..."""
import sys
from PIL import Image, ImageDraw, ImageFont
W,H,G,T=620,349,8,34; L=[a.split(':') for a in sys.argv[2:]]; C=2; R=-(-len(L)//C); F=ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',21)
s=Image.new('RGB',(C*(2*W+3*G),R*(H+T+G)),(24,24,26)); d=ImageDraw.Draw(s)
for i,(n,a,b) in enumerate(L):
    x=i%C*(2*W+3*G)+G; y=i//C*(H+T+G)
    for j,(p,w) in enumerate(((a,'before'),(b,'after'))): s.paste(Image.open(p).convert('RGB').resize((W,H),Image.LANCZOS),(x+j*(W+G),y+T)); d.text((x+j*(W+G)+4,y+6),n+'  '+w,font=F,fill=(235,225,205) if j else (150,150,150))
s.save(sys.argv[1],quality=88)
