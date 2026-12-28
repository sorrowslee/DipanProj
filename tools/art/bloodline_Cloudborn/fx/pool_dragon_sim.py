# 潭底龍影 模擬（Linear 混色，地板＝遊戲截圖，角色＝清過的應龍序列圖）
import numpy as np, cv2, glob, sys, os
from multiprocessing import Pool
P='/mnt/user-data/uploads/DipanProj/TempImage/remake_Cloudborn_fx/src/'
lin=lambda c:np.power(np.clip(c,0,1),2.2).astype(np.float32); srgb=lambda c:np.power(np.clip(c,0,1),1/2.2)
ss=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1))
H=196.0; RX=1.17*H; RY=RX*0.47; FPS=30
# 地板：把截圖中央的該隱與血泊用右側地板補掉
F=cv2.imread('floor_src.png')[:,:,::-1].astype(np.float32)/255
mk=np.zeros(F.shape[:2],np.float32); mk[262:572,668:1024]=1; big_=lambda A,k:cv2.GaussianBlur(A,(0,0),k)
wgt=(1-mk)*1.0; wgt[:,:300]=0; wgt[:,1480:]=0; wgt[:125]=0; wgt[700:]=0; low=sum(k_*big_(F*wgt[...,None],q_) for k_,q_ in((1,38),(.05,120)))/sum(k_*big_(wgt,q_) for k_,q_ in((1,38),(.05,120)))[...,None]
sl=np.zeros_like(F); sl[:,:-372]=F[:,372:]; ll=big_(sl,38); pat=np.clip(sl/np.maximum(ll,.02)*low,0,1); mk=cv2.GaussianBlur(cv2.dilate(mk,np.ones((13,13),np.uint8)),(0,0),6)[...,None]; F=F*(1-mk)+pat*mk
X0,Y0,W,HH=380,130,920,560; floor=lin(F[Y0:Y0+HH,X0:X0+W])
rng=np.random.default_rng(5)
def tnoise(n,sig,seed):
    r=np.random.default_rng(seed).standard_normal((n,n)).astype(np.float32); r=cv2.GaussianBlur(np.tile(r,(3,3)),(0,0),sig)[n:2*n,n:2*n]; lo,hi=np.percentile(r,[1,99]); return np.clip((r-lo)/(hi-lo),0,1)
N1,N2,N3=tnoise(512,16,1),tnoise(512,10,2),tnoise(512,40,3)
def tile(T,u,v): return cv2.remap(T,((u*512)%512).astype(np.float32),((v*512)%512).astype(np.float32),cv2.INTER_LINEAR,borderMode=cv2.BORDER_WRAP)
def load(k):
    a=cv2.imread(P+f'dragon_{k}_top.png')[:,:,::-1].astype(np.float32)/255; mx=a.max(-1); al=np.clip((mx-.07)/.13,0,1); 
    core=cv2.morphologyEx((al>.5).astype(np.uint8),cv2.MORPH_CLOSE,np.ones((9,9),np.uint8)).astype(np.float32); al=np.maximum(al,cv2.GaussianBlur(cv2.erode(core,np.ones((5,5),np.uint8)),(0,0),1.5)); return np.dstack([lin(a)*al[...,None],al]).astype(np.float32)
