# pair.py out shot shot ... : big two-column sheet of build/shots pictures
import sys; from PIL import Image,ImageDraw
L=sys.argv[2:]; w,h=1000,562; s=Image.new('RGB',(2*w,h*(-(-len(L)//2))))
for i,k in enumerate(L):
    im=Image.open(f'build/shots/{k}.jpg').resize((w,h)); ImageDraw.Draw(im).text((8,8),k,fill='yellow'); s.paste(im,(i%2*w,i//2*h))
s.save(f'build/shots/{sys.argv[1]}.jpg',quality=87)
