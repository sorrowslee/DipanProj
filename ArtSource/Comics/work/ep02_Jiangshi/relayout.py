"""ep02 地平線降低：把人物從 GPT 圖去背，重擺到低地平線背景（人物像素不重畫）"""
import cv2,numpy as np,sys,os
HERE=os.path.dirname(os.path.abspath(__file__))
D=sys.argv[1] if len(sys.argv)>1 else os.path.join(HERE,'gpt')   # 來源與輸出預設都是本篇的 gpt/
N=1254
def load(n): return cv2.imread(os.path.join(D,n))[:,:,:3]
def fgmask(im,hill,thr=26):
    """前景遮罩。hill=(山頂列,地平線列)：這段同時接受天空色／山色／地面色當背景"""
    f=im.astype(np.float32); ref=np.median(f[:,5:90],axis=1)
    a,b=hill; sky=ref.copy(); sky[a:b+1]=ref[a-3]
    d=np.abs(f-sky[:,None]).max(2)
    cands=[ref[a-3],ref[b+8]]+[np.median(f[r,5:90],axis=0) for r in range(a,b,6)]
    for c in cands: 
        d[a-5:b+12]=np.minimum(d[a-5:b+12],np.abs(f[a-5:b+12]-c).max(2))
    m=(d>thr).astype(np.uint8)
    m=cv2.morphologyEx(m,cv2.MORPH_CLOSE,np.ones((3,3),np.uint8))
    # 地平線附近殘留的山稜細線（<3px 高）去掉
    m[a-5:b+12]=cv2.morphologyEx(m[a-5:b+12],cv2.MORPH_OPEN,np.ones((4,1),np.uint8))
    # 填滿不連到外圍的洞（臉、墓碑、衣服裡跟背景相近的顏色）
    inv=cv2.copyMakeBorder(1-m,1,1,1,1,cv2.BORDER_CONSTANT,value=1)
    _,lab=cv2.connectedComponents(inv,connectivity=4)
    return (lab!=lab[0,0])[1:-1,1:-1].astype(np.uint8)
def comps(m,minarea=40):
    n,lab,st,cen=cv2.connectedComponentsWithStats(m,connectivity=8)
    return lab,[(i,st[i],cen[i]) for i in range(1,n) if st[i][4]>=minarea]
def pick(lab,cs,fn):
    o=np.zeros(lab.shape,np.uint8)
    for i,s,c in cs:
        if fn(s[0]/N,s[1]/N,(s[0]+s[2])/N,(s[1]+s[3])/N,s[4]/N/N): o[lab==i]=1
    return o
def paste(bg,im,m,k,src,dst):
    """縮放 k，把來源點 src 對到目的點 dst（皆比例）"""
    M=np.float32([[k,0,(dst[0]-src[0]*k)*N],[0,k,(dst[1]-src[1]*k)*N]])
    fl=cv2.INTER_AREA if k<1 else cv2.INTER_CUBIC
    a=cv2.GaussianBlur(m.astype(np.float32),(0,0),0.7)
    # 外圍顏色先往外延伸，避免邊緣混到舊背景
    a2=cv2.warpAffine(a,M,(N,N),flags=cv2.INTER_LINEAR)[...,None]
    c=cv2.warpAffine(im.astype(np.float32),M,(N,N),flags=fl,borderMode=cv2.BORDER_REPLICATE)
    return bg*(1-a2)+np.clip(c,0,255)*a2
