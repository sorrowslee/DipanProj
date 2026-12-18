# 用法：python3 pillar_port.py（在當前資料夾輸出 pillar_port.png）。改 DipanLavaPillar.shader 的算式要連這支一起改。
# DipanLavaPillar.shader frag 逐行翻 numpy（像素格單位 px=1），Linear 下疊灰地面，輸出 sRGB
import numpy as np
from PIL import Image
def frac(x): return x-np.floor(x)
def hsh(ix,iy,s): return frac(np.sin(ix*127.1+iy*311.7+s*74.7)*43758.5453)
def noise(x,y,s):
    ix,iy=np.floor(x),np.floor(y); fx,fy=x-ix,y-iy; ux,uy=fx*fx*(3-2*fx),fy*fy*(3-2*fy)
    a,b,c,d=hsh(ix,iy,s),hsh(ix+1,iy,s),hsh(ix,iy+1,s),hsh(ix+1,iy+1,s)
    return (a*(1-ux)+b*ux)*(1-uy)+(c*(1-ux)+d*ux)*uy
def fbm(x,y,s): return 0.55*noise(x,y,s)+0.3*noise(x*2.1,y*2.1,s+3)+0.15*noise(x*4.3,y*4.3,s+7)
X=np.array([0,0.12,0.28,0.48,0.68,0.86,1.0]); C=np.array([[28,18,16],[70,22,14],[150,34,12],[225,80,18],[255,150,36],[255,215,110],[255,245,200]])/255
def ramp(h):
    h=np.clip(h,0,1); return np.stack([np.interp(h,X,C[:,k]) for k in range(3)],-1)
def s2l(c): return np.where(c<=0.04045,c/12.92,((c+0.055)/1.055)**2.4)
def l2s(c): c=np.clip(c,0,None); return np.where(c<=0.0031308,c*12.92,1.055*c**(1/2.4)-0.055)
def ss(a,b,x): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
W,H=460,460; base=(230,40)   # 柱底（世界 y 朝上）
ys,xs=np.mgrid[0:H,0:W]; wx=xs+0.5; wy=(H-1-ys)+0.5
hc,w,ws,temp,sd,t=352.0,91.0,91/17,0.95,37.0,0.6
dx=wx-base[0]; up=wy-base[1]; sy=-up
v=up/hc; vc=np.clip(v,0,1)
bulge=(fbm(vc*2.6-t*3.2,sd*0.1+0*vc,sd)-0.5)*2
jit=(noise(sy*0.22/ws+t*14,sd+0*sy,sd+1)-0.5)*2
fe=(fbm(sy*0.09+t*5,sd+2+0*sy,sd+3)-0.5)*2
fl=np.clip(1-v*5,0,1)
hw=np.maximum(w*(1-0.38*vc)*(1+0.9*fl*fl)*(1+0.28*bulge+0.07*jit)+3.5*fe,1)
uu=np.minimum(np.abs(dx)/hw,1.5)
vtop=1-0.22*uu*uu+0.11*(noise(dx*0.33/ws+sd,t*11+0*dx,6)-0.5)*2
bottomN=4+6*noise(dx*0.15+sd,sd+4+0*dx,9)
inside=(np.abs(dx)<hw)&(up>=-bottomN)&(v<=vtop)
u=np.minimum(np.abs(dx)/hw,1.3)
flow=fbm(dx*0.10/ws,(sy+t*300*ws)*0.045/ws,sd); streak=fbm(dx*0.22/ws,(sy+t*300*ws)*0.018/ws,sd+5)
heat=0.08+(1-u*u)*0.58+(flow-0.5)*0.85+(streak-0.5)*0.8
heat+= (fbm(dx*0.11,(sy+t*320)*0.05,sd+11)-0.5)*0.42+(fbm(dx*0.32,(sy+t*320)*0.028,sd+13)-0.5)*0.25
heat=heat*temp-0.45*ss(0.72,1.05,u)
col=s2l(ramp(heat))
dOut=np.where((up>=-bottomN)&(v<=vtop),np.abs(dx)-hw,np.where(v>vtop,(up-hc*vtop)+np.maximum(np.abs(dx)-hw,0),9999))
g=np.exp(-(dOut/(w*0.3))**2)*0.25*temp
ground=s2l(np.full((H,W,3),[0.27,0.25,0.23]))
glowc=s2l(np.array([1,0.43,0.12]))
img=np.where(inside[...,None],col,ground+glowc*g[...,None])
Image.fromarray((l2s(img)*255).clip(0,255).astype(np.uint8)).save('pillar_port.png'); print('ok')
