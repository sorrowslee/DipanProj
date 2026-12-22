# 用法: python3 tools/cutout_green.py <in> <out>   純綠 #00FF00 底去背＋去綠溢色＋清碎塊（角色本身不含綠色時用）
import sys, numpy as np, cv2
from PIL import Image
im=np.asarray(Image.open(sys.argv[1]).convert('RGB')).astype(np.float32)
r,g,b=im[...,0],im[...,1],im[...,2]
m=np.maximum(r,b); gr=g-m                      # 綠度
a=np.clip((90-gr)/(90-30),0,1)                 # 綠度>90 全透明、<30 全不透明
a[(g<120)&(gr<60)]=np.maximum(a[(g<120)&(gr<60)],1)  # 暗色不會是背景
g2=np.where(gr>0,np.minimum(g,m+4),g)           # 去綠溢色
g2=np.where(gr>6,np.minimum(g2,(r+b)/2),g2)     # 偏綠的邊緣（牙縫、毛邊）壓回灰暗
a=a*(1-np.clip((gr-25)/40,0,1))                 # 綠度高的混色像素再減透明度
out=np.dstack([r,g2,b,a*255]).clip(0,255).astype(np.uint8)
# 只留最大連通塊及面積>0.2% 的塊
mask=(out[...,3]>40).astype(np.uint8)
n,lab,st,_=cv2.connectedComponentsWithStats(mask,8)
if n>1:
    big=st[1:,cv2.CC_STAT_AREA].max(); keep=np.zeros(n,bool)
    for i in range(1,n): keep[i]=st[i,cv2.CC_STAT_AREA]>=max(big*0.002,30)
    out[...,3][~keep[lab]&(mask>0)]=0
    out[...,3][(lab==0)&(out[...,3]<=40)]=out[...,3][(lab==0)&(out[...,3]<=40)]
Image.fromarray(out).save(sys.argv[2])
print(sys.argv[2], Image.fromarray(out).getchannel('A').getbbox())