def background(im,hz,hill,mound=None,cols=(0,410)):
    """低地平線背景：天空、地面都取自原圖的空白區"""
    H=int(hz*N); a,b=hill
    f=im.astype(np.float32); bg=np.zeros((N,N,3),np.float32)
    bg[:H]=cv2.resize(f[:a-6,cols[0]:cols[1]],(N,H),interpolation=cv2.INTER_CUBIC)
    g=cv2.resize(f[int(.86*N):,:],(N,N-H),interpolation=cv2.INTER_AREA)
    hillc=np.median(f[(a+b)//2+6:b-6,5:60],axis=(0,1)); line=hillc*0.62
    def poly(pts,col,ln):
        p=np.int32([[x*N*8,y*N*8] for x,y in pts]); q=np.int32([[x*N*8,y*N*8] for x,y in pts+[(1,1),(0,1)]])
        msk=np.zeros((N,N),np.uint8); cv2.fillPoly(msk,[q],255,cv2.LINE_AA,3)
        w=msk[...,None]/255.; bg[:]=bg*(1-w)+col*w
        l=np.zeros((N,N),np.uint8); cv2.polylines(l,[p],False,255,2,cv2.LINE_AA,3)
        w=l[...,None]/255.; bg[:]=bg*(1-w)+ln*w
    xs=np.linspace(0,1,200)
    poly([(x,hz-.012-.03*np.exp(-((x-.12)/.13)**2)-.014*np.exp(-((x-.62)/.16)**2)) for x in xs],hillc,line)
    gy=np.full(200,hz)
    if mound: 
        x0,w,h=mound; gy=hz-h/(1+np.exp(-(xs-x0)/w))
    full=np.zeros((N,N,3),np.float32); full[H:]=g; full[:H]=g[:3].mean((0,1))
    poly([(x,y) for x,y in zip(xs,gy)],full,g[:3].mean((0,1))*0.7)
    return bg
def shadow(bg,x,y,rx,ry,op=.42):
    m=np.zeros((N,N),np.float32); cv2.ellipse(m,(int(x*N),int(y*N)),(int(rx*N),int(ry*N)),0,0,360,1,-1,cv2.LINE_AA)
    m=cv2.GaussianBlur(m,(0,0),3)[...,None]*op; return bg*(1-m)+np.float32([38,28,48])*m
def save(bg,n):
    cv2.imwrite(os.path.join(OUT,n),np.clip(bg,0,255).astype(np.uint8))
OUT=sys.argv[2] if len(sys.argv)>2 else D

# ---- 第 1 格：遊屍跳高、影子留在地上 ----
sky=load('p2.png'); h2=(718,775)
im=load('p1_v2.png'); m=fgmask(im,(805,846))
# 小墓碑、樹根跟背景色太近會被挖洞，直接補成前景
for x0,x1,y0,y1 in ((.419,.458,.624,.672),(.473,.533,.587,.670),(.557,.606,.630,.688)):
    cx,rr=(x0+x1)/2,(x1-x0)/2
    cv2.ellipse(m,(int(cx*N),int((y0+rr)*N)),(int(rr*N),int(rr*N)),0,0,360,1,-1)
    m[int((y0+rr)*N):int(y1*N),int(x0*N):int(x1*N)]=1
cv2.fillPoly(m,[np.int32([[v[0]*N,v[1]*N] for v in ((.535,.60),(.60,.54),(.70,.50),(.70,.72),(.61,.69),(.61,.64),(.555,.64),(.535,.66))])],1)
lab,cs=comps(m)
boy=pick(lab,cs,lambda x0,y0,x1,y1,a:a>.05 and x0<.3)
isleaf=lambda x0,y0,x1,y1:x0>.44 and x1<.60 and y1<.38 and y0>.28
kids=pick(lab,cs,lambda x0,y0,x1,y1,a:x0>.35 and not isleaf(x0,y0,x1,y1) and y0<.80)
leaf=pick(lab,cs,lambda x0,y0,x1,y1,a:isleaf(x0,y0,x1,y1))
dust=pick(lab,cs,lambda x0,y0,x1,y1,a:x1<.25 and y0>.70 and y1<.845)
bg=background(sky,.79,h2,(.418,.009,.083))
bg=paste(bg,im,kids,1.0,(.5,.8),(.5,.838))
bg=shadow(bg,.363,.835,.070,.010)
bg=paste(bg,im,dust,.95,(.22,.84),(.285,.835))
bg=paste(bg,im,boy,.83,(.315,.82),(.375,.70))
save(bg,'p1_low.png')
r=lambda v:int(v*N)
# ---- 第 4 格 ----（背景與枯樹取自 p4_blush.png；人物取自綠幕圖 p4_bite.png：真的咬手臂版）
def greenkey(im):
    """綠幕去背：回傳 (去掉綠色溢光的圖, 0~1 遮罩)"""
    f=im.astype(np.float32); B,G,R=f[...,0],f[...,1],f[...,2]
    ex=G-np.maximum(R,B)                         # 綠比其他色多多少
    al=1-np.clip((ex-20)/110,0,1)
    o=f.copy(); o[...,1]=np.minimum(G,np.maximum(R,B))
    return o,al
im4=load('p4_blush.png'); h4=(720,776); m=fgmask(im4,h4); lab,cs=comps(m)
tree4=pick(lab,cs,lambda x0,y0,x1,y1,a:x0>.80 and x1>.95 and a>.005); tree4[r(.586):]=0
bite=cv2.resize(load('p4_bite.png'),(N,N),interpolation=cv2.INTER_AREA); bite,al=greenkey(bite)
bg=background(im4,.79,h4,cols=(0,400))
bg=paste(bg,im4,tree4,1.0,(1,.584),(1,.80))
k,src,dst=.74,(.09,.93),(.365,.85)
for x,rx in ((.32,.075),(.675,.115)): bg=shadow(bg,dst[0]+(x-src[0])*k,.848,rx*.85,.009,.36)
bg=paste(bg,bite,al,k,src,dst)
save(bg,'p4_low.png')
# ---- 第 2 格：兩人放大、站在低地平線上 ----
im=load('p2.png'); m=fgmask(im,h2); r=lambda v:int(v*N)
m[r(.538):r(.573),r(.797):]=0; m[:r(.573),r(.862):]=0
m[r(.573):r(.584),r(.90):]=0
lab,cs=comps(m); main=pick(lab,cs,lambda x0,y0,x1,y1,a:x0>.34 and not (x0>.79 and y1<.576))
bg=background(im,.79,h2)
tree2=tree4.copy(); tree2[:,:r(.872)]=0   # 去掉被人物擋掉一半的小墓碑
bg=paste(bg,im4,tree2,1.0,(1,.584),(1,.80))
bg=paste(bg,im,main,1.2,(.36,.712),(.335,.848))
save(bg,'p2_low.png')
