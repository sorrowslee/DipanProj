# ep10：英文版底圖（需要 cv2）。在本資料夾執行：python3 prep.py
import cv2, numpy as np
# 第 1 格英文旁白在下方，鞋底太靠近 → 頂端天空切掉 4%，最下面的石板地直向拉長補滿
im=cv2.imread('gpt/p1.png'); N=im.shape[0]; k=int(N*.04); y0=int(N*.91); m=int(N*.012)
band=cv2.resize(im[y0:N-m],(im.shape[1],N-m-y0+k+m),interpolation=cv2.INTER_CUBIC)
cv2.imwrite('gpt/p1_en.png',np.concatenate([im[k:y0],band]))
