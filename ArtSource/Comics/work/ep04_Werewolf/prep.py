# ep04：GPT 原圖在本機的小修（需要 cv2），重跑會重新產生 gpt/ 裡的 p3_nodisc.png、p4_zh.png、p4_en.png
import cv2, numpy as np
# 第 4 格：上方三成多是整片天空、看起來像沒有車頂 → 換成車廂內牆＋天花板；下方補長地板。
# 中文版旁白在左上、英文版旁白在下方，各裁一張，人物都放大一點。
im=cv2.imread('gpt/p4.png').astype(np.float32); N=im.shape[0]
wall=np.median(im[840:1000,20:120].reshape(-1,3),axis=0)          # 窗戶下面那片牆的顏色
TOP=443                                                            # 窗框上緣黑線
for y in range(TOP): im[y]=wall*(0.965+0.035*y/TOP)
EDGE=150                                                           # 牆和天花板的交界
im[:EDGE]=np.clip(wall*1.10,0,255)
im[EDGE:EDGE+16]=wall*0.86
im[EDGE-3:EDGE+2]=wall*0.45; im[EDGE+15:EDGE+19]=wall*0.45
im[TOP-1]=im[TOP+3]
E=170; f=np.median(im[-14:],axis=0); f=cv2.GaussianBlur(f[None],(0,0),25)[0]
im=np.concatenate([im]+[(f*(1-0.05*i/E))[None] for i in range(E)])
def crop(x,y,k,name):
    x,y,k=int(x*N),int(y*N),int(k*N); assert y+k<=im.shape[0] and x+k<=N
    cv2.imwrite(name,np.clip(im[y:y+k,x:x+k],0,255).astype(np.uint8))
crop(.06,.10,.88,'gpt/p4_zh.png')
crop(.06,.20,.88,'gpt/p4_en.png')
# 第 3 格：拿掉飛盤（作者：看不出是什麼）。背景是漸層天空，用飛盤左右兩側的天空色補回去
im=cv2.imread('gpt/p3.png').astype(np.float32)
X0,X1,Y0,Y1=818,1006,306,486
sky=np.median(im[Y0:Y1,X1-8:X1],axis=1)[:,None]
diff=(np.abs(im[Y0:Y1,X0:X1]-sky).max(2)>16).astype(np.uint8)
diff[:,:839-X0]=0; diff[428-Y0:458-Y0,:]=1; diff[428-Y0:458-Y0,985-X0:]=0   # x<839 是頭髮的範圍，只有動線尖端那幾列往左多清一點
n,lab,st,_=cv2.connectedComponentsWithStats(cv2.dilate(diff,np.ones((3,3),np.uint8)),connectivity=8)
m=np.isin(lab,[i for i in range(1,n) if st[i][4]>300]).astype(np.uint8)
m[:,839-X0-3:]=cv2.dilate(m,np.ones((9,9),np.uint8))[:,839-X0-3:]
H=Y1-Y0; R=np.stack([np.median(im[Y0+r-1:Y0+r+2,X1:X1+7].reshape(-1,3),0) for r in range(H)])
L=np.full((H,3),np.nan)
for r in range(H):                                                 # 左側天空色：緊貼頭髮的列量不到，用上下列內插
    c=np.median(im[Y0+r-1:Y0+r+2,840:846].reshape(-1,3),0)
    if not m[r,840-X0:846-X0].any() and np.abs(c-R[r]).max()<16: L[r]=c
ok=~np.isnan(L[:,0])
for k in range(3): L[:,k]=np.interp(np.arange(H),np.flatnonzero(ok),L[ok,k])
def smooth(v): return np.stack([np.convolve(np.pad(v[:,k],12,'edge'),np.ones(25)/25,'valid') for k in range(3)],1)
L,R=smooth(L),smooth(R)
t=np.linspace(0,1,X1-X0)[None,:,None]; fill=L[:,None]*(1-t)+R[:,None]*t
noise=cv2.GaussianBlur(np.random.default_rng(4).normal(0,1,(H,X1-X0)).astype(np.float32),(0,0),1.2)*3
a=cv2.GaussianBlur(m.astype(np.float32),(0,0),1.5)[...,None]; a=np.where(m[...,None]>0,1,a); a[:,:839-X0]=m[:,:839-X0,None]
im[Y0:Y1,X0:X1]=im[Y0:Y1,X0:X1]*(1-a)+(fill+noise[...,None])*a
cv2.imwrite('gpt/p3_nodisc.png',np.clip(im,0,255).astype(np.uint8))
# 英文版專用底圖：旁白在下方，腳不能太貼底
# 第 1 格：整張上移 5%，屋頂用鏡射補底（大半會被旁白框蓋住）
a=cv2.imread('gpt/p1.png'); k=int(N*.05)
cv2.imwrite('gpt/p1_en.png',np.concatenate([a[k:],a[-k-1:-1][::-1]]))
# 第 3 格：左邊用鏡射補天空、下面補地面，等於鏡頭往後退 16%
a=cv2.imread('gpt/p3_nodisc.png'); k=int(N*.16)
a=np.concatenate([a[:,1:k+1][:,::-1],a],1).astype(np.float32)
f=cv2.GaussianBlur(np.median(a[-10:],axis=0)[None],(0,0),40)
g=cv2.GaussianBlur(np.random.default_rng(5).normal(0,1,(k,a.shape[1])).astype(np.float32),(0,0),1.2)*3
a=np.concatenate([a,np.repeat(f,k,0)+g[...,None]])
cv2.imwrite('gpt/p3_en.png',np.clip(a,0,255).astype(np.uint8))
