# 該隱「化血」蟄伏序列圖烘焙（2026-12-20，作者選 B「化為血雨」）。全部對齊 idle 第 1 幀的 256 畫布。
#   dormant_in   ＝由頭頂往下侵蝕、碎成血滴落下（melt2_sim.rain_seq）
#   dormant_out  ＝dormant_in 倒放（血滴往上飛回、拼成人形）
#   dormant_loop ＝腳下血面一個小鼓包緩慢起伏（12 張；地上的血泊本體由 BloodlineBloodPool 畫，這裡只是「人在這裡」的一點起伏，也讓蟄伏有可量的幾何）
#   dormant_burst＝被打斷時往外噴的血點（10 張，獨立物件 PlayerDormantBurst 播）
import os, numpy as np
from PIL import Image
import melt2_sim as M2
OUT='../../../../TempImage/remake_Cain/dormant_bake/'
SEQ='../../../../DipanProj_Main/Assets/GameAssets/Main/Characters/SequenceImage/Bloodborn/Cain/'
rng=np.random.default_rng(21)
def save(fr,name,dst):
    os.makedirs(dst,exist_ok=True)
    for i,f in enumerate(fr):
        Image.fromarray((np.clip(f,0,1)*255+0.5).astype(np.uint8)).save(f'{dst}/Cain-{name}_{i+1:02d}.png')
IN=M2.rain_seq()
# 最後幾張可能已經全空（血滴都落地了）：保留到最後一張還有東西的為止
while IN and IN[-1][...,3].max()<0.05: IN.pop()
OUTF=IN[::-1]
H=W=256; G=M2.GROUND; CX=M2.CX
YY,XX=np.mgrid[0:H,0:W].astype(np.float32)
BD=np.array([0.10,0.0,0.012]); BL=np.array([0.55,0.02,0.05]); SH=np.array([1.0,0.6,0.6])
# dormant_loop：人已經整個化進血泊，地上的血全由 BloodlineBloodPool 畫，這組圖**幾乎全透明**。
# 2026-12-20 實機：第一版畫了一個暗紅小鼓包＋反光，作者看到「化完後血池上有一塊紅色」＝就是它（跟血泊不同色、像異物）→ 拿掉。
# 只留腳下一個 alpha 12/255 的淡橢圓：剛好過 PlayerSpriteLibrary 的可見門檻（alpha>10），可見框／幾何量得到（量不到會失效），疊在血泊上看不見。
LOOP=[]
d=((XX-CX)/18)**2+((YY-(G-2))/3)**2
la=np.where(d<=1,12/255,0).astype(np.float32)
for i in range(12):
    LOOP.append(np.dstack([np.broadcast_to(BD,(H,W,3)).astype(np.float32),la]))
BURST=[]
parts=[]
for k in range(40):
    ang=rng.uniform(np.pi*0.1,np.pi*0.9); sp=rng.uniform(60,150); side=rng.choice([-1,1])
    parts.append((CX+rng.uniform(-14,14),G-rng.uniform(20,90),np.cos(ang)*sp*side,-np.sin(ang)*sp*0.8,rng.uniform(1,2.2)))
for f in range(10):
    t=f/12; img=np.zeros((H,W,4),np.float32)
    for x0,y0,vx,vy,s in parts:
        x=x0+vx*t; y=y0+vy*t+300*t*t
        if y>G: continue
        r=int(np.ceil(s)); xi,yi=int(x),int(y)
        for dy in range(-r,r+1):
            for dx in range(-r,r+1):
                if dx*dx+dy*dy<=s*s and 0<=xi+dx<W and 0<=yi+dy<H:
                    img[yi+dy,xi+dx,:3]=BL*(1.4 if dy<0 else 1.0); img[yi+dy,xi+dx,3]=1-f/14
    BURST.append(img)
for name,fr in (('dormant_in',IN),('dormant_out',OUTF),('dormant_loop',LOOP),('dormant_burst',BURST)):
    save(fr,name,OUT+name); print(name,len(fr))
