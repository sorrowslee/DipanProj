# 應龍淚（RainCloudFx）驗證：把真正的五支 DipanRain*.shader 用 glslang＋spirv-cross 轉成 GLSL 畫在遊戲截圖上（路徑是雲端容器的，要用時改掉）。uni()＝RainCloudFx.Apply 的算式，要一起改
# 用真正的 StormRain.shader 畫應龍淚預覽（整張遊戲畫面、Linear 混色）
import re,subprocess,struct,sys,os,glob,numpy as np,cv2,moderngl
D='/home/claude/cw/rain/'
lin=lambda c:np.power(np.clip(c,0,1),2.2).astype(np.float32); srgb=lambda c:np.power(np.clip(c,0,1),1/2.2)
ss=lambda a,b,x:(lambda t:float(t*t*(3-2*t)))(np.clip((x-a)/(b-a),0,1))
W,HH=1280,706; K=W/1683.; H=213*K
# ── 地板：遊戲截圖補掉該隱、左上那隻怪 ──
def floor():
    if os.path.exists(D+'floor.npy'): return np.load(D+'floor.npy')
    cwd=os.getcwd(); os.chdir('/home/claude/cw/pool'); av=sys.argv; sys.argv=['x','none']
    import importlib.util as iu; sp=iu.spec_from_file_location('sim','sim.py'); S=iu.module_from_spec(sp); sp.loader.exec_module(S); os.chdir(cwd); sys.argv=av
    F=S.F.astype(np.float32); ax=837; m=np.zeros(F.shape[:2],np.float32); m[18:292,392:528]=1; mir=F[:,::-1]; sh=2*ax-(F.shape[1]-1); mir=cv2.warpAffine(mir,np.float32([[1,0,sh],[0,1,0]]),(F.shape[1],F.shape[0]),borderMode=1)
    m=cv2.GaussianBlur(m,(0,0),6)[...,None]; F=F*(1-m)+mir*m
    F=cv2.resize(np.clip(F,0,1),(W,round(930*K)),interpolation=cv2.INTER_AREA)[:HH]; F=lin(F); np.save(D+'floor.npy',F); return F
FL=floor()
# ── shader ──
GD=D+'game/shaders/'; CG=open(GD+'DipanRainCommon.cginc').read(); inc=CG
passes=[re.search(r'CGPROGRAM(.*?)ENDCG',open(GD+f'DipanRain{n}.shader').read(),re.S).group(1) for n in('Ground','Water','Fall','Cloud','Splash')]
ctx=moderngl.create_standalone_context(backend='egl')
PXU_=H/2.29
def build(p,fn):
    b=inc+p; b='\n'.join(l for l in b.split('\n') if '#pragma' not in l and '#include' not in l and '#define TEXL' not in l)
    b=re.sub(r'RainV2f RainVert\(RainAppdata v\).*?\n\}','',b,flags=re.S).replace('fixed4','float4')
    b=re.sub(r'sampler2D (_[^;]*);',lambda m:'Texture2D '+m.group(1)+'; SamplerState smp_;',b).replace('sampler2D tex','Texture2D tex')
    b='#define TEXL(t,uv,l) t.SampleLevel(smp_,uv,l)\n'+b; pre=f'/tmp/p{os.getpid()}'
    open(pre+'.hlsl','w').write(b)
    r=subprocess.run(['glslangValidator','-D','-V','--auto-map-bindings','--auto-map-locations','-S','frag','-e',fn,'-o',pre+'.spv',pre+'.hlsl'],capture_output=True,text=True)
    if r.returncode: raise SystemExit(r.stdout)
    r=subprocess.run(['spirv-cross','--version','450','--no-420pack-extension','--output',pre+'.glsl',pre+'.spv'],capture_output=True,text=True)
    if r.returncode: raise SystemExit(r.stderr)
    g=open(pre+'.glsl').read(); loc=re.search(r'layout\(location = (\d+)\) in vec2',g).group(1)
    vs=f'#version 450\nin vec2 p; uniform vec4 RectW; uniform vec2 Scr; layout(location={loc}) out vec2 w; void main(){{ const float PXU={PXU_}; vec2 q=RectW.xy+p*RectW.zw; w=q/PXU; gl_Position=vec4(q.x/Scr.x*2.-1.,q.y/Scr.y*2.+1.,0,1); }}'
    P=ctx.program(vertex_shader=vs,fragment_shader=g); m=re.search(r'uniform _Global\s*\{(.*?)\}',g,re.S); off=0; L={}
    for ty,n in re.findall(r'(float|vec4) (\w+);',m.group(1)):
        sz=4 if ty=='float' else 16; off=(off+sz-1)//sz*sz; L[n]=off; off+=sz
    return P,L,(off+15)//16*16
