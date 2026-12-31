import re,sys
from PIL import Image, ImageDraw
g=re.search(r"'(.*)'",open('build/env.sh').read()).group(1).replace('/c/','C:/',1)+"/game/"; n=sys.argv[2:]; s=Image.new("RGB",(1800,507*(-(-len(n)//2))))
for i,k in enumerate(n):
    im=Image.open((g+f"probe_{k}.jpg") if not k.startswith('@') else f"build/shots/{k[1:]}.jpg").resize((900,506),Image.LANCZOS); ImageDraw.Draw(im).text((8,8),k,fill="yellow"); s.paste(im,(i%2*900,i//2*507))
s.save(sys.argv[1],quality=87)
