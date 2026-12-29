// 2D 火焰流體：速度在半解析度解（浮力＋渦度＋壓力），溫度在全解析度用 MacCormack 搬移（保留細碎火舌）
#include <stdlib.h>
#include <string.h>
#include <math.h>
typedef float f;
#define GW 880
#define GH 760
#define VW (GW/2)
#define VH (GH/2)
#define GN (GW*GH)
#define VN (VW*VH)
static f T[GN],Tn[GN],Tb[GN],U[VN],V[VN],Ua[VN],Va[VN],Pr[VN],Dv[VN],Cu[VN],FX[VN],FY_[VN],EXPN[VN];
static inline f cla(f x,f a,f b){return x<a?a:x>b?b:x;}
static inline f bi(const f*a,int w,int h,f x,f y){x=cla(x,0,w-1.001f);y=cla(y,0,h-1.001f);int i=x,j=y;f p=x-i,q=y-j;const f*r=a+j*w+i;return (r[0]*(1-p)+r[1]*p)*(1-q)+(r[w]*(1-p)+r[w+1]*p)*q;}
static void step(f dt,f buoy,f vort,f cool,f drag){ // 速度單位：全解析度 px/s
  // 外力：浮力
  for(int y=1;y<VH-1;y++)for(int x=1;x<VW-1;x++){int i=y*VW+x,g=(y*2)*GW+x*2; f t=(T[g]+T[g+1]+T[g+GW]+T[g+GW+1])*.25f; V[i]-=buoy*t*dt; U[i]+=FX[i]*dt; V[i]+=FY_[i]*dt;}
  // 渦度增強
  for(int y=1;y<VH-1;y++)for(int x=1;x<VW-1;x++){int i=y*VW+x;Cu[i]=(V[i+1]-V[i-1]-U[i+VW]+U[i-VW])*.5f;}
  for(int y=2;y<VH-2;y++)for(int x=2;x<VW-2;x++){int i=y*VW+x;f gx=(fabsf(Cu[i+1])-fabsf(Cu[i-1]))*.5f,gy=(fabsf(Cu[i+VW])-fabsf(Cu[i-VW]))*.5f;f l=1.f/(sqrtf(gx*gx+gy*gy)+1e-3f);U[i]+=vort*dt*gy*l*Cu[i];V[i]-=vort*dt*gx*l*Cu[i];}
  f dg=expf(-drag*dt); for(int i=0;i<VN;i++){U[i]=cla(U[i]*dg,-1500,1500);V[i]=cla(V[i]*dg,-1500,1500);}
  // 壓力（紅黑 SOR，暖起動）
  for(int y=1;y<VH-1;y++)for(int x=1;x<VW-1;x++){int i=y*VW+x;Dv[i]=(U[i+1]-U[i-1]+V[i+VW]-V[i-VW])*.5f-EXPN[i];}
  for(int k=0;k<26;k++)for(int c=0;c<2;c++)for(int y=1;y<VH-1;y++){f*p=Pr+y*VW;const f*d=Dv+y*VW;for(int x=1+((y+c)&1);x<VW-1;x+=2)p[x]+=1.72f*((p[x-1]+p[x+1]+p[x-VW]+p[x+VW]-d[x])*.25f-p[x]);}
  for(int y=1;y<VH-1;y++)for(int x=1;x<VW-1;x++){int i=y*VW+x;U[i]-=(Pr[i+1]-Pr[i-1])*.5f;V[i]-=(Pr[i+VW]-Pr[i-VW])*.5f;}
  for(int x=0;x<VW;x++){U[x]=U[x+VW];V[x]=V[x+VW];U[(VH-1)*VW+x]=0;V[(VH-1)*VW+x]=0;}
  // 速度自搬移
  f h=dt*.5f; for(int y=0;y<VH;y++)for(int x=0;x<VW;x++){int i=y*VW+x;f a=x-U[i]*h,b=y-V[i]*h;Ua[i]=bi(U,VW,VH,a,b);Va[i]=bi(V,VW,VH,a,b);} memcpy(U,Ua,sizeof U);memcpy(V,Va,sizeof V);
  // 溫度：MacCormack
  #define VEL f u=bi(U,VW,VH,x*.5f,y*.5f)*dt,v=bi(V,VW,VH,x*.5f,y*.5f)*dt
  for(int y=0;y<GH;y++)for(int x=0;x<GW;x++){VEL;Tn[y*GW+x]=bi(T,GW,GH,x-u,y-v);}
  for(int y=0;y<GH;y++)for(int x=0;x<GW;x++){VEL;Tb[y*GW+x]=bi(Tn,GW,GH,x+u,y+v);}
  for(int y=0;y<GH;y++)for(int x=0;x<GW;x++){VEL;int i=y*GW+x;f a=cla(x-u,0,GW-1.001f),b=cla(y-v,0,GH-1.001f);const f*r=T+(int)b*GW+(int)a;f lo=fminf(fminf(r[0],r[1]),fminf(r[GW],r[GW+1])),hi=fmaxf(fmaxf(r[0],r[1]),fmaxf(r[GW],r[GW+1]));f t=cla(Tn[i]+.5f*(T[i]-Tb[i]),lo,hi);t-=dt*cool*(.35f+t*.9f);Tb[i]=t>0?t:0;}
  memcpy(T,Tb,sizeof T);
}
