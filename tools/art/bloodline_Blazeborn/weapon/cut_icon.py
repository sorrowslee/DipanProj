# 尼德霍格之怒 icon 去背（灰底有噪點）：同 cut_icon_tear_v2 的做法＝低階曲面估背景＋連通區挖掉
import cv2,numpy as np
a=cv2.imread('icon_gpt.png')[:,:,:3].astype(np.float32); h,w=a.shape[:2]
yy,xx=np.mgrid[0:h,0:w].astype(np.float32); X=np.stack([np.ones_like(xx),xx/w,yy/h,(xx/w)**2,(yy/h)**2,xx*yy/w/h],-1); m=np.zeros((h,w),bool); b=14; m[:b]=m[-b:]=1; m[:,:b]=m[:,-b:]=1
bg=np.stack([X@np.linalg.lstsq(X[m],a[...,c][m],rcond=None)[0] for c in range(3)],-1); print('bg',bg.min((0,1)),bg.max((0,1)))
s=cv2.GaussianBlur(a,(0,0),1.4); d=np.sqrt(((s-bg)**2).sum(-1)); sat=s.max(-1)-s.min(-1); isbg=((d<20)&(sat<12)).astype(np.uint8)
n,l,st,_=cv2.connectedComponentsWithStats(isbg,connectivity=4); keep=np.zeros_like(isbg)
for k in range(1,n):
    x,y,ww,hh,ar=st[k]; border=x==0 or y==0 or x+ww==w or y+hh==h
    if border or ar>900: keep[l==k]=1
    if ar>300: print(st[k],border)
al=1-keep.astype(np.float32); al=cv2.erode(al,np.ones((3,3))); al=cv2.GaussianBlur(al,(0,0),.9)
n,l,st,_=cv2.connectedComponentsWithStats((al>.5).astype(np.uint8)); big=np.isin(l,[k for k in range(1,n) if st[k,4]>3000]); al*=cv2.dilate(big.astype(np.uint8),np.ones((5,5)))
ys,xs=np.where(al>.5); c=np.dstack([a/255*al[...,None],al])[ys.min():ys.max()+1,xs.min():xs.max()+1]; k=462/max(c.shape[:2]); c=cv2.resize(c,None,fx=k,fy=k,interpolation=cv2.INTER_AREA)
o=np.zeros((500,500,4),np.float32); y=(500-c.shape[0])//2;x=(500-c.shape[1])//2; o[y:y+c.shape[0],x:x+c.shape[1]]=c; o[...,:3]/=np.maximum(o[...,3:],1e-3); cv2.imwrite('/mnt/user-data/outputs/nw_pkg/icon_nidhoggwrath.png',(o*255+.5).clip(0,255).astype(np.uint8))
def on(i,bgc): return i[...,:3]*i[...,3:]+np.float32(bgc)*(1-i[...,3:])
R=[o]+[cv2.imread(f'old/icon_{n}.png',-1).astype(np.float32)/255 for n in('hanbaseal','firestaff','yinglongtear')]
top=np.hstack([on(o,(.17,.16,.15)),on(o,(.85,.88,.9))]+[on(r,(.17,.16,.15)) for r in R[1:3]]); sm=np.full((84,2000,3),.15,np.float32)
for j,i in enumerate(R): sm[10:74,20+j*90:84+j*90]=cv2.resize(on(i,(.17,.16,.15)),(64,64),interpolation=cv2.INTER_AREA)
cv2.imwrite('ic.jpg',(np.vstack([top,sm])*255).astype(np.uint8),[1,93])
