import cv2,sys,numpy as np,base64,json
from collections import deque
W=sys.argv[1]
im=cv2.imread(W+'/p_palmD_gpt.png'); N=im.shape[0]; lum=im.max(2)
m=(cv2.GaussianBlur(lum,(0,0),1.5)>42).astype('uint8')
m[:70]=0; m[60:75,398:822]=1
cs,_=cv2.findContours(m,cv2.RETR_EXTERNAL,cv2.CHAIN_APPROX_NONE); c=max(cs,key=cv2.contourArea)
fill=np.zeros((N,N),'uint8'); cv2.drawContours(fill,[c],-1,1,-1)
# 收掉外暈
sd=cv2.distanceTransform(fill,cv2.DIST_L2,5)-cv2.distanceTransform(1-fill,cv2.DIST_L2,5)-3
# 沿手腕往指尖的距離（BFS，1/4 尺寸）
q=cv2.resize(fill,(N//4,N//4),interpolation=cv2.INTER_NEAREST); h,w=q.shape
D=np.full((h,w),-1.); dq=deque()
import heapq
H=[]
ys=np.argmax(q.any(1))
for x in range(w):
    if q[ys+1,x]: D[ys+1,x]=0;heapq.heappush(H,(0.,ys+1,x))
nb=[(dy,dx,(dy*dy+dx*dx)**.5) for dy in(-1,0,1) for dx in(-1,0,1) if dy or dx]
done=np.zeros((h,w),bool)
while H:
    d,y,x=heapq.heappop(H)
    if done[y,x]:continue
    done[y,x]=1
    for dy,dx,s in nb:
        a,b=y+dy,x+dx
        if 0<=a<h and 0<=b<w and q[a,b] and (D[a,b]<0 or d+s<D[a,b]): D[a,b]=d+s;heapq.heappush(H,(d+s,a,b))
mx=D.max(); G=np.where(D>=0,D/mx,0).astype('float32')
# 外擴，避免邊緣取到 0
known=(D>=0).astype('uint8')
_,lab=cv2.distanceTransformWithLabels(1-known,cv2.DIST_L2,5,labelType=cv2.DIST_LABEL_PIXEL)
v=np.zeros(lab.max()+1,'float32'); v[lab[known>0]]=G[known>0]; G=v[lab]
G=cv2.GaussianBlur(cv2.resize(G,(N,N)),(0,0),4)
# 雷紋遮罩
yy,xx=np.mgrid[:N,:N]; e=((xx-615)/150.)**2+((yy-415)/125.)**2
hi=np.clip((cv2.GaussianBlur(lum,(0,0),1).astype('float32')-150)/70,0,1)
th=(hi>.3).astype('uint8'); n,l=cv2.connectedComponents(th*(e<1.15).astype('uint8'))
ids=[i for i in range(1,n) if (l==i).sum()>1500]; keep=np.isin(l,ids).astype('float32')
E=cv2.GaussianBlur(hi*cv2.dilate(keep,np.ones((5,5)))*np.clip((1.15-e)*5,0,1),(0,0),1.5)
S=512
data=np.dstack([E*255,G*255,np.clip(.5+sd/160,0,1)*255]).astype('uint8')  # BGR: B=雷紋 G=沿骨 R=距離場
data=cv2.resize(data,(S,S),interpolation=cv2.INTER_AREA); cv2.imwrite('data.png',data)
hand=cv2.resize(im,(1024,1024),interpolation=cv2.INTER_AREA); cv2.imwrite('hand.jpg',hand,[1,95])
cv2.imwrite('chk.jpg',cv2.resize(np.hstack([data[:,:,i] for i in range(3)]),None,fx=.6,fy=.6))
# 輪廓點（給地面電弧起點）
cc=c[:,0,:]; cc=cc[cc[:,1]>250]; pts=cc[::max(1,len(cc)//90)].tolist()
fl=cv2.imread(W+'/floor.png'); cv2.imwrite('floor.jpg',fl,[1,88])
for n_ in('df_attack','df_idle'):
    a=cv2.imread(f'{W}/{n_}.png',-1); cv2.imwrite(n_+'.png',a); print(n_,a.shape)
j=cv2.imread(W+'/js_idle.png',-1).astype('float32'); j[...,:3]*=j[...,3:]/255
j=cv2.resize(j,None,fx=.5,fy=.5,interpolation=cv2.INTER_AREA); al=np.maximum(j[...,3:],1e-3); j[...,:3]=np.where(j[...,3:]>0,j[...,:3]*255/al,0)
cv2.imwrite('js_idle.png',np.clip(j,0,255).astype('uint8'))
# 腳底位置
for n_,k in(('df_idle',23),('js_idle',17)):
    a=cv2.imread(n_+'.png',-1)[...,3][:,:256]; y,x=np.where(a>60); print(n_,'腳底',y.max(),'頂',y.min(),'x',x.min(),x.max())
json.dump(pts,open('contour.json','w')); print(len(pts))
