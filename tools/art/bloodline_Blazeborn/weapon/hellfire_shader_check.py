# 雲端容器跑：把真正的 DipanHellfire.shader 轉 GLSL，照 HellfireFx 的算式擺位畫出來
import re,subprocess,numpy as np,cv2,moderngl,math,glob
SH='/mnt/user-data/outputs/nw_v2/DipanHellfire.shader'; N='/home/claude/nw/'
src=re.search(r'CGPROGRAM(.*?)ENDCG',open(SH).read(),re.S).group(1)
b='\n'.join(l for l in src.split('\n') if '#pragma' not in l and '#include' not in l and '#define TEXL' not in l)
b=re.sub(r'v2f vert \(appdata v\).*?\n            \}','',b,flags=re.S).replace('sampler2D _MainTex, _NoiseTex;','Texture2D _MainTex,_NoiseTex; SamplerState smp_;')
open('/tmp/h.hlsl','w').write('#define TEXL(t,uv) t.SampleLevel(smp_,uv,0)\n'+b)
r=subprocess.run(['glslangValidator','-D','-V','--auto-map-bindings','--auto-map-locations','-S','frag','-e','frag','-o','/tmp/h.spv','/tmp/h.hlsl'],capture_output=True,text=True)
if r.returncode: raise SystemExit(r.stdout)
r=subprocess.run(['spirv-cross','--version','450','--no-420pack-extension','--output','/tmp/h.glsl','/tmp/h.spv'],capture_output=True,text=True)
if r.returncode: raise SystemExit(r.stderr)
g=open('/tmp/h.glsl').read(); locs=re.findall(r'layout\(location = (\d+)\) in vec4 (\w+)',g); assert len(locs)==3,locs; locs.sort(key=lambda x:int(x[0]))
ctx=moderngl.create_standalone_context(backend='egl')
vs='#version 450\nin vec2 p; in vec4 a0; in vec4 a1; in vec4 a2; uniform vec4 V;\n'+''.join(f'layout(location={l}) out vec4 o{i};\n' for i,(l,_) in enumerate(locs))+'void main(){ gl_Position=vec4((p-V.xy)/V.zw*2.-1.,0,1); o0=a0;o1=a1;o2=a2; }'
P=ctx.program(vertex_shader=vs,fragment_shader=g)
def noise():
    M=0xFFFFFFFF; X,Y=np.meshgrid(np.arange(128),np.arange(128))
    def H(x,y,p,s):
        h=((x%p).astype(np.uint64)*374761393+(y%p).astype(np.uint64)*668265263+(s*2246822519&M))&M; h=((h^(h>>13))*1274126177)&M; h^=h>>16; return (h&0xFFFFFF)/0xFFFFFF
    def V(fx,fy,p,s):
        x0,y0=np.floor(fx).astype(np.int64),np.floor(fy).astype(np.int64); tx,ty=fx-x0,fy-y0; tx=tx*tx*(3-2*tx); ty=ty*ty*(3-2*ty)
        return (H(x0,y0,p,s)*(1-tx)+H(x0+1,y0,p,s)*tx)*(1-ty)+(H(x0,y0+1,p,s)*(1-tx)+H(x0+1,y0+1,p,s)*tx)*ty
    def F(c,s):
        o=0;am=.5;n=0
        for k in range(4): o=o+am*V(X*c/128,Y*c/128,c,s+k*131); n+=am; am*=.5; c*=2
        return np.clip(o/n,0,1)
    return np.dstack([F(4,11),F(4,47),F(8,83),np.ones((128,128))]).astype('f4')
