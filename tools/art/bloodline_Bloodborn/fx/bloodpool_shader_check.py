# BloodlineBloodPool.shader 的 frag 逐行 numpy 移植，跟模擬 cain_fx_sim.render_ground 並排比對（2026-12-20）。
# 世界座標以角色像素為單位（px=1）、y 向上；畫面 y 向下，所以 world_y = -row。
import numpy as np
from PIL import Image
import cain_fx_sim as S
W,H=S.W,S.H
YY,XX=np.mgrid[0:H,0:W].astype(np.float32)
wx=XX+0.5; wy=-(YY+0.5)
def hash2(x,y): v=np.sin(x*127.1+y*311.7)*43758.5453; return v-np.floor(v)
def vnoise(x,y):
    ix,iy=np.floor(x),np.floor(y); fx,fy=x-ix,y-iy; ux=fx*fx*(3-2*fx); uy=fy*fy*(3-2*fy)
    a=hash2(ix,iy);b=hash2(ix+1,iy);c=hash2(ix,iy+1);d=hash2(ix+1,iy+1)
    return (a+(b-a)*ux)+((c+(d-c)*ux)-(a+(b-a)*ux))*uy
DARK=S.BLOOD_DARK; BL=S.BLOOD; SH=S.SHINE
def shader(cx,cy,t,grow,stamps,bubbles):
    rx=S.RX*grow; ry=rx*S.SQ; trx=S.RX*0.55; tryy=trx*S.SQ
    Cx,Cy=cx,-cy
    tn=0.20*(vnoise(wx/9+3.7,wy/9+3.7)-0.5)
    trail=np.zeros_like(wx)
    for sx,sy,age in stamps:
        r=np.sqrt(((wx-sx)/trx)**2+((wy+sy)/tryy)**2)
        trail=np.maximum(trail,np.clip((1+tn-r)*8,0,1)*np.exp(-age/1.6)*0.55)
    dx=(wx-Cx)/rx; dy=-((wy-Cy)/ry)
    r=np.sqrt(dx*dx+dy*dy); ang=np.arctan2(dy,dx)
    wob=0.10*(vnoise(np.cos(ang)*2.2+3+t*0.35,np.sin(ang)*2.2+5)-0.5)*2+0.05*np.sin(ang*5+t*1.3)
    a=np.clip((1+wob-r)*8,0,1)
    A=np.maximum(a*0.9,trail)
    shade=np.clip(1-r*0.55,0,1)[...,None]
    col=DARK+(BL-DARK)*shade
    rw=r+0.08*(vnoise(wx*0.08+t*0.4,-wy*0.14)-0.5)
    ph=(t/2.6)%1
    ring=np.exp(-((rw-ph)/0.035)**2)*(1-ph)*a*(r<=0.95)
    spec=np.exp(-(((dx+0.28)/0.22)**2+((dy+0.35)/0.22)**2)*2)*a
    rim=np.clip(a-np.clip((1-r)*14-6,0,1),0,1)*(a>=0.2)
    col=col+SH*(ring*0.16+spec*0.30+rim*0.10)[...,None]
    for bx,by,br,bt in bubbles:
        qx=wx-bx; qy=wy+by; rr=np.sqrt(qx*qx+(qy/0.7)**2)
        col=col+SH*(np.clip(1-np.abs(rr-br*bt),0,1)*(1-bt)*0.5)[...,None]
    C=np.where((a>=trail)[...,None],col,BL*0.85)
    return C,A
rows=[]
for (t,grow,stamps,bub) in [(0.6,1.0,[],[]),(1.4,1.3,[],[(170,172,3,0.4),(130,165,3.5,0.7)]),(2.0,1.0,[(60,168,1.2),(90,168,0.8),(120,168,0.3)],[])]:
    a=S.FLOOR.copy(); S.render_ground(a,150,168,t,grow,stamps,[(x,y,r,b) for x,y,r,b in bub])
    b=S.FLOOR.copy(); C,A=shader(150,168,t,grow,stamps,bub); b[:]=C*A[...,None]+b*(1-A[...,None])
    rows.append(np.concatenate([a,b],1))
img=np.concatenate(rows,0)
Image.fromarray((np.clip(img,0,1)*255).astype(np.uint8)).resize((W*4,H*6),Image.NEAREST).save('../../../../TempImage/remake_Cain/fx/bloodpool_shader_check.png')
print('ok')
