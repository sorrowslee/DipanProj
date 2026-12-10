import numpy as np, cv2
from PIL import Image, ImageFilter
from lust_art import noise
S=500
b=np.array(Image.open('weapon_lustheart.png')).astype(np.float32)/255
def tint(t,sz):
    rgb=b[...,:3]*np.array(t,np.float32); im=np.dstack([rgb,b[...,3]])
    return Image.fromarray((im*255).astype(np.uint8),'RGBA').resize((sz,sz),Image.LANCZOS)
# 煙霧底
y,x=np.mgrid[0:S,0:S].astype(np.float32)/S
r=np.hypot(x-0.5,y-0.56)*2
fbm=sum(noise(S,s,i+3)*w for i,(s,w) in enumerate([(80,.5),(30,.3),(10,.2)]))
smoke=np.clip((0.95+(fbm-0.5)*0.5-r)/0.25,0,1)*0.85
col=np.dstack([0.78+0.2*fbm,0.30+0.25*fbm,0.62+0.2*fbm])
bg=Image.fromarray((np.dstack([np.clip(col,0,1),smoke])*255).astype(np.uint8),'RGBA').filter(ImageFilter.GaussianBlur(3))
W=Image.new('RGBA',(S,S),(0,0,0,0)); W.alpha_composite(bg)
W.alpha_composite(tint((1,.55,.81),250),(40,90))
W.alpha_composite(tint((.61,.36,.94),250),(210,90))
W.alpha_composite(tint((.82,.13,.24),300),(100,170))
W.save('icon_lusthell.png')
prev=Image.new('RGBA',(S,S),(40,36,34,255)); prev.alpha_composite(W); prev.save('icon_prev.png')
