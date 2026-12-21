# 血泊顏色挑選（2026-12-20 實機第二版：作者嫌第一版像污水）。用遊戲截圖的地板、模擬 Linear 色彩空間的混色（遊戲就是這樣混的），
# 並排比『現況（模擬遊戲裡的樣子）／A／B／C』；AI 選 A 當 shader 預設值（血痕用 (0.55,0,0.03)、濃度 0.75）。
import numpy as np
from PIL import Image
im=np.asarray(Image.open('../../../../TempImage/remake_Cain/fx/ingame_pool_v1.png').convert('RGB')).astype(np.float32)/255
bg=im[380:600,1000:1420].copy()     # 空地板（跟遊戲同一張）
cur=im[380:600,620:1040].copy()     # 現況截圖
H,W=bg.shape[:2]; PX=1.65
YY,XX=np.mgrid[0:H,0:W].astype(np.float32)
wx=(XX+0.5)/PX; wy=-(YY+0.5)/PX
wx=np.floor(wx)+0.5; wy=np.floor(wy)+0.5
def hash2(x,y): v=np.sin(x*127.1+y*311.7)*43758.5453; return v-np.floor(v)
def vnoise(x,y):
    ix,iy=np.floor(x),np.floor(y); fx,fy=x-ix,y-iy; ux=fx*fx*(3-2*fx); uy=fy*fy*(3-2*fy)
    a=hash2(ix,iy);b=hash2(ix+1,iy);c=hash2(ix,iy+1);d=hash2(ix+1,iy+1)
    return (a+(b-a)*ux)+((c+(d-c)*ux)-(a+(b-a)*ux))*uy
lin=lambda c: np.power(np.clip(c,0,1),2.2); srgb=lambda c: np.power(np.clip(c,0,1),1/2.2)
def pool(P,t=0.7):
    RX=0.56*130; rx=RX; ry=rx*0.4
    Cx,Cy=W/2/PX, -(H*0.55)/PX
    dx=(wx-Cx)/rx; dy=-((wy-Cy)/ry); r=np.sqrt(dx*dx+dy*dy); ang=np.arctan2(dy,dx)
    wob=0.10*(vnoise(np.cos(ang)*2.2+3+t*0.35,np.sin(ang)*2.2+5)-0.5)*2+0.05*np.sin(ang*5+t*1.3)
    a=np.clip((1+wob-r)*8,0,1)
    A=a*P['alpha']
    shade=np.clip(1-r*0.55,0,1)[...,None]
    col=lin(P['dark'])+(lin(P['blood'])-lin(P['dark']))*shade
    rw=r+0.08*(vnoise(wx*0.08+t*0.4,-wy*0.14)-0.5); ph=(t/2.6)%1
    ring=np.exp(-((rw-ph)/0.035)**2)*(1-ph)*a*(r<=0.95)
    spec=np.exp(-(((dx+0.28)/0.22)**2+((dy+0.35)/0.22)**2)*2)*a
    e=(1+wob)-r   # 離邊緣多遠（>0 在裡面）
    rim=np.exp(-((e-0.05)/0.025)**2)*(a>0)
    edge=np.exp(-((e-0.12)/0.08)**2)*(e>0.05)   # 邊緣內側一圈較深（血較厚）
    col=col*(1-P['edgedark']*edge[...,None])
    col=col+lin(P['shine'])*(ring*P['ring']+spec*P['spec']+rim*P['rim'])[...,None]
    out=col*A[...,None]+lin(bg)*(1-A[...,None])     # Linear 空間混色（跟遊戲一樣）
    return srgb(out)
V={
 'now':dict(dark=(0.09,0,0.01),blood=(0.36,0,0.03),shine=(0.95,.45,.45),alpha=0.9,ring=.16,spec=.30,rim=.10,edgedark=0),
 'A':dict(dark=(0.35,0,0.02),blood=(0.62,0.01,0.04),shine=(1,.9,.9),alpha=1.0,ring=.12,spec=.45,rim=.35,edgedark=0.5),
 'B':dict(dark=(0.45,0,0.03),blood=(0.75,0.03,0.05),shine=(1,.9,.9),alpha=1.0,ring=.12,spec=.5,rim=.4,edgedark=0.55),
 'C':dict(dark=(0.30,0,0.02),blood=(0.55,0.0,0.03),shine=(1,.9,.9),alpha=1.0,ring=.15,spec=.55,rim=.4,edgedark=0.45),
}
tiles=[cur]+[pool(p) for p in V.values()]
img=np.concatenate([np.concatenate(tiles[:3],1),np.concatenate(tiles[3:]+[bg],1)],0)
Image.fromarray((img*255).astype(np.uint8)).save('../../../../TempImage/remake_Cain/fx/bloodpool_color_variants.png'); print(list(V))
# 血痕：半透明一塊（不同顏色／濃度）
P=V['A']
def patch(col,al):
    r=np.sqrt(((wx-W/2/PX)/40)**2+((wy+H*0.55/PX)/16)**2)
    a=np.clip((1-r)*8,0,1)*al
    return srgb(lin(np.array(col))*a[...,None]+lin(bg)*(1-a[...,None]))
T=[patch((0.62*0.85,0.0085,0.034),0.55),patch((0.45,0,0.03),0.7),patch((0.55,0.0,0.03),0.8),patch((0.62,0.01,0.04),0.45)]
Image.fromarray((np.concatenate(T,1)*255).astype(np.uint8)).save('../../../../TempImage/remake_Cain/fx/bloodpool_trail_variants.png')
