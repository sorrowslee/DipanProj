# 該隱化血 v2（2026-12-20，作者嫌 v1「塌陷成血水」太 low）：兩個方向
#   A sink ：血從腳底往上爬滿（濕亮＋往下流的條紋）→ 整個人沉入液面（液面切線一圈反光）→ 漣漪
#   B rain ：由頭頂往下侵蝕（邊緣暗紅光）→ 碎成血滴落入血泊
# 只算「角色層」RGBA（256 畫布、腳底 y1），血泊另由 cain_fx_sim 的 render_ground 畫。
import glob, numpy as np
from PIL import Image
import melt_sim as M
rng=np.random.default_rng(11)
SRC=M.load_idle0(); X0,X1,Y0,Y1=M.bbox(SRC); GROUND=Y1; CX=(X0+X1)/2; HB=Y1-Y0
H,W,_=SRC.shape
YY,XX=np.mgrid[0:H,0:W].astype(np.float32)
def smooth(x): x=np.clip(x,0,1); return x*x*(3-2*x)
BD=np.array([0.10,0.0,0.012]); BL=np.array([0.62,0.02,0.06]); SH=np.array([1.0,0.62,0.62])
col_n=M.colnoise(256,9)
dn2=np.random.default_rng(9).random((256,256)).astype(np.float32)              # 每欄雜訊（流痕長短）
fine=np.array([M.colnoise(256,3) for _ in range(1)])[0]
def bloodify(rgb,amount,wet):
    lum=(rgb@np.array([0.3,0.59,0.11]))[...,None]
    b=BD+(BL-BD)*np.clip((lum-0.08)*1.9,0,1)**1.2
    out=rgb*(1-amount[...,None])+b*amount[...,None]
    return out+SH*(wet*amount)[...,None]*0.35
def sink_frame(coat,sink):
    """coat∈[0,1]：血爬到身高的比例（加流痕）；sink∈[0,1]：沉入深度（身高比例）。"""
    dy=sink*(HB+6)
    ys=np.clip(np.round(YY-dy).astype(int),0,H-1)
    samp=SRC[ys,XX.astype(int)].copy(); samp[YY-dy<0]=0
    hgt=(GROUND-(YY-dy))/HB                       # 原圖上的離地高度（0 腳底、1 頭頂）
    front=coat*1.08+col_n[None,:]*0.10*coat        # 血的上緣（每欄不齊）
    # 流痕：上緣以上，部分欄位有細長的血往下流（從上緣往上延伸＝血從身上往下淌的痕跡）
    drip=np.clip((front+0.18*np.clip(fine[None,:],0,None)*coat-hgt)*12,0,1)
    amount=np.clip((front-hgt)*14,0,1); amount=np.maximum(amount,drip*0.85)
    # 濕亮：上緣附近一條亮線＋隨機亮點
    spots=(dn2>0.975)&(SRC[...,3]>0.5)
    spots=spots[ys,XX.astype(int)]
    wet=np.exp(-((hgt-front)/0.03)**2)*0.8+0.35*amount*spots
    rgb=bloodify(samp[...,:3],amount,wet)
    a=samp[...,3].copy()
    # 沉到液面以下＝看不到（液面在 GROUND，俯視稍有厚度：以下 1px 半透明）
    below=YY>GROUND; a[below]=0; a[YY==GROUND]*=0.5
    out=np.dstack([rgb,a])
    # 液面切線反光：身體與液面交界那一排的寬度上，畫一條亮弧
    if 0<sink<1:
        row=GROUND-1; xs=np.nonzero(samp[row,:,3]>0.1)[0]
        if len(xs):
            l,r=xs.min()-3,xs.max()+3; cx=(l+r)/2; rx=(r-l)/2+1
            ex=(XX-cx)/rx; ey=(YY-(GROUND-0.5))/2.2
            ring=np.exp(-((np.sqrt(ex**2+ey**2)-1)/0.18)**2)*(YY<=GROUND+2)
            out[...,:3]=out[...,:3]*(1-ring[...,None]*0.7)+SH*ring[...,None]*0.7
            out[...,3]=np.maximum(out[...,3],ring*0.9)
    return out
def sink_seq(n_coat=8,n_sink=10):
    fr=[sink_frame(smooth((i+1)/n_coat),0) for i in range(n_coat)]
    fr+=[sink_frame(1,smooth((i+1)/n_sink)**1.3) for i in range(n_sink)]
    return fr
# ── B：由頂侵蝕成血滴 ──
dn=np.random.default_rng(5).random((H,W)).astype(np.float32)
from PIL import ImageFilter
dn=np.asarray(Image.fromarray((dn*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(2.2))).astype(np.float32)/255
dn=(dn-dn.min())/(dn.max()-dn.min())
def rain_seq(n=16):
    hgt=(GROUND-YY)/HB
    parts=[]; frames=[]; prev=np.ones((H,W),bool)
    for i in range(n+10):
        t=min(i/n,1.0)
        thr=1.15-t*1.3                                  # 消散線由上往下
        field=hgt+ (dn-0.5)*0.35
        keep=field<thr
        edge=np.clip(1-np.abs(field-thr)/0.05,0,1)*keep
        a=SRC[...,3]*keep
        rgb=bloodify(SRC[...,:3],np.clip(edge*1.2,0,1),edge)
        rgb=rgb+np.array([0.7,0.02,0.05])*edge[...,None]*0.45
        # 新消散的像素 → 血滴
        gone=prev&~keep&(SRC[...,3]>0.3); prev=keep
        ys,xs=np.nonzero(gone)
        sel=rng.random(len(ys))<0.07
        for y,x in zip(ys[sel],xs[sel]): parts.append([x,y,rng.uniform(-6,6),rng.uniform(-10,5)])
        img=np.dstack([rgb,a])
        nxt=[]
        for p in parts:
            p[3]+=260/12; p[0]+=p[2]/12; p[1]+=p[3]/12
            if p[1]<GROUND:
                xi,yi=int(p[0]),int(p[1])
                if 0<=xi<W and 0<=yi<H:
                    img[yi,xi,:3]=BL; img[yi,xi,3]=1
                    for k in (1,2):
                        if yi-k>=0: img[yi-k,xi,:3]=BL*(0.8-0.25*k); img[yi-k,xi,3]=0.9-0.3*k
                    if xi+1<W: img[yi,xi+1,:3]=BL*0.8; img[yi,xi+1,3]=0.9
                nxt.append(p)
        parts=nxt; frames.append(img)
        if t>=1 and not parts: break
    return frames
if __name__=='__main__':
    A=sink_seq(); B=rain_seq()
    for name,fr in (('A_sink',A),('B_rain',B)):
        pick=fr[::max(1,len(fr)//9)][:10]
        strip=np.concatenate([f[50:205,50:206] for f in pick],1)
        bg=np.ones_like(strip); bg[...,:3]=0.33
        a=strip[...,3:4]; comp=strip[...,:3]*a+bg[...,:3]*(1-a)
        im=Image.fromarray((np.clip(comp,0,1)*255).astype(np.uint8)); im=im.resize((im.width*2,im.height*2),Image.NEAREST)
        im.save(f'../../../../TempImage/remake_Cain/fx/melt2_{name}_strip.png'); print(name,len(fr))
