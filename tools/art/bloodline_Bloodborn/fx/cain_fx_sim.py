# 該隱三階「血泊＋化血」模擬（2026-12-20）。單位＝角色像素（idle 可見高 130px＝1 身高），所以天生像素化。
# 三段：A 站著→化血→1 秒→湧出；B 走路留淡血痕→停下；C 化成血後被打斷＝瞬間噴血恢復。輸出 GIF（24fps，角色 12fps）。
import glob, os, numpy as np
from PIL import Image
import melt_sim as M
SEQ=M.SEQ; OUT='../../../../TempImage/remake_Cain/fx/'
W,H=360,220; GY=170                      # 畫面大小（角色像素）與地面線（腳底）
BODY=130.0
rng=np.random.default_rng(3)
fl=np.asarray(Image.open('../../bloodline_Jiangshi/fx/lava_preview_floor.png').convert('RGB'),np.float32)/255
FLOOR=np.tile(fl,(2,2,1))[:H,:W]*0.9
def frames(act): return [np.asarray(Image.open(f).convert('RGBA')).astype(np.float32)/255 for f in sorted(glob.glob(f'{SEQ}/{act}/*.png'))]
IDLE=frames('idle'); WALK=frames('walk')
def rescale(a,s):
    if abs(s-1)<1e-3: return a
    im=Image.fromarray((a*255).astype(np.uint8)); im=im.resize((round(im.width*s),round(im.height*s)),Image.LANCZOS)
    return np.asarray(im).astype(np.float32)/255
WALK=[rescale(f,104.3/160.3) for f in WALK]
# 化血幀
src=IDLE[0]; x0,x1,y0,y1=M.bbox(src); noise=M.colnoise(256)
NM=11; MELT=[M.melt(src,i/(NM-1),noise,y1,(x0+x1)/2) for i in range(NM)]
def feet(a):
    x0,x1,y0,y1=M.bbox(a); return (x0+x1)/2,y1
def blit(canvas,spr,cx,gy):
    fx,fy=feet(spr); ox=int(round(cx-fx)); oy=int(round(gy-fy))
    h,w,_=spr.shape
    X0,Y0=max(ox,0),max(oy,0); X1,Y1=min(ox+w,W),min(oy+h,H)
    if X1<=X0 or Y1<=Y0: return
    s=spr[Y0-oy:Y1-oy,X0-ox:X1-ox]; a=s[...,3:4]
    canvas[Y0:Y1,X0:X1]=s[...,:3]*a+canvas[Y0:Y1,X0:X1]*(1-a)
# ── 值雜訊 ──
def hash2(ix,iy): return np.modf(np.sin(ix*127.1+iy*311.7)*43758.5453)[0]%1.0
def vnoise(x,y):
    ix,iy=np.floor(x),np.floor(y); fx,fy=x-ix,y-iy; fx=fx*fx*(3-2*fx); fy=fy*fy*(3-2*fy)
    a=hash2(ix,iy);b=hash2(ix+1,iy);c=hash2(ix,iy+1);d=hash2(ix+1,iy+1)
    return (a*(1-fx)+b*fx)*(1-fy)+(c*(1-fx)+d*fx)*fy
YY,XX=np.mgrid[0:H,0:W].astype(np.float32)
BLOOD_DARK=np.array([0.09,0.0,0.01]); BLOOD=np.array([0.36,0.0,0.03]); SHINE=np.array([0.95,0.45,0.45])
RX=0.56*BODY; SQ=0.40
def pool_alpha(cx,cy,scale,t,rx=RX):
    dx=(XX-cx)/(rx*scale); dy=(YY-cy)/(rx*scale*SQ)
    r=np.sqrt(dx*dx+dy*dy); ang=np.arctan2(dy,dx)
    wob=0.10*(vnoise(np.cos(ang)*2.2+3+t*0.35,np.sin(ang)*2.2+5)-0.5)*2+0.05*np.sin(ang*5+t*1.3)
    return r,np.clip((1+wob-r)*8,0,1)
