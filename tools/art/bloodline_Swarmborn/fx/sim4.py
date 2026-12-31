# 蟲龍捲 v2：python3 sim2.py <名> [t1,t2..]
# v2 改：①爬行＝俯視蟲朝移動方向、六腿三角步態跟距離綁定、走走停停、彎路；從土洞爬出來 ②散場＝由上往下一隻隻脫隊，順切線飛出、自己轉向、分股飛走
import cv2,numpy as np,sys,os
from multiprocessing import Pool
cv2.setNumThreads(1)
lin=lambda c:np.power(np.clip(c,0,1),2.2).astype(np.float32); srgb=lambda c:np.power(np.clip(c,0,1),1/2.2)
ss=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1))
W,H=1280,820; FX,FY=640.,640.; EH=259.; FPS=30; SQ=.40; BSQ=.66
T_ON,T_UP,T_FULL,T_REL,T_END=.7,2.7,4.5,5.7,9.4
U='/mnt/user-data/uploads/DipanProj/TempImage/'
fl=cv2.imread(U+'bloodline_SpiritRoot_fx/work/floor.png')[:,:,::-1].astype(np.float32)/255; FLOOR=lin(fl[110:110+H,640:640+W])
st=cv2.imread(U+'remake_Swarmborn_fx/work/emp_idle512_strip.png',-1).astype(np.float32)/255; sc=EH/268.; EMP=[]
for i in range(15):
    c=st[:,300*i:300*i+300]; p=np.dstack([lin(c[...,2::-1])*c[...,3:],c[...,3]]); M=np.float32([[sc,0,FX-162*sc],[0,sc,FY-279*sc+4]]); EMP.append(cv2.warpAffine(p,M,(W,H),flags=cv2.INTER_LINEAR))
def mips(P):
    B=np.load(P).astype(np.float32); m=[[b] for b in B]
    for q in m:
        for _ in range(4): q.append(cv2.resize(q[-1],None,fx=.5,fy=.5,interpolation=cv2.INTER_AREA))
    return m
BUG='mix'; SP=('reaper','serpent','maw','ray'); SMU=np.array([1.32,1.5,1.2,1.25]); SIDES=[mips(f'bugs_{b}.npy') for b in SP]; TOPS=[mips(f'top_{b}.npy') for b in SP]; MU=1.; NF=12; STRIDE=205.
rng=np.random.default_rng(11); NB,NS=120,760; N=NB+NS; big=np.arange(N)<NB
hs=np.concatenate([(np.arange(NB)+rng.random(NB))/NB,(np.arange(NS)+rng.random(NS))/NS]); rng.shuffle(hs[:NB]); rng.shuffle(hs[NB:]); hs=hs**1.12
TW=1.55*EH; rad=lambda h:EH*(.375+.03*h+.40*h*h)
size=np.where(big,rng.uniform(.17,.225,N),rng.uniform(.075,.115,N))*EH/300.*MU
ribbon=rng.integers(0,3,N)*2*np.pi/3; loose=rng.random(N)<.20
phi0=2*np.pi*.95*hs+ribbon+rng.normal(0,.27,N)+np.where(loose,rng.uniform(-np.pi,np.pi,N),0)
rj=rng.normal(1,.07,N)*np.where(loose,rng.uniform(.93,1.16,N),1); top=np.clip((hs-.62)/.38,0,1); rj=rj*(1+top*rng.uniform(-.30,.34,N)); yj=top*rng.normal(0,.13,N)*TW
ta=T_UP+(T_FULL-T_UP)*hs**.8*rng.uniform(.75,1.,N)-.1; tau=np.maximum(.3,.95*hs); wob=rng.random((N,6))*6.28; fpsw=rng.uniform(15,20,N); ph=rng.random(N)*4
DT=1/120; TS=np.arange(0,T_END+.2,DT); NT=len(TS)
OM=1.2+4.3*ss(T_ON+.8,T_FULL,TS)+2.2*ss(T_FULL+.1,T_REL-.2,TS)-3.0*ss(T_REL-.1,T_REL+.9,TS); TH=np.cumsum(OM)*DT; thf=lambda t:np.interp(t,TS,TH)
def axis(h,t): a=EH*.30*np.clip(h,0,1.2)**2; return a*np.sin(2.6*h-3.0*t),a*.8*np.cos(2.2*h-2.3*t)
def orbit(t):   # 全部蟲在時刻 t 的繞行位置（向量化）
    th=phi0-thf(t); g=ss(0,1,(t-ta)/tau); h=hs*g; r=rad(h)*rj*(1+.035*np.sin(3.1*t+wob[:,0])); ax,az=axis(h,t)
    return np.stack([ax+r*np.cos(th),az+r*np.sin(th),h*TW+yj*g+EH*.05*np.minimum(1,(t-ta)/.2)+EH*.022*np.sin(4.3*t+wob[:,1])],1)
