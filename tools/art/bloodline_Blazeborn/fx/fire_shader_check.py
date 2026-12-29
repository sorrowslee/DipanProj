# 雲端容器跑（glslang-tools、spirv-cross、moderngl＋EGL）：把真正的 BloodlineFireDragon.shader 轉成 GLSL，用元件同一套算式擺位、照 Unity 的混合畫出來，跟模擬並排
import re,subprocess,numpy as np,cv2,moderngl,struct,sys,math
SH='/mnt/user-data/outputs/game_nid/BloodlineFireDragon.shader'; N='/home/claude/nid/'
src=re.search(r'CGPROGRAM(.*?)ENDCG',open(SH).read(),re.S).group(1)
b='\n'.join(l for l in src.split('\n') if '#pragma' not in l and '#include' not in l and '#define TEXL' not in l)
b=re.sub(r'v2f vert \(appdata v\).*?\n            \}','',b,flags=re.S).replace('fixed4','float4').replace('sampler2D _MainTex, _TexA, _TexB;','Texture2D _MainTex,_TexA,_TexB; SamplerState smp_;')
open('/tmp/p.hlsl','w').write('#define TEXL(t,uv) t.SampleLevel(smp_,uv,0)\n'+b)
r=subprocess.run(['glslangValidator','-D','-V','--auto-map-bindings','--auto-map-locations','-S','frag','-e','frag','-o','/tmp/p.spv','/tmp/p.hlsl'],capture_output=True,text=True)
if r.returncode: raise SystemExit(r.stdout)
r=subprocess.run(['spirv-cross','--version','450','--no-420pack-extension','--output','/tmp/p.glsl','/tmp/p.spv'],capture_output=True,text=True)
if r.returncode: raise SystemExit(r.stderr)
g=open('/tmp/p.glsl').read(); loc=re.search(r'layout\(location = (\d+)\) in vec4',g).group(1)
ctx=moderngl.create_standalone_context(backend='egl')
P=ctx.program(vertex_shader=f'#version 450\nin vec2 p; uniform vec4 Q; uniform vec4 V; layout(location={loc}) out vec4 w; void main(){{ vec2 a=Q.xy+p*Q.zw; gl_Position=vec4((a-V.xy)/V.zw*2.-1.,0,1); w=vec4(a,p); }}',fragment_shader=g)
bl=re.search(r'uniform _Global\s*\{(.*?)\}',g,re.S).group(1); L={};off=0
for ty,n in re.findall(r'(float|vec4) (\w+);',bl):
    s=4 if ty=='float' else 16; off=(off+s-1)//s*s; L[n]=off; off+=s
Z=(off+15)//16*16; vbo=ctx.buffer(np.array([0,0,1,0,0,1,1,1],'f4').tobytes())
def mk(im,c): t=ctx.texture(im.shape[1::-1],c,im[::-1].astype('f4').tobytes(),dtype='f4'); t.filter=(moderngl.LINEAR,)*2; t.repeat_x=t.repeat_y=False; return t
TN=['spiral_0','dragon_0','dragon_1','dragon_2']; TX=[mk(cv2.imread(N+f'tex/{n}.png',0).astype(np.float32)/255,1) for n in TN]
FR={}
for l in open(N+'tex/frames.txt'):
    if l[0]=='#':continue
    c=l.strip().split(','); f=[float(x) for x in c[3:]]; FR[(c[0],int(c[1]))]=(TN.index(c[2]),(f[4],f[5],f[2]/f[6],f[3]/f[6]),(f[0]/f[7],1-f[1]/f[8],f[6]/f[7],-f[6]/f[8]))
