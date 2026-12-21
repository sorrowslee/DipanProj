# 該隱專武「血蓮花」首版模擬（2026-12-21）。零件＝GPT 畫的三種花瓣＋蓮蓬（parts/），程式組花、做動畫。
# 單位：螢幕 px（遊戲截圖，該隱 idle 可見高 H=214px）。俯視：地面 y 壓 K、垂直方向乘 CZ。
import numpy as np, cv2, math, sys, os
from PIL import Image
H=214.0; K=0.45; CZ=math.sqrt(1-K*K)
FPS=30
P='parts/'
def load(n):
    a=np.asarray(Image.open(P+n).convert('RGBA')).astype(np.float32)/255
    return a
OUTER,MID,INNER,POD=load('petal_outer.png'),load('petal_mid.png'),load('petal_inner.png'),load('pod.png')
CAIN=np.asarray(Image.open('cain_idle.png').convert('RGBA')).astype(np.float32)/255
POOL=np.asarray(Image.open('blood_pool_main.png').convert('RGBA')).astype(np.float32)/255
BG=np.asarray(Image.open('floor.png').convert('RGB')).astype(np.float32)/255
HH,WW=BG.shape[:2]
# 尺寸（× H）
L={'o':1.15,'m':0.95,'i':0.70}; R0={'o':0.10,'m':0.07,'i':0.04}
N={'o':8,'m':8,'i':6}; PH={'o':0.0,'m':22.5,'i':0.0}
TEX={'o':OUTER,'m':MID,'i':INNER}
def ease(x): x=min(max(x,0),1); return x*x*(3-2*x)
def seg(t,keys):
    # keys: [(t,val),...] 分段 ease
    if t<=keys[0][0]: return keys[0][1]
    for (t0,v0),(t1,v1) in zip(keys,keys[1:]):
        if t<=t1: return v0+(v1-v0)*ease((t-t0)/(t1-t0))
    return keys[-1][1]
T_BUD=0.35; T_S=[0.55,0.80,1.05]; T_SPIN0=1.15; T_SHOOT=1.85; T_END=2.7
TH={'o':[(0,-18),(T_BUD,-18),(T_S[0]-0.02,30),(T_S[1]-0.02,58),(T_S[2]-0.02,80)],
    'm':[(0,-18),(T_BUD+0.05,-18),(T_S[0]+0.03,18),(T_S[1]+0.03,38),(T_S[2]+0.03,55)],
    'i':[(0,-18),(T_BUD+0.1,-18),(T_S[0]+0.06,-6),(T_S[1]+0.06,4),(T_S[2]+0.06,12)]}
# 旋轉角：越轉越快，放出去那一刻總共轉 SPIN_TOTAL 度。外圈＋、中圈－，兩圈本來錯開 22.5°；
# 總角取 337.5（2×337.5＝675＝15×45）⇒ 放出去時兩圈仍錯開 22.5°，16 片平均分開、不會兩兩疊在一起。
T_DET=0.12          # 脫落：從斜立躺平、往外滑出（作者 2026-12-21：射出去的要是同一片，大小不變）
V_FLY=7.0           # 飛行速度（× H／秒）
FLY_LIFE=0.85       # 交接後飛多久（秒），最後 0.25 秒淡出
_T=T_SHOOT-T_SPIN0
_C=(0.4+2.8*_T)/(0.4*_T+1.4*_T*_T)          # 放出那一刻的角速度／總角
SPIN_TOTAL=337.5/(1+_C*T_DET/2)              # 連同脫落期間的減速餘轉，最後總共 337.5°（兩圈錯開 22.5°，16 片平均分開）
def spin_angle(t):
    tt=max(0.0,t-T_SPIN0)
    if t<=T_SHOOT: return SPIN_TOTAL*(0.4*tt+1.4*tt*tt)/(0.4*_T+1.4*_T*_T)
    w=SPIN_TOTAL*_C; u=min(t-T_SHOOT,T_DET)
    return SPIN_TOTAL+w*(u-u*u/(2*T_DET))      # 角速度在脫落期間線性降到 0
