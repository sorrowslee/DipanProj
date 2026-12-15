# 黑日特效模擬（numpy＋cairo）。單位：H＝角色可見身高；R＝太陽半徑＝0.5H。遊戲端 BloodlineBlackSun 照抄算式。
import numpy as np, cairocffi as cairo, cv2, glob, crow, crow3, sys
crow.STROKES=crow3.STROKES; crow.SHARP=crow3.SHARP
from PIL import Image
K=2                                   # 放大倍率（序列圖 256 → 512）
IDLE=sorted(glob.glob(sys.argv[1] if len(sys.argv)>1 else '../../../../DipanProj_Main/Assets/GameAssets/Main/Characters/SequenceImage/Nightcrowborn/ThreeLeggedGoldenCrow/idle/*.png'))
frames=[np.array(Image.open(f).convert('RGBA').resize((256*K,256*K),Image.LANCZOS)).astype(np.float32)/255 for f in IDLE]
a=frames[0][...,3]>0.04; ys=np.nonzero(a.any(1))[0]; xs=np.nonzero(a.any(0))[0]
H=ys.max()-ys.min()+1; feetY=ys.max(); cx=(xs.min()+xs.max())/2
# ── 參數（＝元件 Inspector 預設值）──
SunDiameter=1.0          # × H
EndY=1.52                # 太陽中心最後的高度（× H，從腳底）：底緣 ≈ 1.02H＝整顆在頭頂上
StartY=0.45; StartScale=0.75
RiseTime=1.2; AppearTime=0.5; Settle=0.1; DrawTime=1.5; HoldTime=1.0; FadeTime=0.8
CrowScale=0.92           # 線稿佔太陽半徑的比例
LineW=0.032; GlowW=0.10  # × R（核心全寬、光暈半徑）
GOLD=np.array([1.0,0.78,0.34]); GOLD2=np.array([1.0,0.62,0.20])
total=RiseTime+Settle+DrawTime+HoldTime+FadeTime
W,Hc=600,int(feetY+40+0)            # 畫布
TOP=int((EndY*H+0.5*SunDiameter*H*1.45)-feetY)+30
Hc=feetY+40+TOP; OY=TOP          # 角色往下平移 OY
def ease_out_cubic(u): u=np.clip(u,0,1); return 1-(1-u)**2
def ss(a,b,x): x=np.clip((x-a)/(b-a),0,1); return x*x*(3-2*x)
# 太陽 RGBA（premultiplied）——shader 的 numpy 版
def sun_rgba(size,R,t):
    yy,xx=np.mgrid[0:size,0:size].astype(np.float32); c=(size-1)/2
    dx=(xx-c)/R; dy=(c-yy)/R; r=np.sqrt(dx*dx+dy*dy)+1e-6; th=np.arctan2(dy,dx)
    # 日冕條紋：幾個不同頻率的正弦，慢慢轉
    st=0.55+0.25*np.sin(7*th+t*0.6)+0.15*np.sin(13*th-t*0.9+1.3)+0.10*np.sin(23*th+t*1.4+2.1)
    st=np.clip(st,0,1.2)
    out=r-1
    corona=np.where(out>0, np.exp(-out/0.16)*(0.55+0.45*st) + 0.35*np.exp(-out/0.45)*st, 0)
    rim=np.exp(-(out/0.022)**2)*1.5
    inside=r<1
    limb=np.where(inside, 0.22*ss(0.78,1.0,r)**2, 0)
    disk=np.where(inside,1.0, ss(1.0,1.004,r)*0)    # 盤面不透明
    aa=np.clip((1-r)*R*0.8+0.5,0,1)                  # 盤面邊緣抗鋸齒
    rgb=np.zeros((size,size,3),np.float32); A=np.zeros((size,size),np.float32)
    # 先日冕（premult：rgb=色×強度、alpha=強度×0.55＝半加色）
    g=np.clip(corona,0,1.5)
    rgb+=GOLD2*g[...,None]; A+=np.clip(g*0.55,0,1)
    # 盤面蓋上去（over）
    dc=np.array([0.035,0.025,0.035])+GOLD*limb[...,None]
    rgb=rgb*(1-aa[...,None])+dc*aa[...,None]; A=A*(1-aa)+aa
    # 金環（加色）
    rgb+=GOLD*rim[...,None]
    return rgb,np.clip(A,0,1)