def ss(a,b,x): t=min(max((x-a)/(b-a),0),1); return t*t*(3-2*t)
T0,T1,TB,TR,TH,TO,TE=1.2,2.55,3.45,4.95,6.25,7.15,8.35
def head(t): x=(t-T0)/(T1-T0); return 0 if x<0 else x*.55+.45*x*x if x<1 else 1+(x-1)*2.1
CNT,CS,CFY,CFX=[float(x) for x in open(N+'b/meta.txt').read().split()]; CS=int(CS); CNT=int(CNT)
CH=np.fromfile(N+'b/char.bin',np.float32).reshape(CNT,CS,CS,4); FL=np.fromfile(N+'b/floor.bin',np.float32).reshape(900,960,3)
W,HH=960,900; fbt=ctx.texture((W,HH),4,dtype='f4'); fb=ctx.framebuffer([fbt]); ctx.enable(moderngl.BLEND)
FT=800-225
def render(t,size=1.,face=1,foot=(390.,100.),H=225.,fade=0.,floor=None,body=1.75):
    # 世界＝像素、y 朝上（視窗 960x900）；foot 是世界座標
    fl=FL if floor is None else floor; dx,dy=(((np.arange(W)-foot[0])/H)[None],((HH-1-np.arange(HH)-foot[1])/H*2)[:,None])
    base=fl*(1-.55*np.exp(-(((dx*H/52)**2+(dy*H/2/22)**2)**1.6)))[...,None]
    fbt.write(np.dstack([base,np.ones((HH,W),np.float32)])[::-1].astype('f4').tobytes()); fb.use()
    hd=head(t); heli=ss(T0,T0+.3,t)*(1-ss(.5,1.7,hd)*.7)*(1-ss(1.5,2.02,hd)); dl=(ss(T1-.3,TB,t)*.6+.7*ss(TB,TB+.3,t))*(1-ss(TO+.3,TE+.4,t))*(1+.9*ss(TR-.05,TR+.1,t)*(1-ss(TH-.3,TH+.2,t))+1.2*math.exp(-abs(t-TB-.08)*9)); k=1-fade
    light=(heli*k,dl*k,min(max(hd*1.3,0),1.1),0)
    def quad(q,U,tex,bf):
        U=dict(dict(_Gain=1.,_Mode=0.,_Map=(0,)*4,_RectA=(0,)*4,_UvA=(0,)*4,_RectB=(0,)*4,_UvB=(0,)*4,_Range=(0,)*4,_Light=light,_Center=(*foot,H,0)),**U); bb=bytearray(Z)
        for n,o in L.items(): v=np.atleast_1d(np.array(U[n],'f4')); struct.pack_into(f'{len(v)}f',bb,o,*v)
        B=ctx.buffer(bytes(bb)); sl=0
        for n in P:
            if n=='_Global': P[n].binding=0
            else:
                for s_ in('_MainTex','_TexA','_TexB'):
                    if s_ in n and s_ in tex: tex[s_].use(sl); P[n].value=sl; sl+=1
        B.bind_to_uniform_block(0); P['Q'].value=q; P['V'].value=(0,0,W,HH); ctx.blend_func=bf; ctx.vertex_array(P,[(vbo,'2f','p')]).render(moderngl.TRIANGLE_STRIP); B.release()
    ONE,INV,DC=moderngl.ONE,moderngl.ONE_MINUS_SRC_ALPHA,moderngl.DST_COLOR; bk=TX[0]
    def fire(layer,f,s,rng):
        i=math.floor(f); a=FR.get((layer,i)); b=FR.get((layer,i+1)); z=(0,(0,)*4,(0,)*4)
        if a is None and b is None: return
        A,Bb=a or z,b or z; ra=(a or b)[1]; rb=(b or a)[1]; x0,y0=min(ra[0],rb[0]),min(ra[1],rb[1]); x1,y1=max(ra[0]+ra[2],rb[0]+rb[2]),max(ra[1]+ra[3],rb[1]+rb[3]); u=H/225*s
        wx=foot[0]+face*u*((x0+x1)/2-390); wy=foot[1]+H/225*(800-FT)+u*(FT-(y0+y1)/2); w,h=(x1-x0)*u,(y1-y0)*u; by=foot[1]+H*(800-FT)/225
        quad((wx-w/2,wy-h/2,w,h),dict(_Map=(390-foot[0]*face/u,face/u,FT+by/u,-1/u),_RectA=A[1],_UvA=A[2],_RectB=Bb[1],_UvB=Bb[2],_Range=(rng,f-i,fade,1. if layer=='D' else 0.)),{'_MainTex':bk,'_TexA':TX[A[0]],'_TexB':TX[Bb[0]]},(ONE,INV))
    none={'_MainTex':bk,'_TexA':bk,'_TexB':bk}
    quad((foot[0]-3*H,foot[1]-1.5*H,6*H,3*H),dict(_Mode=1.),none,(DC,ONE))
    ls=1+(size-1)*ss(TB-.05,TB+.35,t); fire('B',(t-1.2)*30,1.,2.1); fire('D',(t-2.05)*20,ls,5.)
    c=CH[int(t*9)%CNT].copy(); c[...,:3]*=body; c=c if face>0 else c[:,::-1]; s=CS*H/225; st=c.copy(); st[...,:3]/=np.maximum(st[...,3:],1e-4)
    ox=CFX if face>0 else CS-CFX; q=(foot[0]-ox*H/225,foot[1]-(CS-CFY)*H/225,s,s); ct=mk(c,4); sst=mk(st,4)
    CP.use(ct); CPP['Q'].value=q; CPP['V'].value=(0,0,W,HH); ctx.blend_func=(ONE,INV); ctx.vertex_array(CPP,[(vbo,'2f','p')]).render(moderngl.TRIANGLE_STRIP)
    if fade<=0: quad(q,dict(_Mode=2.),{'_MainTex':sst,'_TexA':bk,'_TexB':bk},(ONE,ONE))
    fire('F',(t-1.2)*30,1.,2.1); ct.release(); sst.release()
    o=np.frombuffer(fbt.read(),'f4').reshape(HH,W,4)[::-1,:,:3]; return (np.clip(o,0,1)**(1/2.2)*255+.5).astype(np.uint8)[...,::-1]
CPP=ctx.program(vertex_shader='#version 450\nin vec2 p; uniform vec4 Q; uniform vec4 V; out vec2 u; void main(){ gl_Position=vec4((Q.xy+p*Q.zw-V.xy)/V.zw*2.-1.,0,1); u=p; }',fragment_shader='#version 450\nin vec2 u; out vec4 o; uniform sampler2D T; void main(){o=texture(T,u);}')
class CP:
    @staticmethod
    def use(t): t.use(5); CPP['T'].value=5
if __name__=='__main__':
    ts=[1.8,2.4,3.0,3.4,3.7,4.5,5.6,7.4]; o=subprocess.run(['./sim3','0','280','1']+[str(t) for t in ts],capture_output=True,cwd=N).stdout; A=np.frombuffer(o,np.uint8).reshape(-1,900,960,3)[...,::-1]
    rows=[]
    for k in range(0,8,4): rows+=[np.hstack([cv2.resize(A[j],(480,450),interpolation=cv2.INTER_AREA) for j in range(k,k+4)]),np.hstack([cv2.resize(render(ts[j]),(480,450),interpolation=cv2.INTER_AREA) for j in range(k,k+4)])]
    cv2.imwrite(N+'cmp_gl.jpg',np.vstack(rows),[1,92])
