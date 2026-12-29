# ep05：GPT 原圖在本機的小修（需要 cv2）。第 1、2 格整張下移 4%（上面補天空），讓出姓名牌、對話框、旁白的位置
import cv2, numpy as np
for n in (1,2):
    im=cv2.imread(f'gpt/p{n}.png').astype(np.float32); N=im.shape[0]; k=int(N*.04)
    top=cv2.GaussianBlur(np.median(im[:12],axis=0)[None],(0,0),40)
    g=cv2.GaussianBlur(np.random.default_rng(n).normal(0,1,(k,N)).astype(np.float32),(0,0),1.2)*3
    out=np.concatenate([np.repeat(top,k,0)+g[...,None],im[:-k]])
    cv2.imwrite(f'gpt/p{n}_zh.png',np.clip(out,0,255).astype(np.uint8))
# 第 2、4 格英文版：整張上移 5%，地磚用鏡射補底，下方旁白才不會蓋到遊客的腳
for n in (2,4):
    a=cv2.imread(f'gpt/p{n}.png'); k=int(a.shape[0]*.05)
    cv2.imwrite(f'gpt/p{n}_en.png',np.concatenate([a[k:],a[-k-1:-1][::-1]]))