# ── 爬行路徑：速度走走停停、路線彎曲；時間從 ta 往回推 ──
K=240; CR=[]   # 每隻：te、時間軸、xy、距離
lead=rng.uniform(.95,2.0,N)*np.where(big,1.,.92); te=np.maximum(ta-lead,T_ON+rng.random(N)*.45); cdur=ta-te; re_=rng.uniform(.95,2.35,N)*EH
dk=np.linspace(0,1,K)
for i in range(N):
    d=cdur[i]; tt=dk*d; v=np.ones(K); t0=rng.uniform(.15,.5)
    while t0<d-.12:                       # 停頓：0.06～0.14 秒，前後急停急走
        w=rng.uniform(.05,.12); v*=1-.93*np.exp(-((tt-t0)/w)**4); t0+=rng.uniform(.26,.62)
    v*=.75+.25*np.sin(tt*rng.uniform(5,9)+wob[i,2])**2; v[:4]*=.4; s=np.cumsum(v); s=(s-s[0])/(s[-1]-s[0])
    r=re_[i]+(rad(0)*rj[i]-re_[i])*s**1.02; A=rng.uniform(.06,.17)*np.sin(np.pi*s)**.7
    th1=phi0[i]-thf(ta[i]); th=th1+(1-s)*rng.uniform(-1.05,1.75)+A*np.sin(2*np.pi*rng.uniform(1.1,2.3)*s+wob[i,3])
    xy=np.stack([r*np.cos(th),r*np.sin(th)],1); ds=np.r_[0,np.cumsum(np.hypot(*np.diff(xy,axis=0).T))]
    q=np.gradient(xy,axis=0); ker=np.ones(13)/13; q=np.stack([np.convolve(np.pad(q[:,j],6,'edge'),ker,'valid') for j in(0,1)],1)   # 朝向平滑
    CR.append((xy,ds,np.unwrap(np.arctan2(q[:,1],q[:,0]))))