# 身體：週期 288 → 取 576 做無縫一段（左右交叉淡化）
B=load('body')[340:684]; L=576; fd=90; seg=B[:,200:200+L+fd].copy(); w=np.linspace(0,1,fd,dtype=np.float32)[None,:,None]; seg[:,:fd]=seg[:,:fd]*w+seg[:,L:L+fd]*(1-w); BODY=cv2.resize(seg[:,:L],(L//4,86),interpolation=cv2.INTER_AREA)
HD=load('head'); HD[:,:330]*=ss(0,330,np.arange(330,dtype=np.float32))[None,:,None]
HS=cv2.resize(HD,(384,256),interpolation=cv2.INTER_AREA); HB=cv2.resize(HD,(768,512),interpolation=cv2.INTER_AREA)
# 眼睛遮罩（金色）
raw=cv2.imread(P+'dragon_head_top.png')[:,:,::-1].astype(np.float32)/255
g=((raw[...,0]>.6)&(raw[...,2]<.42)&(raw[...,0]-raw[...,2]>.35)).astype(np.uint8); n,l,s,c=cv2.connectedComponentsWithStats(cv2.morphologyEx(g,cv2.MORPH_CLOSE,np.ones((9,9),np.uint8))); o=np.argsort(s[1:,4])[::-1][:2]+1
EYES=[(float(c[i][0]),float(c[i][1]),int(s[i,2]),int(s[i,3])) for i in o]
EM=np.zeros(raw.shape[:2],np.float32)
for i in o: EM[l==i]=1
EM=cv2.dilate(EM,np.ones((7,7),np.uint8)); EMB=cv2.resize(cv2.GaussianBlur(EM,(0,0),2),(768,512),interpolation=cv2.INTER_AREA); EMS=cv2.resize(EMB,(384,256),interpolation=cv2.INTER_AREA)
blur=lambda T,s:cv2.GaussianBlur(T,(0,0),s)
BODYb=cv2.GaussianBlur(np.concatenate([BODY]*3,1),(0,0),3)[:,L//4:L//2]; HSb=blur(HS,5); HBb=blur(HB,9)
SEQ={a:[cv2.imread(f,cv2.IMREAD_UNCHANGED) for f in sorted(glob.glob(f'/home/claude/cw/yl/out/{a}/*.png'))] for a in('idle','walk')}
KS=H/170
def spr(a,i):
    q=SEQ[a][i%len(SEQ[a])][:,:,[2,1,0,3]].astype(np.float32)/255; r=lin(q[...,:3])*q[...,3:]; q=np.dstack([r,q[...,3]]); return cv2.resize(q,None,fx=KS,fy=KS,interpolation=cv2.INTER_CUBIC).clip(0,1)
def samp(T,x,y): return cv2.remap(T,x.astype(np.float32),y.astype(np.float32),cv2.INTER_LINEAR,borderMode=cv2.BORDER_CONSTANT,borderValue=0)
# ── 時間軸 ──
DUR=17.0; T_IN,T_EYE,T_OUT,T_END=5.6,7.5,9.6,10.8; W0,W1=12.4,14.6
CX0,CX1=350.0,640.0; CY=390.0
def cx_at(t): return CX0+(CX1-CX0)*np.clip((t-W0)/(W1-W0),0,1)
def moving(t): return W0<=t<W1
def rad(t):
    r=1.0
    if t<1.0: r=.42+.58*ss(0,1,t)
    if t>=W0: r=1-.6*ss(W0,W0+.35,t)
    if t>=W1: r=.4+.6*ss(W1+.1,W1+1.5,t)
    return float(r)
drops=[(k*.42+rng.random()*.2,*(lambda a,q:(q*np.cos(a),q*np.sin(a)))(rng.random()*6.28,.3+.55*rng.random()**.5)) for k in range(int(DUR/.42)+2)]
steps=[(t,cx_at(t)+(-10 if i%2 else 10)) for i,t in enumerate(np.arange(W0+.1,W1+.05,.27))]
motes=[dict(t0=rng.random()*DUR,x=rng.uniform(-.95,.95),y=rng.uniform(-.7,.8),v=rng.uniform(22,48),s=rng.uniform(1.0,2.0),l=rng.uniform(1.6,2.8)) for _ in range(46)]+[dict(t0=T_EYE+rng.random()*.5,x=rng.uniform(-1,1),y=rng.uniform(-.8,.9),v=rng.uniform(50,125),s=rng.uniform(1.2,2.7),l=rng.uniform(1.3,2.3)) for _ in range(60)]
YY,XX=np.mgrid[0:HH,0:W].astype(np.float32)
def frame(fi):
    t=fi/FPS; cx=cx_at(t); R=rad(t); out=floor.copy()
    u=(XX-cx)/RX; v=(YY-CY)/RY; r=np.sqrt(u*u+v*v); ang=np.arctan2(v,u)
    wx=XX/RX; wy=YY/RY
    # 水面高度：腳下漣漪＋零星雨滴圈＋開眼大波＋細波
    h=np.zeros_like(u)
    def ring(h,x,y,age,c,wd,amp,life):
        if age<0 or age>life: return h
        d=np.sqrt((u-x)**2+(v-y)**2)-c*age; return h+amp*(1-age/life)**1.5*np.exp(-(d/wd)**2)*np.cos(d/wd*2.2)
    for k in range(3): h=ring(h,0,0,(t%1.9)+1.9*k-.0,.42,.05,.55,3.0)
    for a in drops: h=ring(h,a[1]*R,a[2]*R,t-a[0],.34,.026,.55,1.15)
    for k in range(4): h=ring(h,0,.05,t-T_EYE-k*.22,.95,.075,1.7-.25*k,1.6)
    n1=tile(N1,wx*.55+t*.021,wy*.55-t*.013); n2=tile(N2,wx*.7-t*.024,wy*.7+t*.018); h=h+(n1+n2-1)*.42
    h=h.astype(np.float32); gx=cv2.Sobel(h,cv2.CV_32F,1,0,ksize=3)*RX/8/60; gy=cv2.Sobel(h,cv2.CV_32F,0,1,ksize=3)*RY/8/60
    # 邊緣
    wob=.17*(tile(N3,np.cos(ang)*.17+.3+t*.008,np.sin(ang)*.17+.6)-.5)*2+.055*(tile(N1,np.cos(ang)*.17+t*.014,np.sin(ang)*.17+.1)-.5)*2+.012*np.sin(ang*9+t*1.3)-.03
    e=R*(1+wob)-r; ins=ss(0,.022,e); dep=1-np.exp(-np.clip(e,0,None)*4.2)
    dep=dep*ss(.25,.85,np.full_like(e,R))*1.0+dep*.35*(1-ss(.25,.85,np.full_like(e,R)))
    # 透過水看到的地板（折射＋吸收）
    rf=cv2.remap(floor,np.clip(XX+gx*26,0,W-1).astype(np.float32),np.clip(YY+gy*18,0,HH-1).astype(np.float32),cv2.INTER_LINEAR)
    sig=np.array([7.6,4.6,3.2],np.float32); Tr=np.exp(-dep[...,None]*sig)
    sc=np.array([.0035,.017,.047],np.float32)
    # 開眼前後水變得更深
    dk=ss(T_IN,T_IN+.8,t)*(1-ss(T_OUT+.3,T_END+.4,t))
    core_=ss(.15,.95,e)[...,None]; water=rf*Tr*.9+sc*(1-Tr)*(1-.62*core_)*(1-.35*dk)
    uu=u+gx*.10; vv=v+gy*.10; vis_edge=ss(.05,.32,e)
    # 繞圈的龍
    ringV=(1-ss(T_IN,T_IN+.9,t))+ss(T_END-.3,T_END+1.0,t); ringV*=ss(.5,1.5,t)*(1-ss(W0-.35,W0+.1,t))+ss(W1+.7,W1+1.9,t)
    if ringV>.01:
        om=.80; th=1.1+om*t; a=np.arctan2(vv,uu); rr=np.sqrt(uu*uu+vv*vv)
        LEN,R0,KD,HW=7.7,.655,.012,.140      # 身長(弧度)、頭的半徑、每弧度往內縮、半寬
        Rad=lambda b:R0-KD*b-.30*ss(4.3,7.7,b)+(.102-.035*ss(4.5,7.7,b))*np.sin(2.55*b-t*2.3)*(.35+.65*np.clip(b*.7,0,1))
        base=(th-a)%(2*np.pi); q=np.zeros(u.shape+(4,),np.float32); dv2=np.zeros_like(u)
        for wd_ in (1,0):                      # 先畫裡圈（尾），再畫外圈（頭）
            beh=base+2*np.pi*wd_; tp=beh/LEN; s=(R0+.02)*beh; sl_=(Rad(beh+.05)-Rad(beh-.05))/.1/np.maximum(Rad(beh),.2)
            hw=HW*(1-.84*ss(.30,1.0,tp)); d=(rr-Rad(beh))/np.sqrt(1+sl_*sl_)
            x=((-s/(2*HW/86*L/4))%1.0)*(L//4-1); y=(d/hw*.5+.5)*85
            dv=np.clip(.58+.52*np.sin(beh*1.25-t*.9+1.2),0,1)
            q0=samp(BODY,x,y); q1=samp(BODYb,x,y); p_=q1+(q0-q1)*(dv*(1-ss(.50,.80,tp)))[...,None]
            p_*=((beh<LEN)&(y>=0)&(y<=85))[...,None]*(1-ss(.88,1.0,tp))[...,None]*ss(.0,.10,beh)[...,None]
            q=p_+q*(1-p_[...,3:]); dv2=dv*p_[...,3]+dv2*(1-p_[...,3])
        hr=Rad(0.); hx,hy=hr*np.cos(th),hr*np.sin(th); b1=.12; tx=hx-Rad(b1)*np.cos(th-b1); ty=hy-Rad(b1)*np.sin(th-b1); ta=np.arctan2(ty,tx)+.14+.05*np.sin(t*1.7); tx,ty=np.cos(ta),np.sin(ta)
        px,py=uu-hx,vv-hy; sx=px*tx+py*ty; sy=-px*ty+py*tx; k=384/.80
        hxp=sx*k+92; hyp=sy*k+128; hq=samp(HS,hxp,hyp)*.92+samp(HSb,hxp,hyp)*.08
        q=hq+q*(1-hq[...,3:]); dv2=dv2*(1-hq[...,3])+hq[...,3]
        glint=.75+.6*(tile(N2,wx*.9+t*.05,wy*.9)>.5)*tile(N2,wx*.9+t*.05,wy*.9); vis_r=ss(.03,.20,e)
        am=(vis_r*ringV*(.20+.76*dv2))[...,None]; tint=np.array([.34,.64,.95],np.float32)
        water=water*(1-q[...,3:]*am*.85)+q[...,:3]*tint*am*glint[...,None]*1.15
        em=samp(EMS,hxp,hyp); water+= (em*vis_r*ringV)[...,None]*np.array([1.0,.62,.12],np.float32)*.55
    # 巨龍正面浮上來
    big=ss(T_IN+.7,T_EYE-.1,t)*(1-ss(T_OUT,T_END,t))
    if big>.01:
        z=.74+.26*ss(T_IN+.5,T_EYE+.1,t)+.03*np.sin(t*1.7)-.12*ss(T_OUT,T_END,t); Lh=2.95*z; k=768/Lh
        ex=.5*(EYES[0][0]+EYES[1][0])/2; ey=.5*(EYES[0][1]+EYES[1][1])/2
        hxp=(vv-.30)*k+ex; hyp=-uu*k+ey          # 鼻子朝下（朝鏡頭）
        q0=samp(HB,hxp,hyp); q1=samp(HBb,hxp,hyp); cl=ss(T_EYE-1.0,T_EYE+.3,t)*(1-ss(T_OUT,T_END,t)); q=q1+(q0-q1)*cl
        op=ss(T_EYE,T_EYE+.16,t)*(1-ss(T_OUT+.1,T_OUT+.55,t)); em=samp(EMB,hxp,hyp)
        am=(vis_edge*big*(.34+.42*cl))[...,None]; tint=np.array([.22,.52,.90],np.float32); bodyc=q[...,:3]*(1-em[...,None]*(1-.05))
        water=water*(1-q[...,3:]*am)+bodyc*tint*am*1.05
        fl=1+1.3*np.exp(-max(0,t-T_EYE)*5)
        water+=(em*op*vis_edge)[...,None]*np.array([1.0,.60,.10],np.float32)*1.5*fl
        for E in EYES:
            gxp=(E[0]*.5-ex)/k+.30; gup=-(E[1]*.5-ey)/k; dd=((u-gup)**2+(v-gxp)**2)
            water+=((np.exp(-dd/.012)*.55+np.exp(-dd/.07)*.16)*op*fl*ins)[...,None]*np.array([1.0,.55,.12],np.float32)
    # 水面：光網、反光、漣漪亮線
    c1=1-np.abs(2*tile(N1,wx*.95+t*.03+gx*.02,wy*.95+t*.022)-1); c2=1-np.abs(2*tile(N1,wx*1.1-t*.026+.4,wy*1.1+t*.031+.2)-1); ca=np.clip(c1*c2,0,1)**5
    shal=np.exp(-((e-.10)/.13)**2); water+=(ca*(.10+.50*shal))[...,None]*np.array([.20,.46,.58],np.float32)*.62
    lit=np.clip(-(gy*1.1+gx*.5)-.10,0,1.2); water+=(lit**1.4)[...,None]*np.array([.42,.66,.85],np.float32)*.36
    water*=(1-np.clip((gy*1.0+gx*.4),0,1)*.16)[...,None]
    rim=np.exp(-((e-.018)/.011)**2)*(.35+.9*tile(N1,np.cos(ang)*.5+t*.02,np.sin(ang)*.5)); water+=(rim*(.60+.40*np.clip(-v,-1,1)))[...,None]*np.array([.34,.58,.70],np.float32)*.42
    wet=ss(-.085,0,e)*(1-ins)
    out=out*(1-wet*.42)[...,None]
    # 走路留下的水紋（貼地淡圈）
    for st,sxp in steps:
        ag=t-st
        if 0<ag<1.5:
            d=np.sqrt(((XX-sxp)/RX)**2+((YY-CY)/RY)**2); rr=.08+.30*ag
            rg=np.exp(-((d-rr)/.020)**2)+.6*np.exp(-((d-rr*.6)/.018)**2); dkk=np.clip(1-d/rr,0,1)**.4*(d<rr)*.30; f=(1-ag/1.5)**1.4
            out=out*(1-(dkk*f)[...,None]*np.array([.9,.6,.45],np.float32))+(rg*f)[...,None]*np.array([.16,.30,.40],np.float32)*.55
    out=out*(1-ins[...,None])+water*ins[...,None]
    # 角色
    a='walk' if moving(t) else 'idle'; sp=spr(a,int(t*(12 if a=='walk' else 9))); foot=214*KS; x0=int(round(cx-sp.shape[1]/2+2)); y0=int(round(CY+8-foot))
    # 倒影
    fl_=sp[:int(foot)][::-1]; hh=min(fl_.shape[0],HH-(y0+int(foot))); yy0=y0+int(foot)-4; hh=min(hh,HH-yy0); lay=np.zeros((HH,W,4),np.float32); lay[yy0:yy0+hh,x0:x0+sp.shape[1]]=fl_[:hh]
    lay=cv2.remap(cv2.resize(cv2.resize(lay,None,fx=.5,fy=.5,interpolation=cv2.INTER_AREA),(W,HH)),(XX+gx*22).astype(np.float32),(YY+gy*12).astype(np.float32),cv2.INTER_LINEAR); k_=(ins*vis_edge*.30*(1-.75*(big if big>.01 else 0))*np.exp(-np.clip(YY-CY,0,None)/70))[...,None]
    out=out*(1-lay[...,3:]*k_)+lay[...,:3]*k_*np.array([.6,.85,1.0],np.float32)
    def dots(front):
        for q in motes:
            ag=t-q['t0']
            if not 0<ag<q['l'] or (q['y']>.05)!=front or R<.8: continue
            f=ag/q['l']; X=cx+q['x']*RX*R*.9+4*np.sin(ag*2+q['x']*9); Y=CY+q['y']*RY*R*.85-q['v']*ag*(1-.25*f); a_=np.sin(np.pi*min(1,f*1.02))**.7
            if (q['x']**2+q['y']**2)>.95: continue
            rr=int(q['s']*4+2); xi,yi=int(X),int(Y)
            if xi-rr<0 or yi-rr<0 or xi+rr>=W or yi+rr>=HH: continue
            yy,xx=np.mgrid[yi-rr:yi+rr+1,xi-rr:xi+rr+1]; d=((xx-X)/q['s'])**2+((yy-Y)/(q['s']*1.25))**2; gl=(np.exp(-d*.9)*.85+np.exp(-d*.12)*.10)*a_
            out[yi-rr:yi+rr+1,xi-rr:xi+rr+1]+=gl[...,None]*np.array([.42,.72,.95],np.float32)
    dots(False)
    out[y0:y0+sp.shape[0],x0:x0+sp.shape[1]]=out[y0:y0+sp.shape[0],x0:x0+sp.shape[1]]*(1-sp[...,3:])+sp[...,:3]
    dots(True)
    return (srgb(out)*255).astype(np.uint8)
if __name__=='__main__':
    if sys.argv[1]=='still':
        fs=[frame(int(float(x)*FPS)) for x in sys.argv[2].split(',')]; cols=2; rows=-(-len(fs)//cols); S=np.zeros((rows*HH,cols*W,3),np.uint8)
        for i,f in enumerate(fs): S[i//cols*HH:(i//cols+1)*HH,i%cols*W:(i%cols+1)*W]=f
        cv2.imwrite('still.jpg',S[:,:,::-1],[1,92])
    else:
        cv2.setNumThreads(1); import subprocess
        p=subprocess.Popen(['ffmpeg','-y','-loglevel','error','-f','rawvideo','-pix_fmt','rgb24','-s',f'{W}x{HH}','-r',str(FPS),'-i','-','-c:v','libx264','-crf','17','-preset','slow','-pix_fmt','yuv420p','-movflags','+faststart',sys.argv[2]],stdin=subprocess.PIPE)
        with Pool(2) as po:
            for f in po.imap(frame,range(int(DUR*FPS)),chunksize=4): p.stdin.write(f.tobytes())
        p.stdin.close(); p.wait()
