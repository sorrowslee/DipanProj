# 三足金烏「古符號」版 v4（青銅器／瓦當動物紋語彙）：控制點由幾何函式產生，輸出 STROKES/SHARP（crow.py 同介面）。
import numpy as np
def spiral(c, r0, a0, turns, cw, n=None, shrink=0.55):
    n=n or max(6,int(turns*10)); pts=[]
    for i in range(n+1):
        u=i/n; a=a0-(2*np.pi*turns*u)*(1 if cw else -1); r=r0*(shrink**(turns*u*2.2))
        pts.append((c[0]+r*np.cos(a), c[1]+r*np.sin(a)))
    return pts
def arc(c,r,a0,a1,n=12): return [(c[0]+r*np.cos(a),c[1]+r*np.sin(a)) for a in np.linspace(a0,a1,n)]
def ang(c,p): return np.arctan2(p[1]-c[1],p[0]-c[0])
def curl(pts,c,turns,cw,r_scale=1.0):
    e=pts[-1]; r0=np.hypot(e[0]-c[0],e[1]-c[1])*r_scale
    return pts+spiral(c,r0,ang(c,e),turns,cw)[1:]
S=[]; SH=[]
def add(pts,sharp=False): S.append([(round(float(x),3),round(float(y),3)) for x,y in pts]); SH.append(sharp)
# 0 內環
add(arc((0,0),0.93,np.pi*0.5,np.pi*0.5-2*np.pi,40))
# 1 身體外輪廓：後腦 → 頭頂 → 額 → 厚喙 → 喉 → 胸 → 腹 → 尾根
add([(0.12,0.40),(0.22,0.51),(0.36,0.53),(0.46,0.46),(0.64,0.39),(0.47,0.33),(0.42,0.24),(0.44,0.08),(0.36,-0.07),(0.18,-0.17),(-0.04,-0.19),(-0.26,-0.13),(-0.40,-0.04)])
# 2 後頸＋背
add([(0.12,0.40),(0.06,0.27),(-0.10,0.14),(-0.40,-0.04)])
# 3 冠羽：往後飄、末端往下捲
add(curl([(0.27,0.52),(0.20,0.62),(0.08,0.68),(-0.02,0.66)],(0.02,0.59),1.0,False))
# 4 肩上雲紋漩渦（翅根）
add(spiral((0.10,0.12),0.10,np.pi*0.95,1.4,True))
# 5 翼緣：肩 → 上揚 → 翼尖往內捲
add(curl([(0.18,0.16),(0.12,0.34),(0.02,0.50),(-0.14,0.63),(-0.34,0.71),(-0.52,0.70)],(-0.47,0.61),1.1,False))
# 6～8 飛羽三片：細長葉形（根 → 外緣 → 羽尖 → 內緣回根）
def feather(root,tip,w,bend=0.04):
    rx,ry=root; tx,ty=tip; dx,dy=tx-rx,ty-ry; L=np.hypot(dx,dy); nx,ny=-dy/L,dx/L
    side=lambda u,s: (rx+dx*u+nx*(bend+s*w)*np.sin(np.pi*u**0.8), ry+dy*u+ny*(bend+s*w)*np.sin(np.pi*u**0.8))
    return [side(u,1) for u in (0,0.25,0.5,0.75,0.92)]+[(tx,ty)]+[side(u,-1) for u in (0.92,0.75,0.5,0.25,0)]
add(feather((-0.02,0.34),(-0.44,0.56),0.04))
add(feather((-0.06,0.24),(-0.54,0.40),0.04))
add(feather((-0.12,0.13),(-0.56,0.22),0.04))
# 9～11 尾羽三根：往上／往左／往下扇開的長曲線＋末端漩渦（往身體那側捲）
add(curl([(-0.40,-0.03),(-0.58,0.02),(-0.72,0.10),(-0.80,0.22)],(-0.73,0.24),1.15,True))
add(curl([(-0.40,-0.07),(-0.58,-0.14),(-0.74,-0.20),(-0.86,-0.16)],(-0.82,-0.10),1.15,True))
add(curl([(-0.38,-0.11),(-0.50,-0.26),(-0.60,-0.42),(-0.64,-0.58)],(-0.57,-0.58),1.15,False))
# 12～14 三隻腳：筆直平行、ψ 爪
for xt,yb in [(-0.10,-0.18),(0.08,-0.18),(0.26,-0.12)]:
    xb=xt-0.02
    add([(xt,yb),(xb,-0.60),(xb-0.09,-0.70),(xb,-0.60),(xb,-0.72),(xb,-0.60),(xb+0.09,-0.70)],True)
# 15 眼圈＋16 眼珠
add(arc((0.36,0.43),0.05,0,2*np.pi,10))
add(arc((0.36,0.43),0.014,0,2*np.pi,6))
STROKES=S; SHARP={i for i,s in enumerate(SH) if s}
