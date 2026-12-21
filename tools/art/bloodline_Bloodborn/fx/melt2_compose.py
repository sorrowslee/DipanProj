# A／B 兩種化血並排合成（血泊沿用 cain_fx_sim 的 render_ground）：站著→化血→血泊 1 秒→湧出→站著，再一次被打斷噴血。
import numpy as np, subprocess, tempfile
from PIL import Image
import cain_fx_sim as S, melt2_sim as M2
A=M2.sink_seq(); B=M2.rain_seq()
def run(seqfr, cx, img_list_append, t0):
    pass
FPS=24; SPF=2; W=S.W
def scenario(MELT):
    n=len(MELT); plan=[('idle',i) for i in range(12)]+[('melt',i) for i in range(n)]+[('loop',0)]*12+[('melt',n-1-i) for i in range(n)]+[('idle',i) for i in range(10)]
    plan+=[('idle',i) for i in range(4)]+[('melt',i) for i in range(n)]+[('loop',0)]*4+[('burst',i) for i in range(10)]+[('idle',i) for i in range(6)]
    return plan
def render(MELT,cx,t,kind,i,bt,parts,bub):
    n=len(MELT); img=S.FLOOR.copy()
    mp=i/(n-1) if kind=='melt' else (1.0 if kind=='loop' else 0.0)
    sc=1+0.30*S.smooth(mp) if kind!='burst' else 1+0.30*max(0,1-bt*6)
    S.render_ground(img,cx,S.GY-2,t,sc,[],bub)
    S.shadow(img,cx,S.GY,alpha=0.35*(1-mp))
    if kind=='idle' or kind=='burst': S.blit(img,S.IDLE[i%len(S.IDLE)],cx,S.GY)
    elif kind=='melt':
        f=MELT[i]
        if f[...,3].max()>0.05:
            # 角色層用原圖的腳底對位（沉下去時 bbox 會變，不能用 feet()）
            ox=int(round(cx-M2.CX)); oy=int(round(S.GY-M2.GROUND)); h,w,_=f.shape
            X0,Y0=max(ox,0),max(oy,0); X1,Y1=min(ox+w,W),min(oy+h,S.H)
            s=f[Y0-oy:Y1-oy,X0-ox:X1-ox]; a=s[...,3:4]; img[Y0:Y1,X0:X1]=s[...,:3]*a+img[Y0:Y1,X0:X1]*(1-a)
    if kind=='burst': S.draw_splash(img,cx,S.GY-30,parts,bt)
    return img
frames=[]
pa=S.scenario if False else None
planA=scenario(A); planB=scenario(B); L=max(len(planA),len(planB))
partsA=S.splash_particles(); partsB=S.splash_particles(); t=0.0; bubA=[]; bubB=[]
for k in range(L):
    for sub in range(SPF):
        t+=1/FPS; row=[]
        for plan,MELT,parts,bub in ((planA,A,partsA,bubA),(planB,B,partsB,bubB)):
            kind,i=plan[min(k,len(plan)-1)]
            if kind in('melt','loop') and np.random.random()<0.2: bub.append([150+np.random.uniform(-50,50),S.GY-2+np.random.uniform(-14,14),np.random.uniform(2,4),0.0])
            for b in bub: b[3]+=1/(FPS*0.5)
            bub[:]=[b for b in bub if b[3]<=1]
            bt=(i*SPF+sub)/FPS if kind=='burst' else -1
            row.append(render(MELT,150,t,kind,i,bt,parts,bub)[40:200,40:260])
        img=np.concatenate(row,1)
        frames.append(Image.fromarray((np.clip(img,0,1)*255).astype(np.uint8)).resize((img.shape[1]*2,img.shape[0]*2),Image.NEAREST))
d=tempfile.mkdtemp()
for i,f in enumerate(frames): f.save(f'{d}/{i:04d}.png')
OUT='../../../../TempImage/remake_Cain/fx/'
subprocess.run(['ffmpeg','-y','-loglevel','error','-framerate',str(FPS),'-i',f'{d}/%04d.png','-c:v','libx264','-preset','veryfast','-pix_fmt','yuv420p','-crf','18',OUT+'cain_melt_AB_v1.mp4'],check=True)
keys=[frames[i] for i in range(0,len(frames),len(frames)//8)][:8]
sh=Image.new('RGB',(keys[0].width*2,keys[0].height*4))
for j,f in enumerate(keys): sh.paste(f,((j%2)*f.width,(j//2)*f.height))
sh.resize((sh.width//2,sh.height//2)).save(OUT+'cain_melt_AB_keys_v1.png'); print(len(frames))
