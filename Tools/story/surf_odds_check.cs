using System; using System.Collections.Generic;
class Bot {
  static void Main(string[] a){
    foreach (var sp in LuminarSurfRules.Spots) foreach (var skill in new[]{0.3f,0.7f,1f}) {
      int N=80; int[] tiers=new int[5]; long sum=0; float tsum=0; long rid=0; int caught=0, inside=0, wipes=0;
      for(int g=0;g<N;g++){
        var r=new Random(g*7+1); var S=new LuminarSurfRules(g+1); S.Begin(sp.key);
        float dt=1/30f; float tapT=0; int dir=-1; float popAim=0; int serial=0;
        for(int f=0; f<30*700; f++){
          var p=new LuminarSurfRules.Pad();
          if(S.phase==LuminarSurfRules.Phase.Paddle){
            var w=S.Nearest; float tx = w!=null? w.peakX + w.dir*4f : 0f, tz=6f;
            bool go = w!=null && !w.broken && w.crestZ - S.pz < w.F + 9f && w.crestZ - S.pz > 0f && Math.Abs(S.px-tx)<8f && w.g>0.6f;
            if(go){ p.x=0; p.y=-1; tapT-=dt; if(tapT<=0){p.ride=true; tapT=0.22f+(1-skill)*0.3f;} }
            else { foreach(var ww in S.waves){ float zz=ww.crestZ-S.pz; if(ww.broken && zz>-3f && zz<0.5f && r.NextDouble()<skill*0.5) p.stall=true; } float dx=tx-S.px, dz=tz-S.pz; float m=(float)Math.Sqrt(dx*dx+dz*dz); if(m>1.5f){p.x=dx/m;p.y=dz/m; tapT-=dt; if(tapT<=0 && m>8){p.ride=true;tapT=0.6f;}} else {p.x=0;p.y=0.4f;} }
          } else if(S.phase==LuminarSurfRules.Phase.Pop){ if(S.popT>0.05f && S.popRing<=0.18f+popAim){p.ride=true; popAim=(float)((r.NextDouble()-0.5)*0.5*(1.2-skill));} }
          else if(S.phase==LuminarSurfRules.Phase.Ride){
            if(S.air!=null){ if(S.air.spinT<=S.air.spin+0.01f && S.air.vy>2f && skill>0.45f && S.air.spinT<LuminarSurfRules.PI) p.ride=true; p.stallHeld=skill>0.7f && S.air.vy<2f; }
            else {
              bool barrelOn = S.LipOpen()>0.5f && skill>0.6f && S.x<3f;
              if(barrelOn){ p.x=1; p.y=(0.5f-S.s)*2f; p.stallHeld = S.x>0.2f+(1-skill); }
              else { if(dir<0&&S.s<0.18f)dir=1; if(dir>0&&S.s>0.95f)dir=-1; float mx=Math.Max(0.25f,Math.Min(1.1f,0.25f+0.2f*(S.x-0.5f))); float ang=dir>0?mx:-mx;
                if(S.x>8f && skill>0.5f){p.x=-1;p.y=0;} else {p.x=(float)Math.Cos(ang);p.y=(float)Math.Sin(ang);} if(r.NextDouble()<(1-skill)*0.03) p.x=-p.x; }
            }
          } else if(S.phase==LuminarSurfRules.Phase.Results) break;
          S.Tick(dt,p);
          if(S.callSerial!=serial){serial=S.callSerial; if(S.lastCall.StartsWith("CAUGHT INSIDE"))inside++; if(S.lastCall.StartsWith("POP"))caught++; if(S.lastCall.Contains("WHITEWATER")||S.lastCall.Contains("CLOSED")||S.lastCall.Contains("OVER-"))wipes++; if(a.Length>0&&g==0)Console.WriteLine($"  {S.t:0} {S.lastCall}");}
        }
        int ti=Array.IndexOf(LuminarSurfRules.Tiers,LuminarSurfRules.TierFor(S.score)); tiers[ti]++; sum+=S.score; tsum+=S.sessionT; rid+=S.wavesRidden;
      }
      Console.WriteLine($"{sp.key,-9} skill {skill}: mean {sum/N} time {tsum/N:0}s rode {rid/(float)N:0.0} inside {inside/(float)N:0.0} wipes {wipes/(float)N:0.0} | narrow {tiers[0]} gold {tiers[1]} silver {tiers[2]} bronze {tiers[3]} drift {tiers[4]}");
    }
  }
}
