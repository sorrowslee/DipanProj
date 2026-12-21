# 血花落蓮花零件圖集（2026-12-21）：GPT 畫的三種花瓣＋蓮蓬（TempImage/remake_Cain/lotus/parts/）拼成一張 1024×512。
# 版面要跟 DipanVfx/Runtime/BloodLotus/BloodLotusFx.cs 的 Rects 一致（左上原點、像素）：
#   外瓣 (0,0,374,360)  中瓣 (384,0,204,360)  內瓣 (598,0,148,360)  蓮蓬 (752,0,270,195)
# 花瓣都是「正面直立、根部在下緣中點」。
import os
from PIL import Image
P=os.path.expanduser('~/mnt/DipanProj/TempImage/remake_Cain/lotus/parts/')
OUT=os.path.expanduser('~/mnt/DipanProj/DipanProj_Main/Assets/Resources/VfxEffects/BloodLotus/lotus_atlas.png')
os.makedirs(os.path.dirname(OUT),exist_ok=True)
A=Image.new('RGBA',(1024,512),(0,0,0,0))
def put(name,x,y,w,h):
    im=Image.open(P+name).convert('RGBA')
    if im.size!=(w,h): im=im.resize((w,h),Image.LANCZOS)
    A.alpha_composite(im,(x,y)); print(name,im.size,'->',(x,y,w,h))
put('petal_outer.png',0,0,374,360)
put('petal_mid.png',384,0,204,360)
put('petal_inner.png',598,0,148,360)
put('pod.png',752,0,270,195)
A.save(OUT); print(OUT)