def slide(tau):     # 根部往外滑的距離（× H）：脫落期間從 0 加速到 V_FLY，之後等速
    if tau<=T_DET: return V_FLY*tau*tau/(2*T_DET)
    return V_FLY*T_DET/2+V_FLY*(tau-T_DET)
def stage_radius(k):   # 第 k 段傷害半徑（× H）：外瓣尖投到地上的距離
    if k==0: return 0.40
    th=[30,58,80][k-1]; return R0['o']+L['o']*math.sin(math.radians(th))
def petal_quad(C,phi,theta,length,width,r0):
    ph=math.radians(phi); th=math.radians(theta)
    B=np.array([C[0]+r0*math.cos(ph), C[1]+r0*K*math.sin(ph)])
    d=np.array([math.sin(th)*math.cos(ph), K*math.sin(th)*math.sin(ph) - CZ*math.cos(th)])*length
    w=np.array([-math.sin(ph), K*math.cos(ph)])*width
    return B,d,w
def blit_affine(layer,tex,B,d,w,alpha=1.0):
    h,wd=tex.shape[:2]
    src=np.float32([[wd/2,h],[wd/2,0],[0,h]])
    dst=np.float32([B,B+d,B-w/2])
    M=cv2.getAffineTransform(src,dst)
    warped=cv2.warpAffine(tex,M,(WW,HH),flags=cv2.INTER_LINEAR,borderValue=(0,0,0,0))
    a=warped[...,3:4]*alpha
    layer[...,:3]=warped[...,:3]*a+layer[...,:3]*(1-a)
    layer[...,3:4]=a+layer[...,3:4]*(1-a)
def blit(img,spr,x,y,alpha=1.0):  # 左上角
    h,w=spr.shape[:2]; x0,y0=int(round(x)),int(round(y))
    X0,Y0,X1,Y1=max(x0,0),max(y0,0),min(x0+w,WW),min(y0+h,HH)
    if X1<=X0 or Y1<=Y0: return
    s=spr[Y0-y0:Y1-y0,X0-x0:X1-x0]; a=s[...,3:4]*alpha
    img[Y0:Y1,X0:X1]=s[...,:3]*a+img[Y0:Y1,X0:X1]*(1-a)
GHOST_COL=np.array([0.9,0.05,0.08])
def ghost_composite(img,layer,strength=1.0):
    # 半透明虛影：底下的地板透一半上來（蓋掉 55%），花瓣原色疊上去，再加一層原色的加亮（發光感）＋外圍暗紅光暈
    a=layer[...,3:4]*strength
    tex=layer[...,:3]
    glow=cv2.GaussianBlur(layer[...,3],(0,0),10)[...,None]*strength
    out=img*(1-0.6*a)+tex*a*0.6+tex*a*0.22
    out=out+GHOST_COL*glow*0.18
    return np.clip(out,0,1)
