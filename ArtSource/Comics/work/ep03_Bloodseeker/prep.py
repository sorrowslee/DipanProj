"""ep03 出圖後的小處理：第 2 格上移補地面、第 3 格去掉叉子。python3 prep.py（在本篇資料夾執行）"""
from PIL import Image, ImageDraw, ImageFilter
# 第 2 格：腳太貼下緣，畫面上移 8%，下方石板拉長補滿（留給英文旁白）
im=Image.open('gpt/p2.png').convert('RGB'); N=im.width; s,c=int(.08*N),int(.957*N)
o=Image.new('RGB',(N,N)); o.paste(im.crop((0,s,N,c)),(0,0))
o.paste(im.crop((0,c,N,N)).resize((N,N-(c-s)),Image.LANCZOS),(0,c-s)); o.save('gpt/p2_ext.png')
# 第 3 格：飛出去的叉子擋在對話框和嘴之間，用左邊同寬的木板蓋掉（木板縫間距約 0.075，平移兩片剛好對齊）
im=Image.open('gpt/p3.png').convert('RGB'); N=im.width; dx=int(.1515*N)
m=Image.new('L',im.size,0); ImageDraw.Draw(m).polygon([(int(x*N),int(y*N)) for x,y in ((.255,.345),(.335,.345),(.352,.385),(.41,.39),(.41,.47),(.388,.50),(.388,.565),(.255,.565))],fill=255)
src=Image.new('RGB',im.size); src.paste(im,(dx,0)); im.paste(src,(0,0),m.filter(ImageFilter.GaussianBlur(3))); im.save('gpt/p3_nofork.png')
# 第 1 格：剪影提亮（手機上才看得到），把原圖的小蝙蝠放大、多複製幾隻往右上飛（黑底，取較亮的像素疊上去就沒有接縫）
import cv2, numpy as np
im=cv2.imread('gpt/p1.png').astype(np.float32); N=im.shape[0]
g=im.max(2); n,lab,st,_=cv2.connectedComponentsWithStats((g>18).astype(np.uint8),connectivity=8)
bats=[]
for i in range(1,n):
    x,y,w,h,a=st[i]
    if .62<x/N<.80 and .28<y/N<.50 and .012<w/N<.13 and h/N<.10 and a>60:
        c=im[y:y+h,x:x+w].copy(); c[lab[y:y+h,x:x+w]!=i]=0; bats.append(c)
bats.sort(key=lambda c:-c.size); print('bats',[b.shape[:2] for b in bats])
def lift(a,gm,k):   # 只調亮度、不改色相（逐色提亮會從深紅變桃紅）
    a=np.clip(a,0,255); v=a.max(2,keepdims=True); return np.clip(a*(np.clip(255*(v/255)**gm*k,0,255)/np.maximum(v,1)),0,255)
out=lift(im,.72,1.12)
out[g<8]=0
for bi,cx,cy,w,rot,flip in ((0,.76,.235,.15,8,0),(0,.90,.13,.12,-14,1),(0,.665,.10,.10,-6,0),(0,.80,.055,.075,12,1),(0,.945,.27,.085,16,0),(0,.585,.06,.05,-10,1)):
    b=bats[bi]; b=b[:,::-1] if flip else b
    k=w*N/b.shape[1]; b=cv2.resize(b,None,fx=k,fy=k,interpolation=cv2.INTER_CUBIC)
    p=max(b.shape[:2]); q=np.zeros((p*2,p*2,3),np.float32); oy,ox=(p*2-b.shape[0])//2,(p*2-b.shape[1])//2; q[oy:oy+b.shape[0],ox:ox+b.shape[1]]=b
    q=cv2.warpAffine(q,cv2.getRotationMatrix2D((p,p),rot,1),(p*2,p*2)); q=lift(q,.62,1.25); q[q.max(2)<30]=0
    x0,y0=int(cx*N)-p,int(cy*N)-p; X0,Y0=max(0,x0),max(0,y0); X1,Y1=min(N,x0+2*p),min(N,y0+2*p)
    out[Y0:Y1,X0:X1]=np.maximum(out[Y0:Y1,X0:X1],q[Y0-y0:Y1-y0,X0-x0:X1-x0])
cv2.imwrite('gpt/p1_bats.png',out.astype(np.uint8))
# 第 1 格英文版：整張下移 10.5%，頂端空出一行橫式旁白（純黑底，沒有接縫）
dy=int(N*.105); en=np.zeros_like(out); en[dy:]=out[:-dy]
cv2.imwrite('gpt/p1_bats_en.png',en.astype(np.uint8))
