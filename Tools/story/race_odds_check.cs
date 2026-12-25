// Rides the steeplechase out with model riders (Assets/Luminar/Scripts/LuminarRaceRules.cs). Compile with that file and run with dotnet.
using System; using System.Collections.Generic;
public static class P { public static void Main(){
  foreach(var key in new[]{"hearthvale","ironhold","dusthaven"}){ var c=LuminarRaceRules.Build(LuminarRaceRules.Def(key)); int LAPS=c.laps; Console.WriteLine(key); Console.WriteLine($"lap {c.len:0} m x{LAPS}, min radius {Min(c.rad):0.0}");
  var rnd=new Random(5);
  // model: (name, beat error sd as fraction of a stride, chance to try a jump well: sd seconds of jump timing, urge policy: stamina rest threshold)
  var models=new (string,double,double)[]{("first try",0.20,0.30),("getting it",0.13,0.18),("good",0.08,0.11),("great",0.05,0.07)};
  foreach(var pace in new[]{ key=="hearthvale"?LuminarRaceRules.HearthvalePace: key=="ironhold"?LuminarRaceRules.IronholdPace: LuminarRaceRules.DusthavenPace }) foreach(var mount in new[]{0,2}) { LuminarRaceRules.RivalPace[0]=pace[0];LuminarRaceRules.RivalPace[1]=pace[1];LuminarRaceRules.RivalPace[2]=pace[2]; Console.WriteLine("pace "+pace[2]+" mount "+LuminarRaceRules.Horses[mount].name);
  foreach(var md in models){ int[] places=new int[5]; double tsum=0; int N=150;
   for(int n=0;n<N;n++){ var rivals=LuminarRaceRules.Field(LuminarRaceRules.Horses[mount], out var me); float t=0, dt=1/60f; bool resting=false; float nextTap=0; bool jumpPlanned=false; float jumpAt=0;
    // the player taps once a stride near the beat with gaussian error
    float tapPhase= (float)(rnd.NextDouble()); 
    while(me.prog < c.len*LAPS && t<200){ 
      // urge policy
      if(me.stamina<0.25f) resting=true; if(me.stamina>0.8f) resting=false;
      float f=me.phase-(float)Math.Floor(me.phase);
      if(!resting && !me.tired){ // plan a tap each stride at beat+error
        if(me.phase>=nextTap){ LuminarRaceRules.Urge(me); double err=Gauss(rnd)*md.Item2; nextTap=(float)(Math.Floor(me.phase)+1+err); }
      } else nextTap=(float)Math.Floor(me.phase)+1;
      // jump: when the take-off line approaches, press at line + error seconds
      var J=LuminarRaceRules.NextFence(c,me,40); 
      if(J!=null){ float to=(J.Value.d-c.takeoff)-me.prog; float tt=to/Math.Max(4f,me.v); if(!jumpPlanned){ jumpPlanned=true; jumpAt=t+tt+(float)(Gauss(rnd)*md.Item3); } if(jumpPlanned && t>=jumpAt){ var res=LuminarRaceRules.Jump(c,me); jumpPlanned=false; if(res==LuminarRaceRules.Leap.Early) {} } }
      LuminarRaceRules.Step(c,me,rivals,me.lane,false,dt); t+=dt;
      foreach(var r in rivals) if(!r.finished && r.prog>=c.len*LAPS){ r.finished=true; r.finishTime=t; }
    }
    int place=1; foreach(var r in rivals){ if(r.finished && r.finishTime<t) place++; } places[place]++; tsum+=t; }
   Console.WriteLine($"  {md.Item1,-11} win {100.0*places[1]/N,5:0.0}%  2nd {100.0*places[2]/N,5:0.0}%  3rd {100.0*places[3]/N,5:0.0}%  4th {100.0*places[4]/N,5:0.0}%  avg {tsum/N:0.0}s");
  } }
  }
  // rivals' own times
  var c2=LuminarRaceRules.RoyalParkCourse();
  var rv=LuminarRaceRules.Field(LuminarRaceRules.Horses[0], out var m2); float tt2=0; while(tt2<200){ LuminarRaceRules.Step(c2,m2,rv,0,false,1/60f); tt2+=1/60f; foreach(var r in rv) if(!r.finished && r.prog>=c2.len*3){ r.finished=true; r.finishTime=tt2; } if(rv.TrueForAll(x=>x.finished)) break; }
  foreach(var r in rv) Console.WriteLine($"rival {r.mount.name} {r.finishTime:0.0}s");
 }
 static float Min(List<float> l){ float m=1e9f; foreach(var x in l) m=Math.Min(m,x); return m; }
 static double Gauss(Random r)=>Math.Sqrt(-2*Math.Log(1-r.NextDouble()))*Math.Cos(2*Math.PI*r.NextDouble());
}
