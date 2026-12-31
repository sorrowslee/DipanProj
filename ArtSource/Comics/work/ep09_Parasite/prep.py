# ep09：英文版底圖（需要 cv2）。在本資料夾執行：python3 prep.py
import cv2, numpy as np
# 第 2 格英文旁白在下方，盤子太靠底 → 頂端切掉 6%，桌子正面（橫向木紋）直向拉長補滿
im=cv2.imread('gpt/p2.png'); N=im.shape[0]; k=int(N*.06); y0=int(N*.925); m=int(N*.012)
band=cv2.resize(im[y0:N-m],(im.shape[1],N-m-y0+k+m),interpolation=cv2.INTER_CUBIC)
cv2.imwrite('gpt/p2_en.png',np.concatenate([im[k:y0],band]))
