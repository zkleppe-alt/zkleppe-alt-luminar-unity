using System;
class Bot {
  static void Main(){
    foreach (var skill in new[]{0.2f,0.5f,0.8f,1f}) {
      int N=300; int[] tiers=new int[5]; long sum=0; int best=0;
      for(int g=0;g<N;g++){
        var r=new Random(g*7+1); var S=new LuminarSurfRules(g+1); S.Begin();
        float dt=1/60f; float tapT=0; int dir=-1; float popAim=(float)((r.NextDouble()-0.5)*0.5*(1.2-skill));
        int frames=0; bool done=false;
        while(!done && frames<60*400){ frames++;
          var p=new LuminarSurfRules.Pad();
          switch(S.phase){
            case LuminarSurfRules.Phase.Lineup: tapT-=dt; if(tapT<=0){p.ride=true; tapT=0.18f+(1-skill)*0.25f;} break;
            case LuminarSurfRules.Phase.Pop: if(S.popT>0.05f && S.popRing<=0.18f+popAim){p.ride=true; popAim=(float)((r.NextDouble()-0.5)*0.5*(1.2-skill));} break;
            case LuminarSurfRules.Phase.Ride:
              if(S.air!=null){ if(S.air.spinT<=S.air.spin+0.01f && S.air.vy>2f && skill>0.45f && S.air.spinT<LuminarSurfRules.PI*(skill>0.9f?2:1)) p.ride=true; p.stallHeld=skill>0.7f && S.air.vy<2f; break; }
              bool barrelOn = S.W.hollow && S.LipOpen()>0.5f && skill>0.6f && S.x<3f;
              if(barrelOn){ p.x=1; p.y=(0.5f-S.s)*2f; p.stallHeld = S.x>0.2f+ (1-skill); }
              else {
                // pump: go down to the bottom, then up to the lip; stay near the curl
                if(dir<0 && S.s<0.18f) dir=1; if(dir>0 && S.s>0.95f) dir=-1;
                float mx=Math.Max(0.25f,Math.Min(1.1f,0.25f+0.2f*(S.x-0.5f))); float ang = dir>0 ? mx : -mx;
                if(S.x>8f && skill>0.5f){ p.x=-1; p.y=0; } // cutback
                else { p.x=(float)Math.Cos(ang); p.y=(float)Math.Sin(ang); }
                if(r.NextDouble()<(1-skill)*0.03) { p.x=-p.x; }
              }
              break;
            case LuminarSurfRules.Phase.Results: done=true; break;
          }
          S.Tick(dt,p);
        }
        int ti=Array.IndexOf(LuminarSurfRules.Tiers,LuminarSurfRules.TierFor(S.score)); tiers[ti]++; sum+=S.score; best=Math.Max(best,S.score);
      }
      Console.WriteLine($"skill {skill}: mean {sum/N} best {best}  narrow {tiers[0]} gold {tiers[1]} silver {tiers[2]} bronze {tiers[3]} drift {tiers[4]}");
    }
  }
}
