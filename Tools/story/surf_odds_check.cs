using System;
// Plays whole sessions and heats at every break with three players (no Unity needed; compile with LuminarSurfRules.cs):
//   lazy: taps RIDE when a wave's offered, then hands off; masher: random stick, RIDE all the time; carver: down and up the face.
class SurfOddsCheck {
  static void Main() {
    foreach (var who in new[]{"lazy","masher","carver"}) foreach (var sp in LuminarSurfRules.Spots) foreach (var heat in new[]{-1,0,2}) {
      int N=60, rode=0, wipes=0, bad=0; long sum=0; float T=0; var tiers=new int[5]; var places=new int[5];
      for (int g=0; g<N; g++) {
        var S=new LuminarSurfRules(g+11); S.Begin(sp.key,heat); var r=new Random(g+3); int dir=-1; float pt=0,mt=0,mx=1,my=0;
        for (int f=0; f<30*700 && S.phase!=LuminarSurfRules.Phase.Results; f++) {
          float dt=1/30f; var p=new LuminarSurfRules.Pad(); bool riding=S.phase==LuminarSurfRules.Phase.Ride;
          if (who=="masher") { pt-=dt; if(pt<=0){p.ride=true;pt=.4f;} mt-=dt; if(mt<=0){mt=.6f;double a=r.NextDouble()*6.28;mx=(float)Math.Cos(a);my=(float)Math.Sin(a);} if(riding){p.x=mx;p.y=my;} }
          else if (S.phase==LuminarSurfRules.Phase.Paddle) p.ride=S.offer!=null;
          else if (who=="carver" && riding && S.air==null) {
            if (S.floatT>0) { p.x=S.floatT>.5f?.5f:1f; p.y=S.floatT>.5f?-1f:0f; }
            else { pt-=dt; if(pt<=0&&Math.Sin(S.th)<0){p.ride=true;pt=.6f;} if(dir<0&&S.s<.18f)dir=1; if(dir>0&&S.s>.95f)dir=-1;
              float m=Math.Max(.25f,Math.Min(1.1f,.25f+.2f*(S.x-.5f))),a=dir>0?m:-m; if(S.x>8)p.x=-1; else {p.x=(float)Math.Cos(a);p.y=(float)Math.Sin(a);} }
          }
          S.Tick(dt,p); if (riding && S.phase==LuminarSurfRules.Phase.Wipe) wipes++; if (float.IsNaN(S.x+S.v+S.px+S.pz)) bad++;
        }
        sum+=S.score; rode+=S.wavesRidden; T+=S.sessionT; if(heat>=0) places[S.place]++; else tiers[Array.IndexOf(LuminarSurfRules.Tiers,S.tier)]++;
      }
      Console.WriteLine($"{who,-7}{sp.key,-10}{(heat<0?"free ":heat==0?"rnd 1":"final")} score {sum/N,6} waves {rode/(float)N:0.0} wipes {wipes/(float)N:0.0} length {T/N:0}s {(bad>0?"NaN!":"")} " + (heat>=0?$"1st-4th {places[1]}/{places[2]}/{places[3]}/{places[4]}":$"narrow {tiers[0]} gold {tiers[1]} silver {tiers[2]} bronze {tiers[3]} drift {tiers[4]}"));
    }
  }
}
