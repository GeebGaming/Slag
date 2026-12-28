"""sheet.py out.jpg columns width a.jpg b.jpg ...  puts pictures side by side"""
import sys; from PIL import Image
o,c,w=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]); I=[Image.open(f).convert('RGB') for f in sys.argv[4:]]; h=int(w*I[0].height/I[0].width); S=Image.new('RGB',(w*c,h*((len(I)+c-1)//c)))
for i,m in enumerate(I): S.paste(m.resize((w,h),Image.LANCZOS),(i%c*w,i//c*h))
S.save(o,quality=92)
