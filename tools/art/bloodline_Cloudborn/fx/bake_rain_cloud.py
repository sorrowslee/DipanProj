# 白底烏雲 → 1024×512 straight-alpha（顏色往外擴，免得邊緣發白）
import cv2,numpy as np
a=cv2.imread('/mnt/user-data/uploads/DipanProj/TempImage/remake_Cloudborn_fx/src/storm_cloud.png')[:,:,:3].astype(np.float32)/255
al=np.clip((1-a.min(-1)-.02)/.42,0,1)
mn=a.min(-1); bg=(mn>.955).astype(np.uint8); n,l,st,_=cv2.connectedComponentsWithStats(bg)
for k in range(1,n):
    if st[k,4]<40: bg[l==k]=0
d=cv2.distanceTransform(1-bg,cv2.DIST_L2,5); al=np.maximum(al,np.clip((d-5)/12,0,1)); al[bg>0]=0; al=cv2.GaussianBlur(al.astype(np.float32),(0,0),.8)
c=np.clip((a-(1-al[...,None]))/np.maximum(al[...,None],.05),0,1)
w=(al>.5).astype(np.float32); fill=c.copy(); 
num=np.zeros_like(c);den=np.zeros_like(al)
for s in(4,12,40): num+=cv2.GaussianBlur(c*w[...,None],(0,0),s);den+=cv2.GaussianBlur(w,(0,0),s)
m=np.clip(al/.5,0,1)[...,None]; c=c*m+num/np.maximum(den,1e-4)[...,None]*(1-m)
x0,x1=128,1408; h=(x1-x0)//2; cy=(214+793)//2; r=slice(cy-h//2,cy-h//2+h)
o=np.dstack([c,al])[r,x0:x1]; o=cv2.resize(o,(1024,512),interpolation=cv2.INTER_AREA); cv2.imwrite('tex/storm_cloud.png',(o*255+.5).clip(0,255).astype(np.uint8))
bg=np.full((512,1024,3),(.16,.3,.36),np.float32); cv2.imwrite('m.jpg',((bg*(1-o[...,3:])+o[...,:3]*o[...,3:])*255).clip(0,255).astype(np.uint8))
