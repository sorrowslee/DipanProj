# 在雲端容器跑（需要 glslang-tools、spirv-cross、moderngl＋EGL）；路徑是 2026-12-28 容器裡的，重跑要改 SH（shader）、T（貼圖）、sim.py（＝pool_dragon_sim.py）。
# 把真正的 .shader 用 glslang＋spirv-cross 轉成 GLSL，在 GL 上照 Unity 的混合方式畫到地板上（Linear）
import re,subprocess,numpy as np,cv2,moderngl,os
import sys; sys.argv=['x','none']
import importlib.util
sp=importlib.util.spec_from_file_location('sim','/home/claude/cw/pool/sim.py'); S=importlib.util.module_from_spec(sp); sp.loader.exec_module(S)
SH='/mnt/user-data/outputs/game/BloodlineDragonPool.shader'; T='/home/claude/cw/pool/tex/'
src=open(SH).read(); inc=re.search(r'CGINCLUDE(.*?)ENDCG',src,re.S).group(1); passes=re.findall(r'CGPROGRAM(.*?)ENDCG',src,re.S)
ctx=moderngl.create_standalone_context(backend='egl')
def build(p,fn):
    b=inc+p; b='\n'.join(l for l in b.split('\n') if '#pragma' not in l and '#include' not in l and '#define TEXL' not in l)
    b=re.sub(r'v2f vert \(appdata v\).*?\n    \}','',b,flags=re.S).replace('fixed4','float4')
    b=b.replace('sampler2D _BodyTex, _HeadTex, _EyeTex, _NoiseTex, _HostTex;','Texture2D _BodyTex,_HeadTex,_EyeTex,_NoiseTex,_HostTex; SamplerState smp_;').replace('sampler2D tex','Texture2D tex')
    b='#define TEXL(t,uv,l) t.SampleLevel(smp_,uv,l)\n'+b
    open('/tmp/p.hlsl','w').write(b)
    r=subprocess.run(['glslangValidator','-D','-V','--auto-map-bindings','--auto-map-locations','-S','frag','-e',fn,'-o','/tmp/p.spv','/tmp/p.hlsl'],capture_output=True,text=True)
    if r.returncode: raise SystemExit(r.stdout)
    r=subprocess.run(['spirv-cross','--version','450','--no-420pack-extension','--output','/tmp/p.glsl','/tmp/p.spv'],capture_output=True,text=True)
    if r.returncode: raise SystemExit(r.stderr)
    g=open('/tmp/p.glsl').read()
    loc=re.search(r'layout\(location = (\d+)\) in vec2',g); 
    vs=f'#version 450\nin vec2 p; uniform vec4 RectW; layout(location={loc.group(1)}) out vec2 w; void main(){{ gl_Position=vec4(p*2.-1.,0,1); w=RectW.xy+p*RectW.zw; }}'
    return ctx.program(vertex_shader=vs,fragment_shader=g),g
P1,g1=build(passes[0],'fragFloor'); P2,g2=build(passes[1],'fragWater')
vbo=ctx.buffer(np.array([0,0,1,0,0,1,1,1],'f4').tobytes())
def tex(n,srgb,rep=False):
    im=cv2.imread(T+n,cv2.IMREAD_UNCHANGED); im=im if im.ndim==3 else np.dstack([im]*3)
    im=im[...,[2,1,0]+([3] if im.shape[2]==4 else [])][::-1].astype(np.float32)/255
    if im.shape[2]==3: im=np.dstack([im,np.ones(im.shape[:2],np.float32)])
    if srgb: im[...,:3]=np.where(im[...,:3]<=.04045,im[...,:3]/12.92,((im[...,:3]+.055)/1.055)**2.4)
    t=ctx.texture(im.shape[1::-1],4,im.astype('f4').tobytes(),dtype='f4'); t.build_mipmaps(); t.filter=(moderngl.LINEAR_MIPMAP_LINEAR,moderngl.LINEAR); t.repeat_x=rep; t.repeat_y=rep and n.startswith('water'); return t
TX={'_BodyTex':tex('dragon_body.png',1,True),'_HeadTex':tex('dragon_head.png',1),'_EyeTex':tex('dragon_eyes.png',0),'_NoiseTex':tex('water_noise.png',0,True)}

import struct
W,HH=S.W,S.HH
def ubo_layout(prog,g):
    b=re.search(r'uniform _Global\s*\{(.*?)\}',g,re.S).group(1); off=0; L={}
    for ty,n,arr in re.findall(r'(float|vec4) (\w+)(?:\[(\d+)\])?;',b):
        sz=4 if ty=='float' else 16; off=(off+sz-1)//sz*sz; L[n]=(off,int(arr or 0)); off+=sz*(int(arr) if arr else 1)
    return L,(off+15)//16*16
L1,z1=ubo_layout(P1,g1); L2,z2=ubo_layout(P2,g2)
def pack(L,z,U):
    b=bytearray(z)
    for n,(o,arr) in L.items():
        v=np.atleast_1d(np.array(U[n],'f4')).ravel(); struct.pack_into(f'{len(v)}f',b,o,*v)
    return bytes(b)
