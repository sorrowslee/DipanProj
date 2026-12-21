# 該隱走路血痕圖集（2026-12-20 晚）：GPT 一張圖橫排 4 塊血跡 → 切開、各自等比縮進 160×64 的格子（俯視比例 2.5）、橫排成 640×64。
# 用法：python3 prep_bloodstain_atlas.py <src.png> <dst.png>
import sys, numpy as np
from PIL import Image
from scipy import ndimage
src,dst=sys.argv[1],sys.argv[2]
CW,CH,PAD=160,64,0.06
im=Image.open(src).convert('RGBA'); a=np.asarray(im)[...,3]
lab,n=ndimage.label(a>20)
sizes=ndimage.sum(np.ones_like(a),lab,range(1,n+1)); objs=ndimage.find_objects(lab)
big=sorted([objs[i] for i in range(n) if sizes[i]>2000],key=lambda s:s[1].start)[:4]
atlas=Image.new('RGBA',(CW*len(big),CH),(0,0,0,0))
for k,(sy,sx) in enumerate(big):
    piece=im.crop((sx.start,sy.start,sx.stop,sy.stop))
    s=min(CW*(1-2*PAD)/piece.width,CH*(1-2*PAD)/piece.height)
    p=piece.resize((max(1,round(piece.width*s)),max(1,round(piece.height*s))),Image.LANCZOS)   # Pillow 內部 premultiplied，不留黑邊
    atlas.alpha_composite(p,(k*CW+(CW-p.width)//2,(CH-p.height)//2))
atlas.save(dst); print(dst,atlas.size,len(big))
