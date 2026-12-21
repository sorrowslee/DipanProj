# 血泊第三版（半透明吸光）挑選與驗證（2026-12-20 晚，作者：第二版像紅油漆、不像鮮血）。地板＝遊戲截圖，照 Linear 混色。
# 拼圖：左上 現況／右上 A（作者選這個，shader 預設值）／左下 B 更深／右下 血痕。算式跟 Resources/Shaders/BloodlineBloodPool.shader 一致（改要兩邊一起改）。
import numpy as np
from PIL import Image
im=np.asarray(Image.open('../../../../TempImage/remake_Cain/fx/ingame_pool_v2.png').convert('RGB')).astype(np.float32)/255
bg=im[380:600,1040:1460].copy(); cur=im[380:600,630:1050].copy()
H,W=bg.shape[:2]; PX=1.65
YY,XX=np.mgrid[0:H,0:W].astype(np.float32)
wx=np.floor((XX+0.5)/PX)+0.5; wy=np.floor(-(YY+0.5)/PX)+0.5
def hash2(x,y): v=np.sin(x*127.1+y*311.7)*43758.5453; return v-np.floor(v)
def vnoise(x,y):
    ix,iy=np.floor(x),np.floor(y); fx,fy=x-ix,y-iy; ux=fx*fx*(3-2*fx); uy=fy*fy*(3-2*fy)
    a=hash2(ix,iy);b=hash2(ix+1,iy);c=hash2(ix,iy+1);d=hash2(ix+1,iy+1)
    return (a+(b-a)*ux)+((c+(d-c)*ux)-(a+(b-a)*ux))*uy
lin=lambda c: np.power(np.clip(c,0,1),2.2); srgb=lambda c: np.power(np.clip(c,0,1),1/2.2)
def realpool(P,t=0.7):
    rx=0.56*130*P.get('size',1); ry=rx*0.4
    Cx,Cy=W/2/PX,-(H*0.55)/PX
    dx=(wx-Cx)/rx; dy=-((wy-Cy)/ry); r=np.sqrt(dx*dx+dy*dy); ang=np.arctan2(dy,dx)
    # 邊緣：多一層高頻、讓輪廓有分瓣
    wob=0.13*(vnoise(np.cos(ang)*2.2+3+t*0.2,np.sin(ang)*2.2+5)-0.5)*2+0.06*(vnoise(np.cos(ang)*6+9,np.sin(ang)*6+1)-0.5)*2+0.03*np.sin(ang*5+t*0.8)
    e=(1+wob)-r                    # 離邊緣（以半徑為 1）
    inside=np.clip(e*40,0,1)      # 邊緣硬（液體表面張力）
    # 濺點：輪廓外的小血滴（固定在血泊座標上）
    gx,gy=dx*5,dy*2.2
    cell=np.floor(gx),np.floor(gy); h=hash2(cell[0]+11,cell[1]+7)
    fx,fy=gx-cell[0]-0.5,gy-cell[1]-0.5
    drop=((h>=1-0.28)*(np.sqrt(fx*fx+fy*fy)<=0.12+0.14*hash2(cell[0],cell[1]))*(e<=-0.04)*(e>=-0.32)).astype(np.float32)
    thick=np.clip(e,0,None)
    h_=np.clip(thick/0.35,0,1)**0.7*P['depth']*inside + drop*0.25   # 厚度：邊緣薄、往內變厚
    h_=h_*(0.85+0.3*vnoise(wx/10,wy/10))
    sigma=np.array(P['sigma'])                                    # 吸收（紅少吸、綠藍多吸）
    T=np.exp(-sigma*h_[...,None])
    film=np.maximum(inside,drop)[...,None]
    out=lin(bg)*(1-film+film*T)                                   # 乘法：地板透過血、薄處看得到石紋
    # 表面：極少量自身色（散射），讓厚處不是死黑
    out=out+film*lin(np.array(P['scatter']))*np.clip(h_,0,1)[...,None]*0.5
    # 反光：銳利、左上一條 ＋ 遠側（上緣）內側一條亮線
    sx=(dx+0.30)/0.13; sy=(dy+0.40)/0.05
    spec=np.clip((np.exp(-(sx*sx+sy*sy))-0.45)*4,0,1)*inside
    s2x=(dx+0.05)/0.05; s2y=(dy+0.45)/0.03
    spec=spec+0.7*np.clip((np.exp(-(s2x*s2x+s2y*s2y))-0.45)*4,0,1)*inside
    toprim=np.exp(-((e-0.04)/0.018)**2)*np.clip(-dy*1.2,0,1)*inside
    dspec=np.clip(np.exp(-(((dx+0.28)/0.35)**2+((dy+0.3)/0.25)**2))-0.2,0,1)*inside
    out=out+lin(np.array([1,0.95,0.95]))*(spec*P['spec']+toprim*0.6+dspec*0.025)[...,None]+drop[...,None]*0
    return srgb(out)
# trail
def trail(P):
    rx=40;ry=16;Cx,Cy=W/2/PX,-(H*0.55)/PX
    d=np.sqrt(((wx-Cx)/rx)**2+((wy-Cy)/ry)**2)+0.25*(vnoise(wx/6,wy/6)-0.5)
    inside=np.clip((1-d)*30,0,1); h_=0.25*inside*(0.7+0.6*vnoise(wx/5+3,wy/5))
    T=np.exp(-np.array(P['sigma'])*h_[...,None]); return srgb(lin(bg)*T)
V={'A':dict(depth=1.0,sigma=(1.2,6.0,6.0),scatter=(0.25,0.0,0.01),spec=0.9),
   'B':dict(depth=1.3,sigma=(1.6,7.0,6.5),scatter=(0.2,0.0,0.01),spec=0.9),
   'C':dict(depth=0.9,sigma=(0.8,5.0,5.0),scatter=(0.35,0.0,0.02),spec=0.8)}
tiles=[cur,realpool(V['A']),realpool(V['B']),trail(V['A'])]
img=np.concatenate([np.concatenate(tiles[:2],1),np.concatenate(tiles[2:],1)],0)
Image.fromarray((img*255).astype(np.uint8)).resize((W*4,H*4)).save('../../../../TempImage/remake_Cain/fx/bloodpool_real_check.png')
