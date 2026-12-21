# 該隱「化血」模擬（2026-12-20）：拿 idle 第 1 幀（256 畫布、腳底 y≈194）算融化幀。
# 想法：每一欄像素往地面壓扁（高度倍率 s 依時間與每欄雜訊不同＝滴落不齊），往下越寬（攤開），顏色從原色轉成血色。
import glob, numpy as np
from PIL import Image
SEQ='../../../../DipanProj_Main/Assets/GameAssets/Main/Characters/SequenceImage/Bloodborn/Cain'
def load_idle0():
    return np.asarray(Image.open(sorted(glob.glob(SEQ+'/idle/*.png'))[0]).convert('RGBA')).astype(np.float32)/255
def bbox(a):
    ys,xs=np.nonzero(a[...,3]>0.04); return xs.min(),xs.max(),ys.min(),ys.max()
rng=np.random.default_rng(7)
def colnoise(n,scale=16):
    k=rng.standard_normal(n//scale+3); x=np.arange(n)/scale
    i=np.floor(x).astype(int); f=x-i; f=f*f*(3-2*f); return k[i]*(1-f)+k[i+1]*f
BLOOD_D=np.array([0.20,0.00,0.02]); BLOOD_L=np.array([0.78,0.06,0.10])
def melt(src,t,noise,ground,cx):
    """t∈[0,1]：0＝原圖、1＝一攤血。回傳 RGBA float。"""
    H,W,_=src.shape; out=np.zeros_like(src)
    x0,x1,y0,y1=bbox(src); hmax=ground-y0+1
    yy,xx=np.mgrid[0:H,0:W].astype(np.float32)
    # 每欄的壓扁倍率：時間 t 加上雜訊（有的欄先塌＝滴落），最後剩 ~4% 高
    tc=np.clip(t*1.18+noise[None,:]*0.07*np.sin(np.pi*t),0,1)
    s=np.maximum(1-tc*(1-0.045),0.045)
    spread=1+0.55*t**1.5                       # 越化越攤開
    h_out=ground-yy                            # 離地高度（像素，0＝地面）
    # 越靠地面越寬：寬度倍率在底部最大
    wfac=1+(spread-1)*np.clip(1-h_out/(hmax*s+1e-3),0,1)
    xs=cx+(xx-cx)/wfac
    ys=ground-h_out/s
    xi=np.clip(np.round(xs).astype(int),0,W-1); yi=np.clip(np.round(ys).astype(int),0,H-1)
    valid=(h_out>=-1)&(ys>=0)
    samp=src[yi,xi]*valid[...,None]
    lum=(samp[...,:3]@np.array([0.3,0.59,0.11]))[...,None]
    blood=BLOOD_D+(BLOOD_L-BLOOD_D)*np.clip(lum*1.6,0,1)
    k=np.clip(t*1.6-0.15+ (1-np.clip(h_out/(hmax*s+1e-3),0,1))[...,None]*0.35*t,0,1)
    rgb=samp[...,:3]*(1-k)+blood*k
    # 表面一條亮光（濕潤感）：每欄最上面 1px
    out[...,:3]=rgb; out[...,3]=samp[...,3]
    return out
if __name__=='__main__':
    src=load_idle0(); x0,x1,y0,y1=bbox(src); ground=y1; cx=(x0+x1)/2
    noise=colnoise(src.shape[1])
    N=11; frames=[melt(src,(i)/(N-1),noise,ground,cx) for i in range(N)]
    strip=np.concatenate([f[60:220,40:216] for f in frames],1)
    bg=np.ones_like(strip); bg[...,:3]=0.35
    a=strip[...,3:4]; comp=strip[...,:3]*a+bg[...,:3]*(1-a)
    im=Image.fromarray((comp*255).astype(np.uint8)); im=im.resize((im.width*2,im.height*2),Image.NEAREST)
    im.save('../../../../TempImage/remake_Cain/fx/melt_strip_v2.png'); print(im.size)
