# HellfireFx.cs 的算式 1:1（真 shader＋同一套擺位），畫出整把武器的施放；雲端容器跑
exec(open('/home/claude/nw/v2/base.py').read().split("k=2.535*S/225\nif __name__")[0])
k=2.535*S/225; CORE,FT,FILL,DROP,JF=.21,16/512,342/512,1.2,1.1
eo=lambda x:1-(1-min(max(x,0),1))**2.4
def simulate(style,player,T,seed=5,step=.8,cfg=None):
    c=cfg or (dict(H=2.6,HJ=.18,n=2,sp=.4,R=.12,Hd=.12,F=.34) if style=='Jet' else dict(H=2.6,HJ=.10,n=1,sp=0,R=.15,Hd=.13,F=.36)); r=random.Random(seed); ev=[]; t=.5
    while t<T-1.2:
        for w in((0,) if player else (0,.15)):
            for an in((0,) if player else (-40,-20,0,20,40)):
                dx,dy=math.cos(math.radians(an)),math.sin(math.radians(an)); L=11.7; hit=0
                if (WALL-MZ[0])/dx<L: L=(WALL-MZ[0])/dx; hit=1
                d=step
                while d<L: ev.append((t+w+d/13,0,(MZ[0]+dx*d,MZ[1]+dy*d),(dx,dy))); d+=step
                if hit: ev.append((t+w+L/13,1,(MZ[0]+dx*L,MZ[1]+dy*L),(dx,dy)))
        t+=.7 if player else .5
        if not player and t>2.4: break
    ev.sort(key=lambda e:e[0]); fl=[]; em=[]
    def add(**f): f.update(seed=r.random()*10,col=r.randrange(4),flip=r.random()<.5); fl.append(f)
    for b,kind,p,d in ev:
        if kind==0:
            for i in range(c['n']-1,-1,-1):
                j=r.uniform(-1,1); h=c['H']*(1+r.uniform(-c['HJ'],c['HJ'])); x,y=p[0]-d[0]*i*c['sp'],p[1]-d[1]*i*c['sp']
                if style=='Jet': y+=-DROP*.35+.16*j
                else: x+=.10*j; y+=-DROP+.10
                add(k=style,b=b,pos=(x,y),dir=d,cH=h/FILL,w=j,rise=c['R'],hold=c['Hd'],fall=c['F'],mf=JF)
                if r.random()<.35:
                    sp=r.uniform(1.2,3.4) if style=='Jet' else 0; em.append((b,(x+r.uniform(-.25,.25),y+r.uniform(-.25,.25)),(d[0]*sp+r.uniform(-.5,.5),d[1]*sp+r.uniform(.3,1.5)),r.uniform(.08,.15),r.uniform(.35,.8),r.random()*10))
        else:
            R=1.12
            for f in fl:
                if f['k']!='Jet' or b-f['b']>.35: continue
                tx_,ty_=p[0]-f['pos'][0],p[1]-f['pos'][1]; ah=tx_*f['dir'][0]+ty_*f['dir'][1]; sd=abs(tx_*f['dir'][1]-ty_*f['dir'][0])
                if ah<-.3*R or ah>f['mf'] or sd>.8*R: continue
                f['mf']=max(0,ah)
            add(k='Impact',b=b,pos=p,dir=d,cH=2*R/FILL,w=0,rise=.12,hold=1.53*.55-.12,fall=1.53*.45,mf=0)
            for _ in range(5): em.append((b,p,(r.uniform(-1.6,1.6)*R,r.uniform(.4,2.4)*R),r.uniform(.08,.15)*R,r.uniform(.35,.8),r.random()*10))
    return fl,em