def render_ground(img,cx,cy,t,scale,stamps,bubbles):
    # 血痕（淡）：足跡點橢圓取最大
    trail=np.zeros((H,W),np.float32)
    for (sx,sy,age) in stamps:
        k=np.exp(-age/1.6)
        if k<0.08: continue
        _,a=pool_alpha(sx,sy,0.55,t+sx*0.1)
        trail=np.maximum(trail,a*k*0.55)
    r,a=pool_alpha(cx,cy,scale,t)
    A=np.maximum(a*0.9,trail)
    # 液面：中間稍亮、邊緣深；波紋＝由中心往外的細亮環；左上一塊反光
    shade=np.clip(1-r*0.55,0,1)[...,None]
    col=BLOOD_DARK+(BLOOD-BLOOD_DARK)*shade
    rw=r+0.08*(vnoise(XX*0.08+t*0.4,YY*0.14)-0.5)
    ph=(t/2.6)%1.0
    ring=np.exp(-((rw-ph*1.0)/0.035)**2)*(1-ph)*a*(r<0.95)
    spec=np.exp(-(((XX-(cx-RX*scale*0.28))/(RX*scale*0.22))**2+((YY-(cy-RX*scale*SQ*0.35))/(RX*scale*SQ*0.22))**2)*2)*a
    rim=np.clip(a-np.clip((1-r)*14-6,0,1),0,1)*(a>0.2)
    col=col+SHINE*(ring*0.16+spec*0.30+rim*0.10)[...,None]
    # 泡泡
    for (bx,by,br,bt) in bubbles:
        if 0<=bt<=1:
            rr=np.sqrt((XX-bx)**2+((YY-by)/0.7)**2); edge=np.clip(1-np.abs(rr-br*bt)/1.0,0,1)*(1-bt)
            col=col+SHINE*(edge*0.5)[...,None]
    tcol=BLOOD*0.85
    final=np.where(a[...,None]>=trail[...,None],col,tcol)
    img[:]=final*A[...,None]+img*(1-A[...,None])
def shadow(img,cx,cy,w=0.42*BODY,alpha=0.35):
    d=((XX-cx)/w)**2+((YY-cy)/(w*0.3))**2; a=np.clip(1-d,0,1)*alpha
    img[:]=img*(1-a[...,None])
def splash_particles(n=26):
    p=[]
    for i in range(n):
        ang=rng.uniform(np.pi*0.05,np.pi*0.95); sp=rng.uniform(40,110)
        p.append([np.cos(ang)*sp*rng.choice([-1,1]), -np.sin(ang)*sp, rng.uniform(1,2.2)])
    return p
def draw_splash(img,cx,cy,parts,tt):
    if tt<0 or tt>0.55: return
    for vx,vy,s in parts:
        x=cx+vx*tt; y=cy+vy*tt+260*tt*tt
        if y>cy+4: continue
        xi,yi=int(x),int(y); r=int(np.ceil(s))
        for dy in range(-r,r+1):
            for dx in range(-r,r+1):
                if dx*dx+dy*dy<=s*s and 0<=xi+dx<W and 0<=yi+dy<H:
                    img[yi+dy,xi+dx]=BLOOD*1.3 if dy<0 else BLOOD
