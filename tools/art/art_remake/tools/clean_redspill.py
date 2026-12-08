# 用法: python3 tools/clean_redspill.py <cut.png>  就地：洋紅底滲進黑髮／黑皮膚變成的暗紅、紫紅細條 → 去飽和成同明度的暗灰
# 判斷：r 明顯高於 g，且 b 不低於 g（洋紅系）；鏽色是 g 明顯高於 b，不會被動到
import sys
from PIL import Image
import numpy as np
p=sys.argv[1]; a=np.array(Image.open(p).convert("RGBA")).astype(int)
r,g,b,al=a[...,0],a[...,1],a[...,2],a[...,3]
m=(al>0)&(r-g>25)&(b-g>-6)
lum=(0.3*r+0.59*g+0.11*b)*0.85
for c in range(3): a[...,c]=np.where(m,lum,a[...,c])
Image.fromarray(a.clip(0,255).astype(np.uint8)).save(p); print("red spill",int(m.sum()))