# 金烏線稿（cairo 畫 mask → 光暈）
POLY=crow.polylines(); LENS=[np.sum(np.linalg.norm(np.diff(p,axis=0),axis=1)) for p in POLY]; TOT=sum(LENS)
def crow_mask(size,R,prog,facing=1):
    s=cairo.ImageSurface(cairo.FORMAT_A8,size,size); c=cairo.Context(s)
    c.set_line_cap(cairo.LINE_CAP_ROUND); c.set_line_join(cairo.LINE_JOIN_ROUND); c.set_line_width(LineW*R)
    cc=(size-1)/2; left=prog*TOT; tip=None
    for p,L in zip(POLY,LENS):
        if left<=0: break
        c.move_to(cc+facing*p[0,0]*CrowScale*R, cc-p[0,1]*CrowScale*R); acc=0
        for i in range(1,len(p)):
            seg=np.linalg.norm(p[i]-p[i-1])
            if acc+seg>=left:
                q=p[i-1]+(p[i]-p[i-1])*(left-acc)/max(seg,1e-6)
                c.line_to(cc+facing*q[0]*CrowScale*R, cc-q[1]*CrowScale*R); tip=q; acc=left; break
            c.line_to(cc+facing*p[i,0]*CrowScale*R, cc-p[i,1]*CrowScale*R); acc+=seg
        c.set_source_rgba(1,1,1,1); c.stroke(); left-=L
    m=np.ndarray((size,s.get_stride()),np.uint8,s.get_data())[:, :size].astype(np.float32)/255
    return m, tip
def render(t, fi):
    bg=np.zeros((Hc,W,3),np.float32)+np.array([0.16,0.14,0.13]); 
    rng=np.random.RandomState(3); bg+=rng.rand(Hc,W,1)*0.02
    # 時間軸
    u=t/RiseTime; k=ease_out_cubic(u)
    cy=StartY+(EndY-StartY)*k; sc=StartScale+(1-StartScale)*k
    alpha=ss(0,AppearTime,t)*(1-ss(total-FadeTime,total,t))
    tDraw=t-(RiseTime+Settle); prog=ss(0,1,tDraw/DrawTime) if False else np.clip(tDraw/DrawTime,0,1)
    prog=prog*prog*(3-2*prog) if prog<1 else 1.0
    flash=np.exp(-max(0,tDraw-DrawTime)/0.25) if tDraw>=DrawTime else 0
    R=0.5*SunDiameter*H*sc
    size=int(R*2*1.9)|1
    rgb,A=sun_rgba(size,R,t)
    rgb*=alpha; A*=alpha
    if tDraw>0:
        m,tip=crow_mask(size,R,prog)
        glow=cv2.GaussianBlur(m,(0,0),GlowW*R*0.5)
        lb=(1.0+0.7*flash)
        add=GOLD*(m[...,None]*1.25*lb)+GOLD2*(glow[...,None]*1.4*lb)
        rgb+=add*alpha
        if tip is not None and prog<1:          # 筆尖火花
            yy,xx=np.mgrid[0:size,0:size]; c=(size-1)/2
            d2=((xx-(c+tip[0]*CrowScale*R))**2+(yy-(c-tip[1]*CrowScale*R))**2)/(0.05*R)**2
            rgb+=np.array([1,0.95,0.8])*(np.exp(-d2)*1.6)[...,None]*alpha
    # 疊到背景（premultiplied over）
    scx=cx; scy=OY+feetY-cy*H
    x0=int(round(scx-size/2)); y0=int(round(scy-size/2))
    X0,Y0=max(0,x0),max(0,y0); X1,Y1=min(W,x0+size),min(Hc,y0+size)
    sr=rgb[Y0-y0:Y1-y0,X0-x0:X1-x0]; sa=A[Y0-y0:Y1-y0,X0-x0:X1-x0]
    bg[Y0:Y1,X0:X1]=bg[Y0:Y1,X0:X1]*(1-sa[...,None])+sr
    # 影子＋角色（角色在太陽前面）
    ch=frames[fi%len(frames)][:Hc-OY]
    ox=int(W/2-cx); 
    cv2.ellipse(bg,(int(W/2),OY+feetY-6),(int(H*0.3),int(H*0.08)),0,0,360,(0.08,0.07,0.07),-1)
    sub=bg[OY:OY+ch.shape[0], ox:ox+ch.shape[1]]
    sub[:]=sub*(1-ch[...,3:])+ch[...,:3]*ch[...,3:]
    return np.clip(bg,0,1)
if __name__=='__main__':
    cx0=cx; cx=W/2
    fps=20; n=int((total+0.6)*fps)
    imgs=[]
    for i in range(n):
        t=i/fps
        im=render(min(t,total-1e-3) if t<total else total, int(t*10))
        imgs.append(Image.fromarray((im*255).astype(np.uint8)))
    imgs[0].save('blacksun.gif',save_all=True,append_images=imgs[1:],duration=int(1000/fps),loop=0)
    for tt,name in [(0.6,'a'),(1.25,'b'),(2.0,'c'),(2.9,'d'),(3.6,'e')]:
        Image.fromarray((render(tt,0)*255).astype(np.uint8)).save(f'still_{name}.png')
    print('H',H,'frames',n,'canvas',W,Hc)
