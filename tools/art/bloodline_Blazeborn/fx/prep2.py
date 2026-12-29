import cv2,numpy as np
exec(open('prep.py').read().split('# 火龍')[0].replace('W,H=960,820','W,H=960,900').replace('150:150+H','120:120+H'))
ss=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1))
d=cv2.imread(U+'remake_Blazeborn_fx/work/dragon2_front_gpt.png')[:,:,::-1]; mx=d.max(-1)
m=(mx>16).astype(np.uint8); m=cv2.morphologyEx(m,cv2.MORPH_CLOSE,cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(13,13)))
yy,xx=np.mgrid[0:1254,0:1254].astype(np.float32)
n,l,s,_=cv2.connectedComponentsWithStats(1-m)
for i in range(1,n):
    if s[i,4]<5000: m[l==i]=1
n,l,s,_=cv2.connectedComponentsWithStats(m); 
for i in range(1,n):
    if s[i,4]<2500: m[l==i]=0
a=cv2.GaussianBlur(cv2.erode(m,np.ones((3,3),np.uint8)).astype(np.float32),(0,0),1.6)
f=d.astype(np.float32)/255; L=f@np.array([.35,.5,.15],np.float32)
# 外緣是火的地方改成依亮度半透明（火不該有硬邊）
red=ss(.10,.34,f[...,0]-f[...,2]); soft=ss(.03,.30,mx.astype(np.float32)/255); dist=cv2.distanceTransform(m,cv2.DIST_L2,5); edge=1-ss(14,60,dist)
a=a*(1-edge*(1-soft)); gap=(1-ss(215,290,xx))*(1-ss(520,620,yy)); a=a*(1-gap*(1-soft)); lf=ss(2,75,xx+18*np.sin(yy*.045)+14*np.sin(yy*.11)); a=a*lf
face=ss(560,760,xx-(yy-420)*.10)*(1-ss(980,1060,yy)); face*=np.where(yy>600,ss(-30,50,xx-(585+(yy-600)*.80)),1)
fire=ss(.22,.62,f[...,0])*red; src=cv2.GaussianBlur(fire,(0,0),2.0)*(1-face*.86); flow=cv2.GaussianBlur(fire,(0,0),5)*(1-face)
fade=1-ss(1090,1235,yy); 
A=np.dstack([lin(f),a*(1-ss(1130,1245,yy)),src*(1-ss(1180,1250,yy)*.4),flow]).astype(np.float32); A[...,:3]*=((1-ss(1130,1245,yy))*lf)[...,None]; A[...,4]*=(.35+.65*lf)
A=np.dstack([cv2.resize(A[...,i],(640,640),interpolation=cv2.INTER_AREA) for i in range(6)]); A.tofile('b/drg.bin')
v=np.hstack([np.repeat((A[...,3:4]*255),3,2),np.repeat(A[...,4:5]*255,3,2),np.repeat(A[...,5:6]*255,3,2)]); cv2.imwrite('s.jpg',v)
S=[cv2.imread(q,-1) for q in sorted(glob.glob('idle/*.png'))]
