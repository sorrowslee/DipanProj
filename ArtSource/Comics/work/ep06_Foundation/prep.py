# ep06：GPT 原圖在本機的小修（需要 cv2）。第 3、4 格整張下移 4%（上面補天空），讓出旁白、內心話的位置
import cv2, numpy as np
for n in (3,4):
    im=cv2.imread(f'gpt/p{n}.png').astype(np.float32); N=im.shape[0]; k=int(N*.04)
    top=cv2.GaussianBlur(np.median(im[:12],axis=0)[None],(0,0),40)
    g=cv2.GaussianBlur(np.random.default_rng(n).normal(0,1,(k,N)).astype(np.float32),(0,0),1.2)*3
    out=np.concatenate([np.repeat(top,k,0)+g[...,None],im[:-k]])
    cv2.imwrite(f'gpt/p{n}_zh.png',np.clip(out,0,255).astype(np.uint8))
# 英文版底圖：旁白在下方，腳要離底部遠一點
def ground(a,k,seed):                                              # 用最下面幾列的顏色補長地面
    f=cv2.GaussianBlur(np.median(a[-10:],axis=0)[None],(0,0),40)
    g=cv2.GaussianBlur(np.random.default_rng(seed).normal(0,1,(k,a.shape[1])).astype(np.float32),(0,0),1.2)*3
    return np.concatenate([a,np.repeat(f,k,0)+g[...,None]])
def save(n,a): cv2.imwrite(f'gpt/p{n}_en.png',np.clip(a,0,255).astype(np.uint8))
# 第 1 格：左邊鏡射補天空、下面補草地＝鏡頭後退 14%
a=cv2.imread('gpt/p1.png').astype(np.float32); k=int(N*.14)
save(1,ground(np.concatenate([a[:,1:k+1][:,::-1],a],1),k,11))
# 第 3 格：上方天空裁掉 10%，下面補地面
a=cv2.imread('gpt/p3.png').astype(np.float32); k=int(N*.10); save(3,ground(a[k:],k,13))
# 第 4 格：上移 4%，雲用鏡射補底
a=cv2.imread('gpt/p4.png').astype(np.float32); k=int(N*.04); save(4,np.concatenate([a[k:],a[-k-1:-1][::-1]]))
