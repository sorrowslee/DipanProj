# 對話框裡的小鬼臉圖示（龍奴 Q 版：雙角、亂髮、擠眼、吐舌頭），程式畫，輸出 gpt/icon_face.png
from PIL import Image, ImageDraw
import math
S=1400; im=Image.new('RGBA',(S,S),(0,0,0,0)); d=ImageDraw.Draw(im)
INK=(20,20,20,255); SKIN=(240,214,204,255); HAIR=(46,40,42,255); RED=(214,52,52,255); HORN=(158,130,118,255); W=36
C=(700,830)
def P(a,r,sx=1,sy=1): t=math.radians(a); return (C[0]+r*sx*math.cos(t),C[1]+r*sy*math.sin(t))
def bez(a,b,c,n=24): return [tuple((1-t)**2*a[i]+2*t*(1-t)*b[i]+t*t*c[i] for i in (0,1)) for t in [k/n for k in range(n+1)]]
def shape(p,f): d.polygon(p,fill=f); d.line(p+p[:2],fill=INK,width=W,joint='curve')
for m in (1,-1):                                                         # 彎角（左右鏡射）
    X=lambda x:C[0]+m*(x-C[0])
    out=bez((X(1130),560),(X(1330),330),(X(1120),40)); inn=bez((X(1120),40),(X(1130),280),(X(880),420))
    shape(out+inn,HORN)
    tip=out[14:]+inn[:11]; d.polygon(tip,fill=RED); d.line(out,fill=INK,width=W,joint='curve'); d.line(inn,fill=INK,width=W,joint='curve')
spk=[]                                                                   # 亂髮：外圈尖刺
for i,a in enumerate(range(150,391,12)): spk.append(P(a,610 if i%2 else 480,1.04,1))
shape(spk+[P(60,430),P(120,430)],HAIR)
R=450; d.ellipse([C[0]-R,C[1]-R+20,C[0]+R,C[1]+R+20],fill=SKIN,outline=INK,width=W)
top=[P(a,R+4) for a in range(192,349,4)]                                 # 瀏海
shape(top+[(1080,800),(985,650),(900,790),(800,600),(690,800),(590,610),(500,790),(415,650),(320,800)],HAIR)
for pts in ([(395,800),(600,890),(395,980)],[(1005,800),(800,890),(1005,980)]): d.line(pts,fill=INK,width=58,joint='curve')   # 擠眼 > <
for x in (370,1030): d.ellipse([x-85,1015,x+85,1090],fill=(236,130,130,190))
mouth=[(500,1010)]+bez((500,1010),(700,1080),(900,1010))+bez((900,1010),(880,1230),(700,1230))+bez((700,1230),(520,1230),(500,1010))
shape(mouth,(120,30,42,255))
d.rounded_rectangle([590,1100,810,1375],105,fill=(240,96,110,255),outline=INK,width=W)                                          # 大舌頭
d.line([(700,1130),(700,1270)],fill=(176,50,66,255),width=22)
im=im.crop(im.getbbox()); im.resize((480,int(480*im.height/im.width)),Image.LANCZOS).save('gpt/icon_face.png')