FPS=24; SPF=2
def smooth(x): x=np.clip(x,0,1); return x*x*(3-2*x)
if __name__=='__main__':
    def smooth(x): x=np.clip(x,0,1); return x*x*(3-2*x)
    out=[]
    def emit(img): out.append(Image.fromarray((np.clip(img,0,1)*255).astype(np.uint8)))
    # ── A：站著 → 化血 → 血泊 1 秒 → 湧出 → 站著 ──
    cx,cy=150,GY; seq=[]
    seq+= [('idle',i%len(IDLE),0) for i in range(12)]
    seq+= [('melt',i,0) for i in range(NM)]
    seq+= [('melt',NM-1,0) for i in range(12)]
    seq+= [('melt',NM-1-i,1) for i in range(NM)]
    seq+= [('idle',i%len(IDLE),0) for i in range(12)]
    bub=[]; t=0.0
    for k,(kind,i,rev) in enumerate(seq):
        for sub in range(SPF):
            t+=1/FPS
            img=FLOOR.copy()
            meltp = (i/(NM-1)) if kind=='melt' else 0
            if kind=='melt' and meltp>0.6 and rng.random()<0.25:
                bub.append([cx+rng.uniform(-RX*0.8,RX*0.8),cy+rng.uniform(-RX*SQ*0.6,RX*SQ*0.6),rng.uniform(2,4),0.0])
            for b in bub: b[3]+=1/(FPS*0.5)
            bub=[b for b in bub if b[3]<=1]
            render_ground(img,cx,cy-2,t,1+0.35*smooth(meltp),[],bub)
            shadow(img,cx,cy,alpha=0.35*(1-meltp))
            spr=IDLE[i] if kind=='idle' else MELT[i]
            blit(img,spr,cx,cy)
            emit(img)
    # ── B：走路留淡血痕 → 停下 ──
    stamps=[]; px=60.0; last=px
    for k in range(48):
        for sub in range(SPF):
            t+=1/FPS
            moving = k<36
            if moving: px+=2.6
            if abs(px-last)>RX*0.25: stamps.append([px,GY-2,0.0]); last=px
            for s in stamps: s[2]+=1/FPS
            img=FLOOR.copy()
            render_ground(img,px,GY-2,t,1.0,[s for s in stamps if abs(s[0]-px)>2],[])
            shadow(img,px,GY)
            spr=WALK[k%len(WALK)] if moving else IDLE[k%len(IDLE)]
            blit(img,spr,px,GY)
            emit(img)
    # ── C：化成血 → 被打斷：瞬間恢復＋噴血 ──
    cx=150; parts=splash_particles()
    seq=[('idle',i%len(IDLE)) for i in range(6)]+[('melt',i) for i in range(NM)]+[('melt',NM-1) for i in range(5)]+[('burst',i) for i in range(14)]
    for k,(kind,i) in enumerate(seq):
        for sub in range(SPF):
            t+=1/FPS
            img=FLOOR.copy()
            meltp=(i/(NM-1)) if kind=='melt' else 0
            bt=(i*SPF+sub)/FPS if kind=='burst' else -1
            render_ground(img,cx,GY-2,t,1+0.35*smooth(meltp) if kind!='burst' else 1+0.35*max(0,1-bt*6),[],[])
            shadow(img,cx,GY,alpha=0.35*(1-meltp))
            blit(img,IDLE[i%len(IDLE)] if kind!='melt' else MELT[i],cx,GY)
            draw_splash(img,cx,GY-30,parts,bt)
            emit(img)
    big=[f.crop((30,40,330,205)).resize((600,330),Image.NEAREST) for f in out]
    big[0].save(OUT+'cain_fx_sim_v2.gif',save_all=True,append_images=big[1:],duration=int(1000/FPS),loop=0)
    # 關鍵幀總覽
    keys=[out[i] for i in (10,30,46,66,80,104,150,200,246,252,262)]
    sh=Image.new('RGB',(W*len(keys),H)); [sh.paste(k,(i*W,0)) for i,k in enumerate(keys)]
    sh.resize((sh.width*2,sh.height*2),Image.NEAREST).save(OUT+'cain_fx_keys_v2.png')
    print(len(out),'frames')
    
    import subprocess,tempfile
    d=tempfile.mkdtemp()
    for i,f in enumerate(big): f.save(f'{d}/{i:04d}.png')
    subprocess.run(['ffmpeg','-y','-loglevel','error','-framerate',str(FPS),'-i',f'{d}/%04d.png','-c:v','libx264','-preset','veryfast','-pix_fmt','yuv420p','-crf','18',OUT+'cain_fx_sim_v2.mp4'],check=True)
    