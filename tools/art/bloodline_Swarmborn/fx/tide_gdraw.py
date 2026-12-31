# 用遊戲的 BloodlineSwarm.shader 畫 Dump 倒出來的頂點；輸出緩衝用 8 位元 sRGB（同 LDR 畫面，會截亮部）
import re,subprocess,numpy as np,cv2,moderngl,struct,sys,os
SH=open('/home/claude/wb/DipanProj_Main/Assets/Resources/Shaders/BloodlineSwarm.shader').read(); TEX='/home/claude/bugfx/tex/swarm_atlas.png'; UP='/mnt/user-data/uploads/DipanProj/TempImage/'
b=re.search(r'CGPROGRAM(.*?)ENDCG',SH,re.S).group(1); b='\n'.join(l for l in b.split('\n') if '#pragma' not in l and '#include' not in l)
b=re.sub(r'v2f vert \(appdata v\).*?\n            \}','',b,flags=re.S).replace('sampler2D _MainTex;','Texture2D _MainTex; SamplerState smp_;').replace('tex2D(_MainTex,','_MainTex.Sample(smp_,')
open('/tmp/s.hlsl','w').write(b)
def go(c):
    r=subprocess.run(c,capture_output=True,text=True)
    if r.returncode: raise SystemExit(r.stdout+r.stderr)
go(['glslangValidator','-D','-V','--auto-map-bindings','--auto-map-locations','-S','frag','-e','frag','-o','/tmp/s.spv','/tmp/s.hlsl']); go(['spirv-cross','--version','450','--no-420pack-extension','--output','/tmp/s.glsl','/tmp/s.spv'])
g=open('/tmp/s.glsl').read(); locs=re.findall(r'layout\(location = (\d+)\) in vec4 (\w+)',g)
ctx=moderngl.create_standalone_context(backend='egl'); ctx.enable(moderngl.BLEND); ctx.enable_direct(0x8DB9)
la,lb=[l for l,_ in sorted(locs,key=lambda q:int(q[0]))][:2]
P=ctx.program(vertex_shader=f'#version 450\nlayout(location=0) in vec3 p; layout(location=1) in vec4 ia; layout(location=2) in vec4 ib; uniform vec4 V; layout(location={la}) out vec4 a; layout(location={lb}) out vec4 b; void main(){{ gl_Position=vec4((p.xy-V.xy)/V.zw,0,1); a=ia; b=ib; }}',fragment_shader=g)
CP=ctx.program(vertex_shader='#version 450\nin vec2 p; uniform vec4 Q; uniform vec4 V; out vec2 u; void main(){ gl_Position=vec4((Q.xy+p*Q.zw-V.xy)/V.zw,0,1); u=p; }',fragment_shader='#version 450\nin vec2 u; out vec4 o; uniform sampler2D T; uniform float M; void main(){vec4 c=texture(T,u); o=vec4(c.rgb*M,c.a);}')
bl=re.search(r'uniform _Global\s*\{(.*?)\}',g,re.S).group(1); L={};off=0
for ty,n in re.findall(r'(float|vec4) (\w+);',bl): s=4 if ty=='float' else 16; off=(off+s-1)//s*s; L[n]=off; off+=s
Z=(off+15)//16*16
at=cv2.imread(TEX,-1)[::-1,:,[2,1,0,3]]; T=ctx.texture(at.shape[1::-1],4,at.tobytes(),internal_format=0x8C43); T.build_mipmaps(); T.filter=(moderngl.LINEAR_MIPMAP_LINEAR,moderngl.LINEAR); T.repeat_x=T.repeat_y=False

lin=lambda c:np.power(np.clip(c,0,1),2.2).astype(np.float32)
def ftex(im): t=ctx.texture(im.shape[1::-1],4,im[::-1].astype('f4').tobytes(),dtype='f4'); t.filter=(moderngl.LINEAR,)*2; t.repeat_x=t.repeat_y=False; return t
quad=ctx.buffer(np.array([0,0,1,0,0,1,1,1],'f4').tobytes()); IX=ctx.buffer((np.arange(16000)[:,None]*4+np.array([0,1,2,0,2,3])[None]).astype('u4').tobytes())
# 怪物／角色：straight 取樣在 linear、premultiplied；EAT 0~1＝被啃多少，前半露出血肉、後半穿洞
MP=ctx.program(vertex_shader='#version 450\nin vec2 p; uniform vec4 Q; uniform vec4 V; uniform float F; out vec2 u; void main(){ gl_Position=vec4((Q.xy+p*Q.zw-V.xy)/V.zw,0,1); u=vec2(F>0.?p.x:1.-p.x,p.y); }',
 fragment_shader="""#version 450
in vec2 u; out vec4 o; uniform sampler2D T; uniform float E; uniform float S; uniform vec4 G; uniform float M;
float h(vec2 p){p=fract(p*vec2(.1031,.1030));p+=dot(p,p.yx+33.33);return fract((p.x+p.y)*p.x*7.13);}
float n(vec2 p){vec2 i=floor(p),f=p-i;f=f*f*(3.-2.*f);return mix(mix(h(i),h(i+vec2(1,0)),f.x),mix(h(i+vec2(0,1)),h(i+vec2(1,1)),f.x),f.y);}
void main(){ vec4 c=texture(T,u); vec3 r=c.rgb*M; float a=c.a;
 if(E>0.){ vec2 q=u*vec2(26.)+S*17.; float v=n(q)*.62+n(q*2.3+5.)*.38; v=clamp((v-.18)/.64,0.,1.);
  float w=E*1.25-v; float f=smoothstep(0.,.05,w); float rim=smoothstep(-.07,0.,w)*(1.-smoothstep(0.,.09,w));
  vec3 meat=vec3(.17,.012,.014)*(.6+.8*n(q*4.)); r=mix(r*(1.-.35*E),meat*a,f); r+=vec3(1.1,.26,.03)*rim*a*.55;
  float hole=smoothstep(.0,.05,(E-.52)*2.3-v); r*=1.-hole; a*=1.-hole; }
 r+=G.rgb*a; o=vec4(r,a); }""")
