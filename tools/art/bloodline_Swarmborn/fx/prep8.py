# 八格拆件圖 → bugs_<名>.npy（側飛）＋ top_<名>.npy（爬行 12 格＋俯視飛 3 格）
import cv2,numpy as np,sys
P='/mnt/user-data/uploads/DipanProj/TempImage/remake_Swarmborn_fx/work/'
# c＝身體中心離頭尖的比例；hip＝腿根 x；y＝腿根離中線；base＝腿角；len；wave＝腳步波（多足）；bend＝身體扭動幅度
CFG={'reaper':dict(c=.40,hip=[38,2,-34],y=16,base=[52,96,140],len=112,amp=27),'serpent':dict(c=.50,hip=[92,50,8,-34,-76],y=8,base=[62,76,90,104,118],len=70,amp=25,wave=.2,bend=17),
 'maw':dict(c=.42,hip=[22,-8,-38],y=20,base=[50,98,146],len=132,amp=27),'ray':dict(c=.44,hip=[56,8,-38],y=16,base=[50,94,138],len=116,amp=27)}
L0=340; NF=12; lin=lambda c:np.power(np.clip(c,0,1),2.2); over=lambda d,q:d*(1-q[...,3:4])+q; sheet=[]
def wob(q,A,ph,lam=250.):   # 沿身體的橫向波，頭部幅度小
    if not A: return q
    yy,xx=np.mgrid[0:512,0:512].astype(np.float32); a=A*np.clip((430-xx)/200,.25,1); return cv2.remap(q,xx,yy+a*np.sin(2*np.pi*(xx/lam+ph)).astype(np.float32),cv2.INTER_LINEAR)
for nm in (sys.argv[1:] or CFG):
    C=CFG[nm]; im=cv2.imread(P+nm+'_gpt.png')[:,:,::-1].astype(np.float32); r,g,b=im[...,0],im[...,1],im[...,2]; m=np.maximum(r,b); gr=g-m
    a=np.clip((90-gr)/60,0,1); a[(g<120)&(gr<60)]=1; g2=np.where(gr>0,np.minimum(g,m+4),g); a=a*(1-np.clip((gr-25)/40,0,1)); g2=np.minimum(g2,r*.95+2); rgb=np.dstack([r,g2,b])/255
    n,l,s,ct=cv2.connectedComponentsWithStats((a>.5).astype(np.uint8)); K=[i for i in range(1,n) if s[i,4]>2500]; K.sort(key=lambda i:(ct[i][1]>520,ct[i][0])); assert len(K)==8,(nm,[tuple(s[i]) for i in K])
    gl=cv2.GaussianBlur(((r>225)&(g>95)&(b<100)&(r-b>140)).astype(np.float32),(0,0),2.2); Lb=s[K[4]][2]; k=L0/Lb
    def head(i,top):   # 頭尖 x 與身體中線 y（取頭部那一段的重心）
        x,y,w,h=s[i][:4]; xr=x+w; z=(l==i)[:,int(xr-.16*Lb):xr]; ys=np.nonzero(z.any(1))[0]; return xr,(ys[0]+ys[-1])/2
    def cut(i,top):
        xr,yc=head(i,top); cx=xr-C['c']*Lb; A=a*cv2.dilate((l==i).astype(np.uint8),np.ones((5,5),np.uint8)); pm=np.dstack([lin(rgb)*A[...,None],A,gl*A]).astype(np.float32); M=np.float32([[k,0,256-cx*k],[0,k,256-yc*k]])
        return np.dstack([cv2.warpAffine(pm[...,:4],M,(512,512),flags=cv2.INTER_AREA),cv2.warpAffine(pm[...,4],M,(512,512))])
    S=[cut(i,0) for i in K[:3]]; bd=C.get('bend',0); side=[wob(S[j],bd*.8,p) for j,p in((0,0),(1,.25),(2,.5),(1,.75))]; B=np.stack(side+side[:2]+[wob(S[0],bd*.8,.1),wob(S[2],bd*.8,.6)]); np.save(f'bugs_{nm}.npy',B.astype(np.float16))
    i=K[3]; x,y,w,h=s[i][:4]; lm=(l==i); hx=x+w*.08; hy=np.nonzero(lm[:,int(hx)])[0].mean(); q=np.nonzero(lm[:,int(x+w*.97)])[0]; fx,fy=x+w*.97,q.mean(); la=np.arctan2(fy-hy,fx-hx); LL=np.hypot(fx-hx,fy-hy); A=a*cv2.dilate(lm.astype(np.uint8),np.ones((5,5),np.uint8)); LEG=np.dstack([lin(rgb)*A[...,None],A]).astype(np.float32)
    def leg(D,hip,ang,ln,sd):
        t=np.radians(ang); c_,s_=np.cos(-la),np.sin(-la); R0=np.array([[c_,-s_],[s_,c_]]); R0=np.diag([1.,-1.])@R0 if sd>0 else R0; R=np.array([[np.cos(t),-np.sin(t)],[np.sin(t),np.cos(t)]])@R0*(ln/LL); T=np.array([256+hip[0],256+hip[1]])-R@np.array([hx,hy]); return over(D,cv2.warpAffine(LEG,np.float32(np.c_[R,T]),(512,512),flags=cv2.INTER_AREA))
    body=cut(K[4],1); out=[]
    for f in range(NF):
        D=np.zeros((512,512,4),np.float32)
        for j,hxp in enumerate(C['hip']):
            for sd in(-1,1):
                p=(f/NF+((.5 if (j+(sd>0))%2 else 0) if 'wave' not in C else j*C['wave']+(.5 if sd>0 else 0)))%1; sw=p>=.6; u=p/.6 if not sw else (p-.6)/.4; q=(1-2*u) if not sw else -np.cos(np.pi*u); D=leg(D,(hxp,C['y']*sd),(C['base'][j]-C['amp']*q)*sd,C['len']*(.86+.14*(1-np.sin(np.pi*u)) if sw else 1.),sd)
        y=np.zeros((512,512,5),np.float32); y[...,:4]=over(D,body[...,:4]); y[...,4]=body[...,4]; out.append(wob(y,bd,-f/NF))
    out+=[wob(cut(i,1),bd,p) for i,p in zip(K[5:],(0,.33,.66))]; T=np.stack(out); np.save(f'top_{nm}.npy',T.astype(np.float16)); print(nm,'身長',Lb,'腿',round(float(LL)))
    sheet.append(np.hstack([(np.clip(np.full((512,512,3),.12)*(1-q[...,3:4])+q[...,:3],0,1)**(1/2.2)*255)[90:422,50:470] for q in(side[0],side[2],T[0],T[4],T[8],T[12])]))
cv2.imwrite('prep8.jpg',cv2.resize(np.vstack(sheet).astype(np.uint8)[:,:,::-1],None,fx=.78,fy=.78,interpolation=cv2.INTER_AREA),[1,90])
