# python3 scene.py <player|dream> <out.mp4|-> [t1,t2,...] [x,y 放大]
import sys,struct,numpy as np,cv2,glob,subprocess
sys.path.insert(0,'/home/claude/tw/run'); import gdraw as D
R='/home/claude/tide/src/'; U=2.574; MODE=sys.argv[1]; EH=1080/(3.95 if MODE=='player' else 4.3)/U
def load(p,st=False):
    F=[cv2.imread(f,-1).astype(np.float32)/255 for f in sorted(glob.glob(R+p))]; L=[D.lin(f[...,2::-1]) for f in F]
    return F,[D.ftex(np.dstack([l*f[...,3:],f[...,3]])) for l,f in zip(L,F)],[D.ftex(np.dstack([l,f[...,3]])) for l,f in zip(L,F)] if st else None
S='GameAssets/Main/Characters/SequenceImage/Swarmborn/Swarm Emperor/'; EI,EIt,_=load(S+'idle/*.png'); EA,EAt,_=load(S+'attack/*.png'); a=EI[0][...,3]>.2; y=np.nonzero(a.any(1))[0]; EU=U/(y[-1]-y[0]); EF=y[-1]; EX=np.nonzero(a[EF-12:EF].any(0))[0].mean()
K=[]
for p in('Modules/BloodFang/Monsters/SequenceImage/VampireSoldier','Modules/BloodFang/Monsters/SequenceImage/WerewolfSoldier','Main/Monsters/SequenceImage/ZhaYu_Gun','Main/Monsters/SequenceImage/ZhaYu_HugeSword'):
    F,P,T=load(p+'/walk/*.png',True); a=np.max([f[...,3]>.47 for f in F],0); y=np.nonzero(a.any(1))[0]; e=cv2.erode((F[0][...,3]>.47).astype(np.uint8),np.ones((5,5),np.uint8)); K.append((P,T,np.median(np.nonzero(e)[1]),y[-1],y[-1]-y[0],F[0].shape[0]))
fl=cv2.imread(D.UP+'bloodline_SpiritRoot_fx/work/floor.png')[:,:,::-1].astype(np.float32)/255; V=D.View(1920,1080,EH,(.45 if MODE=='player' else .35)*U,.2*U,fl)
d=open(MODE+'.bin','rb').read(); o=0
def rd(f):
    global o
    v=struct.unpack_from('<'+f,d,o); o+=struct.calcsize('<'+f); return v
def quads():
    global o
    n,=rd('i'); A=np.frombuffer(d,np.float32,n*44,o).reshape(n,4,11); o+=n*176; return A
def B(x,y,hx,hy,k):
    A=np.zeros((1,4,11),np.float32); A[0,:,0]=[x-hx,x+hx,x+hx,x-hx]; A[0,:,1]=[y+hy,y+hy,y-hy,y-hy]; A[0,:,3]=[-1.7,1.7,1.7,-1.7]; A[0,:,4]=[1.7,1.7,-1.7,-1.7]; A[0,:,5]=2; A[0,:,6]=1; A[0,:,7]=1; A[0,:,8]=k; return A
eat={}; out=sys.argv[2]; ts=[float(q) for q in sys.argv[3].split(',')] if len(sys.argv)>3 else []; pic=[]; pipe=None; pt=0
if out!='-': pipe=subprocess.Popen(['ffmpeg','-y','-loglevel','error','-f','rawvideo','-pix_fmt','bgr24','-s','1920x1080','-r','60','-i','-','-c:v','libx264','-crf','19','-pix_fmt','yuv420p','-movflags','+faststart',out],stdin=subprocess.PIPE)
while o<len(d):
    t,ct,ex,ey=rd('4f'); M=[rd('i8f') for _ in range(rd('i')[0])]; G=quads(); GR=[(*rd('iif'),quads()) for _ in range(rd('i')[0])]; dt=t-pt; pt=t; want=any(abs(t-q)<1/120 for q in ts)
    for i,m in enumerate(M):   # 照 SwarmTideField.Gnaw 的規則
        e=eat.get(i,0.); eat[i]=.60+.5*min(1,m[5]/.22) if m[5]>=0 else ((lambda g:min(g,e+dt*.7) if e<g else g)(.18+.40*(1-max(0,m[8]))) if m[6]>=0 else max(0,e-dt*.8))
    if not(pipe or want): continue
    V.begin(); V.mesh(np.concatenate([B(ex,ey,.26*U,.1*U,.6)]+[B(m[1],m[2],.3*m[3],.12*m[3],.6) for m in M if m[5]<0])); V.mesh(G)
    items=[(-ey,1,None)]+[(-m[2],1,i) for i,m in enumerate(M) if m[5]<.22]+[(-g[2],0,g) for g in GR if g[0]<0]; items.sort(key=lambda q:(q[0],q[1]))
    for _,k,q in items:
        if k==0: V.mesh(q[3]); continue
        if q is None:
            c=ct+8/15; tx=EAt[min(14,int(c*15))] if 0<=c<1 else EIt[int(t*11)%len(EIt)]
            V.sprite(tx,(ex-EX*EU,ey-(256-EF)*EU,256*EU,256*EU)); continue
        kd,x,yy,h,an,de,bt,sd,_hp=M[q]; P,T,cx,fy,ph,N=K[kd]; u=h/ph; r=(x-(N-cx)*u,yy-(N-fy)*u,N*u,N*u); f=int(an)%len(P)
        for g in GR:
            if g[0]==q and g[1]: V.mesh(g[3])
        if de<0: V.sprite(P[f],r,flip=-1.)
        if eat[q]>.005: D.gnaw(V,T[f],r,-1.,eat[q],1. if de>=0 else 0.,sd,(x,yy),h)
        for g in GR:
            if g[0]==q and not g[1]: V.mesh(g[3])
    im=V.read()
    if pipe: pipe.stdin.write(im.tobytes())
    if want:
        if len(sys.argv)>4: zx,zy=[int(q) for q in sys.argv[4].split(',')]; im=cv2.resize(im[zy:zy+540,zx:zx+960],None,fx=2,fy=2,interpolation=cv2.INTER_CUBIC)
        pic.append(cv2.putText(im.copy(),f'{t:.2f}',(20,60),0,1.6,(0,255,255),3))
if pipe: pipe.stdin.close(); pipe.wait()
if pic: cv2.imwrite(MODE+'.jpg',cv2.resize(np.vstack([np.hstack(pic[i:i+2]) for i in range(0,len(pic)//2*2,2)]),None,fx=.6,fy=.6,interpolation=cv2.INTER_AREA),[1,88])
