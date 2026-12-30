# ep08：GPT 原圖在本機的小修（需要 cv2）。在本資料夾執行：python3 prep.py
import cv2, numpy as np
S=4
def up(im): return cv2.resize(im,None,fx=S,fy=S,interpolation=cv2.INTER_CUBIC)
def paste(im,big,boxes):                                         # 只把改過的範圍貼回原圖
    out=cv2.resize(big,(im.shape[1],im.shape[0]),interpolation=cv2.INTER_AREA); r=im.copy()
    for x0,y0,x1,y1 in boxes: r[y0:y1,x0:x1]=out[y0:y1,x0:x1]
    return r
# 第 3 格：地上的繃帶捲中間有圓筒，看起來像衛生紙 → 頂面補成米白，改畫螺旋線（實心捲）
im=cv2.imread('gpt/p3.png'); big=up(im); R=((219,1081,45,9),(380,1152,35,7))      # 頂面橢圓：中心、半徑
for cx,cy,rx,ry in R:
    cv2.ellipse(big,(cx*S,cy*S),(rx*S,ry*S),0,0,360,(212,230,250),-1,cv2.LINE_AA)
    t=np.linspace(0,3*2*np.pi,240); r=.05+.80*t/t.max()
    pts=np.stack([cx+rx*r*np.cos(t),cy+ry*r*np.sin(t)],1)*S
    cv2.polylines(big,[pts.round().astype(np.int32)],False,(120,150,185),5,cv2.LINE_AA)
cv2.imwrite('gpt/p3_fix.png',paste(im,big,[(cx-rx-2,cy-ry-2,cx+rx+2,cy+ry+2) for cx,cy,rx,ry in R]))
# 第 4 格：搖尾巴的動作線太小 → 蝴蝶結左邊補兩條、右邊補一條弧線
im=cv2.imread('gpt/p4.png'); big=up(im); cx,cy=1127,817
for rad,a0,a1 in ((108,196,238),(130,200,234),(100,304,332)):
    a=np.radians(np.linspace(a0,a1,40)); pts=np.stack([cx+rad*np.cos(a),cy+rad*np.sin(a)],1)*S
    p=[pts.round().astype(np.int32)]
    cv2.polylines(big,p,False,(48,28,24),9*S//2*2,cv2.LINE_AA); cv2.polylines(big,p,False,(235,245,250),5*S,cv2.LINE_AA)
cv2.imwrite('gpt/p4_fix.png',paste(im,big,[(980,670,1254,830)]))
# 英文版底圖（第 1 格）：旁白在下方，人物上移 9%；底下用右下角的乾淨石板左右鏡射鋪滿，上緣羽化接合
im=cv2.imread('gpt/p1.png'); N=im.shape[0]; k=int(N*.09); m=int(N*.012)
im=im[:N-m]; H=im.shape[0]; h=k+m; x0=int(N*.865); src=im[H-h:,x0:]; w=N-x0
band=np.zeros((h,N,3),np.float32); x=x0; f=False
while x>-w:
    t=src[:,::-1] if f else src; a=max(x,0); band[:,a:x+w]=t[:,a-x:]; x-=w; f=not f
a=np.linspace(0,1,34)[:,None,None]; edge=np.repeat(im[-6:].mean(0)[None],34,0); band[:34]=edge*(1-a)+band[:34]*a
cv2.imwrite('gpt/p1_en.png',np.concatenate([im[k:].astype(np.float32),band]).clip(0,255).astype(np.uint8))
