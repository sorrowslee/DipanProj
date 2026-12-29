import cv2,numpy as np
U='/mnt/user-data/uploads/DipanProj/TempImage/'; lin=lambda c:np.power(np.clip(c,0,1),2.2).astype(np.float32)
ss=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1)); G=lambda a,s:cv2.GaussianBlur(a,(0,0),s)
f=cv2.imread(U+'remake_Blazeborn_fx/work/dragon3_flame_gpt.png')[:,:,::-1].astype(np.float32)/255; f=np.clip((f-.02)/.98,0,1); N=1254
yy,xx=np.mgrid[0:N,0:N].astype(np.float32); fade=1-ss(1150,1250,yy)
L=f@np.array([.5,.4,.1],np.float32); g=G(L,1.5); gx=cv2.Sobel(g,cv2.CV_32F,1,0); gy=cv2.Sobel(g,cv2.CV_32F,0,1)
a,b,c=G(gx*gx,9),G(gx*gy,9),G(gy*gy,9); th=.5*np.arctan2(2*b,a-c)+np.pi/2; dx,dy=np.cos(th),np.sin(th)
# 走向消歧：頭往後上、頸由下往上再往後
rx=np.where(yy>800,.35,-.9); ry=np.where(yy>800,-1.,-.35); rx=G(rx.astype(np.float32),60); ry=G(ry.astype(np.float32),60)
# 下顎往前下吐
s=np.sign(dx*rx+dy*ry); dx,dy=dx*s,dy*s; dx,dy=G(dx,10),G(dy,10); n=np.hypot(dx,dy)+1e-3; k=np.minimum(1,n*1.2); dx,dy=dx/n*k,dy/n*k
S=np.clip(L*1.55,0,1); m=(G(L,6)>.05).astype(np.uint8); m=cv2.morphologyEx(m,cv2.MORPH_CLOSE,cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(61,61))); 
mouth=np.zeros((N,N),np.uint8); cv2.fillPoly(mouth,[np.array([[800,560],[880,500],[1000,540],[1110,580],[1254,700],[1254,1254],[900,1254],[830,1000],[620,700],[520,690],[470,700],[560,760],[700,800],[850,980],[960,780],[900,740],[830,620]])],1)
hull=G(m.astype(np.float32),10)*(1-G((L<.04).astype(np.float32)*mouth,8))
eye=np.exp(-(((xx-862)*.87+(yy-385)*.5)**2/52**2+(-(xx-862)*.5+(yy-385)*.87)**2/17**2))
col=lin(f)*fade[...,None]
A=np.dstack([col,S*fade,hull*fade,eye.astype(np.float32),dx,dy]).astype(np.float32)
A=np.dstack([cv2.resize(A[...,i],(640,640),interpolation=cv2.INTER_AREA) for i in range(8)]); A.tofile('b/drg3.bin')
v=(np.clip(np.hstack([A[...,3],A[...,4],A[...,6]*.5+.5,A[...,7]*.5+.5]),0,1)*255).astype(np.uint8); cv2.imwrite('s.jpg',cv2.resize(v,None,fx=.7,fy=.7))
