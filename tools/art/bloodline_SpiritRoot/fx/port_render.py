# port.py <json> <outdir> [viewH=5]：用翻譯過的「遊戲正式 shader」＋C# 算出來的頂點畫圖
import sys,re,json,base64,os
from playwright.sync_api import sync_playwright
js,out=sys.argv[1],sys.argv[2];view=float(sys.argv[3]) if len(sys.argv)>3 else 5
def fs(n):
    s=open(f'/home/claude/cc/sh/{n}.frag.glsl').read()
    m=re.search(r'layout\(std140\) uniform _Global\s*\{(.*?)\}\s*(\w+);',s,re.S)
    if m:
        mem=[l.strip() for l in m.group(1).split('\n') if l.strip() and 'mat4' not in l]
        s=s.replace(m.group(0),'\n'.join('uniform '+l.replace('layout(row_major) ','') for l in mem)).replace(m.group(2)+'.','')
    return s
b=lambda f:'data:image/png;base64,'+base64.b64encode(open(f,'rb').read()).decode()
P='/home/claude/palm/';C='/home/claude/cc/'
html='''<canvas id=c width=1280 height=720></canvas><script>
const FS=%s,A=%s;const gl=c.getContext('webgl2',{antialias:false,preserveDrawingBuffer:true,alpha:false});gl.getExtension('EXT_color_buffer_float');
const vs=(uv)=>`#version 300 es
layout(location=0)in vec2 p;layout(location=1)in vec2 t;layout(location=2)in vec2 k;uniform vec3 cam;out highp vec2 i_uv;out highp vec2 i_k;out highp vec2 uv;
void main(){i_uv=${uv};uv=t;i_k=k;gl_Position=vec4((p-cam.xy)/vec2(cam.z*16./9.,cam.z),0,1);}`;
const V={Hand:vs('vec2(t.x,1.-t.y)'),Ground:vs('vec2(t.x,1.-t.y)'),Arc:vs('t'),Glow:vs('t*2.-1.'),spr:vs('t'),out_:vs('t')};
FS.spr=`#version 300 es
precision highp float;uniform sampler2D tx;in vec2 uv;out vec4 o;void main(){vec4 a=texture(tx,uv);o=vec4(a.rgb*a.a,a.a);}`;
FS.out_=`#version 300 es
precision highp float;uniform sampler2D tx;in vec2 uv;out vec4 o;void main(){vec3 x=clamp(texture(tx,uv).rgb,0.,1.);o=vec4(mix(x*12.92,1.055*pow(x,vec3(1./2.4))-.055,step(.0031308,x)),1);}`;
const PR={};for(const k in FS){const p=gl.createProgram();for(const[t,s]of[[gl.VERTEX_SHADER,V[k]],[gl.FRAGMENT_SHADER,FS[k]]]){const x=gl.createShader(t);gl.shaderSource(x,s);gl.compileShader(x);if(!gl.getShaderParameter(x,gl.COMPILE_STATUS))throw Error(k+gl.getShaderInfoLog(x));gl.attachShader(p,x)}gl.linkProgram(p);PR[k]=p}
gl.bindBuffer(gl.ARRAY_BUFFER,gl.createBuffer());[[0,2,0],[1,2,8],[2,2,16]].forEach(([i,n,o])=>{gl.enableVertexAttribArray(i);gl.vertexAttribPointer(i,n,gl.FLOAT,false,24,o)});
const TX={};let cam=[0,0,%g];
const ready=Promise.all(Object.entries(A).map(([k,s])=>new Promise(r=>{const i=new Image;i.onload=()=>{const t=gl.createTexture();gl.bindTexture(gl.TEXTURE_2D,t);gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL,true);gl.texImage2D(gl.TEXTURE_2D,0,gl.SRGB8_ALPHA8,gl.RGBA,gl.UNSIGNED_BYTE,i);gl.generateMipmap(gl.TEXTURE_2D);gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_MIN_FILTER,gl.LINEAR_MIPMAP_LINEAR);gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_WRAP_S,gl.CLAMP_TO_EDGE);gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_WRAP_T,gl.CLAMP_TO_EDGE);TX[k]=t;r()};i.src=s})));
const ft=gl.createTexture(),fb=gl.createFramebuffer();gl.bindTexture(gl.TEXTURE_2D,ft);gl.texImage2D(gl.TEXTURE_2D,0,gl.RGBA16F,1280,720,0,gl.RGBA,gl.HALF_FLOAT,null);gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_MIN_FILTER,gl.NEAREST);gl.bindFramebuffer(gl.FRAMEBUFFER,fb);gl.framebufferTexture2D(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,gl.TEXTURE_2D,ft,0);
function draw(k,v,u={},tx={}){if(!v.length)return;const p=PR[k];gl.useProgram(p);const L=n=>gl.getUniformLocation(p,n);gl.uniform3fv(L('cam'),cam);for(const n in u)Array.isArray(u[n])?gl.uniform4fv(L(n),u[n]):gl.uniform1f(L(n),u[n]);let i=0;for(const n in tx){gl.activeTexture(gl.TEXTURE0+i);gl.bindTexture(gl.TEXTURE_2D,tx[n]);gl.uniform1i(L(n),i++)}gl.bufferData(gl.ARRAY_BUFFER,new Float32Array(v),gl.STREAM_DRAW);gl.drawArrays(gl.TRIANGLES,0,v.length/6)}
const Q=(cx,cy,w,h,u0=0,u1=1)=>{const a=(x,y,u,v)=>[cx+x*w/2,cy+y*h/2,u,v,0,0];return[...a(-1,-1,u0,0),...a(1,-1,u1,0),...a(1,1,u1,1),...a(-1,-1,u0,0),...a(1,1,u1,1),...a(-1,1,u0,1)]};
function render(F){gl.bindFramebuffer(gl.FRAMEBUFFER,fb);gl.viewport(0,0,1280,720);gl.enable(gl.BLEND);gl.blendFunc(gl.ONE,gl.ONE_MINUS_SRC_ALPHA);
 draw('spr',Q(0,0,19.2,10.8),{},{tx:TX.floor});
 const PT={SPIRV_Cross_Combined_HandTexsmp_:TX.hand,SPIRV_Cross_Combined_MaskTexsmp_:TX.mask};
 const blob=(p,b,l,d)=>{if(b[4]>.002)draw('Glow',Q(p.x+b[0],p.y+b[1],b[2]*2,b[3]*2),{_Light:l.map(x=>x*b[4]),_Dark:d*b[4]})};
 const strip=(p,s)=>{const v=s.slice();for(let i=0;i<v.length;i+=6){v[i]+=p.x;v[i+1]+=p.y}draw('Arc',v,{_Gain:1})};
 for(const p of F.p){blob(p,p.shade,[0,0,0,0],1);if(p.pre>.001||p.sc>.001)draw('Ground',Q(p.x+p.pc[0],p.y+p.pc[1],p.K*p.side,p.K),{_T:p.t,_Seed:p.seed,_Pre:p.pre,_Scorch:p.sc,_Ember:p.em},PT);blob(p,p.gg,[.16,.5,1,0],0);strip(p,p.ga)}
 for(const[x,y]of[[1.15,-.35],[3.9,-.2],[-.2,-1.5],[2.6,-1.75]])draw('spr',Q(x,y+1.28*1.35-.81,2.56*1.35,2.56*1.35,0,1/17),{},{tx:TX.js});
 draw('spr',Q(-5.7,-1.5+.99,2.816,2.816,8/25,9/25),{},{tx:TX.df});
 for(const p of F.p){blob(p,p.wg,[.25,.65,1,0],0);if(p.vis)for(const[i,g]of[...p.gh,p.hand].entries())draw('Hand',Q(p.x+g[0],p.y+g[1],g[2]*p.side,g[2]),{_T:p.t,_Seed:p.seed,_Reveal:p.rev,_Dissolve:p.dis,_Flash:i==p.gh.length?p.fl:0,_Charge:p.ch,_Fade:g[3],_Gain:1},PT);blob(p,p.ig,[.35,.7,1,0],0);strip(p,p.aa)}
 gl.bindFramebuffer(gl.FRAMEBUFFER,null);gl.disable(gl.BLEND);const k=cam;cam=[0,0,1];draw('out_',Q(0,0,32/9,2),{},{tx:ft});cam=k}
</script>'''%(json.dumps({n:fs(n) for n in('Hand','Ground','Arc','Glow')}),json.dumps(dict(floor=b(P+'floor.jpg'),hand=b(C+'tex/palm_hand.png'),mask=b(C+'tex/palm_mask.png'),js=b(P+'js_idle.png'),df=b(P+'df_attack.png'))),view)
open('/home/claude/cc/port/port.html','w').write(html);os.makedirs(out,exist_ok=True)
with sync_playwright() as p:
    br=p.chromium.launch(args=['--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader','--ignore-gpu-blocklist']);pg=br.new_page(viewport=dict(width=1300,height=760));pg.on('pageerror',lambda m:print('!!',str(m)[:1500]))
    pg.goto('file:///home/claude/cc/port/port.html');pg.evaluate('ready.then(()=>1)')
    for i,F in enumerate(json.load(open(js))):
        d=pg.evaluate("F=>{render(F);return c.toDataURL('image/jpeg',.95)}",F);open(f'{out}/{i:03d}.jpg','wb').write(base64.b64decode(d.split(',')[1]))
    br.close()
