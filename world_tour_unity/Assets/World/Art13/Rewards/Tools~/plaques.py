import sys, os
from PIL import Image, ImageDraw, ImageFont
FONT='D:/repos/hall_pass/world_tour_unity/Assets/World/Art12/Town12/Fonts/LilitaOne-Regular.ttf'
names={'coffee':'TWINKLE TANGLE','records':'SKIPPY SCRATCH','rec':'WOOFER WOBBLER','rooftop':'SPOTLIGHT SNEAK','club':'FEEDBACK FIEND','theater':'CURTAIN CREEP','arena':'JUMBO JITTER','festival':'BUNTING BUNGLER'}
acc={'coffee':'#ffb066','records':'#ff8a2a','rec':'#4be3ff','rooftop':'#ffe34d','club':'#ff4fa8','theater':'#c4202e','arena':'#7cf08a','festival':'#a78bfa'}
out=sys.argv[1]; os.makedirs(out,exist_ok=True)
for k,n in names.items():
    W,H=512,144; S=2
    im=Image.new('RGBA',(W*S,H*S),'#e8b230'); d=ImageDraw.Draw(im)
    d.rounded_rectangle([14*S,14*S,(W-14)*S,(H-14)*S],radius=22*S,fill='#fbf1cf',outline='#8a5a12',width=5*S)
    d.rounded_rectangle([30*S,(H-34)*S,(W-30)*S,(H-26)*S],radius=4*S,fill=acc[k])
    sz=88
    while True:
        f=ImageFont.truetype(FONT,sz*S); b=d.textbbox((0,0),n,font=f)
        if b[2]-b[0]<(W-80)*S: break
        sz-=2
    w=b[2]-b[0]; h=b[3]-b[1]
    d.text(((W*S-w)/2-b[0],(H-30)*S/2-h/2-b[1]-4*S),n,font=f,fill='#3a2412')
    im.convert('RGB').resize((W,H),Image.LANCZOS).save(os.path.join(out,'trophy_plaque_%s.png'%k))