# ── 脫隊飛走 ──
hh=np.clip(hs*TW+yj,0,None)/TW; order=np.clip(1-hh/hh.max(),0,1); tr=T_REL+1.45*order**.9+rng.random(N)*.30
FL=8; fa=np.sort((np.arange(FL)+rng.uniform(-.28,.28,FL))/FL*2*np.pi); fv=rng.uniform(.22,.80,FL)   # 九股：方向、爬升
pr=np.zeros((N,3)); vr=np.zeros((N,3)); 
for i in range(N): a,b=orbit(tr[i])[i],orbit(tr[i]+.01)[i]; pr[i]=a; vr[i]=(b-a)/.01
az0=np.arctan2(vr[:,1],vr[:,0]); dif=lambda a,b:(a-b+np.pi)%(2*np.pi)-np.pi
# 選前方 0～120 度內的一股（繞行是遞減角方向，往前＝再往同方向轉一點）
cost=np.abs(dif(fa[None],az0[:,None]-.35))+rng.normal(0,.22,(N,FL)); fk=cost.argmin(1); gz=fa[fk]+rng.normal(0,.05,N); lone=rng.random(N)<.10
# 八股蟲流各一種蟲：對面兩股同種，相鄰必不同；再挑讓四種數量最平均的配法
import itertools
_fc=np.bincount(fk,minlength=FL); _ang=np.argsort(np.argsort(np.mod(fa,2*np.pi)))
fsp=min((np.array(p)[_ang%4] for p in itertools.permutations(range(4))),key=lambda a:np.abs(np.bincount(a,_fc,4)*SMU**2-(_fc.sum()*np.mean(SMU**2)/4)).sum())
sp=np.where(lone,rng.integers(0,4,N),fsp[fk]); size=size*SMU[sp]; print('各種數量',np.bincount(sp),'大隻',np.bincount(sp[big]),'各股',fsp,'方位',np.degrees(fa).round())
gz=np.where(lone,rng.uniform(0,2*np.pi,N),gz)
spd=rng.uniform(2.5,3.7,N)*EH*np.where(big,.92,1.); climb=np.where(lone,rng.uniform(-.05,.9,N),fv[fk]+rng.normal(0,.12,N))*EH*1.05
lane=rng.normal(0,.17,N)*EH; laneh=rng.normal(0,.13,N)*EH
FP=np.full((NT,N,3),np.nan,np.float32); P=pr.copy(); V=vr.copy(); on=np.zeros(N,bool); w1=rng.uniform(7,12,N); w2=rng.uniform(13,21,N); amp=np.where(big,1.,1.35)
for k in range(NT):
    t=TS[k]; new=(~on)&(t>=tr); on|=new; u=np.maximum(t-tr,0)
    want=.55+.45*ss(.05,.9,u); gzz=gz+.45*np.sin(1.9*u+wob[:,4])*ss(.2,.8,u)   # 起飛先慢再加速，航向緩緩擺
    G=np.stack([np.cos(gzz)*spd*want,np.sin(gzz)*spd*want,climb*ss(0,.6,u)],1)
    dx_,dz_=np.cos(gz),np.sin(gz); al_=P[:,0]*dx_+P[:,1]*dz_; lt=-P[:,0]*dz_+P[:,1]*dx_; coh=(3.2*ss(.15,.7,u)*np.where(lone,0,1))   # 往自己那股蟲流的中線靠
    el=lt-lane; hy_=P[:,2]-(EH*(.95+.10*np.sin(fk*2.1))+np.maximum(al_,0)*(climb/spd)+laneh); G[:,0]+=dz_*el*coh; G[:,1]-=dx_*el*coh; G[:,2]-=hy_*coh*.8; resp=1.2+2.6*ss(0,.5,u); V=np.where(on[:,None],V+(G-V)*(resp*DT)[:,None],V)
    n=np.stack([-V[:,1],V[:,0]],1); n/=np.linalg.norm(n,axis=1,keepdims=True)+1e-3; fl_=EH*amp*ss(.05,.4,u)
    J=np.stack([n[:,0]*np.sin(w1*t+wob[:,0]),n[:,1]*np.sin(w1*t+wob[:,0]),.8*np.sin(w2*t*.7+wob[:,1])],1)*(fl_*.42)[:,None]
    P=np.where(on[:,None],P+(V+J)*DT,P); P[:,2]=np.maximum(P[:,2],EH*.10); FP[k]=np.where(on[:,None],P,np.nan)
def frame_state(t):
    """回傳 list：(z,i,X,Y,vx,vy,階段,額外)；階段 0 爬 1 繞 2 飛走"""
    O,O2=orbit(t),orbit(t+.015); k=min(int(t/DT),NT-3); L=[]
    for i in range(N):
        if t<te[i]: continue
        if t<ta[i]:
            f=(t-te[i])/cdur[i]*(K-1); a=int(f); w=f-a; b=min(a+1,K-1); xy,ds,hd=CR[i]; p=xy[a]*(1-w)+xy[b]*w; L.append((p[1],i,FX+p[0],FY+p[1]*SQ,hd[a]*(1-w)+hd[b]*w,ds[a]*(1-w)+ds[b]*w,0,0))
        elif t<tr[i]: p,q=O[i],O2[i]; L.append((p[1],i,FX+p[0],FY+p[1]*SQ-p[2],(q[0]-p[0])/.015,((q[1]-p[1])*SQ-(q[2]-p[2]))/.015,1,np.hypot(q[0]-p[0],q[1]-p[1])/.015))
        else:
            p,q=FP[k,i],FP[min(k+2,NT-1),i]
            if np.isnan(p[0]): p=pr[i]; q=pr[i]+vr[i]*.0166
            L.append((p[1],i,FX+p[0],FY+p[1]*SQ-p[2],(q[0]-p[0])/.0166,((q[1]-p[1])*SQ-(q[2]-p[2]))/.0166,2,np.hypot(q[0]-p[0],q[1]-p[1])/.0166))
    L.sort(key=lambda q:q[0]); return L
