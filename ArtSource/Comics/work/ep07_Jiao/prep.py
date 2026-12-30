# ep07：GPT 原圖在本機的小修（需要 cv2）。在本資料夾執行：python3 prep.py
import cv2, numpy as np
# 第 1 格：GPT 第一版（人物大的那張）多畫了一隻手，不能用；改用第二版（正確的兩隻手），裁掉四周讓人物變大
im=cv2.imread('gpt/p1.png'); x,y,k=160,112,978
cv2.imwrite('gpt/p1_zh.png',cv2.resize(im[y:y+k,x:x+k],(1254,1254),interpolation=cv2.INTER_LANCZOS4))
# 第 2～4 格：腫包原本偏膚色，縮圖看不清楚 → 只把腫包那一塊加紅，三格調到同一個平均色（膚色連通區，手指有黑線隔開不會染到）
RED=np.array([112,108,246],np.float32)   # 目標平均色 BGR
BUMP={2:((800,325,945,470),(870,370)),3:((445,405,560,500),(505,435)),4:((595,715,675,782),(633,746))}   # (範圍 x0,y0,x1,y1)，(種子點)
for n,((x0,y0,x1,y1),(sx,sy)) in BUMP.items():
    a=cv2.imread(f'gpt/p{n}.png').astype(np.float32); r=a[y0:y1,x0:x1]; b,gr,rd=r[...,0],r[...,1],r[...,2]
    skin=((rd>185)&(rd-b>35)&(gr<235)).astype(np.uint8)
    _,lab=cv2.connectedComponents(skin,connectivity=4); i=lab[sy-y0,sx-x0]; assert i>0, n
    m=(lab==i).astype(np.uint8); mean=r[m>0].mean(0)
    m=cv2.GaussianBlur(cv2.morphologyEx(m,cv2.MORPH_CLOSE,np.ones((5,5),np.uint8)).astype(np.float32),(0,0),1.0)[...,None]
    red=r*(RED/mean)                                          # 整塊等比例加紅，保留原本的明暗和亮面
    a[y0:y1,x0:x1]=r*(1-m)+red*m; print(n,'bump px',int(m.sum()),'mean',mean.round())
    if n==3:                                                  # 第 3 格整張下移 2.5%（上面補天空），讓旁白離頭髮遠一點
        N=a.shape[0]; k=int(N*.025); top=cv2.GaussianBlur(np.median(a[:12],axis=0)[None],(0,0),40)
        a=np.concatenate([np.repeat(top,k,0),a[:-k]])
    cv2.imwrite(f'gpt/p{n}_red.png',np.clip(a,0,255).astype(np.uint8))
# 英文版底圖：旁白在下方，人物要往上移
im=cv2.imread('gpt/p1.png'); x,y,k=160,235,978              # 第 1 格：同一張圖改裁低一點，倒影就不會被旁白蓋到
cv2.imwrite('gpt/p1_en.png',cv2.resize(im[y:y+k,x:x+k],(1254,1254),interpolation=cv2.INTER_LANCZOS4))
a=cv2.imread('gpt/p3_red.png'); N=a.shape[0]; d=int(N*.025); k=int(N*.065)
a=np.concatenate([a[d:],cv2.imread('gpt/p3.png')[-d:]])     # 第 3 格：先還原下移，再上移 6.5%；最下面 5.5% 純石板拉長補底（用鏡射會出現箭頭形接痕）
g=int(N*.055)
cv2.imwrite('gpt/p3_en.png',np.concatenate([a[k:-g],cv2.resize(a[-g:],(N,g+k),interpolation=cv2.INTER_CUBIC)]))
