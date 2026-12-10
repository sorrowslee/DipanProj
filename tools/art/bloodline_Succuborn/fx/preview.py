# numpy 預覽：色慾的身後粉霧（照 BloodlineMist shader 的算式；A＝暗底粉邊、B＝半透明粉煙）＋愛心（小愛心上飄＋大愛心凝結）
import numpy as np
from PIL import Image, ImageDraw, ImageFont
U='/mnt/user-data/uploads/DipanProj/'
def load_gray(p,size=512):
    return np.asarray(Image.open(p).convert('L').resize((size,size),Image.BILINEAR)).astype(np.float32)/255.
SA=load_gray(U+'DipanProj_Main/Assets/Resources/UI/BossIntroPanel/BossIntroPanel_Smoke1.png')
SB=load_gray(U+'DipanProj_Main/Assets/Resources/UI/BossIntroPanel/BossIntroPanel_Smoke2.png')
HTI=Image.open(U+'TempImage/bloodline_Succuborn/fx/lust_heart.png').convert('RGBA')
HT=np.asarray(HTI).astype(np.float32)/255.
HTS=np.asarray(HTI.resize((64,64),Image.LANCZOS)).astype(np.float32)/255.   # 小愛心用（模擬 mipmap）
def samp(tex,u,v):
    n=tex.shape[0]; x=(u%1)*n-0.5; y=(v%1)*n-0.5
    x0=np.floor(x).astype(int); y0=np.floor(y).astype(int); fx=x-x0; fy=y-y0
    x0%=n; y0%=n; x1=(x0+1)%n; y1=(y0+1)%n; t=tex
    return (t[y0,x0]*(1-fx)*(1-fy)+t[y0,x1]*fx*(1-fy)+t[y1,x0]*(1-fx)*fy+t[y1,x1]*fx*fy)
def sampclamp(tex,u,v):   # clamp + bilinear（遊戲裡有雙線性＋mipmap，預覽別用最近點）
    n=tex.shape[0]; x=np.clip(u,0,1)*n-0.5; y=np.clip(v,0,1)*n-0.5
    x0=np.clip(np.floor(x).astype(int),0,n-1); y0=np.clip(np.floor(y).astype(int),0,n-1)
    x1=np.clip(x0+1,0,n-1); y1=np.clip(y0+1,0,n-1); fx=np.clip(x-x0,0,1); fy=np.clip(y-y0,0,1)
    fx=fx[...,None] if tex.ndim==3 else fx; fy=fy[...,None] if tex.ndim==3 else fy
    return tex[y0,x0]*(1-fx)*(1-fy)+tex[y0,x1]*fx*(1-fy)+tex[y1,x0]*(1-fx)*fy+tex[y1,x1]*fx*fy
def ss(a,b,x): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def rot(u,v,a): s,c=np.sin(a),np.cos(a); return c*u-s*v, s*u+c*v
def lin(c): c=np.array(c)/255.; return np.where(c<=0.04045,c/12.92,((c+0.055)/1.055)**2.4)
def srgb(c): c=np.clip(c,0,1); return np.where(c<=0.0031308,c*12.92,1.055*c**(1/2.4)-0.055)

PAL={
 'A':dict(Deep=lin((10,2,8)),Glow=lin((235,80,160)),Heart=lin((255,150,200)),BodyTint=0.10,Wisp=0.25,Rim=0.65,FogMin=0.55,MaxOp=0.95,Scatter=0.05,DLo=0.10,DHi=0.85),
 'B':dict(Deep=lin((235,125,185)),Glow=lin((255,185,225)),Heart=lin((255,215,235)),BodyTint=0.50,Wisp=0.20,Rim=0.30,FogMin=0.08,MaxOp=0.45,Scatter=0.14,DLo=-0.10,DHi=1.30,TexScale=0.8,Warp=0.08,TopFade0=0.68,TopNarrow=0.70),
}
G=dict(DensityLo=0.10,DensityHi=0.85,TexScale=1.2,Flow=0.8,Rise=0.10,Warp=0.12,Inner=0.10,Outer=0.33,Bite=0.30,TopFade0=0.55,TopFade1=0.98,CenterY=0.45,TopNarrow=0.55)