def put(I,m,x,y,A,q,shade,alpha,glow,rev=None):
    k=0
    while q<.5 and k<4: q*=2; k+=1; A=A*2
    src=m[k]; hS=src.shape[0]/2; R=int(np.ceil(hS*q*1.05))+2; x0,y0=int(np.floor(x))-R,int(np.floor(y))-R; D=2*R
    if x0>=W or y0>=H or x0+D<=0 or y0+D<=0: return
    if rev is not None: src=src*np.clip((np.arange(src.shape[1],dtype=np.float32)-(hS+rev/2**k))/(6/2**k+1),0,1)[None,:,None]
    T=np.array([x-x0,y-y0])-A@np.array([hS,hS]); p=cv2.warpAffine(src,np.float32(np.c_[A,T]),(D,D),flags=cv2.INTER_LINEAR)
    a0,b0=max(0,-x0),max(0,-y0); a1,b1=min(D,W-x0),min(D,H-y0)
    p=p[b0:b1,a0:a1]*alpha; d=I[y0+b0:y0+b1,x0+a0:x0+a1]; d*=1-p[...,3:4]; d+=p[...,:3]*shade; d+=p[...,4:5]*np.float32([1.5,.48,.06])*glow
rot=lambda a:np.array([[np.cos(a),-np.sin(a)],[np.sin(a),np.cos(a)]])
def topA(S,scr_ang,sq): ph_=np.arctan2(np.sin(scr_ang)/sq,np.cos(scr_ang)); return np.diag([1.,sq])@rot(ph_)*S
YY,XX=np.mgrid[0:H,0:W].astype(np.float32)
def noise(n,sg,seed): r=np.random.default_rng(seed).standard_normal((n,n)).astype(np.float32); r=cv2.GaussianBlur(np.tile(r,(3,3)),(0,0),sg)[n:2*n,n:2*n]; lo,hi=np.percentile(r,[2,98]); return np.clip((r-lo)/(hi-lo),0,1)
NZ=noise(512,7,1)*.6+noise(512,3,2)*.4
def haze(t,front):
    amt=ss(T_UP+.2,T_FULL,t)*(1-ss(T_REL+.5,T_REL+1.7,t))
    if amt<=0: return None
    tp=ss(T_UP,T_FULL+.1,t)*(1-.85*ss(T_REL,T_REL+1.6,t)); h=(FY-YY)/TW; z=0.
    for _ in range(3): r=rad(np.clip(h,0,1))*.95; ax,az=axis(np.clip(h,0,1),t); u=np.clip((XX-FX-ax)/r,-1,1); z=np.sqrt(1-u*u)*(1 if front else -1); h=(FY+(z*r+az)*SQ-YY-EH*.05)/TW
    e=np.abs(XX-FX-ax)/r; th=np.arctan2(z,u); tt=float(thf(t)); bnd=.5+.5*np.cos(3*(th+tt)-6*np.pi*.95*h)
    n=cv2.remap(NZ,(((th+tt)/(2*np.pi)*1024)%512).astype(np.float32),((h*700+tt*52)%512).astype(np.float32),cv2.INTER_LINEAR,borderMode=cv2.BORDER_WRAP)
    a=(e<1)*ss(1.,.93,e)*ss(-.03,.06,h)*ss(tp*.98,tp*.98-.34,h)*ss(.12,.60,n*.62+bnd*.50); return (a*amt*(.93 if front else .75)).astype(np.float32),(bnd*n).astype(np.float32)