class View:
    def __init__(s,W,H,EH,cx,cy,floor):   # 畫面中心的世界座標（身高＝1）
        s.W,s.H=W,H; s.V=(cx,cy,W/2/EH,H/2/EH); s.t=ctx.texture((W,H),4,internal_format=0x8C43); s.fb=ctx.framebuffer([s.t]); s.fl=ftex(np.dstack([lin(floor),np.ones(floor.shape[:2],np.float32)]))
        s.v=ctx.buffer(reserve=44*4*16000,dynamic=True); s.va=ctx.vertex_array(P,[(s.v,'3f 4f 4f',0,1,2)],IX)
    def begin(s):
        s.fb.use(); ctx.viewport=(0,0,s.W,s.H); s.sprite(s.fl,(s.V[0]-s.V[2],s.V[1]-s.V[3],2*s.V[2],2*s.V[3]))
    def sprite(s,tx,q,flip=1.,eat=0.,seed=0.,add=(0,0,0),mul=1.):
        tx.use(5)
        for k,v in dict(T=5,E=eat,S=seed,G=(*add,0),F=flip,Q=q,V=s.V,M=mul).items(): MP[k].value=v
        ctx.blend_func=(moderngl.ONE,moderngl.ONE_MINUS_SRC_ALPHA); ctx.vertex_array(MP,[(quad,'2f','p')]).render(moderngl.TRIANGLE_STRIP)
    def mesh(s,A):   # A: (n,4,11) float32
        if not len(A): return
        bb=bytearray(Z); struct.pack_into('f',bb,L['_Mode'],0.); B=ctx.buffer(bytes(bb)); P['_Global'].binding=0; B.bind_to_uniform_block(0); T.use(0); P['V'].value=s.V
        for n in P:
            if '_MainTex' in n: P[n].value=0
        s.v.write(A.astype('f4').tobytes()); ctx.blend_func=(moderngl.ONE,moderngl.ONE_MINUS_SRC_ALPHA); s.va.render(moderngl.TRIANGLES,vertices=len(A)*6); B.release()
    def read(s): return np.frombuffer(s.t.read(),np.uint8).reshape(s.H,s.W,4)[::-1,:,2::-1]

# ── 真正的 SwarmGnaw.shader ──
def hl(path,vfn):
    b=re.search(r'CGPROGRAM(.*?)ENDCG',open(path).read(),re.S).group(1); b='\n'.join(l for l in b.split('\n') if '#pragma' not in l and '#include' not in l)
    b=re.sub(r'v2f vert \(appdata v\).*?\n            \}','',b,flags=re.S).replace('sampler2D _MainTex;','Texture2D _MainTex; SamplerState smp_;').replace('tex2D(_MainTex,','_MainTex.Sample(smp_,')
    open('/tmp/g.hlsl','w').write(b); go(['glslangValidator','-D','-V','--auto-map-bindings','--auto-map-locations','-S','frag','-e','frag','-o','/tmp/g.spv','/tmp/g.hlsl']); go(['spirv-cross','--version','450','--no-420pack-extension','--output','/tmp/g.glsl','/tmp/g.spv']); return open('/tmp/g.glsl').read()
gg=hl('/home/claude/wb/DipanProj_Main/Assets/Resources/Shaders/SwarmGnaw.shader',0); gl=re.search(r'layout\(location = (\d+)\) in vec4',gg).group(1)
GP=ctx.program(vertex_shader=f'#version 450\nin vec2 p; uniform vec4 Q; uniform vec4 V; uniform float F; layout(location={gl}) out vec4 w; void main(){{ vec2 a=Q.xy+p*Q.zw; gl_Position=vec4((a-V.xy)/V.zw,0,1); w=vec4(a,F>0.?p.x:1.-p.x,p.y); }}',fragment_shader=gg)
gb=re.search(r'uniform _Global\s*\{(.*?)\}',gg,re.S).group(1); GL={};off=0
for ty,n in re.findall(r'(float|vec4) (\w+);',gb): q_=4 if ty=='float' else 16; off=(off+q_-1)//q_*q_; GL[n]=off; off+=q_
GZ=(off+15)//16*16
def gnaw(V,tx,q,flip,eat,corpse,seed,feet,h):
    bb=bytearray(GZ)
    for n,v in(('_Eat',(eat,)),('_Corpse',(corpse,)),('_Seed',(seed,)),('_Body',(feet[0],feet[1],h,0))): struct.pack_into(f'{len(v)}f',bb,GL[n],*v)
    B=ctx.buffer(bytes(bb)); GP['_Global'].binding=0; B.bind_to_uniform_block(0); tx.use(6)
    for n in GP:
        if '_MainTex' in n: GP[n].value=6
    GP['Q'].value=q; GP['V'].value=V.V; GP['F'].value=flip; ctx.blend_func=(moderngl.ONE,moderngl.ONE_MINUS_SRC_ALPHA); ctx.vertex_array(GP,[(quad,'2f','p')]).render(moderngl.TRIANGLE_STRIP); B.release()
