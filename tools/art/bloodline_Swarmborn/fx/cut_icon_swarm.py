# 噬界蟲潮 icon：綠底去背 → 500x500（內容最長邊 462，同其他武器圖示）
import cv2,numpy as np,sys
a=cv2.imread(sys.argv[1])[:,:,:3].astype(np.float32); b,g,r=a[...,0],a[...,1],a[...,2]; m=np.maximum(r,b); gr=g-m
al=np.clip((95-gr)/65,0,1); n,l,s,_=cv2.connectedComponentsWithStats((al>.5).astype(np.uint8)); al*=cv2.dilate(np.isin(l,[k for k in range(1,n) if s[k,4]>3000]).astype(np.uint8),np.ones((5,5),np.uint8))
g2=np.where(gr>0,np.minimum(g,m*.92+2),g); g2=np.minimum(g2,r*.92+4); c=np.dstack([b,g2,r])/255
ys,xs=np.where(al>.5); y0,y1,x0,x1=ys.min(),ys.max()+1,xs.min(),xs.max()+1; p=np.dstack([c*al[...,None],al])[y0:y1,x0:x1]; k=462/max(p.shape[:2]); p=cv2.resize(p,None,fx=k,fy=k,interpolation=cv2.INTER_AREA)
o=np.zeros((500,500,4),np.float32); y=(500-p.shape[0])//2; x=(500-p.shape[1])//2; o[y:y+p.shape[0],x:x+p.shape[1]]=p; o[...,:3]/=np.maximum(o[...,3:],1e-3); cv2.imwrite(sys.argv[2],(o*255+.5).clip(0,255).astype(np.uint8))
