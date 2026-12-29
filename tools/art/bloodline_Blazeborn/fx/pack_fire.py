# 把烤好的火（綠通道、線性）縮小、編碼成單通道、裁框、排進 2048 圖集；輸出 PNG＋影格表
import numpy as np,cv2,glob,os
W,H=960,900; out='tex/'; lines=[]; sheets=[]
def load(p): return np.memmap(p,np.float32,'r').reshape(-1,H,W)
S=load('b/s.raw'); D=load('b/d.raw'); items=[]
def add(layer,i,img,sc,rm):
    w,h=int(round(W*sc)),int(round(H*sc)); q=cv2.resize(np.asarray(img),(w,h),interpolation=cv2.INTER_AREA); e=np.clip(q/rm,0,1)**.4; e=np.where(e<.045,0,e); u=(e*255+.5).astype(np.uint8)
    ys,xs=np.nonzero(u>18); 
    if len(ys)<12: items.append((layer,i,None,0,0,sc)); return
    x0,x1,y0,y1=xs.min(),xs.max()+1,ys.min(),ys.max()+1; items.append((layer,i,u[y0:y1,x0:x1],x0,y0,sc))
for i in range(len(S)//2): add('F',i,S[2*i],.8,2.1); add('B',i,S[2*i+1],.8,2.1)
for i in range(len(D)): add('D',i,D[i],.55,5.)
def pack(its,name,size=2048,pad=2):
    order=sorted([k for k in its if k[2] is not None],key=lambda k:-k[2].shape[0]); shs=[]; pos={}
    for k in order:
        h,w=k[2].shape; ok=False
        for si,(im,shelves) in enumerate(shs):
            for sh in shelves:
                if sh[1]>=h and sh[2]+w+pad<=size: x,y=sh[2],sh[0]; sh[2]+=w+pad; ok=True; break
            if not ok:
                y=shelves[-1][0]+shelves[-1][1]+pad if shelves else pad
                if y+h+pad<=size: shelves.append([y,h,pad+w+pad]); x=pad; ok=True
            if ok: break
        if not ok: shs.append([np.zeros((size,size),np.uint8),[[pad,h,pad+w+pad]]]); si=len(shs)-1; x,y=pad,pad
        shs[si][0][y:y+h,x:x+w]=k[2]; pos[k[:2]]=(si,x,y,w,h)
    for si,(im,shelves) in enumerate(shs):
        hh=-(-(shelves[-1][0]+shelves[-1][1]+pad)//4)*4; im=im[:hh]; p=f'{out}{name}_{si}.png'; cv2.imwrite(p,im,[cv2.IMWRITE_PNG_COMPRESSION,9]); print(p,im.shape,os.path.getsize(p)//1024,'KB','BC4',im.size//2048,'KB')
    return pos,[im.shape for im,_ in shs],[-(-(s[-1][0]+s[-1][1]+pad)//4)*4 for _,s in shs]
for f in glob.glob('tex/*.png'): os.remove(f)
P={}; HH={}
for nm,ls in(('spiral','FB'),('dragon','D')):
    pos,_,hs=pack([k for k in items if k[0] in ls],nm); P.update({k:(nm,)+v for k,v in pos.items()}); HH[nm]=hs
txt=['# 焚天龍影 影格表（pack_fire.py 產生，勿手改）。圖層(F 捲火前/B 捲火後/D 火球與龍),第幾格,圖集,x,y,w,h（圖集像素，y 由上往下）,左,上（畫布像素 960x900、腳底中心＝390,800、角色高 225）,縮放,圖集寬,圖集高']
for k in items:
    if k[:2] in P:
        nm,si,x,y,w,h=P[k[:2]]; txt.append(f'{k[0]},{k[1]},{nm}_{si},{x},{y},{w},{h},{k[3]/k[5]:.2f},{k[4]/k[5]:.2f},{k[5]},2048,{HH[nm][si]}')
open('tex/frames.txt','w').write('\n'.join(txt)+'\n'); print(len(S)//2,len(D),len(txt)-1,HH)