PR=[build(p,'frag') for p in passes]
vbo=ctx.buffer(np.array([0,0,1,0,0,1,1,1],'f4').tobytes())
def tex(n,srgb_,rep=False,repy=False):
    im=cv2.imread(D+'tex/'+n,-1); im=im if im.ndim==3 else np.dstack([im]*3); im=im[...,[2,1,0]+([3] if im.shape[2]==4 else [])][::-1].astype(np.float32)/255
    if im.shape[2]==3: im=np.dstack([im,np.ones(im.shape[:2],np.float32)])
    if srgb_: im[...,:3]=np.where(im[...,:3]<=.04045,im[...,:3]/12.92,((im[...,:3]+.055)/1.055)**2.4)
    t=ctx.texture(im.shape[1::-1],4,im.astype('f4').tobytes(),dtype='f4'); t.build_mipmaps(); t.filter=(moderngl.LINEAR_MIPMAP_LINEAR,moderngl.LINEAR); t.repeat_x=rep; t.repeat_y=repy; return t
TX={'CloudTex':tex('storm_cloud.png',1),'RainNoise':tex('water_noise.png',1,True,True)}
fbt=ctx.texture((W,HH),4,dtype='f4'); fb=ctx.framebuffer([fbt]); ctx.enable(moderngl.BLEND)
def put(a): fbt.write(np.dstack([a,np.ones(a.shape[:2],np.float32)])[::-1].astype('f4').tobytes())
def get(): return np.frombuffer(fbt.read(),'f4').reshape(HH,W,4)[::-1,:,:3].copy()
def draw(i,U,rect):
    P,L,z=PR[i]; b=bytearray(z)
    for n,o in L.items(): v=np.atleast_1d(np.array(U[n],'f4')); struct.pack_into(f'{len(v)}f',b,o,*v)
    B=ctx.buffer(bytes(b)); sl=0
    for n in P:
        m=re.search(r'_(CloudTex|RainNoise)',n)
        if m: TX[m.group(1)].use(sl); P[n].value=sl; sl+=1
        elif n=='_Global': P[n].binding=0
    fb.use(); B.bind_to_uniform_block(0); P['RectW'].value=rect; P['Scr'].value=(W,HH); ctx.blend_func=(moderngl.DST_COLOR,moderngl.ZERO) if i==0 else (moderngl.ONE,moderngl.ONE_MINUS_SRC_ALPHA)
    ctx.vertex_array(P,[(vbo,'2f','p')]).render(moderngl.TRIANGLE_STRIP); B.release()
# ── 演出 ──
FPS=30; DUR=7.4; T0=1.55; CX,CY=eval(os.environ.get('AT','(790.,410.)'))       # T0＝施放（應龍出手）
_s=float(os.environ.get('SC','1')); RX,RY,CZ,CW=3.9/2.29*_s,3.9/2.29*.47*_s,1.80,2.05
CRASH=99.; REND=3.45; TICKS=[.62+.3*i for i in range(10)]
LOOK=dict(big=(1,1,1,1),small=(.50,.72,.80,.30))[os.environ.get('LOOK','small')]; SM=LOOK[0]<1
def seq(p,s,flip=False,edge=False):
    o=[]
    for f in sorted(glob.glob(p+'/*.png')):
        a=cv2.imread(f,-1).astype(np.float32)/255; a=a[...,[2,1,0,3]]; a[...,3]=np.clip((a[...,3]-.45)/.5,0,1) if edge else a[...,3]; r=lin(a[...,:3])*a[...,3:]; a=np.dstack([r,a[...,3]]); a=cv2.resize(a,None,fx=s,fy=s,interpolation=cv2.INTER_AREA); o.append(a[:,::-1] if flip else a)
    return o
