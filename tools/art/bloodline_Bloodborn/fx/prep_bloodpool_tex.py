# 該隱血泊貼圖前處理（2026-12-20 晚，第四版：改用 GPT 畫的血泊，作者選第 2 張）。
# 裁可見框 → 壓成遊戲的俯視比例（寬:高 2.5）→ 縮圖（Pillow 內部 premultiplied，不留黑邊）→ 四周留透明邊給蠕動用。
# 用法：python3 prep_bloodpool_tex.py <src.png> <dst.png> <寬> [高]
import sys, numpy as np
from PIL import Image
src,dst,w=sys.argv[1],sys.argv[2],int(sys.argv[3])
h=int(sys.argv[4]) if len(sys.argv)>4 else round(w/2.5)
im=np.asarray(Image.open(src).convert('RGBA')).astype(np.float32)/255
a=im[...,3]; ys,xs=np.nonzero(a>0.04)
im=im[ys.min():ys.max()+1,xs.min():xs.max()+1]
pad=0.06   # 四周留 6% 透明
iw,ih=round(w*(1-2*pad)),round(h*(1-2*pad))
# Pillow 縮 RGBA 時內部會先轉 premultiplied 再縮、再除回去 ⇒ 直接縮就不會有黑邊
r=np.asarray(Image.fromarray((im*255+0.5).astype(np.uint8),'RGBA').resize((iw,ih),Image.LANCZOS)).astype(np.float32)/255
rgb,al=r[...,:3],r[...,3:4]
out=np.zeros((h,w,4),np.float32); oy,ox=(h-ih)//2,(w-iw)//2
out[oy:oy+ih,ox:ox+iw]=np.dstack([np.clip(rgb,0,1),al])
Image.fromarray((out*255+0.5).astype(np.uint8),'RGBA').save(dst)
print(dst,out.shape)