fbt=ctx.texture((W,HH),4,dtype='f4'); fb=ctx.framebuffer([fbt]); ctx.enable(moderngl.BLEND)
def draw(floor,U,host):
    fbt.write(np.dstack([floor,np.ones(floor.shape[:2],np.float32)])[::-1].astype('f4').tobytes()); fb.use()
    for P,L,z,bl in((P1,L1,z1,(moderngl.DST_COLOR,moderngl.ZERO)),(P2,L2,z2,(moderngl.ONE,moderngl.ONE_MINUS_SRC_ALPHA))):
        B=ctx.buffer(pack(L,z,U)); sl=0
        for n in P:
            m=re.search(r'_(Body|Head|Eye|Noise|Host)Tex',n)
            if m: t=host if m.group(1)=='Host' else TX[m.group(0)]; t.use(sl); P[n].value=sl; sl+=1
            elif n=='_Global': P[n].binding=0
        B.bind_to_uniform_block(0); P['RectW'].value=(0.,-HH,W,HH); ctx.blend_func=bl
        ctx.vertex_array(P,[(vbo,'2f','p')]).render(moderngl.TRIANGLE_STRIP); B.release()
    return np.frombuffer(fbt.read(),'f4').reshape(HH,W,4)[::-1,:,:3].copy()
CONST=dict(_DragonGain=1.15,_BigGain=1.05,_EyeGain=1.5,_WaveGain=1.,_ReflectAlpha=.30)
def host_tex(a,i):
    q=S.SEQ[a][i%len(S.SEQ[a])][:,:,[2,1,0,3]][::-1].astype(np.float32)/255; q[...,:3]=S.lin(q[...,:3]); t=ctx.texture((256,256),4,q.astype('f4').tobytes(),dtype='f4'); t.filter=(moderngl.NEAREST,moderngl.NEAREST); return t
def frame_gl(t):
    ss=S.ss; H=S.H; cx=S.CX0; R=S.rad(t); f=float
    ring=(1-ss(S.T_IN,S.T_IN+.9,t))+ss(S.T_END-.3,S.T_END+1.0,t); ring*=ss(.5,1.5,t)
    big=ss(S.T_IN+.7,S.T_EYE-.1,t)*(1-ss(S.T_OUT,S.T_END,t)); z=.74+.26*ss(S.T_IN+.5,S.T_EYE+.1,t)+.03*np.sin(t*1.7)-.12*ss(S.T_OUT,S.T_END,t)
    cl=ss(S.T_EYE-1.0,S.T_EYE+.3,t)*(1-ss(S.T_OUT,S.T_END,t)); op=ss(S.T_EYE,S.T_EYE+.16,t)*(1-ss(S.T_OUT+.1,S.T_OUT+.55,t))
    dk=ss(S.T_IN,S.T_IN+.8,t)*(1-ss(S.T_OUT+.3,S.T_END+.4,t)); dr=[(a[1]*R,a[2]*R,t-a[0],0) for a in S.drops if 0<t-a[0]<1.15][:3]; dr+=[(0,0,-1,0)]*(3-len(dr))
    foot=S.CY+8; mir=-(foot-2); sc=S.KS*1.0; left=cx+2-128*sc; top=foot-214*sc     # 世界＝像素、y 朝上
    U=dict(CONST,_Center=(cx,-S.CY,0,0),_Radius=(S.RX,S.RY,H,R),_FxTime=t,_Ring=(f(ring),1.1+.8*t,0,0),_Big=(f(big),f(z),f(cl),f(op)),_Pulse=(1+1.3*np.exp(-max(0,t-S.T_EYE)*5),f(dk),t-S.T_EYE if t>=S.T_EYE else -1,0),_Drops=dr,
      _HostUV=(-left/(256*sc),1/(256*sc),1+top/(256*sc),1/(256*sc)),_HostRect=(0,0,1,1),_HostInfo=(mir,1,0,0))
    ht=host_tex('idle',int(t*9)); out=draw(S.floor,U,ht); ht.release()
    sp=S.spr('idle',int(t*9)); x0=int(round(cx-sp.shape[1]/2+2)); y0=int(round(S.CY+8-214*S.KS)); q=out[y0:y0+sp.shape[0],x0:x0+sp.shape[1]]; q[:]=q*(1-sp[...,3:])+sp[...,:3]
    return (S.srgb(out)*255).astype(np.uint8)
if __name__=='__main__':
    rows=[]
    for t in(2.4,4.6,7.0,8.2):
        a=S.frame(int(t*30))[250:530,90:650]; b=frame_gl(int(t*30)/30)[250:530,90:650]; rows.append(np.hstack([a,b])); print(t,'平均差',np.abs(a.astype(int)-b).mean().round(2))
    cv2.imwrite('cmp_gl.jpg',np.vstack(rows)[:,:,::-1],[1,92])
