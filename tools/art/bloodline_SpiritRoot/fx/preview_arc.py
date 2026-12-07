# 化神期身邊電弧預覽（照抄 BloodlineArc.cs／BloodlineArc.shader；用到折線距離近似 uv.y）
import numpy as np, math, random, sys
from PIL import Image
CH=sys.argv[1]; OUT=sys.argv[2]
S=2  # 256 → 512
char=Image.open(CH).convert('RGBA').resize((512,512),Image.NEAREST)
bbox=(82*S,42*S,166*S,220*S); H=(bbox[3]-bbox[1])*1.0; feet=np.array([(bbox[0]+bbox[2])/2, bbox[3]],float)
W=Hh=512
def srgb2lin(c): c=np.array(c,float); return np.where(c<=0.04045,c/12.92,((c+0.055)/1.055)**2.4)
def lin2srgb(c): c=np.clip(c,0,None); return np.where(c<=0.0031308,c*12.92,1.055*np.power(c,1/2.4)-0.055)
CORE=srgb2lin([0.80,0.92,1.0]); GLOW=srgb2lin([0.16,0.45,1.0])
CenterY,RX,RY=0.52,0.21,0.50; Jag=0.032; Width=0.021
def Hash(a,b,c):
    h=(a*374761393+b*668265263+c*2246822519)&0xFFFFFFFF; h=((h^(h>>13))*1274126177)&0xFFFFFFFF; h^=h>>16; return (h&0xFFFFFF)/16777215
yy,xx=np.mgrid[0:Hh,0:W]; P=np.stack([xx,yy],-1).astype(float)
def field(pts,hw,taper):
    best=np.full((Hh,W),9.0)
    for i in range(len(pts)-1):
        a,b=pts[i],pts[i+1]; ab=b-a; L2=ab@ab+1e-9
        t=np.clip(((P-a)@ab)/L2,0,1); q=a+t[...,None]*ab; d=np.linalg.norm(P-q,axis=-1)
        tt=(i+t)/(len(pts)-1); w=hw*((1-tt*0.85) if taper else (0.55+0.45*np.sin(tt*math.pi)))
        best=np.minimum(best,d/np.maximum(w,1e-3))
    return best
def shade(y,k):
    y=np.where(y<=1,y,9); core=np.clip(np.exp(-y*y*16)*1.1,0,1)*1.0; glow=np.exp(-y*y*2.2)*np.clip(1-y*y,0,1)*1.15
    c1=np.clip(core,0,1); return (CORE*core[...,None]+GLOW*(glow*(1-c1))[...,None])*k
# 世界座標：y 往上；畫面 y 往下 → 轉換
def to_img(p): return np.array([p[0], p[1]])
c=feet+np.array([0,-CenterY*H])
def ell(th,r): return c+np.array([math.cos(th)*RX, -math.sin(th)*RY])*H*r
def pick_angle(R):
    r=R.random()
    if r<0.2: return R.uniform(60,120)
    if r<0.65: return R.uniform(-25,35) if R.random()<0.5 else R.uniform(145,205)
    if r<0.9: return R.uniform(-80,-45) if R.random()<0.5 else R.uniform(-135,-100)
    return R.uniform(0,360)
def simulate(seed,tEnd,dt=1/60):
    R=random.Random(seed); arcs=[]; t=0; acc=0; burst=R.uniform(0.2,0.6); sn=0
    while t<tEnd:
        t+=dt
        for a in arcs: a['age']+=dt
        arcs=[a for a in arcs if a['age']<a['life']]
        acc+=dt*6.67; spawn=0
        while acc>=1: acc-=1; spawn+=1
        burst-=dt
        if burst<=0: burst=R.uniform(4.8,12.0); spawn+=R.randint(4,6)
        for _ in range(spawn):
            if len(arcs)>=22: break
            a=dict(age=0,life=R.uniform(0.36,0.96),seed=(sn*7919)^R.randint(1,1<<20),front=R.random()<0.55,spark=R.random()<0.25,theta=pick_angle(R)); sn+=1
            if a['spark']: a.update(r=R.uniform(0.75,1.0),len=R.uniform(0.08,0.17),out=R.uniform(-40,40))
            else: a.update(r=R.uniform(0.7,1.08),sweep=R.uniform(14,38)*(-1 if R.random()<0.5 else 1),branch=R.random()<0.3)
            arcs.append(a)
    return arcs,t
def render(arcs,t,bgc):
    step=int(t*5)
    lin=np.ones((Hh,W,3))*srgb2lin(np.array(bgc)/255)
    front=np.zeros((Hh,W,3)); back=np.zeros((Hh,W,3))
    for a in arcs:
        k=a['age']/a['life']; al=(1.35 if k<0.25 else 1)*((1-k)/0.3 if k>0.7 else 1)*(0.65+0.35*Hash(a['seed'],step,7))
        tgt=front if a['front'] else back
        layers=[]
        if a['spark']:
            th=math.radians(a['theta']); p0=ell(th,a['r']); oa=th+math.radians(a['out']); d=np.array([math.cos(oa),-math.sin(oa)]); n=np.array([-d[1],d[0]])
            pts=[p0+d*a['len']*H*(i/4)+n*(0 if i==0 else (Hash(a['seed'],step,1000+i)*2-1)*Jag*H) for i in range(5)]
            layers.append((pts,Width*0.75*H,al,True))
        else:
            pts=[]
            for j in range(8):
                tt=j/7; th=math.radians(a['theta']+a['sweep']*tt); r=a['r']*(1+(Hash(a['seed'],step,100+j)-0.5)*0.18); pts.append(ell(th,r))
            pts=np.array(pts); out=[]
            for i in range(8):
                tg=pts[min(7,i+1)]-pts[max(0,i-1)]; tg=tg/np.linalg.norm(tg); nn=np.array([-tg[1],tg[0]])
                out.append(pts[i]+nn*((Hash(a['seed'],step,2000+i)*2-1)*Jag*H))
            layers.append((out,Width*H,al,False))
            if a['branch']:
                mid=out[4]; o=mid-c; o=o/np.linalg.norm(o); rot=(Hash(a['seed'],0,3)-0.5)*math.radians(80)
                bd=np.array([o[0]*math.cos(rot)-o[1]*math.sin(rot),o[0]*math.sin(rot)+o[1]*math.cos(rot)]); n=np.array([-bd[1],bd[0]])
                L=(0.06+0.07*Hash(a['seed'],0,4))*H
                bp=[mid+bd*L*(i/3)+n*(0 if i==0 else (Hash(a['seed']+31,step,3000+i)*2-1)*Jag*0.7*H) for i in range(4)]
                layers.append((bp,Width*0.55*H,al*0.85,True))
        for pts,hw,aa,tp in layers: tgt+=shade(field(pts,hw,tp),aa)
    lin=lin+back
    ch=np.array(char).astype(float)/255; ca=ch[...,3:4]; lin=srgb2lin(ch[...,:3])*ca+lin*(1-ca)
    lin=lin+front
    return (np.clip(lin2srgb(lin),0,1)*255).astype(np.uint8)
frames=[]
for bgc in ([46,44,48],[110,104,96]):
    row=[]
    for i,tt in enumerate([1.0,1.05,1.10,1.15,1.20,1.25]):
        arcs,t=simulate(7,tt); row.append(render(arcs,t,bgc)[40:470,96:400])
    frames.append(np.concatenate(row,1))
Image.fromarray(np.concatenate(frames,0)).save(OUT)