def build(f,a):
    end=f['rise']+f['hold']; er=min(max((a-end)/f['fall'],0),1); s=gx=gy=1.; x,y=f['pos']; dx,dy=f['dir']
    if f['k']=='Impact':
        q=min(a/f['rise'],1); e=1-(1-q)**2; gx=lerp(.4,1,e); gy=lerp(.35,1,e)*(1+.045*math.sin(a*11+f['seed']*6)); ht=1-ss(.06,.24,a); co=ss(0,.45,er); rot=0; y-=1.12*.6-(CORE-FT)*f['cH']
    elif f['k']=='Jet':
        s=lerp(.35,1,eo(a/(f['rise']+.06)))*(1-.28*er); ht=.55*(1-ss(.03,.18,a)); co=.95*ss(.8*f['rise'],end+.4*f['fall'],a); m=min(JF*eo(a/.6),f['mf']); x+=dx*m; y+=dy*m+.30*er; tx_,ty_=-dx*.95,-dy*.95+.30+.45*er; rot=math.atan2(-tx_,ty_)+.30*f['w']
    else: s=lerp(.3,1,eo(a/(f['rise']+.05)))*(1-.30*er); ht=.55*(1-ss(.03,.20,a)); co=ss(.6*f['rise'],end+.12*f['fall'],a); y+=.36*s+.75*er**1.4; rot=.10*dx+.26*f['w']
    cs,sn=math.cos(rot),math.sin(rot); hw=f['cH']*.25*s; y0,y1=-CORE*f['cH']*s,(1.05-CORE)*f['cH']*s; L=1. if f['flip'] else 0.; J=0. if f['k']=='Ball' else 1.
    V=[(x-hw*cs-y0*sn,y-hw*sn+y0*cs,L,0),(x+hw*cs-y0*sn,y+hw*sn+y0*cs,1-L,0),(x-hw*cs-y1*sn,y-hw*sn+y1*cs,L,1.05),(x+hw*cs-y1*sn,y+hw*sn+y1*cs,1-L,1.05)]; o=[]
    for i in(0,2,1,1,2,3): px,py,u,v=V[i]; o+=[px,py,u,v,f['col'],J,gx,gy,er,ht,f['seed'],a,1.,co]
    return o
DOT=None
def scene(t,D):
    o=f0.copy(); c=ch[int(t*9)%CN]; over(o,c,FOOT[0]*S-CFX*k,(VH-FOOT[1])*S-CFY*k)
    d=[]; n=0
    for g in D[0]:
        a=t-g['b']
        if 0<=a<g['rise']+g['hold']+g['fall']: d+=build(g,a); n+=1
    H_,W_=o.shape[:2]; tt=ctx.texture((W_,H_),4,np.dstack([o,np.ones((H_,W_),np.float32)])[::-1].astype('f4').tobytes(),dtype='f4'); fb=ctx.framebuffer([tt]); fb.use(); ctx.enable(moderngl.BLEND); ctx.blend_func=(moderngl.ONE,moderngl.ONE_MINUS_SRC_ALPHA)
    if d:
        nz.use(0); tx.use(1)
        for q in P:
            if '_NoiseTex' in q: P[q].value=0
            elif '_MainTex' in q: P[q].value=1
            elif q=='_Global': P[q].binding=0
        B.bind_to_uniform_block(0); P['V'].value=(0,0,VW,VH); vb=ctx.buffer(np.array(d,'f4').tobytes()); ctx.vertex_array(P,[(vb,'2f 4f 4f 4f','p','a0','a1','a2')]).render(moderngl.TRIANGLES); vb.release()
    o=np.frombuffer(tt.read(),'f4').reshape(H_,W_,4)[::-1,:,:3].copy(); fb.release(); tt.release()
    for b,p,v,sz,life,sd in D[1]:   # 火星（VfxEmbers 的近似）
        a=t-b
        if not 0<=a<life: continue
        q=a/life; al=q/.15 if q<.15 else 1-(q-.15)/.85; dr=(1-math.exp(-.9*a))/.9; x=int((p[0]+v[0]*dr+math.sin((a+sd)*7)*.05)*S); y=int((VH-p[1]-v[1]*dr-.17*a*a)*S); R=max(2,int(sz*S*.9*(1-.6*q)))
        if R<=x<W_-R and R<=y<H_-R:
            yy,xx=np.mgrid[-R:R+1,-R:R+1]; g=np.clip(1-np.hypot(xx,yy)/(R+.5),0,1); g=(g*g*(3-2*g)*al*1.5)[...,None]; o[y-R:y+R+1,x-R:x+R+1]+=g*np.float32((1,.17,.01))
    return np.ascontiguousarray(srgb(o)),n
f0=f.copy()