YS=H/170; YL={a:seq(f'/home/claude/cw/yl/out/{a}',YS) for a in('idle','attack')}
ZS=.86*H/459; Z1=seq('ZhaYu',ZS,True,True); GS=.95*H/124; Z2=seq('ZhaYu_HugeSword',GS,True)
# 怪：x,y（腳）,速度,種類(圖,腳的 y 比例,fps)
MON=[(940,345,62,0,.0),(1090,418,70,1,.4),(960,486,60,0,.7),(1195,356,72,0,.2),(1150,500,70,1,.9)]
FOOT=[485*ZS,185*GS]; SEQ=[Z1,Z2]; HGT=[H*.86,H*.93]
def inside(x,y): return ((x-CX)/(RX*H))**2+((y-CY)/(RY*H))**2<1
MX=[]; 
for x,y,v,k,o in MON:      # 逐幀先算好位置：雨裡變慢、重砸被推開
    r=[]; px=x; kb=0; ph=o*8
    for i in range(int(DUR*FPS)):
        t=i/FPS-T0; slow=.32 if inside(px,y) and .5<t<3.5 else 1.
        if inside(px,y) and abs(t-CRASH-.05)<.5/FPS: kb=230*np.sign(px-CX+.1)
        px+=(-v*slow*(abs(kb)<15)+kb)/FPS; kb*=.84; ph+=slow*(abs(kb)<15)*11/FPS; r.append((px,ph,slow,kb))
    MX.append(r)
HITS=[(ti,m) for ti in TICKS for m in range(len(MON)) if inside(MX[m][int((ti+T0)*FPS)][0],MON[m][1])]
rng=np.random.default_rng(3); HR=rng.random((len(HITS),4))
def blit(o,s,x,y,flash=0,tint=None):
    x=int(round(x));y=int(round(y));h,w=s.shape[:2];x0,y0=max(x,0),max(y,0);x1,y1=min(x+w,W),min(y+h,HH)
    if x1<=x0 or y1<=y0: return
    c=s[y0-y:y1-y,x0-x:x1-x]; col=c[...,:3]
    if tint is not None: col=col*np.float32(tint)+c[...,3:]*np.float32([.003,.006,.010])
    if flash>0: col=col*(1-flash)+c[...,3:]*np.float32([.42,.66,.9])*flash
    q=o[y0:y1,x0:x1]; q[:]=q*(1-c[...,3:])+col
def shadow(o,x,y,r):
    x0,x1,y0,y1=int(x-r*1.3),int(x+r*1.3),int(y-r*.55),int(y+r*.55); x0=max(x0,0);x1=min(x1,W);y1=min(y1,HH)
    if x1<=x0: return
    yy,xx=np.mgrid[y0:y1,x0:x1]; d=((xx-x)/r)**2+((yy-y)/(r*.4))**2; o[y0:y1,x0:x1]*=(1-.6*np.clip(1-d,0,1)**.7)[...,None].astype(np.float32)
SC=float(os.environ.get('SC','1')); UN=2.29; PXU=H/UN; OFF=(CX,-CY)     # 像素→世界
def uni(t):          # = RainCloudFx.Apply
    f=ss; s=SC; e=.42+3.0; tail=1.75; rx=3.9*s/UN; ry=rx*.47; cw=rx*1.206; cv=3.9/UN*1.206*(s if s<1 else s**.35); cy=4.1/UN+(.35*(s-1) if s>1 else -.5*(1-s))
    sm=lambda x:float(np.clip(x,0,1))
    return dict(_Center=(CX/PXU,-CY/PXU,UN,0),_Area=(rx,ry,cy,cw),_FxTime=max(t,0),_Look=(min(1.25,.5*(s if s>1 else s**.5)),.72,.8,.3),
      _Cloud=(sm(t/.55),sm((t-e-.06*tail)/(.6*tail)),cv,.3*f(.2,.6,t)*(1-f(e-.05,e+.55,t))),
      _Rain=(f(.42,.8,t)*(1-f(e-.2,e+.25,t)),0,.42,e),
      _Pool=(.88*f(.6,1.9,t)*(1-f(e+.2*tail,e+.94*tail,t)),.8*f(.05,.6,t)*(1-f(e+.09*tail,e+.66*tail,t)),0,0),_Burst=(0,0,-1,1))
