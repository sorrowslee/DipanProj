# GPT 黑底火球（hits_gpt.png，四款一張）→ hellfire.png：1024×512，一列 4 款、每格 256×512。RGB＝手繪顏色（已除 alpha）、A＝亮度
import cv2,numpy as np,sys
D=sys.argv[1] if len(sys.argv)>1 else './'
out=np.zeros((512,1024,4),np.float32); info=[]
for row,(n,cw,ch) in enumerate((('hits',204,392),)):
    a=cv2.imread(D+n+'_gpt.png')[:,:,:3].astype(np.float32)/255; m=a.max(-1); al=np.clip((m-.035)/.30,0,1); al=al*al*(3-2*al)
    lab=cv2.connectedComponentsWithStats((cv2.dilate((al>.12).astype(np.uint8),np.ones((25,25)))),connectivity=8); st=lab[2][1:]; idx=[k+1 for k in np.argsort(-st[:,4])[:4]]; idx.sort(key=lambda k:lab[2][k,0]); print(n,[tuple(lab[2][k,:4]) for k in idx])
    for c,k in enumerate(idx):
        q=np.dstack([a,al])*(lab[1]==k)[...,None]; ys,xs=np.nonzero(q[...,3]>.08); q=q[ys.min():ys.max()+1,xs.min():xs.max()+1]; h,w=q.shape[:2]
        s=min(cw/w,ch/h); q=cv2.resize(q,(int(w*s),int(h*s)),interpolation=cv2.INTER_AREA); h,w=q.shape[:2]
        # 腳的中心對到格子中央（底部 12% 的亮度重心）
        f=q[int(h*.86):,:,3]; cx=(f.sum(0)*np.arange(w)).sum()/f.sum(); x=int(round(np.clip(128-cx,18,256-18-w))); y=512-16-h; out[row*512+y:row*512+y+h,c*256+x:c*256+x+w]=q; info.append((row,c,w,h,x))
print(info)
rgb=out[...,:3]; al=out[...,3:]; rgb=np.where(al>.02,rgb/np.maximum(np.maximum(al,rgb.max(-1,keepdims=True)),1e-3),0)
# 透明處補鄰近顏色，免得雙線性取樣沾到黑邊
v=(al[...,0]>.02).astype(np.float32); f=rgb*v[...,None]; w=v.copy()
for s in(2,5,12): B=cv2.GaussianBlur(f,(0,0),s); Wt=cv2.GaussianBlur(w,(0,0),s); fill=B/np.maximum(Wt,1e-4)[...,None]; t=(v<.5)&(Wt>.002); rgb[t]=fill[t]; v[t]=1
cv2.imwrite('hellfire.png',(np.dstack([rgb,al])*255+.5).clip(0,255).astype(np.uint8),[cv2.IMWRITE_PNG_COMPRESSION,9])