nz=ctx.texture((128,128),4,noise().tobytes(),dtype='f4'); nz.repeat_x=nz.repeat_y=True; nz.filter=(moderngl.LINEAR,)*2
i=cv2.imread(N+'hellfire.png',-1)[::-1,:,[2,1,0,3]].astype(np.float32)/255; i[...,:3]=np.where(i[...,:3]<=.04045,i[...,:3]/12.92,((i[...,:3]+.055)/1.055)**2.4); tx=ctx.texture((1024,512),4,i.astype('f4').tobytes(),dtype='f4'); tx.repeat_x=tx.repeat_y=False; tx.filter=(moderngl.LINEAR,)*2
ubo=[n for n in P if n=='_Global']; bl=re.search(r'uniform _Global\s*\{(.*?)\}',g,re.S).group(1); names=re.findall(r'float (\w+);',bl); CV=dict(_Gain=1.35,_Cover=.94,_Sway=.12)
B=ctx.buffer(np.array([CV[n] for n in names]+[0]*(4-len(names)%4),'f4').tobytes())
def ss(a,b,x): t=min(max((x-a)/(b-a),0),1); return t*t*(3-2*t)
def lerp(a,b,t): return a+(b-a)*t
def quad(f,a):
    # f: dict(foot,cellH,rise,hold,fall,impact,seed,col,flip,dim)
    k=min(a/f['rise'],1); er=min(max((a-f['rise']-f['hold'])/f['fall'],0),1)
    if f['impact']: e=1-(1-k)**2; gx=lerp(.4,1,e); gy=lerp(.35,1,e)*(1+.045*math.sin(a*11+f['seed']*6)); ht=1-ss(.06,.24,a); co=ss(0,.45,er)
    else: e=1-(1-k)**2.2; gx=lerp(.28,1,e); gy=lerp(.08,1,e)*(1+.05*min(max((a-f['rise'])/(f['hold']+f['fall']),0),1)); ht=1-ss(.3,1.35,a/f['rise']); co=.9*ss(.8*f['rise'],f['rise']+f['hold']+.55*f['fall'],a)
    w=f['cellH']*.25; y0=f['foot'][1]-f['cellH']/32; y1=y0+f['cellH']*1.08; L=1. if f['flip'] else 0.; r=1. if f['impact'] else 0.; x=f['foot'][0]; o=[]
    for px,py,u,v in((x-w,y0,L,0),(x+w,y0,1-L,0),(x-w,y1,L,1.08),(x+w,y0,1-L,0),(x-w,y1,L,1.08),(x+w,y1,1-L,1.08)): o+=[px,py,u,v,f['col'],r,gx,gy,er,ht,f['seed'],a,f.get('dim',1.),co]
    return o
def draw(base,fl,view):
    # base：線性 float HxWx3；fl：[(flame,age)]；view：(x0,y0,w,h) 世界
    H,W=base.shape[:2]; t=ctx.texture((W,H),4,np.dstack([base,np.ones((H,W),np.float32)])[::-1].astype('f4').tobytes(),dtype='f4'); fb=ctx.framebuffer([t]); fb.use(); ctx.enable(moderngl.BLEND); ctx.blend_func=(moderngl.ONE,moderngl.ONE_MINUS_SRC_ALPHA)
    d=[]
    for f,a in sorted(fl,key=lambda z:-z[0]['foot'][1]):
        if 0<=a<f['rise']+f['hold']+f['fall']: d+=quad(f,a)
    if d:
        nz.use(0); tx.use(1)
        for n in P:
            if '_NoiseTex' in n: P[n].value=0
            elif '_MainTex' in n: P[n].value=1
            elif n=='_Global': P[n].binding=0
        B.bind_to_uniform_block(0); P['V'].value=view; vb=ctx.buffer(np.array(d,'f4').tobytes()); ctx.vertex_array(P,[(vb,'2f 4f 4f 4f','p','a0','a1','a2')]).render(moderngl.TRIANGLES); vb.release()
    o=np.frombuffer(t.read(),'f4').reshape(H,W,4)[::-1,:,:3].copy(); fb.release(); t.release(); return o
def srgb(o): return (np.clip(o,0,1)**(1/2.2)*255+.5).astype(np.uint8)[...,::-1]
if __name__=='__main__':
    base=np.full((300,1968,3),.045,np.float32); base[...,2]*=1.05
    pil=lambda x,s,c:dict(foot=(x,-1.5),cellH=3.05/(470/512),rise=.2,hold=.1,fall=.32,impact=False,seed=s,col=c,flip=c%2)
    ims=[]
    fs=[(pil(.8+1.64*j,1.3,0),(j+.5)*.05) for j in range(12)]; ims.append(srgb(draw(base,fs,(0,-1.6,19.68,3.3*300/330+.0))))
    fs=[(pil(.8+1.64*j,4.1,j%4),(j+.5)*.05) for j in range(12)]; ims.append(srgb(draw(base,fs,(0,-1.6,19.68,3.0))))
    im=lambda x,s,c:dict(foot=(x,-.68),cellH=2.24/(342/512),rise=.12,hold=1.53*.55-.12,fall=1.53*.45,impact=True,seed=s,col=c,flip=c%2)
    fs=[(im(.8+1.64*j,2.2,1),(j+.4)*1.53/12) for j in range(12)]; ims.append(srgb(draw(base,fs,(0,-1.1,19.68,3.0))))
    cv2.imwrite(N+'c.jpg',np.vstack(ims),[1,93])
