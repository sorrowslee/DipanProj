using System;using System.Collections.Generic;using System.Globalization;using System.Text;using System.IO;using UnityEngine;using Dipan.Vfx;
static class Dump{
 static string F(float v)=>v.ToString("0.####",CultureInfo.InvariantCulture);
 static void Main(string[] a){ // out scale combo times...
  var d=new ThunderPalmData();float scale=float.Parse(a[1],CultureInfo.InvariantCulture);int combo=int.Parse(a[2]);
  var sims=new List<(ThunderPalmSim s,Vector2 o,float t0)>();
  for(int i=0;i<combo;i++){var off=d.ComboPlacement(i,scale,out bool left);sims.Add((new ThunderPalmSim(d,scale,left,211+i*53),new Vector2(1.5f,-0.35f)+off,i*0.44f));}
  var sb=new StringBuilder("[");int maxV=0;
  for(int k=3;k<a.Length;k++){float T=float.Parse(a[k],CultureInfo.InvariantCulture);if(k>3)sb.Append(',');sb.Append("{\"T\":"+F(T)+",\"p\":[");bool first=true;
   foreach(var (s,o,t0) in sims){float t=T-t0;if(t<0||t>=d.EndTime)continue;s.Step(t);maxV=Math.Max(maxV,s.Air.V.Count+s.Ground.V.Count);if(!first)sb.Append(',');first=false;
    float side=s.LeftHand?-1:1;
    sb.Append("{\"x\":"+F(o.x)+",\"y\":"+F(o.y)+",\"K\":"+F(s.K)+",\"side\":"+F(side)+",\"seed\":"+(s.Seed%89)+",\"t\":"+F(t)+",\"rev\":"+F(s.Reveal)+",\"dis\":"+F(s.Dissolve)+",\"fl\":"+F(s.Flash)+",\"ch\":"+F(s.Charge)+",\"pre\":"+F(s.Pre)+",\"sc\":"+F(s.Scorch)+",\"em\":"+F(s.Ember)+",\"vis\":"+(s.HandVisible?1:0));
    sb.Append(",\"pc\":["+F(s.PrintCenter.x)+","+F(s.PrintCenter.y)+"],\"hand\":["+F(s.Hand.Center.x)+","+F(s.Hand.Center.y)+","+F(s.Hand.Size)+",1],\"gh\":[");
    for(int g=0;g<s.GhostCount;g++)sb.Append((g>0?",":"")+"["+F(s.Ghosts[g].Center.x)+","+F(s.Ghosts[g].Center.y)+","+F(s.Ghosts[g].Size)+","+F(s.Ghosts[g].Gain)+"]");sb.Append("]");
    void B(string n,ThunderPalmSim.Blob b){sb.Append(",\""+n+"\":["+F(b.Center.x)+","+F(b.Center.y)+","+F(b.Half.x)+","+F(b.Half.y)+","+F(b.A)+"]");}
    B("shade",s.Shade);B("gg",s.GroundGlow);B("wg",s.WristGlow);B("ig",s.ImpactGlow);
    void S(string n,ThunderPalmSim.Strip q){sb.Append(",\""+n+"\":[");for(int i=0;i<q.I.Count;i++){int j=q.I[i];if(i>0)sb.Append(',');sb.Append(F(q.V[j].x)+","+F(q.V[j].y)+","+F(q.UV[j].x)+","+F(q.UV[j].y)+","+F(q.C[j].r)+","+F(q.C[j].a));}sb.Append("]");}
    S("ga",s.Ground);S("aa",s.Air);sb.Append("}");}
   sb.Append("]}");}
  sb.Append("]");File.WriteAllText(a[0],sb.ToString());Console.WriteLine("最多頂點/掌 "+maxV);
 }}