def heart_layer(u,v,cx,cy,sz,aspect):
    ku=(u-cx)/sz+0.5; kv=(v-cy)/(sz*aspect)+0.5
    inside=(ku>0)&(ku<1)&(kv>0)&(kv<1)
    s=sampclamp(HT if sz>0.15 else HTS,ku,1-kv); return s[...,0], s[...,3]*inside, ku, kv

def mist(W,H,t,P,big=None,smalls=()):
    u,v=np.meshgrid((np.arange(W)+0.5)/W,1-(np.arange(H)+0.5)/H)
    tt=t*G['Flow']; aspect=W/H
    qx=u-0.5; qy=v-G['CenterY']
    wfac=1+(P.get('TopNarrow',G['TopNarrow'])-1)*np.clip(v,0,1)
    d=np.sqrt((qx/wfac*1.2)**2+(qy*0.8)**2)
    TS=P.get('TexScale',G['TexScale']); WA=P.get('Warp',G['Warp'])
    su=u*TS; sv=v*TS-tt*G['Rise']
    wx=samp(SB,su*0.25+tt*0.013,sv*0.25-tt*0.021); wy=samp(SB,su*0.25+0.37-tt*0.017,sv*0.25+0.71+tt*0.011)
    wu=su+(wx-0.5)*WA*2; wv=sv+(wy-0.5)*WA*2
    r=rot(wu,wv,0.0); a1=samp(SA,r[0]*0.42+tt*0.010,r[1]*0.42-tt*0.022)
    r=rot(wu,wv,2.1); a2=samp(SA,r[0]*0.75-tt*0.015,r[1]*0.75-tt*0.031)
    thick=1-(1-a1)*(1-a2)
    r=rot(wu,wv,1.1); b1=samp(SB,r[0]*0.60+tt*0.021,r[1]*0.60-tt*0.040)
    r=rot(wu,wv,4.0); b2=samp(SB,r[0]*1.05-tt*0.029,r[1]*1.05-tt*0.055)
    wisp=np.maximum(b1,b2)
    radial=1-ss(G['Inner'],G['Outer'],d-(thick-0.5)*G['Bite'])
    radial*=1-ss(P.get('TopFade0',G['TopFade0']),G['TopFade1'],v)*(1-thick*0.5)
    radial*=ss(0.02,0.16,v)
    body=ss(P['DLo'],P['DHi'],thick)*radial
    k=np.clip(body*P['BodyTint'],0,1)[...,None]
    col=P['Deep']*(1-k)+P['Glow']*k
    col=col+P['Glow']*(wisp*P['Wisp']*body*(1-body*0.6))[...,None]
    rim=ss(0.02,0.18,radial)*(1-ss(0.22,0.45,radial))*ss(0.05,0.5,thick)
    col=col+P['Glow']*(rim*P['Rim'])[...,None]
    a=(P['FogMin']+(P['MaxOp']-P['FogMin'])*body)*radial
    scatter=P['Glow']*((body*P['Scatter'])+rim*0.05)[...,None]
    # 大愛心：霧凝結（同骷髏）
    if big is not None:
        cx,cy,sz,c=big
        lum,sa,ku,kv=heart_layer(u,v,cx,cy,sz,aspect)
        m=samp(SB,ku*0.9+0.13,kv*0.9+0.57)
        form=np.clip(c,0,1); gone=np.clip(c-1,0,1); th=1-form
        keep=ss(th-0.18,th+0.18,m*0.55+sa*0.45)*(1-ss(0,1,gone*1.4-(1-kv)*0.4))
        sk=sa*keep*0.85
        hc=P['Deep']*(1-lum[...,None])+P['Heart']*lum[...,None]
        col=col*(1-sk[...,None])+hc*sk[...,None]; a=np.maximum(a,sk*0.92)
        scatter=scatter+P['Glow']*(sk*lum*0.18)[...,None]
    # 小愛心：從霧裡往上飄、邊飄邊淡（每顆 alpha 由元件餵）
    for (cx,cy,sz,al) in smalls:
        lum,sa,_,_=heart_layer(u,v,cx,cy,sz,aspect)
        sk=sa*al
        hc=P['Glow']*(1-lum[...,None])+P['Heart']*lum[...,None]
        col=col*(1-sk[...,None])+hc*sk[...,None]; a=np.maximum(a,sk*0.95)
        scatter=scatter+P['Glow']*(sk*0.15)[...,None]
    outA=np.clip(a,0,1); rgb=np.clip(col*outA[...,None]+scatter,0,1)
    return rgb,outA