def R(U,k):
    rx,ry,cy,cw=U['_Area']; cv=U['_Cloud'][2]; ox=-.11*cy
    x0,y0,x1,y1=[(-2.2*rx,-2.2*ry,2.2*rx,2.2*ry),(-1.45*rx,-1.45*ry,1.45*rx,1.45*ry+.2),(-1.36*rx,-ry-.1,1.36*rx,cy+.1),(ox-1.35*cw,cy-.8*cv,ox+1.35*cw,cy+.8*cv)][k]
    return (CX+x0*H,-CY+y0*H,(x1-x0)*H,(y1-y0)*H)
def frame(i):
    T=i/FPS; t=T-T0; U=uni(t); fx=0<=t<5.3; full=(0.,-HH,W,HH)
    if fx: put(FL); draw(0,U,R(U,0)); draw(1,U,R(U,1)); o=get()
    else: o=FL.copy()
    ents=[(480,'y',0)]+[(MON[m][1],'m',m) for m in range(len(MON))]
    yx,yy=330,480
    for y,k,m in ents: shadow(o,*((yx,yy,30) if k=='y' else (MX[m][i][0],y,34)))
    for y,k,m in sorted(ents):
        if k=='y':
            at=T-(T0-8/14); s=YL['attack'][min(int(at*14),24)] if 0<=at<25/14 else YL['idle'][int(T*9)%len(YL['idle'])]; blit(o,s,yx-128*YS,yy-212*YS)
        else:
            px,ph,sl,kb=MX[m][i]; q=SEQ[MON[m][3]]; fl=max([0]+[1-(t-ti)/.14 for ti,mm in HITS if mm==m and 0<=t-ti<.14]); s=q[int(ph)%len(q)]; jx=2.5*np.sin(T*70)*(fl>0)
            blit(o,s,px-s.shape[1]/2+jx,y-FOOT[MON[m][3]]-(abs(kb)/230)*16,fl*(.6 if t>=CRASH else (.18 if SM else .28)),(.62,.74,.92) if sl<1 else None)
    if fx:
        put(o)
        for j,(ti,m) in enumerate(HITS):
            if 0<=t-ti<.42:
                bx=MX[m][i][0]+(HR[j,0]-.5)*40; by=MON[m][1]-HGT[MON[m][3]]*(.45+.4*HR[j,1]); sz=(.22 if SM else .30) if ti<CRASH else .44; r=.5*2.2*PXU; draw(4,dict(U,_Burst=(bx/PXU,-by/PXU,t-ti,.5/UN)),(bx-r,-by-r,2*r,2*r))
        draw(2,U,R(U,2)); draw(3,U,R(U,3)); o=get()
    im=np.ascontiguousarray((srgb(o)*255+.5).clip(0,255).astype(np.uint8))
    for j,(ti,m) in enumerate(HITS):         # 傷害數字（示意）
        a=t-ti
        if 0<=a<.65:
            big=ti>=CRASH; n=str(int((88 if big else 11)*(1+.5*HR[j,2]))); sc=(1.25 if big else .72)*(1+.35*np.exp(-a*18)); x=int(MX[m][i][0]+(HR[j,3]-.5)*50-9*len(n)*sc); y=int(MON[m][1]-HGT[MON[m][3]]-6-46*(1-(1-a/.65)**2)); 
            cv2.putText(im,n,(x,y),2,sc,(8,20,40),5,cv2.LINE_AA); cv2.putText(im,n,(x,y),2,sc,(255,236,150) if big else (190,228,255),2 if big else 1,cv2.LINE_AA)
    return im
if __name__=='__main__':
    if sys.argv[1]=='still':
        ts=[float(x) for x in sys.argv[2].split(',')]; fs=[frame(int((x+T0)*FPS)) for x in ts]
        if len(fs)>1: fs=[np.vstack([np.hstack(fs[k:k+2]) for k in range(0,len(fs)//2*2,2)])]
        cv2.imwrite(sys.argv[3] if len(sys.argv)>3 else 'still.jpg',fs[0][:,:,::-1],[1,90])
    else:
        a,b=int(sys.argv[2]),int(sys.argv[3]); p=subprocess.Popen(['ffmpeg','-y','-loglevel','error','-f','rawvideo','-pix_fmt','rgb24','-s',f'{W}x{HH}','-r',str(FPS),'-i','-','-c:v','libx264','-crf','16','-preset','medium','-pix_fmt','yuv420p',sys.argv[4]],stdin=subprocess.PIPE)
        for i in range(a,min(b,int(DUR*FPS))): p.stdin.write(frame(i).tobytes())
        p.stdin.close(); p.wait()
