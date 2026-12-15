# 遊戲版（BloodlineBlackSun.cs AdvanceLines 的距離貼圖＋BloodlineBlackSun.shader frag）逐行翻成 numpy，跟 sim.py 同一時刻比
import numpy as np, crow, crow3, sim, cv2
from PIL import Image
crow.STROKES=crow3.STROKES; crow.SHARP=crow3.SHARP
N=256; DMAX=0.25
polys=crow.polylines()
segA=[];segB=[];S0=[];S1=[];acc=0
for p in polys:
    for k in range(1,len(p)):
        L=np.linalg.norm(p[k]-p[k-1]); segA.append(p[k-1]); segB.append(p[k]); S0.append(acc); S1.append(acc+L); acc+=L
TOT=acc
yy,xx=np.mgrid[0:N,0:N]; PX=(xx+0.5)*2/N-1; PY=(yy+0.5)*2/N-1
def dist_tex(prog, steps=60):
    dist=np.full((N,N),DMAX,np.float32); drawn=0
    for st in range(1,steps+1):          # 模擬「每幀補一小段」
        target=min(prog*TOT, prog*TOT*st/steps)
        for a,b,s0,s1 in zip(segA,segB,S0,S1):
            if s1<=drawn: continue
            if s0>=target: break
            L=s1-s0; u0=np.clip((drawn-s0)/L,0,1) if L>1e-6 else 0; u1=np.clip((target-s0)/L,0,1) if L>1e-6 else 1
            pa=a+(b-a)*u0; pb=a+(b-a)*u1; ab=pb-pa
            t=np.clip(((PX-pa[0])*ab[0]+(PY-pa[1])*ab[1])/max(1e-10,ab@ab),0,1)
            d=np.hypot(PX-(pa[0]+ab[0]*t),PY-(pa[1]+ab[1]*t)); dist=np.minimum(dist,d)
        drawn=target
    return np.round(np.clip(dist/DMAX,0,1)*255)/255
def bilinear(img,u,v):
    x=u*N-0.5; y=v*N-0.5; x0=np.floor(x).astype(int); y0=np.floor(y).astype(int); fx=x-x0; fy=y-y0
    g=lambda yi,xi: img[np.clip(yi,0,N-1),np.clip(xi,0,N-1)]
    return g(y0,x0)*(1-fx)*(1-fy)+g(y0,x0+1)*fx*(1-fy)+g(y0+1,x0)*(1-fx)*fy+g(y0+1,x0+1)*fx*fy
GOLD=sim.GOLD; GOLD2=sim.GOLD2
def frag(size,R,t,prog,flash,tip,tex,facing=1,Q=1.9,CS=0.92,LW=0.032,GW=0.10):
    c=(size-1)/2; jj,ii=np.mgrid[0:size,0:size].astype(np.float32)
    px=(ii-c)/R; py=(c-jj)/R; r=np.hypot(px,py)+1e-5; th=np.arctan2(py,px); o=r-1
    st=np.clip(0.55+0.25*np.sin(7*th+t*0.6)+0.15*np.sin(13*th-t*0.9+1.3)+0.10*np.sin(23*th+t*1.4+2.1),0,1.2)
    cor=np.minimum(np.where(o>0,np.exp(-o/0.16)*(0.55+0.45*st)+0.35*np.exp(-o/0.45)*st,0),1.5)*np.clip((Q-r)/(Q*0.18),0,1)
    rgb=GOLD2*cor[...,None]
    aa=np.clip((1-r)*R*0.8+0.5,0,1); limb=np.where(r<1,0.22*sim.ss(0.78,1.0,r)**2,0)
    rgb=rgb*(1-aa[...,None])+(np.array([0.035,0.025,0.035])+GOLD*limb[...,None])*aa[...,None]
    rgb+=GOLD*(np.exp(-(o/0.022)**2)*1.5)[...,None]
    if prog>=0:
        u=(px*facing/CS)*0.5+0.5; v=(py/CS)*0.5+0.5; ins=(u>0)&(u<1)&(v>0)&(v<1)
        d=bilinear(tex,u,v)*DMAX*CS
        core=np.clip((LW*0.5-d)*R+0.5,0,1); sg=GW*0.5; glow=(LW/(2.5066*sg))*np.exp(-d*d/(2*sg*sg))
        rgb+=((GOLD*core[...,None]*1.25+GOLD2*glow[...,None]*1.4)*(1+flash))*ins[...,None]
        if tip is not None: rgb+=np.array([1,0.95,0.8])*(np.exp(-((px-tip[0])**2+(py-tip[1])**2)/0.05**2)*1.6)[...,None]
    return rgb
def pointat(prog):
    s=prog*TOT
    for a,b,s0,s1 in zip(segA,segB,S0,S1):
        if s<=s1: return a+(b-a)*((s-s0)/(s1-s0) if s1-s0>1e-6 else 0)
    return segB[-1]
out=[]
for t in (2.0,3.2):
    tD=t-1.3; u=np.clip(tD/1.5,0,1); prog=u*u*(3-2*u) if u<1 else 1.0; fl=0.7*np.exp(-(tD-1.5)/0.25) if tD>=1.5 else 0
    R=0.5*sim.H; size=int(R*2*1.9)|1; tip=pointat(prog)*0.92 if 0<prog<1 else None
    g=frag(size,R,t,prog,fl,tip,dist_tex(prog))
    s,_=sim.sun_rgba(size,R,t); m,tp=sim.crow_mask(size,R,prog); gl=cv2.GaussianBlur(m,(0,0),0.10*R*0.5); lb=1+fl
    s=s+GOLD*(m[...,None]*1.25*lb)+GOLD2*(gl[...,None]*1.4*lb)
    if tp is not None and prog<1:
        yy2,xx2=np.mgrid[0:size,0:size]; c=(size-1)/2
        s+=np.array([1,0.95,0.8])*(np.exp(-((xx2-(c+tp[0]*0.92*R))**2+(yy2-(c-tp[1]*0.92*R))**2)/(0.05*R)**2)*1.6)[...,None]
    diff=np.abs(np.clip(g,0,1)-np.clip(s,0,1)); print(f't={t} prog={prog:.2f} 平均差 {diff.mean()*255:.2f}/255  >24/255 的像素 {(diff.max(-1)>24/255).mean()*100:.2f}%')
    out.append(np.concatenate([np.clip(s,0,1),np.clip(g,0,1)],1))
Image.fromarray((np.concatenate(out,0)*255).astype(np.uint8)).resize((size,size)).save('port_check2.png')