LAY=(1.7,1.55,-0.125)   # 寬、高（×角色高）、中心相對身體中心往上（×角色高）；色慾 2026-12-10 實機後改 (1.5,1.55,0.18)
SPR=Image.open(U+'DipanProj_Main/Assets/GameAssets/Main/Characters/SequenceImage/Succuborn/Lust/idle/Lust-iso_idle_right-trimmed_01.png').convert('RGBA')
def frame(t,P,big,smalls,bgc=(36,32,34)):
    m=np.asarray(SPR)[...,3]>40; ys,xs=np.nonzero(m)
    S=2; h=(ys.max()-ys.min())*S; feetY=ys.max()*S; cx=(xs.min()+xs.max())/2*S
    Wc,Hc=520,620
    bg=np.ones((Hc,Wc,3))*lin(bgc)
    qw,qh=int(LAY[0]*h),int(LAY[1]*h)
    ox=Wc/2; footY=Hc-70; bodyC=footY-h/2; qcy=bodyC-LAY[2]*h
    rgb,al=mist(qw,qh,t,P,big,smalls)
    x0=int(ox-qw/2); y0=int(qcy-qh/2)
    xs0,ys0=max(0,x0),max(0,y0); xs1,ys1=min(Wc,x0+qw),min(Hc,y0+qh)
    reg=bg[ys0:ys1,xs0:xs1]; r2=rgb[ys0-y0:ys1-y0,xs0-x0:xs1-x0]; a2=al[ys0-y0:ys1-y0,xs0-x0:xs1-x0]
    reg[:]=r2+reg*(1-a2[...,None])
    img=Image.fromarray((srgb(bg)*255).astype(np.uint8))
    big_s=SPR.resize((256*S,256*S),Image.NEAREST)
    img.paste(big_s,(int(ox-cx),int(footY-feetY)),big_s)
    return img
# 三格：只有小愛心／大愛心凝結中＋小愛心／大愛心成形
SM1=[(0.30,0.60,0.085,0.9),(0.68,0.70,0.07,0.6),(0.42,0.86,0.06,0.35)]
SM2=[(0.62,0.58,0.08,0.95),(0.33,0.78,0.065,0.55)]
cells=[(0.3,None,SM1),(1.0,(0.37,0.70,0.22,0.55),SM2),(1.6,(0.37,0.72,0.22,1.0),[(0.64,0.66,0.075,0.8)])]
rows=[]
for key in ['A','B']:
    ims=[frame(t,PAL[key],b,s) for (t,b,s) in cells]
    W=sum(i.width for i in ims); R=Image.new('RGB',(W,ims[0].height+30),(20,20,20)); d=ImageDraw.Draw(R)
    x=0
    for i in ims: R.paste(i,(x,30)); x+=i.width
    try: f=ImageFont.truetype('/usr/share/fonts/opentype/noto/NotoSansCJK-Regular.ttc',20)
    except: f=None
    d.text((10,4),{'A':'A：暗紫紅本體＋粉色邊光','B':'B：半透明粉色煙'}[key],fill=(255,220,240),font=f)
    rows.append(R)
out=Image.new('RGB',(rows[0].width,sum(r.height for r in rows)))
y=0
for r in rows: out.paste(r,(0,y)); y+=r.height
out.save('lust_mist_AB.png'); print(out.size)
