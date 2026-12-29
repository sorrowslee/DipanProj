#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <math.h>
#include "fluid.h"
#define W 960
#define H 900
#define NP (W*H)
static f *fl_,*nz,*dg,*ch; static int CN,CS; static f CFY,CFX;
static f DA[NP],Er[NP*3],Eb[NP*3],px[NP],py[NP],bk[NP],ba[NP],bz[NP],bg[NP],out[NP*3],occ[NP];
#define FPS 30.f
#define DUR 10.4f
#define CX 390.f
#define FY 800.f
#define HC 225.f
static f ss(f a,f b,f x){f t=(x-a)/(b-a);t=t<0?0:t>1?1:t;return t*t*(3-2*t);}
static f cl(f x,f a,f b){return x<a?a:x>b?b:x;}
static f N(int c,f u,f v){u=(u-floorf(u))*512;v=(v-floorf(v))*512;int x=(int)u&511,y=(int)v&511,X=(x+1)&511,Y=(y+1)&511;f a=u-floorf(u),b=v-floorf(v);return (nz[(y*512+x)*3+c]*(1-a)+nz[(y*512+X)*3+c]*a)*(1-b)+(nz[(Y*512+x)*3+c]*(1-a)+nz[(Y*512+X)*3+c]*a)*b;}
static void dgs(f u,f v,f*q){ if(u<0||v<0||u>=1022||v>=766){q[0]=q[1]=q[2]=q[3]=0;return;} int x=(int)u,y=(int)v;f a=u-x,b=v-y;f*p=dg+(y*1024+x)*4,*r=p+4096;for(int i=0;i<4;i++)q[i]=(p[i]*(1-a)+p[i+4]*a)*(1-b)+(r[i]*(1-a)+r[i+4]*a)*b;}
static void ramp(f x,f*c){ x=cl(x,0,1.25f); c[0]=2.3f*powf(x,1.5f); c[1]=1.25f*powf(x,2.9f); c[2]=.62f*powf(x,5.5f);}
static unsigned sd=7; static f rnd(){sd=sd*1664525u+1013904223u;return (sd>>8)/16777216.f;}
// 時間軸
#define T0 1.2f      // 起火
#define T1 2.55f     // 火頭到頂
#define TG 3.45f     // 集結完
#define TW 4.95f     // 翅膀全開
#define TO 7.0f     // 開始散
#define TE 8.4f
#define TURN 2.6f
#define LENV 1.02f
#define HEND 2.02f
static f head(f t){ f x=(t-T0)/(T1-T0); return x<0?0: x<1? (x*.55f+.45f*x*x) : 1+(x-1)*2.1f; }
static void helix(f s,f*x,f*y,f*z){ // s 0..1 腳底→頭頂上
  f th=-2.2f+6.2832f*TURN*s; f R=HC*(.44f-.07f*s)*(1-ss(.80f,1.f,s)*.97f)*(.25f+.75f*ss(0,.07f,s)); f hy=HC*1.38f*powf(s,1.05f);
  *x=CX+R*cosf(th); *z=sinf(th); *y=FY-4-hy+R*(.13f+.17f*(1-ss(0,.22f,s)))*sinf(th); }
typedef struct{f t0,l,x,y,vx,vy,s,w,b;}P; static P pt[2600]; static int np_=0;
static void add(f t0,f l,f x,f y,f vx,f vy,f s,f b){P*p=&pt[np_++];p->t0=t0;p->l=l;p->x=x;p->y=y;p->vx=vx;p->vy=vy;p->s=s;p->w=rnd()*6.28f;p->b=b;}
static const f DS=.66f; // 紋理(1024 版)px → 螢幕

