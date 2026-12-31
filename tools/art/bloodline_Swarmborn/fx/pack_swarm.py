# 四種異形蟲 → 一張圖集 swarm_atlas.png（premultiplied linear、存成 sRGB 編碼）＋ frames.txt
# 來源：prep8.py 產的 bugs_<名>.npy（側飛 8 格，只取 0,1,2,3）＋ top_<名>.npy（爬行 12 格＋俯視飛 3 格）；格子 512、身長 340、身體中心在 (256,256)
import numpy as np,cv2,os
SP=('reaper','serpent','maw','ray'); AW,AH=2048,1024; PAD=6; os.makedirs('tex',exist_ok=True)
def bbox(F):
    m=(F[...,3].max(0)>.02); y,x=np.nonzero(m.any(1))[0],np.nonzero(m.any(0))[0]; return x[0]-3,y[0]-3,x[-1]+4,y[-1]+4
G=[]
for s,b in enumerate(SP):
    a=np.load(f'bugs_{b}.npy').astype(np.float32); t=np.load(f'top_{b}.npy').astype(np.float32)
    for kind,F in (('S',a[[0,1,2,3]]),('W',t[:12]),('T',t[12:])): G.append((s,kind,F,bbox(F)))
def layout(sc):
    x=y=PAD; row=0; P=[]
    for g in sorted(G,key=lambda g:-(g[3][3]-g[3][1])):
        w=int(np.ceil((g[3][2]-g[3][0])*sc)); h=int(np.ceil((g[3][3]-g[3][1])*sc))
        for f in range(len(g[2])):
            if x+w+PAD>AW: x=PAD; y+=row+PAD; row=0
            P.append((g,f,x,y,w,h)); x+=w+PAD; row=max(row,h)
    return P,y+row+PAD
sc=.9
while layout(sc)[1]>AH: sc-=.002
P,used=layout(sc); A=np.zeros((AH,AW,4),np.float32); L=[]
for g,f,x,y,w,h in P:
    s,k,F,(x0,y0,x1,y1)=g; M=np.float32([[1/sc,0,x0+.5/sc-.5],[0,1/sc,y0+.5/sc-.5]])   # 目標像素 → 來源像素
    src=cv2.GaussianBlur(F[f][...,:4],(0,0),max(.01,.35*(1/sc-1)+.01)) if sc<1 else F[f][...,:4]
    A[y:y+h,x:x+w]=cv2.warpAffine(src,M,(w,h),flags=cv2.INTER_LINEAR|cv2.WARP_INVERSE_MAP); L.append((s,k,f,x,y,w,h,(x0-256),(y0-256),w/sc,h/sc,AW,AH))
def enc(c): c=np.clip(c,0,1); return np.where(c<=.0031308,c*12.92,1.055*c**(1/2.4)-.055)
o=np.dstack([enc(A[...,2::-1]),np.clip(A[...,3],0,1)]); cv2.imwrite('tex/swarm_atlas.png',(o*255+.5).astype(np.uint8))
L.sort(key=lambda q:(q[0],'SWT'.index(q[1]),q[2]))
with open('tex/frames.txt','w') as fo:
    fo.write('# 蟲,種類(S側飛4/W爬行12/T俯視飛3),格,圖集x,y,w,h（像素、y 由上往下）,左,上,寬,高（蟲座標：身長 340、原點＝身體中心、y 朝下、頭朝 +x）,圖集寬,高\n')
    for q in L: fo.write('%d,%s,%d,%d,%d,%d,%d,%g,%g,%.2f,%.2f,%d,%d\n'%q)
print('縮放',round(sc,3),'高',used,os.path.getsize('tex/swarm_atlas.png')/1e6,'MB',len(L),'格')
# 發光遮罩能不能從顏色反推
E=[];Y=[]
for g in G:
    F=g[2]; m=F[...,3]>.6; c=F[...,:3][m]/F[...,3:4][m]; E.append(c); Y.append(F[...,4][m]/F[...,3][m])
c=np.concatenate(E);y=np.concatenate(Y); ss=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1))
for k in((.6,.8,.09,.14,.10,.16),(.55,.75,.08,.14,.12,.2),(.6,.76,.07,.13,.09,.15),(.65,.85,.09,.16,.10,.18)):
  for _ in (0,):
    p=ss(k[0],k[1],c[:,0])*ss(k[2],k[3],c[:,1])*(1-ss(k[4],k[5],c[:,2])); print(k,"corr",round(np.corrcoef(p,y)[0,1],3),round(p.mean(),4),round(y.mean(),4))
cv2.imwrite('atlas_v.jpg',cv2.resize((np.clip(.1*(1-A[...,3:])+A[...,2::-1],0,1)**(1/2.2)*255).astype(np.uint8),(1600,800),interpolation=cv2.INTER_AREA))
