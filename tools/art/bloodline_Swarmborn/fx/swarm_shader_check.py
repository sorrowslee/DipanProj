# 用遊戲的 BloodlineSwarm.shader 畫 Dump 倒出來的頂點；輸出緩衝用 8 位元 sRGB（同 LDR 畫面，會截亮部）
import re,subprocess,numpy as np,cv2,moderngl,struct,sys,os
SH=open('/home/claude/swgame/BloodlineSwarm.shader').read(); TEX='/home/claude/bugfx/tex/swarm_atlas.png'; UP='/mnt/user-data/uploads/DipanProj/TempImage/'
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
def ftex(im): t=ctx.texture(im.shape[1::-1],4,im[::-1].astype('f4').tobytes(),dtype='f4'); t.filter=(moderngl.LINEAR,)*2; return t
fl=cv2.imread(UP+'bloodline_SpiritRoot_fx/work/floor.png')[:,:,::-1].astype(np.float32)/255
st=cv2.imread(UP+'remake_Swarmborn_fx/work/emp_idle512_strip.png',-1).astype(np.float32)/255; EM=[];ES=[]
for i in range(15):
    c=st[:,300*i:300*i+300]; EM.append(ftex(np.dstack([lin(c[...,2::-1])*c[...,3:],c[...,3]]))); ES.append(ftex(np.dstack([lin(c[...,2::-1]),c[...,3]])))
hh=st.shape[0]; unit=1/268.
quad=ctx.buffer(np.array([0,0,1,0,0,1,1,1],'f4').tobytes()); IX=ctx.buffer((np.arange(5000)[:,None]*4+np.array([0,1,2,0,2,3])[None]).astype('u4').tobytes())
def frames(path):
    d=open(path,'rb').read(); o=0
    while o<len(d):
        h=struct.unpack_from('6f',d,o); o+=24; Q=[]
        for _ in range(3): n=struct.unpack_from('i',d,o)[0]; o+=4; Q.append((n,d[o:o+n*176])); o+=n*176
        yield h,Q
class View:
    def __init__(s,W,H,EH,fx,fy,floor):
        s.W,s.H=W,H; s.V=((W/2-fx)/EH,(fy-H/2)/EH,W/2/EH,H/2/EH); s.t=ctx.texture((W,H),4,internal_format=0x8C43); s.fb=ctx.framebuffer([s.t]); s.fl=ftex(np.dstack([lin(floor),np.ones(floor.shape[:2],np.float32)]))
    def draw(s,h,Q,ghost=(0.,0.)):
        t,spin,top,pulse,live,sc=h; s.fb.use(); ctx.viewport=(0,0,s.W,s.H); ONE,INV,DC=moderngl.ONE,moderngl.ONE_MINUS_SRC_ALPHA,moderngl.DST_COLOR; P['V'].value=s.V; CP['V'].value=s.V
        def blit(tx,q,bf,m=1.): tx.use(5); CP['T'].value=5; CP['M'].value=m; CP['Q'].value=q; ctx.blend_func=bf; ctx.vertex_array(CP,[(quad,'2f','p')]).render(moderngl.TRIANGLE_STRIP)
        def setU(mode,tx):
            bb=bytearray(Z)
            for n,v in(('_Mode',(mode,)),('_Swarm',(t,spin,top,pulse)),('_Light',(live,live*pulse,0,0))): struct.pack_into(f'{len(v)}f',bb,L[n],*v)
            B=ctx.buffer(bytes(bb)); P['_Global'].binding=0; B.bind_to_uniform_block(0); tx.use(0)
            for n in P:
                if '_MainTex' in n: P[n].value=0
            return B
        def mesh(q):
            if not q[0]: return
            B=setU(0.,T); v=ctx.buffer(q[1]); ctx.blend_func=(ONE,INV); ctx.vertex_array(P,[(v,'3f 4f 4f',0,1,2)],IX).render(moderngl.TRIANGLES,vertices=q[0]*6); v.release(); B.release()
        def spr(x,y,w,hh_,mode,tx,bf):
            B=setU(mode,tx); a=[]
            for u,v in((0,0),(1,0),(0,1),(1,1)): a+=[x+u*w,y+v*hh_,0,u,v,0,1,0,0,0,0]
            vb=ctx.buffer(np.array(a,'f4').tobytes()); ctx.blend_func=bf; ctx.vertex_array(P,[(vb,'3f 4f 4f',0,1,2)]).render(moderngl.TRIANGLE_STRIP); vb.release(); B.release()
        blit(s.fl,(s.V[0]-s.V[2],s.V[1]-s.V[3],2*s.V[2],2*s.V[3]),(ONE,moderngl.ZERO))
        if live>.001: spr(-2.2,-.95,4.4,1.9,1.,T,(DC,INV))
        mesh(Q[0]); mesh(Q[1]); k=int(t*12)%15; e=(-162*unit+ghost[0],-(hh-279)*unit-4/259+ghost[1],300*unit,hh*unit); blit(EM[k],e,(ONE,INV))
        if live>.001 and not sc: spr(*e,2.,ES[k],(ONE,INV))
        mesh(Q[2]); return np.frombuffer(s.t.read(),np.uint8).reshape(s.H,s.W,4)[::-1,:,2::-1]
pv=lambda:View(1280,820,259.,640,640,fl[110:930,640:1920])
def wide():
    f=np.tile(np.concatenate([fl,fl[::-1]],0),(2,2,1)); return View(1920,1080,1080/3.95,960,700,f[:1080,:1920])
if __name__=='__main__':
    m=sys.argv[1]
    if m=='cmp':
        sys.path.insert(0,'/home/claude/bugfx'); os.chdir('/home/claude/bugfx'); import sim4
        ts=[float(x) for x in sys.argv[2].split(',')]; v=pv(); F=list(frames('/home/claude/swgame/run/a.bin')); R=[]
        for t in ts:
            h,Q=min(F,key=lambda q:abs(q[0][0]-t)); A=sim4.frame(h[0])[:,:,::-1]; B=v.draw(h,Q); z=(slice(200,720),slice(320,960)) if len(sys.argv)>3 else (slice(60,820),slice(140,1140)); R.append(np.vstack([A[z],B[z]]))
        cv2.imwrite('/home/claude/swgame/run/cmp.jpg',cv2.resize(np.hstack(R),None,fx=.62 if len(sys.argv)<4 else 1.,fy=.62 if len(sys.argv)<4 else 1.,interpolation=cv2.INTER_AREA),[1,90])
    else:
        src,out,vw=sys.argv[2:5]; v=wide() if vw=='wide' else pv(); fps=sys.argv[5] if len(sys.argv)>5 else '30'
        p=subprocess.Popen(['ffmpeg','-y','-loglevel','error','-f','rawvideo','-pix_fmt','bgr24','-s',f'{v.W}x{v.H}','-r',fps,'-i','-','-c:v','libx264','-crf','19','-pix_fmt','yuv420p','-movflags','+faststart',out],stdin=subprocess.PIPE)
        for h,Q in frames(src): p.stdin.write(v.draw(h,Q).tobytes())
        p.stdin.close(); p.wait()