// ── 火龍 ──
#define T_BURST 3.45f   // 火球爆開、龍首衝出
#define T_COIL 4.15f    // 仰頭蓄力
#define T_ROAR 4.95f    // 前撲、張口
#define T_HOLD 6.25f    // 噴火收
#define T_OUT 7.15f     // 開始燒散
#define T_END 8.35f
static f *drg; static f DL[GN*6];
#define OX 40           // 流體格 → 畫面 x 位移
static f chestY(f t){ return FY-HC*1.36f; }
static void smp(f u,f v,f*q){ if(u<0||v<0||u>=638.9f||v>=638.9f){for(int i=0;i<8;i++)q[i]=0;return;} int x=u,y=v;f a=u-x,b=v-y;const f*p=drg+(y*640+x)*8,*r=p+640*8;for(int i=0;i<8;i++)q[i]=(p[i]*(1-a)+p[i+8]*a)*(1-b)+(r[i]*(1-a)+r[i+8]*a)*b;}
static f back(f x){x=x<0?0:x>1?1:x;f y=x-1;return 1+2.4f*y*y*y+1.4f*y*y;}
typedef struct{f s,rot,bend,jaw,dx,dy,vis,burn;}Pose;
static Pose pose(f t){ Pose p; f g=back((t-T_BURST)/.55f); p.s=.365f*(.30f+.70f*g);
  f coil=ss(T_COIL,T_ROAR-.12f,t)*(1-ss(T_ROAR-.10f,T_ROAR+.10f,t)); f lun=ss(T_ROAR-.10f,T_ROAR+.12f,t)*(1-.55f*ss(T_ROAR+.35f,T_HOLD+.5f,t));
  f br=sinf(t*2.1f); f shk=ss(T_ROAR,T_ROAR+.1f,t)*(1-ss(T_HOLD-.3f,T_HOLD,t));
  p.rot=-.10f*coil+.05f*lun+.012f*br; p.bend=-.34f*coil+.17f*lun+.03f*br+.012f*shk*sinf(t*47)-.25f*(1-ss(T_BURST,T_BURST+.5f,t));
  f open=ss(T_BURST+.05f,T_BURST+.35f,t)*.55f; open=open*(1-.75f*coil); open+=(1.22f-open)*ss(T_ROAR-.08f,T_ROAR+.10f,t); open-=.62f*ss(T_HOLD,T_HOLD+.45f,t); open+=.35f*ss(T_OUT,T_OUT+.4f,t); p.jaw=(1-open)*.50f+.03f*shk*sinf(t*39);
  p.dx=-14*coil+20*lun; p.dy=10*coil-8*lun+4*br; p.vis=cl((t-T_BURST)/.34f,0,1); p.burn=cl((t-T_OUT)/(T_END-T_OUT),0,1); return p; }
