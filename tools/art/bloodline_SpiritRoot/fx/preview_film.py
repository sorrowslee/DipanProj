# film.py <mode> <view:5|2.9> <fps> <outdir> t0 t1 ... (或 all:起:迄)
import sys,os,base64
from playwright.sync_api import sync_playwright
mode,view,fps,out=int(sys.argv[1]),float(sys.argv[2]),float(sys.argv[3]),sys.argv[4]
a=sys.argv[5:]
if a[0].startswith('all'): _,s,e=a[0].split(':');n=int(round((float(e)-float(s))*fps));ts=[float(s)+i/fps for i in range(n)]
else: ts=[float(x) for x in a]
os.makedirs(out,exist_ok=True)
with sync_playwright() as p:
    b=p.chromium.launch(args=['--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader','--ignore-gpu-blocklist']);pg=b.new_page(viewport=dict(width=1300,height=860))
    pg.on('console',lambda m:print('>',m.text));pg.on('pageerror',lambda m:print('!!',m))
    pg.goto('file:///home/claude/palm/雷電巨掌_預覽.html#film');pg.evaluate('API.ready.then(()=>1)')
    cam=[0,0,5] if view==5 else [1.5,.35,view]
    pg.evaluate('([c,m])=>{API.setCam(c);API.reset();API.cast(1.5,-.35,1,m)}',[cam,mode])
    for i,t in enumerate(ts):
        d=pg.evaluate("t=>{API.render(1+t);return document.getElementById('c').toDataURL('image/jpeg',.95)}",t)
        open(f'{out}/{i:04d}.jpg','wb').write(base64.b64decode(d.split(',')[1]))
    b.close()
