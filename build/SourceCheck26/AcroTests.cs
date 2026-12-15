using System;
namespace Mayday.Flight {public class FlightSim{public float Pitch,Roll,PitchRate,Speed=75;public bool OnGround;}}
class Test{
 static void Main(){
 foreach(float sign in new[]{-1f,1f})foreach(bool loop in new[]{true,false}){
  var s=new Mayday.Flight.FlightSim();float gamma=0,total=0;
  for(int i=0;i<2000&&Math.Abs(total)<360;i++){
   float p=loop?sign:0,r=loop?0:sign,pr=p*6,rr=r*40;
   CrewOps.FreeFlight(s,p,r,ref pr,ref rr);
   s.PitchRate=pr;s.Pitch+=pr*.02f;
   s.Roll=CrewOps.FreeRoll(s.Roll+rr*.02f,0,0);
   gamma=CrewOps.FreePath(gamma+pr*.02f,s,.02f);
   if(Math.Abs(s.Pitch-gamma)>12||Math.Abs(s.Pitch)>180||Math.Abs(s.Roll)>180)throw new Exception();
   total+=(loop?pr:rr)*.02f;
  }
  if(!(total*sign>=360))throw new Exception();
  Console.WriteLine((loop?"loop ":"roll ")+total);
 }
 }
}
