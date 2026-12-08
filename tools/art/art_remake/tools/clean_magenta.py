# 用法: python3 tools/clean_magenta.py <cut.png> [--strong-only]  就地清除去背後殘留的洋紅／紫溢色（強洋紅→透明，弱→去飽和成暗灰）
import sys
from PIL import Image
import numpy as np
p=sys.argv[1]; a=np.array(Image.open(p).convert("RGBA")).astype(int)
r,g,b,al=a[...,0],a[...,1],a[...,2],a[...,3]
strong=(al>0)&(r>150)&(b>150)&(g<120)
mild=(al>0)&~strong&(r-g>10)&(b-g>8)
if len(sys.argv)>2 and sys.argv[2]=='--strong-only': mild[:]=False  # 角色本身帶紫（一階鬼婆手臂）時只清強洋紅
a[strong,3]=0
lum=(0.3*r+0.59*g+0.11*b)
for c in range(3): a[...,c]=np.where(mild,np.minimum(lum,g+6),a[...,c])
Image.fromarray(a.clip(0,255).astype(np.uint8)).save(p)
print("magenta strong",int(strong.sum()),"mild",int(mild.sum()))