def render(t,cx,cy,shot_ring=None,show_rings=False):
    img=BG.copy()
    # 該隱（左邊）＋血泊
    blit(img,POOL,CAIN_X-POOL.shape[1]/2,CAIN_FY-POOL.shape[0]/2)
    blit(img,CAIN,CAIN_X-CAIN_FX,CAIN_FY-CAIN_FYP)
    C=np.array([cx,cy])
    grow=seg(t,[(0,0.35),(T_BUD,1.0)])
    rest=1.0-ease((t-T_SHOOT-0.15)/(T_END-T_SHOOT-0.15)) if t>T_SHOOT+0.15 else 1.0   # 射完剩下的（內圈＋蓮蓬）淡出
    appear=ease(t/0.2)
    layer=np.zeros((HH,WW,4),np.float32)
    items=[]
    spin=0.0
    if t>T_SPIN0:
        spin=spin_angle(min(t,T_SHOOT))   # 越轉越快
    for ring in 'oim':
        flying=ring in 'om' and t>T_SHOOT
        if flying and t>T_SHOOT+T_DET+FLY_LIFE: continue
        for j in range(N[ring]):
            phi=PH[ring]+360*j/N[ring]+{'o':spin,'m':-spin,'i':0}[ring]   # 外圈順轉、中圈逆轉（作者 2026-12-21：上下兩層反向轉、一起射）
            th=seg(t,TH[ring])
            if flying: th=th+(90-th)*ease((t-T_SHOOT)/T_DET)          # 脫落：躺平
            ln=L[ring]*H*grow; tex=TEX[ring]
            bud=1.0-ease((t-T_BUD)/0.25)
            wd=ln*tex.shape[1]/tex.shape[0]*(1-0.35*bud)
            r0=R0[ring]*H*grow+(slide(t-T_SHOOT)*H if flying else 0.0)
            B,d,w=petal_quad(C,phi,th,ln,wd,r0)
            # 疊放順序：花苞時照前後（前面的蓋後面）；開了以後照層（外→中→內，內層在上面，從上往下看才對）
            # 第一版只照前後排 ⇒ 開完後外瓣蓋住中瓣，旋轉的中瓣像是在底下另外轉（作者 2026-12-21）
            rank={'o':0,'m':1,'i':2}[ring]
            opn=ease((t-T_BUD)/(T_S[0]-T_BUD))
            depth=(B+d*0.5)[1]+opn*rank*10000
            fa=rest if ring=='i' else 1.0
            if flying:
                depth+=50000                                             # 飛出去的蓋在最上面
                fa=1.0-ease((t-T_SHOOT-T_DET-(FLY_LIFE-0.25))/0.25)
            items.append((depth,tex,B,d,w,fa))
    pod_on=ease((t-0.5)/0.3)
    if pod_on>0:
        ps=0.42*H*grow; pod=cv2.resize(POD,(int(ps),int(ps*POD.shape[0]/POD.shape[1])))
        items.append((cy+0.01+pod_on*30000,'pod',pod,None,None,rest))
    items.sort(key=lambda x:x[0])
    for it in items:
        if isinstance(it[1],str):
            pod=it[2]; pl=np.zeros_like(layer); 
            h,w=pod.shape[:2]; x0,y0=int(cx-w/2),int(cy-h*0.75)
            sub=layer[y0:y0+h,x0:x0+w]; a=pod[...,3:4]*pod_on*it[5]
            sub[...,:3]=pod[...,:3]*a+sub[...,:3]*(1-a); sub[...,3:4]=a+sub[...,3:4]*(1-a)
        else:
            blit_affine(layer,it[1],it[2],it[3],it[4],it[5])
    img=ghost_composite(img,layer,appear)
    if show_rings:
        for k in range(4):
            r=stage_radius(k)*H
            cv2.ellipse(img,(int(cx),int(cy)),(int(r),int(r*K)),0,0,360,(1,1,0.3) if k==0 else (0.3,1,1),1,cv2.LINE_AA)
    return img
# 場景配置
CAIN_X=330; CAIN_FY=430
a=CAIN[...,3]; ys,xs=np.nonzero(a>0.04); CAIN_FX=(xs.min()+xs.max())/2; CAIN_FYP=ys.max()
LX,LY=880,400   # 滑鼠位置＝花心
if __name__=='__main__':
    os.makedirs('frames',exist_ok=True)
    n=int(T_END*FPS)+12
    for f in range(n):
        t=f/FPS
        im=render(t,LX,LY)
        cv2.imwrite(f'frames/{f:04d}.jpg',cv2.cvtColor((im*255).astype(np.uint8),cv2.COLOR_RGB2BGR),[cv2.IMWRITE_JPEG_QUALITY,92])
    # 關鍵幀
    ks=[0.2,T_BUD,T_S[0],T_S[1],T_S[2],1.5,T_SHOOT+0.12,T_SHOOT+0.45]
    tiles=[render(t,LX,LY,show_rings=(t<=T_S[2]+0.01)) for t in ks]
    crop=[x[LY-330:LY+170,LX-600:LX+400] for x in tiles]
    rows=[np.concatenate(crop[i:i+2],1) for i in range(0,8,2)]
    Image.fromarray((np.concatenate(rows,0)*255).astype(np.uint8)).resize((1000,1000)).save('keys.png')
    print(n)
