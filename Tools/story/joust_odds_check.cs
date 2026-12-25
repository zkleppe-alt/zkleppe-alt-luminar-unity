// Plays the joust out 20,000 times per opponent with model players (Assets/Luminar/Scripts/LuminarJoustRules.cs). Compile with that file and run with dotnet.
using System;
public static class P { public static void Main(){
  var r=new Random(3);
  // player models: aim error (m, gaussian sd), timing: chance of gold / green / none
  var players=new (string,double,double,double,bool)[]{("first try",0.20,0.20,0.55,false),("getting it",0.13,0.35,0.55,false),("good",0.09,0.55,0.42,false),("good+brace vs champ",0.09,0.55,0.42,true)};
  foreach(var pl in players){ Console.Write($"{pl.Item1,-22}");
   for(int fi=1;fi<5;fi++){ var f=LuminarJoustRules.Foes[fi]; int wins=0,N=20000;
    for(int n=0;n<N;n++){ int me=0,him=0; bool done=false,won=false;
     for(int pass=1;!done;pass++){
       double t=r.NextDouble(); var when=t<pl.Item3?LuminarJoustRules.Timing.Gold:t<pl.Item3+pl.Item4?LuminarJoustRules.Timing.Green:LuminarJoustRules.Timing.None;
       double sway=f.sway; double ex=Gauss(r)*(pl.Item2+sway*0.5), ey=Gauss(r)*(pl.Item2+sway*0.5); float miss=(float)Math.Sqrt(ex*ex+ey*ey);
       int m=LuminarJoustRules.Mine(miss,when,pl.Item5); int h=LuminarJoustRules.His(f,pl.Item5,r);
       if(LuminarJoustRules.Unhorsed(f,m,r)){done=true;won=true;break;}
       if(LuminarJoustRules.KnightUnhorsed(h,pl.Item5,r)){done=true;won=false;break;}
       me+=m; him+=h;
       if(pass>=3&&me!=him){done=true;won=me>him;}
       if(pass>8){done=true;won=me>him;}
     }
     if(won)wins++; }
    Console.Write($"{f.name.Split(' ')[^1],12}: {100.0*wins/N,5:0.0}%");
   } Console.WriteLine(); } }
 static double Gauss(Random r){ return Math.Sqrt(-2*Math.Log(1-r.NextDouble()))*Math.Cos(2*Math.PI*r.NextDouble()); }
}
