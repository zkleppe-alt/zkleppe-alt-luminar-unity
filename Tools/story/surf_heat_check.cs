using System; using System.Collections.Generic;
class Bot {
  static void Main(string[] a){
    foreach (var sp in LuminarSurfRules.Spots) foreach (var tricks in new[]{false,true}) foreach (var skill in new[]{0.7f}) foreach (var round in new[]{0,1,2}) if(a.Length==0 || (sp.key==a[0] && skill>0.6f && skill<0.8f && tricks) || a.Length==1) {
      int N=60; int[] tiers=new int[5]; int[] places=new int[5]; float myTot=0, rivTop=0; int nInt=0; long sum=0; float tsum=0; long rid=0; var tal=new Dictionary<string,int>(); int caught=0, inside=0, wipes=0, fl=0, outr=0, rails=0;
      for(int g=0;g<N;g++){
        var r=new Random(g*7+1); var S=new LuminarSurfRules(g+1); S.Begin(sp.key, round);
        float dt=1/30f; float tapT=0; float pumpT2=0; int dir=-1; float popAim=0; int serial=0;
        for(int f=0; f<30*700; f++){
          var p=new LuminarSurfRules.Pad();
          if(S.phase==LuminarSurfRules.Phase.Paddle){
            var w=S.Nearest; float tx = w!=null? w.peakX + w.dir*4f : 0f, tz=6f;
            bool go = w!=null && !S.rivals.Exists(q=>q.state==1&&q.w==w) && !w.broken && w.crestZ - S.pz < w.F + 9f && w.crestZ - S.pz > 0f && Math.Abs(S.px-tx)<8f && w.g>0.6f;
            if(go){ p.x=0; p.y=-1; tapT-=dt; if(tapT<=0){p.ride=true; tapT=0.22f+(1-skill)*0.3f;} }
            else { foreach(var ww in S.waves){ float zz=ww.crestZ-S.pz; if(ww.broken && zz>-3f && zz<0.5f && r.NextDouble()<skill*0.5) p.stall=true; } float dx=tx-S.px, dz=tz-S.pz; float m=(float)Math.Sqrt(dx*dx+dz*dz); if(m>1.5f){p.x=dx/m;p.y=dz/m; tapT-=dt; if(tapT<=0 && m>8){p.ride=true;tapT=0.6f;}} else {p.x=0;p.y=0.4f;} }
          } else if(S.phase==LuminarSurfRules.Phase.Pop){ if(S.popT>0.05f && S.popRing<=0.18f+popAim){p.ride=true; popAim=(float)((r.NextDouble()-0.5)*0.5*(1.2-skill));} }
          else if(S.phase==LuminarSurfRules.Phase.Ride){
            if(S.meter>=1f && tricks){ p.grab=true; p.trick=true; }
            else if(S.air!=null){ if(S.air.spinT<=S.air.spin+0.01f && S.air.vy>2f && skill>0.45f && S.air.spinT<LuminarSurfRules.PI) p.ride=true; p.stallHeld=skill>0.7f && S.air.vy<2f;
              if(tricks){ if(S.air.grabName==null && S.air.t>0.05f){p.grab=true; p.x=(float)(r.NextDouble()*2-1); p.y=(float)(r.NextDouble()*2-1);} else if(S.air.grabName!=null) p.grabHeld=true;
                if(S.air.flip==null && S.air.t<0.05f && S.air.vy>6.5f && r.NextDouble()<skill){p.trick=true; p.x=0; p.y=1;} } }
            else if(tricks && S.s>0.88f && S.x<5f && S.lipTrickT<=0 && r.NextDouble()<0.08){ p.trick=true; p.x=(float)(r.NextDouble()*2-1); p.y=(float)(r.NextDouble()*2-1); }
            else if(tricks && S.hangT>0 && S.hangT<1.6f){ p.trickHeld=true; }
            else if(tricks && S.s<0.5f && Math.Abs(S.rail)<0.3f && r.NextDouble()<0.01){ p.trickHeld=true; }
            else if(S.floatT>0f){ if(S.floatT>0.35f+(1-skill)*0.8f){p.x=0.5f;p.y=-1f;} else {p.x=1f;p.y=0f;} }
            else {
              pumpT2-=dt; if(pumpT2<=0 && Math.Sin(S.th)<0){p.ride=true; pumpT2=0.5f+(float)r.NextDouble()*0.3f;}
              bool barrelOn = S.LipOpen()>0.5f && skill>0.6f && S.x<3f;
              if(barrelOn){ p.x=1; p.y=(0.5f-S.s)*2f; p.stallHeld = S.x>0.2f+(1-skill); }
              else { if(dir<0&&S.s<0.18f)dir=1; if(dir>0&&S.s>0.95f)dir=-1; float mx=Math.Max(0.25f,Math.Min(1.1f,0.25f+0.2f*(S.x-0.5f))); float ang=dir>0?mx:-mx;
                if(S.x>8f && skill>0.5f){p.x=-1;p.y=0;} else {p.x=(float)Math.Cos(ang);p.y=(float)Math.Sin(ang);} if(r.NextDouble()<(1-skill)*0.03) p.x=-p.x; }
            }
          } else if(S.phase==LuminarSurfRules.Phase.Results) break;
          S.Tick(dt,p); if(a.Length>5&&g==0&&S.phase==LuminarSurfRules.Phase.Ride&&f%5==0 && S.t<60f) Console.WriteLine($"    x{S.x:0.0} s{S.s:0.00} th{S.th:0.00} v{S.v:0.0} rail{S.rail:0.00} curl{S.W.CurlX:0.0} broken{S.W.broken} jump{S.W.jump}");
          if(S.callSerial!=serial){serial=S.callSerial; if(a.Length>2){var m=System.Text.RegularExpressions.Regex.Match(S.lastCall,@"^([A-Z' ]+?)[ 0-9.s·GRAB]*\+(\d+)"); if(m.Success){string k=m.Groups[1].Value.Trim(); tal[k]=(tal.ContainsKey(k)?tal[k]:0)+int.Parse(m.Groups[2].Value);}} if(S.lastCall.StartsWith("CAUGHT INSIDE"))inside++; if(S.lastCall.StartsWith("POP"))caught++; if(S.lastCall.Contains("WHITEWATER")||S.lastCall.Contains("CLOSED")||S.lastCall.Contains("OVER-")||S.lastCall.Contains("RAIL")||S.lastCall.Contains("LIP TOOK"))wipes++; if(S.lastCall.StartsWith("FLOAT"))fl++; if(S.lastCall.StartsWith("OUTRAN"))outr++; if(S.lastCall.Contains("RAIL"))rails++; if(a.Length>0&&g==0)Console.WriteLine($"  {S.t:0} {S.lastCall}");}
        }
        places[S.place]++; myTot+=S.standings.Find(q=>q.you).total; rivTop+=S.standings.Find(q=>!q.you).total; if(S.interfered)nInt++; sum+=S.score; tsum+=S.sessionT; rid+=S.wavesRidden;
      }
      if(a.Length>2) foreach(var kv in tal) Console.WriteLine($"   {kv.Key}: {kv.Value/N}");
      Console.WriteLine($"{sp.key,-9} {(tricks?"tricks":"plain ")} round {round}: you {myTot/N:0.0} best rival {rivTop/N:0.0} interf {nInt} | 1st {places[1]} 2nd {places[2]} 3rd {places[3]} 4th {places[4]}"); continue; Console.WriteLine($" mean {sum/N} time {tsum/N:0}s rode {rid/(float)N:0.0} inside {inside/(float)N:0.0} wipes {wipes/(float)N:0.0} floaters {fl/(float)N:0.0} outran {outr/(float)N:0.0} rails {rails/(float)N:0.0} | narrow {tiers[0]} gold {tiers[1]} silver {tiers[2]} bronze {tiers[3]} drift {tiers[4]}");
    }
  }
}
