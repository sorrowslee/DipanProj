import sys,random
exec(open('/home/claude/nw/v2/check.py').read().split("if __name__")[0])
from PIL import Image,ImageDraw,ImageFont
import glob as G
S=62.; W,H=960,600; VW,VH=W/S,H/S; FOOT=(2.,3.7); MZ=(2.,4.9); WALL=11.2
n=np.fromfile('/home/claude/nid/b/floor.bin',np.float32).reshape(900,960,3); f=cv2.resize(n[60:760,150:],None,fx=.72,fy=.72,interpolation=cv2.INTER_AREA); f=np.hstack([f,f[:,::-1]]); f=np.vstack([f,f[::-1]])[:H,:W].copy()
wx=int(WALL*S); f[:,wx:]*=.22; f[:,wx:wx+5]*=2.2
m=open('/home/claude/nid/b/meta.txt').read().split(); CN,CS=int(m[0]),int(m[1]); CFY,CFX=float(m[2]),float(m[3]); ch=np.fromfile('/home/claude/nid/b/char.bin',np.float32).reshape(CN,CS,CS,4); k=2.535*S/225; ch=np.stack([cv2.resize(c,None,fx=k,fy=k,interpolation=cv2.INTER_AREA) for c in ch]); ch[...,:3]*=1.6
def over(o,sp,x,y):  # sp premult linear；x,y 左上 px
    x,y=int(round(x)),int(round(y)); h,w=sp.shape[:2]; x0,y0=max(x,0),max(y,0); x1,y1=min(x+w,W),min(y+h,H)
    if x1<=x0 or y1<=y0: return
    q=sp[y0-y:y1-y,x0-x:x1-x]; r=o[y0:y1,x0:x1]; r[:]=r*(1-q[...,3:])+q[...,:3]
def ld(p,sc):
    i=cv2.imread(p,-1)[:,:,[2,1,0,3]].astype(np.float32)/255; i[...,:3]=i[...,:3]**2.2*i[...,3:]; k=sc*S/100; return cv2.resize(i,None,fx=k,fy=k,interpolation=cv2.INTER_NEAREST if k>1 else cv2.INTER_AREA)
OP=[ld(p,3.3) for p in sorted(G.glob('old/VfxEffects/HellfireTrail/*.png'))]; OH=[ld(p,2) for p in sorted(G.glob('old/VfxEffects/GroundFire_Red/*.png'))]
def shots(player,T):
    P=[];Hh=[]; t=.5; rnd=random.Random(5)
    while t<T-1.2:
        for w in((0,) if player else (0,.15)):
            for an in((0,) if player else (-40,-20,0,20,40)):
                dx,dy=math.cos(math.radians(an)),math.sin(math.radians(an)); L=11.7; hit=None
                if dx>0 and (WALL-MZ[0])/dx<L: L=(WALL-MZ[0])/dx; hit=1
                d=.8
                while d<L: P.append((t+w+d/13,(MZ[0]+dx*d,MZ[1]+dy*d))); d+=.8
                if hit: Hh.append((t+w+L/13,(MZ[0]+dx*L,MZ[1]+dy*L)))
        t+=.7 if player else .5
        if not player and t>2.4: break
    rr=lambda:dict(seed=rnd.random()*10,col=rnd.randrange(4),flip=rnd.random()<.5)
    FL=[(b,dict(foot=(p[0],p[1]-1.2),cellH=3.05*(1+rnd.uniform(-.08,.08))/(470/512),rise=.2,hold=.1,fall=.32,impact=False,**rr())) for b,p in P]+[(b,dict(foot=(p[0],p[1]-2.24*.3),cellH=2.24/(342/512),rise=.12,hold=1.53*.55-.12,fall=1.53*.45,impact=True,**rr())) for b,p in Hh]
    return P,Hh,FL
def frame(t,mode,D):
    P,Hh,FL=D; o=f.copy(); c=ch[int(t*9)%CN]; over(o,c,FOOT[0]*S-CFX*k*1.0*(1),(VH-FOOT[1])*S-CFY*k)
    if mode=='old':
        for b,p in P:
            i=int((t-b)*20); 
            if t>=b and i<12: q=OP[i]; over(o,q,p[0]*S-q.shape[1]/2,(VH-p[1])*S-q.shape[0]/2)
        for b,p in Hh:
            i=int((t-b)*15)
            if t>=b and i<23: q=OH[i]; over(o,q,p[0]*S-q.shape[1]/2,(VH-p[1])*S-q.shape[0]/2)
    else: o=draw(o,[(fl,t-b) for b,fl in FL if t>=b],(0,0,VW,VH))
    return np.ascontiguousarray(srgb(o))
k=2.535*S/225
if __name__=='__main__':
    fo=ImageFont.truetype(sys.argv[1],26) if len(sys.argv)>1 else ImageFont.load_default(26)
    def lab(im,s): p=Image.fromarray(im[...,::-1]); d=ImageDraw.Draw(p); d.text((16,10),s,font=fo,fill=(255,235,200),stroke_width=2,stroke_fill=(0,0,0)); return np.array(p)[...,::-1]
    D=shots(False,4.6); PL=shots(True,5.2)
    if 'still' in sys.argv:
        cv2.imwrite('v.jpg',np.vstack([np.hstack([frame(t,'old',D),frame(t,'new',D)]) for t in(1.05,2.0)]+[np.hstack([frame(t,'new',PL) for t in(1.2,2.0)])])); sys.exit()
    def enc(p,h): return subprocess.Popen(f'ffmpeg -y -loglevel error -f rawvideo -pix_fmt bgr24 -s 960x{h} -r 30 -i - -vf format=yuv420p -c:v libx264 -crf 23 -movflags +faststart {p}'.split(),stdin=subprocess.PIPE)
    O='/mnt/user-data/outputs/remake_Blazeborn_fx/'
    e=enc(O+'Nidhogg_wrath_old_vs_new.mp4',1200)
    for r in range(2):
        for i in range(int(4.4*30)): e.stdin.write(np.vstack([lab(frame(i/30,'old',D),'現有：焚獄炎杖（特效包）'),lab(frame(i/30,'new',D),'新版：尼德霍格之怒（夢境版）')]).tobytes())
    e.stdin.close(); e.wait()
    e=enc(O+'Nidhogg_wrath_player.mp4',600)
    for i in range(int(5.2*30)): e.stdin.write(lab(frame(i/30,'new',PL),'玩家版：尼德霍格之怒').tobytes())
    e.stdin.close(); e.wait()
