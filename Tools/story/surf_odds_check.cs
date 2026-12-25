using System;
// Plays whole sessions and heats at every break with simple players (no Unity needed; compile with LuminarSurfRules.cs):
//   lazy: taps RIDE when a wave's offered, then hands off; short: the same, but takes the short side; masher: random stick and
//   JUMP; carver: down and up the face; jumper: holds JUMP down the face, flies off the lip, grabs and spins.
class SurfOddsCheck {
  static void Main() {
    foreach (var who in new[]{"lazy","short","masher","carver","jumper"}) foreach (var sp in LuminarSurfRules.Spots) foreach (var heat in new[]{-1,0}) {
      int N=50, rode=0, wipes=0, airs=0, bad=0; long sum=0; float ride=0; var tiers=new int[5]; var places=new int[5];
      for (int g=0; g<N; g++) {
        var S=new LuminarSurfRules(g+11); S.Begin(sp.key,heat); var r=new Random(g+3); int dir=-1; float pt=0,mt=0,mx=1,my=0; bool was=false;
        for (int f=0; f<30*700 && S.phase!=LuminarSurfRules.Phase.Results; f++) {
          float dt=1/30f; var p=new LuminarSurfRules.Pad(); bool riding=S.phase==LuminarSurfRules.Phase.Ride;
          if (who=="masher") { pt-=dt; if(pt<=0)pt=.5f; p.rideHeld=pt>.25f; mt-=dt; if(mt<=0){mt=.6f;double a=r.NextDouble()*6.28;mx=(float)Math.Cos(a);my=(float)Math.Sin(a);} if(riding){p.x=mx;p.y=my;} }
          else {
            if (S.phase==LuminarSurfRules.Phase.Paddle && S.offer!=null && S.commit==null) p.rideHeld=!was;
            if (who=="short" && S.phase==LuminarSurfRules.Phase.Pop && S.W.better) p.x=-1;
            if ((who=="carver"||who=="jumper") && riding && S.air==null) {
              if (S.floatT>0) { p.x=S.floatT>.5f?.5f:1f; p.y=S.floatT>.5f?-1f:0f; }
              else { if(dir<0&&S.s<.18f)dir=1; if(dir>0&&S.s>.93f)dir=-1; p.x=S.x<2?.9f:.45f; p.y=dir*.9f; if(S.x>13){p.x=-1;p.y=0;} if(who=="jumper") p.rideHeld=dir<0?S.s<.8f:S.s<.9f; }
            }
            if (who=="jumper" && S.air!=null) { if(S.air.grabName==null){p.grab=true;p.y=1;} else p.grabHeld=true; p.rideHeld=S.air.t<.3f&&S.air.t>.1f&&!S.air.small; }
          }
          p.ride=p.rideHeld&&!was; was=p.rideHeld; bool aired=S.air!=null;
          S.Tick(dt,p); if(riding)ride+=dt; if(!aired&&S.air!=null&&!S.air.small)airs++; if (riding && S.phase==LuminarSurfRules.Phase.Wipe) wipes++; if (float.IsNaN(S.x+S.v+S.px+S.pz+S.s+S.th)) bad++;
        }
        sum+=S.score; rode+=S.wavesRidden; if(heat>=0) places[S.place]++; else tiers[Array.IndexOf(LuminarSurfRules.Tiers,S.tier)]++;
      }
      Console.WriteLine($"{who,-7}{sp.key,-10}{(heat<0?"session":"round 1")} score {sum/N,6} ride {ride/rode:0.0}s airs {airs/(float)rode:0.0} falls {wipes/(float)rode:0.00} {(bad>0?"NaN!":"")} " + (heat>=0?$"1st-4th {places[1]}/{places[2]}/{places[3]}/{places[4]}":$"narrow {tiers[0]} gold {tiers[1]} silver {tiers[2]} bronze {tiers[3]} drift {tiers[4]}"));
    }
  }
}