def frame(t):
    I=FLOOR.copy(); live=ss(T_UP,T_FULL,t)*(1-ss(T_REL+.2,T_REL+1.6,t)); pulse=(.35+.65*ss(T_FULL,T_REL-.2,t)*(.78+.22*np.sin(t*9)))*(1-.5*ss(T_REL,T_REL+1,t))
    d=np.hypot((XX-FX),(YY-FY)/.42)/EH; I*=(1-.55*np.exp(-(d/.23)**2)-.42*live*np.exp(-(d/.62)**4))[...,None]; I+=FLOOR*(np.exp(-(d/.85)**2)*live*pulse*1.1)[...,None]*np.float32([2.2,.75,.12])
    L=frame_state(t)
    for q in L:   # 土洞：身體爬出來後慢慢合起來
        i=q[1]
        if q[6]: continue
        u=t-te[i]
        if u<.9:
            x0,z0=CR[i][0][0]; Hx,Hy=FX+x0,FY+z0*SQ; r=size[i]*300*.40; k=ss(0,.08,u)*(1-ss(.4,.9,u))*(.85 if big[i] else .55); sl=(slice(max(0,int(Hy-r*3)),max(0,min(H,int(Hy+r*2)))),slice(max(0,int(Hx-r*3)),max(0,min(W,int(Hx+r*3)))))
            if I[sl].size==0: continue
            e=((XX[sl]-Hx)/r)**2+((YY[sl]-Hy)/(r*.55))**2; I[sl]*=(1-.88*k*ss(1.1,.45,e))[...,None]; rg=np.exp(-((np.sqrt(e)-1.12)/.20)**2)*k*.6; I[sl]=I[sl]*(1-rg[...,None])+rg[...,None]*np.float32([.13,.10,.08])
            if big[i] and u<.5:
                for j in range(7):
                    s_=wob[i,j%6]+j; X1=Hx+np.sin(s_*3.1)*r*(1+2.0*u*3); Y1=Hy-r*(2.2+np.cos(s_*2.3))*u*3+r*9*u*u*2
                    if 2<X1<W-3 and 2<Y1<H-3: cv2.circle(I,(int(X1*8),int(Y1*8)),int((1.1+j%3*.5)*8),(.15,.115,.09),-1,cv2.LINE_AA,3)
    def crawl(q):
        z,i,X,Y,hd,ds,_,_=q; S=size[i]*1.04; sh=.92 if big[i] else .50; gait=ds/(STRIDE*S)+ph[i]; f=int((gait%1)*NF); hd=hd+.10*np.sin(2*np.pi*gait); left=ta[i]-t
        sa=np.arctan2(np.sin(hd)*SQ,np.cos(hd)); r=S*150; sl=(slice(max(0,int(Y-r)),max(0,min(H,int(Y+r)))),slice(max(0,int(X-r*1.3)),max(0,min(W,int(X+r*1.3)))))
        if I[sl].size: e=((XX[sl]-X)/(r*.85))**2+((YY[sl]-Y-S*18)/(r*.62))**2; I[sl]*=(1-.55*np.exp(-e*1.6))[...,None]
        if left<.12: f=NF+int(t*22+ph[i])%3
        rev=(150-ds/S) if ds/S<300 else None
        put(I,TOPS[sp[i]][f],X,Y-S*22-(1-min(left/.12,1))*S*60,topA(S,sa,BSQ),S,sh,1.,.35 if big[i] else .8,None if rev is None else rev-150-150+150)
    def fly(q):
        z,i,X,Y,vx,vy,s,v3=q; dep=np.clip(z/rad(1.),-1,1); sh=max((.62+.42*dep)*(1. if big[i] else .42),.10); al=1.; S=size[i]*(1+.10*dep); fr=int(t*fpsw[i]+ph[i]); gl=(.35 if big[i] else .8)+(1.5 if big[i] else 1.1)*pulse*(s==1)
        if s==2:
            u=t-tr[i]; sh=sh+(.95*(1. if big[i] else .60)-sh)*ss(0,.4,u); far=np.hypot(X-FX,(Y-FY+EH*.6))/EH; S*=1+.22*ss(0,1.2,u)*np.sign(z)*min(1,abs(z)/EH); al=(1-ss(2.5,3.2,far))*(1-ss(1.8,2.3,u))
            if al<=.01: return
            if abs(vy)>.62*abs(vx) and u>.12:   # 往畫面深處或往前飛：俯視圖轉向
                put(I,TOPS[sp[i]][NF+[0,1,2,1][fr%4]],X,Y,topA(S,np.arctan2(vy,vx)+.10*np.sin(9*t+wob[i,5]),.80),S,sh,al,gl); return
        idx=fr%4 if (big[i] or i%4==0) else 6+fr%2; sx=np.clip(abs(vx)/max(v3,1),.42 if s==1 else .62,1); fl=-1 if vx<0 else 1; ang=np.clip(np.arctan2(vy,max(abs(vx),60)),-.7,.7)*fl
        put(I,SIDES[sp[i]][idx],X,Y,rot(ang)@np.diag([fl*sx,1.])*S,S,sh,al,gl)
    def trails(side):
        fa_=ss(T_UP,T_UP+.6,t)*(1-ss(T_REL+.1,T_REL+1.3,t))
        if fa_<=0: return
        g=np.zeros((H//2,W//2),np.float32); n=7; Os=[orbit(t-.17*k/(n-1)) for k in range(n)]
        for q in L:
            i=q[1]
            if q[6]!=1 or (q[0]>=0)!=side or not(big[i] or i%3==0): continue
            P=[(( FX+o[i,0])/2-(12*size[i]*(1 if q[4]>0 else -1)),(FY+o[i,1]*SQ-o[i,2])/2) for k,o in enumerate(Os) if t-.17*k/(n-1)>=ta[i]]
            for k in range(len(P)-1): cv2.line(g,(int(P[k][0]*16),int(P[k][1]*16)),(int(P[k+1][0]*16),int(P[k+1][1]*16)),float((1-k/(n-1))**1.6*(1. if big[i] else .55)),2 if big[i] and k<3 else 1,cv2.LINE_AA,4)
        g=g+1.2*cv2.GaussianBlur(g,(0,0),1.6); I[:]+=(cv2.resize(g,(W,H))*fa_*(.75 if side else .30)*(.45+.55*pulse))[...,None]*np.float32([1.25,.36,.045])
    cr=[q for q in L if q[6]==0]; ai=[q for q in L if q[6]]
    for q in cr:
        if q[0]<0: crawl(q)
    hz=haze(t,False)
    if hz: a,b=hz; I=I*(1-a[...,None])+a[...,None]*(np.float32([.020,.007,.016])+b[...,None]*np.float32([.10,.025,.02])*pulse)
    trails(False)
    for q in ai:
        if q[0]<0: fly(q)
    E=EMP[int(t*12)%15]; I=I*(1-E[...,3:4])+E[...,:3]*(np.float32([1,1,1])*(1-.35*live)+np.float32([1.3,.42,.08])*(live*pulse*.55))
    for q in cr:
        if q[0]>=0: crawl(q)
    hz=haze(t,True)
    if hz: a,b=hz; I=I*(1-a[...,None])+a[...,None]*(np.float32([.020,.007,.016])+b[...,None]*np.float32([.20,.048,.035])*pulse)
    trails(True)
    for q in ai:
        if q[0]>=0: fly(q)
    s=cv2.resize(I,(W//4,H//4),interpolation=cv2.INTER_AREA); s=np.maximum(s-.55,0); s=cv2.GaussianBlur(s,(0,0),3)+.6*cv2.GaussianBlur(s,(0,0),9); I=I+cv2.resize(s,(W,H))*.55
    return (srgb(I/(1+np.maximum(I-1,0)*.5))*255).astype(np.uint8)
def job(k): cv2.imwrite(f'f_{BUG}/{k:04d}.jpg',frame(k/FPS)[:,:,::-1],[1,95]); return k
if __name__=='__main__':
    os.makedirs('f_'+BUG,exist_ok=True)
    v=sys.argv[1]
    if len(sys.argv)>2:
        ts=[float(x) for x in sys.argv[2].split(',')]
        with Pool(2) as p: F=p.map(frame,ts)
        F=[cv2.putText(f.copy(),f'{t:.2f}s',(12,40),0,1.1,(255,255,0),2) for f,t in zip(F,ts)]; c=3; o=np.vstack([np.hstack(F[i:i+c]+[np.zeros_like(F[0])]*(c-len(F[i:i+c]))) for i in range(0,len(F),c)]); cv2.imwrite(f'{v}.jpg',cv2.resize(o,None,fx=.52,fy=.52,interpolation=cv2.INTER_AREA)[:,:,::-1],[1,90])
        if len(sys.argv)>3: x,y,w,h=map(int,sys.argv[3].split(',')); cv2.imwrite(f'{v}_z.jpg',np.hstack([cv2.resize(f[y:y+h,x:x+w],None,fx=2,fy=2,interpolation=cv2.INTER_CUBIC) for f in F[:3]])[:,:,::-1],[1,90])
    else:
        with Pool(2) as p: list(p.imap_unordered(job,range(int(T_END*FPS)),chunksize=4))
        os.system(f'ffmpeg -y -loglevel error -framerate {FPS} -i f_{BUG}/%04d.jpg -c:v libx264 -crf 18 -pix_fmt yuv420p -movflags +faststart {v}.mp4'); print(os.path.getsize(v+'.mp4'))
