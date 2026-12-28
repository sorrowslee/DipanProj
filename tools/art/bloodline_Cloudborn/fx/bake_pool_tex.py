# 潭底龍影貼圖：GPT 兩張俯視圖（黑底）→ 遊戲貼圖。用法: python3 bake_pool_tex.py <src資料夾> <輸出資料夾>
# dragon_body：左右無縫一段（週期 288px 取兩段）512×128…RGB＝預乘 alpha 後轉 sRGB、A＝形狀（shader 不再乘 alpha）
# dragon_head：同上 768×512；dragon_eyes：金眼遮罩（線性、R）384×256；water_noise：三種平鋪雜訊（線性、RGB）512²
import sys, numpy as np, cv2
P,O=sys.argv[1].rstrip('/')+'/',sys.argv[2].rstrip('/')+'/'
lin=lambda c:np.power(np.clip(c,0,1),2.2).astype(np.float32); srgb=lambda c:np.power(np.clip(c,0,1),1/2.2)
ss=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1))
def load(k):
    a=cv2.imread(P+f'dragon_{k}_top.png')[:,:,::-1].astype(np.float32)/255; mx=a.max(-1); al=np.clip((mx-.07)/.13,0,1)
    core=cv2.morphologyEx((al>.5).astype(np.uint8),cv2.MORPH_CLOSE,np.ones((9,9),np.uint8)).astype(np.float32)
    al=np.maximum(al,cv2.GaussianBlur(cv2.erode(core,np.ones((5,5),np.uint8)),(0,0),1.5)); return np.dstack([lin(a)*al[...,None],al]).astype(np.float32)
def save(n,T): cv2.imwrite(O+n+'.png',(np.dstack([srgb(T[...,2::-1]),T[...,3]])*255).round().clip(0,255).astype(np.uint8))
B=load('body')[340:684]; L=576; fd=90; seg=B[:,200:200+L+fd].copy(); w=np.linspace(0,1,fd,dtype=np.float32)[None,:,None]
seg[:,:fd]=seg[:,:fd]*w+seg[:,L:L+fd]*(1-w); save('dragon_body',cv2.resize(seg[:,:L],(256,128),interpolation=cv2.INTER_AREA))
H=load('head'); H[:,:330]*=ss(0,330,np.arange(330,dtype=np.float32))[None,:,None]; save('dragon_head',cv2.resize(H,(768,512),interpolation=cv2.INTER_AREA))
raw=cv2.imread(P+'dragon_head_top.png')[:,:,::-1].astype(np.float32)/255
g=((raw[...,0]>.6)&(raw[...,2]<.42)&(raw[...,0]-raw[...,2]>.35)).astype(np.uint8)
n,l,s,c=cv2.connectedComponentsWithStats(cv2.morphologyEx(g,cv2.MORPH_CLOSE,np.ones((9,9),np.uint8))); o=np.argsort(s[1:,4])[::-1][:2]+1
E=np.zeros(raw.shape[:2],np.float32)
for i in o: E[l==i]=1
E=cv2.GaussianBlur(cv2.dilate(E,np.ones((7,7),np.uint8)),(0,0),2); cv2.imwrite(O+'dragon_eyes.png',(cv2.resize(E,(384,256),interpolation=cv2.INTER_AREA)*255).round().astype(np.uint8))
print('眼睛中心（uv，原點左上）',[(round(c[i][0]/1536,4),round(c[i][1]/1024,4)) for i in o])
def tn(n,sig,seed):
    r=np.random.default_rng(seed).standard_normal((n,n)).astype(np.float32); r=cv2.GaussianBlur(np.tile(r,(3,3)),(0,0),sig)[n:2*n,n:2*n]; lo,hi=np.percentile(r,[1,99]); return np.clip((r-lo)/(hi-lo),0,1)
N=np.dstack([tn(512,40,3),tn(512,10,2),tn(512,16,1)])   # BGR 寫檔：R＝N1(16) G＝N2(10) B＝N3(40)
cv2.imwrite(O+'water_noise.png',(N*255).round().astype(np.uint8))
