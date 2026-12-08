# 用法（repo 根目錄）：python3 tools/art/art_remake/tools/hcenter.py <SpriteFolder>...（例 Yomiborn/Izanami）；見 readme/PROBLEMS.md G31
# 各動作身體水平位置（換算成 idle 像素、相對畫布中心、+＝面向那邊）：頭（可見框上 20%）與腳底帶（下 10%）的 x 中心
import sys,glob,numpy as np
from PIL import Image
SEQ='DipanProj_Main/Assets/GameAssets/Main/Characters/SequenceImage/'
def meas(f):
    a=np.asarray(Image.open(f).convert('RGBA'))[...,3]>10; ys,xs=np.nonzero(a); H,W=a.shape
    t,b=ys.min(),ys.max(); h=b-t+1
    head=a[t:t+max(2,int(h*0.2))]; hy,hx=np.nonzero(head)
    foot=a[b-max(2,int(h*0.1)):b+1]; fy,fx=np.nonzero(foot)
    return hx.mean()-W/2, fx.mean()-W/2, h, a.sum()
def scale(fs):
    m=[meas(f) for f in fs]; return np.sqrt(np.median([x[2] for x in m])*np.median([np.sqrt(x[3]) for x in m]))
for sf in sys.argv[1:]:
    d={s:sorted(glob.glob(SEQ+sf+'/'+s+'/*.png')) for s in ['idle','walk','attack','dead']}
    si=scale(d['idle']); print(sf)
    for s in ['idle','walk','attack','dead']:
        k=1 if s in('idle','dead') else si/scale(d[s])
        ms=[meas(f) for f in d[s]]
        hx=np.array([m[0] for m in ms])*k; fx=np.array([m[1] for m in ms])*k
        print(f"  {s:6s} 倍率{k:.3f} 頭x 首{hx[0]:+.1f} 末{hx[-1]:+.1f} 中位{np.median(hx):+.1f} | 腳x 首{fx[0]:+.1f} 末{fx[-1]:+.1f} 中位{np.median(fx):+.1f}")