static const f NX=540/1.959f,NY=1215/1.959f; // 頸底（640 版座標）
static void drawDragon(f t){ memset(DL,0,sizeof DL); if(t<T_BURST||t>T_END+.05f)return; Pose P=pose(t); f k=P.s*1.959f; f ax=CX-OX,ay=FY-HC*.99f; f fA=t*2.1f;
  f roar=ss(T_ROAR-.08f,T_ROAR+.12f,t)*(1-ss(T_HOLD-.2f,T_HOLD+.4f,t));
  for(int y=0;y<GH;y++)for(int x=0;x<GW;x++){ f X=(x-ax)/k,Y=(y-ay)/k; if(Y>30||Y<-720||fabsf(X)>580)continue;
    // 火的抖動：越外圈越大
    f w1=N(0,x/300.f,y/300.f+t*1.05f)-.5f,w2=N(1,x/210.f+.4f,y/210.f+t*1.5f)-.5f,hh=cl(-Y/600,0,1.1f); f fc=ss(20,110,X)*ss(-300,-380,Y); f am=(5+16*hh)*(1+.5f*roar)*(1-.55f*fc); X+=(w1*1.3f+w2*.6f)*am; Y+=(w2*1.2f-w1*.5f)*am;
    f h=cl(-Y/600,0,1.1f); f th=-(P.rot+P.bend*h*h*(1.5f-.5f*h)); X-=P.dx*h/k; Y-=P.dy*h/k; f px=-40,py=-250; f cs=cosf(th),sn=sinf(th); f wh=ss(.18f,.62f,h);
    f rx=(X-px*wh)*cs-(Y-py*wh)*sn+px*wh, ry=(X-px*wh)*sn+(Y-py*wh)*cs+py*wh; f u=rx+NX,v=ry+NY;
    f jx=u-388,jy=v-258,r=hypotf(jx,jy); if(r>14&&r<300){ f a=atan2f(jy,jx),al=P.jaw*.62f*ss(14,80,r); f a0=.34f,a1=.70f,a15=1.36f,a2=r<175?2.25f:1.46f+.79f*(1-ss(175,215,r)); f b1=fmaxf(a1-al,a0+.06f),b15=a15-al; if(a>a0&&a<a2){ f sa=a<b1?a0+(a-a0)*(a1-a0)/(b1-a0):a<b15?a1+(a-b1)*(a15-a1)/(b15-b1):a15+(a-b15)*(a2-a15)/(a2-b15); u=388+r*cosf(sa); v=258+r*sinf(sa);} }
    f q0[8]; smp(u,v,q0); if(q0[4]<.003f&&q0[3]<.003f)continue;
    // 沿著每一道火自己的走向流動（兩相交替）
    f ey=cl(q0[5],0,1); { f A=30*(1-ey)*(1+.6f*roar); f f1=fA-floorf(fA),f2=fA+.5f;f2-=floorf(f2); f p1[8],p2[8]; smp(u-q0[6]*A*(f1-.5f),v-q0[7]*A*(f1-.5f),p1); smp(u-q0[6]*A*(f2-.5f),v-q0[7]*A*(f2-.5f),p2); f w=fabsf(f1-.5f)*2; for(int c=0;c<4;c++)q0[c]=p1[c]*(1-w)+p2[c]*w; }
    f*o=DL+(y*GW+x)*6; f n1=N(1,u/420.f+.2f,v/420.f),dc=hypotf(u-300,v-420)/520.f; f vis=1,ed=0;
    if(P.vis<1){ f D=P.vis*1.35f,z=dc*.75f+n1*.45f; vis=ss(D,D-.12f,z); ed=vis*ss(D-.45f,D-.05f,z)*(1-P.vis); }
    if(P.burn>0){ f D=P.burn*1.30f-.10f,z=(1.05f-dc)*.62f+n1*.50f; vis*=ss(D-.10f,D+.12f,z); ed+=vis*(1-ss(D+.02f,D+.24f,z)); }
    // 火一直在散、又一直聚回來
    f fl=N(0,x/260.f+.3f,y/260.f+t*1.25f)*.6f+N(1,x/170.f,y/170.f+t*1.9f)*.4f; fl=.30f+1.35f*ss(.18f,.80f,fl); fl=fl*(1-ey)+1.25f*ey; f face=ss(330,430,u)*(1-ss(520,560,v)); fl=fl*(1-.55f*face)+1.08f*.55f*face;
    for(int c=0;c<3;c++)o[c]=q0[c]*vis*fl*(1.12f+ed*1.3f+.25f*roar);
    f eb=ey*vis*(1+1.6f*roar); o[0]+=eb*2.2f;o[1]+=eb*1.75f;o[2]+=eb*.95f;
    o[3]=q0[4]*vis; o[4]=(q0[3]*(1-.45f*face)+ed*.9f*q0[3])*vis; o[5]=q0[3]*vis; }
}
static void sim(f t){ // 一格畫面跑兩小步
  drawDragon(t); int on=t>=T_BURST&&t<T_END; f roar=ss(T_ROAR-.05f,T_ROAR+.34f,t)*(1-ss(T_HOLD-.40f,T_HOLD+.05f,t)); Pose P=pose(t); static f ox=0,oy=0;
  for(int k=0;k<2;k++){ f tt=t+k/60.f;
    for(int y=1;y<VH-1;y++)for(int x=1;x<VW-1;x++){int i=y*VW+x;f h=T[(y*2)*GW+x*2]; EXPN[i]=(x*2>CX-OX+95&&y*2>FY-HC*2.1f)?roar*h*4.6f*ss(T_ROAR+.08f,T_ROAR+.45f,t):on?h*1.6f:0; if(h<.02f){FX[i]=FY_[i]=0;continue;} f A=8500,X=(x*1.6f+37*tt)/512,Y=(y*1.6f+tt*330)/512,e=2/512.f; f dy=N(1,X,Y+e)-N(1,X,Y-e),dx=N(1,X+e,Y)-N(1,X-e,Y); f lun=ss(T_ROAR-.1f,T_ROAR+.1f,t)*(1-ss(T_ROAR+.2f,T_HOLD,t)); FX[i]=A*dy*(.4f+h)-h*(1650+2500*lun)*(on?1-ss(CX*.5f-10,CX*.5f+45,x):0); FY_[i]=-A*dx*(.4f+h);}
    // 火球 → 爆開
    f bl=ss(T1-.45f,T_BURST-.1f,t)*(1-ss(T_BURST+.02f,T_BURST+.30f,t)); f bx=CX-OX,by=chestY(t);
    if(bl>.01f){ f R=HC*(.05f+.13f*ss(T1-.4f,T_BURST,t)+.22f*ss(T_BURST-.02f,T_BURST+.18f,t)); f ex=ss(T_BURST-.02f,T_BURST+.04f,t); for(int y=by-R*1.5f;y<by+R*1.5f;y++)for(int x=bx-R*1.5f;x<bx+R*1.5f;x++){f dx=(x-bx)/R,dy=(y-by)/R,d=hypotf(dx,dy); if(d>1.3f)continue; f q=N(1,x/390.f+tt*.4f,y/390.f+tt*1.1f); f v=1.45f*bl*cl((1.15f-d)*1.6f,0,1)*cl((q-.22f)*2.4f,0,1); int i=y*GW+x; if(v>T[i])T[i]+=(v-T[i])*.5f; int j=(y/2)*VW+x/2; f sw=(1-ex)*620; U[j]+=((-dy*sw+dx*ex*2600-dx*(1-ex)*240)-U[j])*.10f; V[j]+=((dx*sw+dy*ex*2200-dy*(1-ex)*240-160)-V[j])*.10f; } }
    // 龍身上的火
    if(on)for(int i=0;i<GN;i++){ f s=DL[i*6+4]; if(s<.06f)continue; int x=i%GW,y=i/GW; f q=N(1,x*1.3f/512,(y*1.3f+tt*700)/512)*.65f+N(0,(x*.9f+99)/512,(y*.9f+tt*420)/512)*.55f; f v=s*1.62f*cl((q-.36f)*2.5f,0,1); if(v>T[i])T[i]+=(v-T[i])*.36f; }
    // 頭頂的火根
    if(t>T_BURST&&t<T_END-.5f){ f a=1-ss(T_END-1.1f,T_END-.5f,t); for(int y=FY-HC*1.10f;y<FY-HC*.90f;y++)for(int x=CX-OX-62;x<CX-OX+62;x++){f d=hypotf((x-CX+OX)/60.f,(y-FY+HC*1.0f)/22.f); if(d>1)continue; f q=N(1,x/330.f,(y+tt*600)/330.f); f v=1.25f*a*(1-d*d)*cl((q-.3f)*2.6f,0,1); int i=y*GW+x; if(v>T[i])T[i]+=(v-T[i])*.4f; } }
    // 咆哮噴火
    if(roar>.01f){ f mx=CX-OX+ (444-NX)*P.s*1.959f+P.dx+6,my=FY-HC*.99f+(318-NY)*P.s*1.959f+10; f ca=.955f,sa=.296f; for(int y=my-75;y<my+110;y++)for(int x=mx-75;x<mx+130;x++){ if(x<2||y<2||x>=GW-2||y>=GH-2)continue; f a=(x-mx)*ca+(y-my)*sa,b=-(x-mx)*sa+(y-my)*ca; f bw=23+a*.26f; if(a<-14||a>118||fabsf(b)>bw)continue; f q=N(1,(a-tt*1500)/300.f,b/200.f+tt*.3f); f v=1.75f*roar*(1-b*b/bw/bw)*cl((q-.12f)*2.6f,0,1); int i=y*GW+x; if(v>T[i])T[i]+=(v-T[i])*.8f; int j=(y/2)*VW+x/2; f sp=1700*roar*(.7f+.6f*q); U[j]+=(sp*ca-U[j])*.35f; V[j]+=(sp*sa-V[j])*.35f; } }
    if(roar>.01f)for(int y=2;y<GH-2;y++)for(int x=(int)(CX-OX+90);x<GW-2;x++){int i=y*GW+x; if(T[i]>.12f)T[i]+=T[i]*.012f*roar;}
    for(int y=0;y<GH;y++)for(int m=0;m<170;m++){f k2=1-.13f*powf(1-m/170.f,1.5f);T[y*GW+GW-1-m]*=k2; if(m<80){k2=1-.10f*powf(1-m/80.f,2);T[y*GW+m]*=k2;}} for(int m=0;m<60;m++)for(int x=0;x<GW;x++){T[m*GW+x]*=1-.08f*powf(1-m/60.f,2);T[(GH-1-m)*GW+x]*=1-.10f*powf(1-m/60.f,2);}
    step(1/60.f,1500,24.f,t>T_OUT?2.7f:t>T_BURST+.3f?2.15f:2.3f,1.1f); }
}
static void ramp2(f a,f*c){a=cl(a,0,1.4f);c[0]=1.9f*powf(a,1.6f);c[1]=.66f*powf(a,2.9f);c[2]=.16f*powf(a,5.2f);}
static void blurs(f*src,f*dst){ // 1/4 尺寸三層光暈
  static f a[(W/4)*(H/4)*3],b[(W/4)*(H/4)*3],s[(W/4)*(H/4)*3]; int w=W/4,h=H/4; memset(s,0,sizeof s);
  for(int y=0;y<h;y++)for(int x=0;x<w;x++)for(int c=0;c<3;c++){f v=0;for(int j=0;j<4;j++)for(int i=0;i<4;i++)v+=src[((y*4+j)*W+x*4+i)*3+c];a[(y*w+x)*3+c]=v/16;}
  f sg[3]={1.6f,5.f,15.f},wt[3]={.30f,.22f,.16f};
  for(int k=0;k<3;k++){ int R=(int)(sg[k]*2.6f)+1; f g[128],S=0;for(int i=-R;i<=R;i++)S+=g[i+R]=expf(-.5f*i*i/sg[k]/sg[k]);
    for(int y=0;y<h;y++)for(int x=0;x<w;x++)for(int c=0;c<3;c++){f v=0;for(int i=-R;i<=R;i++){int X=x+i;if(X>=0&&X<w)v+=a[(y*w+X)*3+c]*g[i+R];}b[(y*w+x)*3+c]=v/S;}
    for(int y=0;y<h;y++)for(int x=0;x<w;x++)for(int c=0;c<3;c++){f v=0;for(int i=-R;i<=R;i++){int Y=y+i;if(Y>=0&&Y<h)v+=b[(Y*w+x)*3+c]*g[i+R];}s[(y*w+x)*3+c]+=v/S*wt[k];}}
  for(int y=0;y<H;y++)for(int x=0;x<W;x++){f u=cl((x-1.5f)/4,0,w-1.001f),v=cl((y-1.5f)/4,0,h-1.001f);int X=u,Y=v;f p=u-X,q=v-Y;for(int c=0;c<3;c++)dst[(y*W+x)*3+c]=(s[(Y*w+X)*3+c]*(1-p)+s[(Y*w+X+1)*3+c]*p)*(1-q)+(s[((Y+1)*w+X)*3+c]*(1-p)+s[((Y+1)*w+X+1)*3+c]*p)*q;}
}
static void frame(f t,unsigned char*o8){
  memset(Er,0,sizeof Er);memset(DA,0,sizeof DA);
  f hd=head(t); int fire=t>T0&&hd<HEND;
  int si=((int)(t*9))%CN; f*sp=ch+(size_t)si*CS*CS*4; int sx=(int)roundf(CX-CFX),sy=(int)roundf(FY-CFY);
  memset(occ,0,sizeof occ); for(int y=0;y<CS;y++)for(int x=0;x<CS;x++){int X=x+sx,Y=y+sy;if(X>=0&&X<W&&Y>=0&&Y<H)occ[Y*W+X]=sp[(y*CS+x)*4+3];}
  if(fire){
    for(int y=0;y<H;y++)for(int x=0;x<W;x++){int i=y*W+x; f a=N(0,x/300.f,y/300.f+t*.95f)-.5f,b=N(1,x/260.f+.3f,y/260.f+t*1.25f)-.5f; px[i]=x+a*30+b*9; py[i]=y+b*20+a*8; bk[i]=9;}
    f LEN=LENV; f pX,pY,pZ,arc=0; helix(0,&pX,&pY,&pZ);
    for(int m=1;m<=1100;m++){ f s=m/1100.f; if(s>hd)break; f x,y,z; helix(s,&x,&y,&z); arc+=hypotf(x-pX,y-pY); pX=x;pY=y; f age=(hd-s)/LEN; if(age>1)continue;
      f hw=(28+7*z)*(1+.35f*ss(.22f,.02f,age))*ss(0,.10f,age*LEN+.004f)*powf(1-age,.42f)*(1-.25f*s); if(hw<1.5f)continue; int R=(int)(hw*2.0f+26);
      int x0=cl(x-R,0,W-1),x1=cl(x+R,0,W-1),y0=cl(y-R*1.3f,0,H-1),y1=cl(y+R,0,H-1);
      for(int j=y0;j<=y1;j++)for(int i=x0;i<=x1;i++){int q=j*W+i; f dx=px[q]-x,dy=py[q]-y; if(dy<0)dy*=.58f; f d=(dx*dx+dy*dy)/(hw*hw); if(d<bk[q]){bk[q]=d;ba[q]=arc;bz[q]=z;bg[q]=age;}}
    }
    for(int y=0;y<H;y++)for(int x=0;x<W;x++){int i=y*W+x; if(bk[i]>4)continue; f v=sqrtf(bk[i]); f n=N(0,x/300.f+.13f,y/300.f+t*1.25f),n2=N(1,ba[i]/330.f-t*1.35f,v*.22f+.1f);
      f I=(1.10f-v)*.84f+(n-.52f)*1.15f*(.22f+v)+(n2-.5f)*.50f-bg[i]*bg[i]*bg[i]*.55f; if(I<=0)continue; f c[3]; ramp(I,c); f front=ss(-.12f,.12f,bz[i]); f k=(1-occ[i]*(1-front))*(.62f+.38f*front)*(1-ss(1.8f,HEND,hd));
      for(int q=0;q<3;q++)Er[i*3+q]+=c[q]*k; }
  }
  // 流體火（龍後面整層）
  for(int y=0;y<GH;y++)for(int x=0;x<GW;x++){f a=T[y*GW+x]; if(a<.01f)continue; f z[3];a*=ss(0,150,x)*ss(0,150,GW-1-x)*ss(-30,50,y)*ss(0,90,GH-1-y); ramp2(a,z);int i=(y*W+x+OX)*3;for(int q=0;q<3;q++)Er[i+q]+=z[q];}
  // 火星
  for(int k=0;k<np_;k++){ P*p=&pt[k]; f a=t-p->t0; if(a<0||a>p->l)continue; f q=a/p->l; f X=p->x+p->vx*a+7*sinf(a*4+p->w)*q,Y=p->y+p->vy*a*(1-.22f*q); f s=p->s*.74f*(1-.55f*q),b=p->b*(1-q)*(1-q*.3f)*ss(0,.06f,a)*(.7f+.3f*sinf(a*31+p->w)); int R=(int)(s*2.6f)+1; int ix=X,iy=Y;
    for(int y=iy-R;y<=iy+R;y++)for(int x=ix-R;x<=ix+R;x++){if(x<0||y<0||x>=W||y>=H)continue; f d=((x-X)*(x-X)+(y-Y)*(y-Y)*.6f)/(s*s); f g=expf(-d*1.1f)*b; int i=(y*W+x)*3; Er[i]+=g*2.2f;Er[i+1]+=g*(.88f-.62f*q);Er[i+2]+=g*(.16f-.15f*q);} }
  // 龍形範圍內，流體火只留在火絲附近（黑縫留空，才看得出形狀）
  if(t>=T_BURST&&t<=T_END+.05f)for(int y=0;y<GH;y++)for(int x=0;x<GW;x++){f*q=DL+(y*GW+x)*6; if(q[3]<.002f&&q[0]<.002f)continue; int i=(y*W+x+OX)*3; f keep=1-cl(q[3],0,1)*(1-cl(.05f+q[5]*q[5]*1.05f,0,1)); for(int c2=0;c2<3;c2++)Er[i+c2]=Er[i+c2]*keep*(1-.35f*q[3])+q[c2]; DA[y*W+x+OX]=.30f*cl(q[3],0,1);}
  blurs(Er,Eb);
  // 地面與角色受光
  double sum=0; for(int i=0;i<NP;i+=7)sum+=Er[i*3]; 
  f heli=fire?ss(T0,T0+.3f,t)*(1-ss(.5f,1.7f,hd)*.7f)*(1-ss(1.5f,HEND,hd)):0; f dl=(ss(T1-.3f,T_BURST,t)*.6f+.7f*ss(T_BURST,T_BURST+.3f,t))*(1-ss(T_OUT+.3f,T_END+.4f,t))*(1+.9f*ss(T_ROAR-.05f,T_ROAR+.1f,t)*(1-ss(T_HOLD-.3f,T_HOLD+.2f,t))+1.2f*expf(-fabsf(t-T_BURST-.08f)*9)); f fk=.9f+.2f*N(0,t*.9f,.3f);
  for(int y=0;y<H;y++)for(int x=0;x<W;x++){int i=(y*W+x)*3; f dx=(x-CX)/HC,dy=(y-FY)/HC*2.0f; f d2=dx*dx+dy*dy; f g=(heli*2.6f*expf(-d2*1.7f)+dl*1.15f*expf(-d2*.42f))*fk; f shd=1-.55f*expf(-powf(((x-CX)*(x-CX)/(52.f*52)+(y-FY+3)*(y-FY+3)/(22.f*22)),1.6f));
    out[i]=fl_[i]*shd*(1+g*2.1f); out[i+1]=fl_[i+1]*shd*(1+g*.85f); out[i+2]=fl_[i+2]*shd*(1+g*.22f);}
  for(int i=0;i<NP;i++)if(DA[i]>0){f a=1-DA[i];out[i*3]*=a;out[i*3+1]*=a;out[i*3+2]*=a;}
  for(int y=0;y<CS;y++)for(int x=0;x<CS;x++){int X=x+sx,Y=y+sy;if(X<0||X>=W||Y<0||Y>=H)continue; f*q=sp+(y*CS+x)*4; if(q[3]<=0)continue; int i=(Y*W+X)*3; f up=cl((FY-Y)/HC,0,1); f lt=(heli*1.5f*expf(-powf((up-cl(hd*1.3f,0,1.1f))/.55f,2))+dl*1.1f*(.35f+.65f*up))*fk; f a=1-q[3];
    out[i]=out[i]*a+q[0]*(1.75f+lt*2.2f)+q[3]*lt*.022f; out[i+1]=out[i+1]*a+q[1]*(1.75f+lt*.95f)+q[3]*lt*.007f; out[i+2]=out[i+2]*a+q[2]*(1.75f+lt*.3f);}
  for(int i=0;i<NP*3;i++){ int b3=i-i%3; f cov=1-expf(-(Er[b3]+Eb[b3]*.8f)*1.5f); f e=Er[i]+Eb[i]*(1-.62f*DA[i/3]); f v=out[i]*(1-cov*.92f)+e; v=v<.7f?v:.7f+.3f*(1-expf(-(v-.7f)/.3f*.55f)); int k=(int)(powf(cl(v,0,1),1/2.2f)*255+.5f); o8[i]=k; }
}
static f*drg; static f DL[GN*6],BG[NP*3];
static f*rd(const char*n,size_t c){f*p=malloc(c*4);FILE*g=fopen(n,"rb");if(fread(p,4,c,g)!=c)exit(3);fclose(g);return p;}
int main(int c,char**v){
  FILE*m=fopen("b/meta.txt","r"); if(fscanf(m,"%d %d %f %f",&CN,&CS,&CFY,&CFX)!=4)return 2; fl_=rd("b/floor.bin",NP*3);nz=rd("b/noise.bin",512*512*3);drg=rd("b/drg3.bin",640*640*8);ch=rd("b/char.bin",(size_t)CN*CS*CS*4);
  for(int k=0;k<34;k++){f a=rnd()*6.28f,r=.2f+rnd()*.35f;add(rnd()*DUR,1.1f+rnd(),CX+cosf(a)*r*HC,FY+sinf(a)*r*HC*.35f,(rnd()-.5f)*14,-(26+rnd()*40),1.3f+rnd()*.9f,.8f);}
  for(int k=0;k<420;k++){f t=T0+rnd()*(T1-T0+.25f);f s=cl(head(t)-rnd()*.12f,0,1);f x,y,z;helix(s,&x,&y,&z);add(t,.45f+rnd()*.8f,x+(rnd()-.5f)*18,y+(rnd()-.5f)*18,(rnd()-.5f)*70-sinf(-2.2f+17.3f*s)*45,-(20+rnd()*95),1.2f+rnd()*1.7f,1.1f);}
  for(int k=0;k<150;k++){f t=T1-.35f+rnd()*.75f,l=.3f+rnd()*.25f,a=rnd()*6.28f,r=70+rnd()*110;f y0=chestY(0);add(t,l,CX+cosf(a)*r,y0+sinf(a)*r,-cosf(a)*r/l*.8f,-sinf(a)*r/l*.8f,1.3f+rnd()*1.2f,1.2f);}
  for(int k=0;k<260;k++){f a=rnd()*6.28f,q=160+rnd()*420;add(T_BURST+rnd()*.12f,.35f+rnd()*.7f,CX+cosf(a)*20,chestY(0)+sinf(a)*16,cosf(a)*q,sinf(a)*q*.8f-60,1.3f+rnd()*1.7f,1.3f);}
  for(int k=0;k<620;k++){f t=T_BURST+.2f+rnd()*(T_END-T_BURST-.3f);add(t,.5f+rnd()*.9f,CX-230+rnd()*400,FY-HC*1.05f-rnd()*390,-40-rnd()*110,-(60+rnd()*190),1.1f+rnd()*1.7f,1.1f);}
  for(int k=0;k<330;k++){f t=T_ROAR+rnd()*(T_HOLD-T_ROAR-.25f),a=.53f+(rnd()-.5f)*.7f,q=380+rnd()*520;add(t,.35f+rnd()*.6f,CX+120,FY-HC*.99f-215,cosf(a)*q,sinf(a)*q,1.3f+rnd()*1.9f,1.3f);}
  unsigned char*o=malloc(NP*3); int st=atoi(v[1]),n=atoi(v[2]),inc=atoi(v[3]);
  int want=c>4; for(int i=0;i<n;i++){ f t=i/FPS; if(t>T1-.5f)sim(t); int go=!want; for(int q=4;q<c;q++)if(fabsf(atof(v[q])-t)<.5f/FPS)go=1; if(i<st)go=0; if(go){frame(t,o);fwrite(o,1,NP*3,stdout);} } }
