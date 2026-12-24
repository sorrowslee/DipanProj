import re,subprocess,sys
for n in ['Hand','Ground','Arc','Glow']:
    s=open(f'src/DipanVfx/Runtime/Resources/Shaders/DipanPalm{n}.shader').read()
    b=re.search(r'CGPROGRAM(.*?)ENDCG',s,re.S).group(1); vert=re.search(r'#pragma vertex (\w+)',b).group(1)
    b='\n'.join(l for l in b.split('\n') if '#pragma' not in l).replace('sampler2D _','sampler2D _')
    # 遞迴展開 include；tex2D(sampler2D) → 用 HLSL 新式貼圖替身
    def inc(m): 
        t=open('sh/'+m.group(1)).read(); return re.sub(r'#include "(.*?)"',inc,t)
    b=re.sub(r'#include "(.*?)"',inc,b)
    b=re.sub(r'sampler2D _HandTex, _MaskTex;','Texture2D _HandTex; Texture2D _MaskTex; SamplerState smp_;',b)
    b=re.sub(r'tex2D\((\w+),',r'\1.Sample(smp_,',b)
    open(f'sh/{n}.hlsl','w').write(b)
    for st,e in(('frag','frag'),('vert',vert)):
        r=subprocess.run(['glslangValidator','-D','-V','--auto-map-bindings','--auto-map-locations','-S',st,'-e',e,'-o',f'sh/{n}.{st}.spv',f'sh/{n}.hlsl'],capture_output=True,text=True)
        print(n,st,'OK' if r.returncode==0 else r.stdout[-1500:])
        r=subprocess.run(['spirv-cross','--es','--version','300','--combined-samplers-inherit-bindings','--output',f'sh/{n}.{st}.glsl',f'sh/{n}.{st}.spv'],capture_output=True,text=True)
        if r.returncode: print(r.stderr[-500:])
